using Ganglion.Adapters;
using Ganglion.Core;
using Ganglion.Safety;
using Ganglion.Simulation;

namespace Ganglion.Runtime.Tests;

public sealed class ExternalBoundaryTests
{
    [Fact]
    public void M4A_StartupLevelReconciliationProducesSemanticInput()
    {
        var sensorTrue = new NeuronId("Sensor.True");
        var sensorFalse = new NeuronId("Sensor.False");
        var sensorUnknown = new NeuronId("Sensor.Unknown");
        var observed = new NeuronId("Observed");

        var network = CreateNetwork(
            [
                new NeuronDefinition(sensorTrue, 1m),
                new NeuronDefinition(sensorFalse, 1m),
                new NeuronDefinition(sensorUnknown, 1m),
                new NeuronDefinition(observed, 1m),
            ],
            [
                new SynapseDefinition(
                    new SynapseId("true-observed"),
                    sensorTrue,
                    observed,
                    1m,
                    NcsTime.Zero),
            ]);

        var source = new VirtualLevelSensorSource(initialValue: true);
        var adapter = CreateBooleanAdapter(
            sensorTrue,
            sensorFalse,
            sensorUnknown);

        var observation = source.Connect(NcsTime.Zero);
        var input = adapter.Encode(observation);

        var simulation = new VirtualSimulation(network);
        RuntimeInputGateway.Inject(simulation.Runtime, input);
        simulation.RunUntilIdle();

        Assert.Equal(SemanticInputKind.Reconciliation, input.Kind);
        Assert.Equal(sensorTrue, input.SourceNeuronId);
        Assert.Contains(
            simulation.Runtime.GeneratedSpikes,
            spike => spike.SourceId == observed);
    }

    [Fact]
    public void M4B_ReconnectReconcilesLevelChangedWhileDisconnected()
    {
        var sensorTrue = new NeuronId("Sensor.True");
        var sensorFalse = new NeuronId("Sensor.False");
        var sensorUnknown = new NeuronId("Sensor.Unknown");
        var observedTrue = new NeuronId("Observed.True");

        var network = CreateNetwork(
            [
                new NeuronDefinition(sensorTrue, 1m),
                new NeuronDefinition(sensorFalse, 1m),
                new NeuronDefinition(sensorUnknown, 1m),
                new NeuronDefinition(observedTrue, 1m),
            ],
            [
                new SynapseDefinition(
                    new SynapseId("true-observed"),
                    sensorTrue,
                    observedTrue,
                    1m,
                    NcsTime.Zero),
            ]);

        var source = new VirtualLevelSensorSource(initialValue: false);
        var adapter = CreateBooleanAdapter(
            sensorTrue,
            sensorFalse,
            sensorUnknown);
        var simulation = new VirtualSimulation(network);

        var first = adapter.Encode(source.Connect(NcsTime.Zero));
        RuntimeInputGateway.Inject(simulation.Runtime, first);
        simulation.RunUntilIdle();

        source.Disconnect();

        var missedEdge = source.Set(
            true,
            NcsTime.FromMilliseconds(5));

        Assert.Null(missedEdge);

        var reconciled = adapter.Encode(
            source.Connect(NcsTime.FromMilliseconds(10)));

        RuntimeInputGateway.Inject(simulation.Runtime, reconciled);
        simulation.RunUntilIdle();

        Assert.Equal(2UL, source.ConnectionGeneration);
        Assert.Equal(SemanticInputKind.Reconciliation, reconciled.Kind);
        Assert.Equal(sensorTrue, reconciled.SourceNeuronId);

        var observedSpike = Assert.Single(
            simulation.Runtime.GeneratedSpikes,
            spike => spike.SourceId == observedTrue);

        Assert.Equal(
            NcsTime.FromMilliseconds(10),
            observedSpike.Timestamp);
    }

    [Fact]
    public void UnknownSensorQualityIsExplicitSemanticInput()
    {
        var sensorTrue = new NeuronId("Sensor.True");
        var sensorFalse = new NeuronId("Sensor.False");
        var sensorUnknown = new NeuronId("Sensor.Unknown");

        var adapter = CreateBooleanAdapter(
            sensorTrue,
            sensorFalse,
            sensorUnknown);

        var input = adapter.Encode(new BooleanObservation(
            true,
            ObservationQuality.Unknown,
            NcsTime.Zero,
            1,
            true));

        Assert.Equal(sensorUnknown, input.SourceNeuronId);
        Assert.Equal(ObservationQuality.Unknown, input.Quality);
    }

    [Fact]
    public void M4C_AllowedActionCompletesAndFeedsBackIntoNetworkDeterministically()
    {
        var first = RunAllowedScenario();
        var second = RunAllowedScenario();

        Assert.Equal(first.IntentSignature, second.IntentSignature);
        Assert.Equal(first.SafetySignature, second.SafetySignature);
        Assert.Equal(first.OutcomeSignature, second.OutcomeSignature);
        Assert.Equal(first.FinalSnapshot, second.FinalSnapshot);

        Assert.Contains("MoveAxis", first.IntentSignature, StringComparison.Ordinal);
        Assert.Contains("|allowed|", first.SafetySignature, StringComparison.Ordinal);
        Assert.Contains("|Completed|", first.OutcomeSignature, StringComparison.Ordinal);
    }

    [Fact]
    public void M4D_DeniedActionNeverInvokesExecutor()
    {
        var scenario = CreateActionScenario();

        var context = new SafetyContextSnapshot(
            "ctx-denied",
            NcsTime.Zero,
            NcsTime.FromMilliseconds(100),
            [new SafetyFact("DoorClosed", false)]);

        scenario.Loop.Inject(CreateTriggerInput(scenario.Trigger, 77));
        scenario.Loop.RunUntilQuiescent(context);

        var decision = Assert.Single(scenario.Loop.SafetyDecisions);

        Assert.False(decision.Allowed);
        Assert.Contains(
            decision.Reasons,
            reason => reason.Code == SafetyReasonCodes.RequiredFactFalse &&
                      reason.FactName == "DoorClosed");
        Assert.Empty(scenario.Executor.Invocations);
        Assert.Empty(scenario.Loop.Outcomes);
    }

    [Fact]
    public void M4E_MissingSafetyContextFailsClosed()
    {
        var scenario = CreateActionScenario();

        scenario.Loop.Inject(CreateTriggerInput(scenario.Trigger, 88));
        scenario.Loop.RunUntilQuiescent(null);

        var decision = Assert.Single(scenario.Loop.SafetyDecisions);

        Assert.False(decision.Allowed);
        Assert.Contains(
            decision.Reasons,
            reason => reason.Code == SafetyReasonCodes.MissingContext);
        Assert.Empty(scenario.Executor.Invocations);
    }

    [Fact]
    public void M4F_ResourceConflictIsIndependentOfInputEnumerationOrder()
    {
        var resource = new ResourceId("Axis1");
        var timestamp = NcsTime.FromMilliseconds(10);

        var intentA = CreateIntent(
            "intent-a",
            "binding-a",
            resource,
            timestamp,
            1);
        var intentB = CreateIntent(
            "intent-b",
            "binding-b",
            resource,
            timestamp,
            2);

        var arbiter = new ExclusiveResourceArbiter();

        var forward = arbiter.Arbitrate([intentA, intentB]);
        var reverse = arbiter.Arbitrate([intentB, intentA]);

        Assert.Equal(
            CanonicalArbitration(forward),
            CanonicalArbitration(reverse));

        Assert.Equal(
            ArbitrationStatus.Selected,
            forward.Single(decision => decision.Intent.Id == intentA.Id).Status);
        Assert.Equal(
            ArbitrationStatus.Rejected,
            forward.Single(decision => decision.Intent.Id == intentB.Id).Status);
    }

    [Fact]
    public void M4G_ExecutorFailureProducesCorrelatedFeedback()
    {
        var scenario = CreateActionScenario(
            failingIntentTypes: ["MoveAxis"]);

        var context = AllowedContext("ctx-failure");

        scenario.Loop.Inject(CreateTriggerInput(scenario.Trigger, 1234));
        scenario.Loop.RunUntilQuiescent(context);

        var outcome = Assert.Single(scenario.Loop.Outcomes);

        Assert.Equal(ActionOutcomeStatus.Failed, outcome.Status);
        Assert.Equal(1234UL, outcome.CorrelationSequence);

        var feedback = Assert.Single(scenario.Loop.FeedbackInputs);
        Assert.Equal(scenario.FailedFeedback, feedback.SourceNeuronId);
        Assert.Equal(1234UL, feedback.CorrelationSequence);

        var failureAck = Assert.Single(
            scenario.Loop.Runtime.GeneratedSpikes,
            spike => spike.SourceId == scenario.FailureAck);

        Assert.Equal(1234UL, failureAck.CorrelationSequence);
    }

    [Fact]
    public void M4F_ClosedLoopRejectsSecondSameTimeIntentForExclusiveResource()
    {
        var trigger = new NeuronId("Trigger");
        var actionA = new NeuronId("Action.A");
        var actionB = new NeuronId("Action.B");
        var completed = new NeuronId("Outcome.Completed");
        var failed = new NeuronId("Outcome.Failed");

        var network = CreateNetwork(
            [
                new NeuronDefinition(trigger, 1m),
                new NeuronDefinition(actionA, 1m),
                new NeuronDefinition(actionB, 1m),
                new NeuronDefinition(completed, 1m),
                new NeuronDefinition(failed, 1m),
            ],
            [
                new SynapseDefinition(
                    new SynapseId("trigger-a"),
                    trigger,
                    actionA,
                    1m,
                    NcsTime.Zero),
                new SynapseDefinition(
                    new SynapseId("trigger-b"),
                    trigger,
                    actionB,
                    1m,
                    NcsTime.Zero),
            ]);

        var executor = new VirtualActionExecutor(new NcsTime(1));
        var safety = CreateSafetyKernel();

        var loop = new ClosedLoopSimulation(
            network,
            [
                new ActionBinding(
                    new ActionBindingId("binding-a"),
                    actionA,
                    "MoveAxis",
                    new ResourceId("Axis1"),
                    "A"),
                new ActionBinding(
                    new ActionBindingId("binding-b"),
                    actionB,
                    "MoveAxis",
                    new ResourceId("Axis1"),
                    "B"),
            ],
            safety,
            executor,
            new OutcomeFeedbackAdapter(new OutcomeFeedbackBinding(
                new SemanticInputBindingId("outcome"),
                CompletedSourceNeuronId: completed,
                FailedSourceNeuronId: failed)));

        loop.Inject(CreateTriggerInput(trigger, 501));
        loop.RunUntilQuiescent(AllowedContext("ctx-conflict"));

        Assert.Equal(2, loop.Intents.Count);
        Assert.Equal(2, loop.ArbitrationDecisions.Count);
        Assert.Single(
            loop.ArbitrationDecisions,
            decision => decision.Status == ArbitrationStatus.Selected);
        Assert.Single(
            loop.ArbitrationDecisions,
            decision => decision.Status == ArbitrationStatus.Rejected);
        Assert.Single(executor.Invocations);
    }

    private static AllowedScenarioResult RunAllowedScenario()
    {
        var scenario = CreateActionScenario();
        var context = AllowedContext("ctx-allowed");

        scenario.Loop.Inject(CreateTriggerInput(scenario.Trigger, 42));
        scenario.Loop.RunUntilQuiescent(context);

        Assert.Single(scenario.Executor.Invocations);
        Assert.Single(
            scenario.Loop.Runtime.GeneratedSpikes,
            spike => spike.SourceId == scenario.CompletionAck);

        return new AllowedScenarioResult(
            string.Join(
                ";",
                scenario.Loop.Intents.Select(static intent =>
                    $"{intent.Id.Value}|{intent.IntentType}|{intent.TargetResourceId.Value}|{intent.CorrelationSequence}")),
            string.Join(
                ";",
                scenario.Loop.SafetyDecisions.Select(static decision =>
                    $"{decision.Id.Value}|{(decision.Allowed ? "allowed" : "denied")}|{string.Join(",", decision.Reasons.Select(reason => reason.Code))}")),
            string.Join(
                ";",
                scenario.Loop.Outcomes.Select(static outcome =>
                    $"{outcome.Id.Value}|{outcome.Status}|{outcome.LogicalTimestamp.Nanoseconds}|{outcome.CorrelationSequence}")),
            RuntimeSnapshotJson.Serialize(scenario.Loop.Simulation.Snapshot()));
    }

    private static ActionScenario CreateActionScenario(
        IEnumerable<string>? failingIntentTypes = null)
    {
        var trigger = new NeuronId("Trigger");
        var action = new NeuronId("Action.Move");
        var completed = new NeuronId("Outcome.Completed");
        var failed = new NeuronId("Outcome.Failed");
        var completionAck = new NeuronId("Completion.Ack");
        var failureAck = new NeuronId("Failure.Ack");

        var network = CreateNetwork(
            [
                new NeuronDefinition(trigger, 1m),
                new NeuronDefinition(action, 1m),
                new NeuronDefinition(completed, 1m),
                new NeuronDefinition(failed, 1m),
                new NeuronDefinition(completionAck, 1m),
                new NeuronDefinition(failureAck, 1m),
            ],
            [
                new SynapseDefinition(
                    new SynapseId("trigger-action"),
                    trigger,
                    action,
                    1m,
                    NcsTime.Zero),
                new SynapseDefinition(
                    new SynapseId("completed-ack"),
                    completed,
                    completionAck,
                    1m,
                    NcsTime.Zero),
                new SynapseDefinition(
                    new SynapseId("failed-ack"),
                    failed,
                    failureAck,
                    1m,
                    NcsTime.Zero),
            ]);

        var executor = new VirtualActionExecutor(
            new NcsTime(1),
            failingIntentTypes);
        var safety = CreateSafetyKernel();

        var loop = new ClosedLoopSimulation(
            network,
            [
                new ActionBinding(
                    new ActionBindingId("move-axis"),
                    action,
                    "MoveAxis",
                    new ResourceId("Axis1"),
                    "Target=100",
                    Priority: 0),
            ],
            safety,
            executor,
            new OutcomeFeedbackAdapter(new OutcomeFeedbackBinding(
                new SemanticInputBindingId("action-outcome"),
                CompletedSourceNeuronId: completed,
                FailedSourceNeuronId: failed)));

        return new ActionScenario(
            loop,
            executor,
            trigger,
            completed,
            failed,
            completionAck,
            failureAck);
    }

    private static ReferenceSafetyKernel CreateSafetyKernel() =>
        new(new SafetyPolicy(
            new SafetyPolicyVersion("policy-v1"),
            ["DoorClosed"]));

    private static SafetyContextSnapshot AllowedContext(
        string version) =>
        new(
            version,
            NcsTime.Zero,
            NcsTime.FromMilliseconds(100),
            [new SafetyFact("DoorClosed", true)]);

    private static SemanticInput CreateTriggerInput(
        NeuronId sourceId,
        ulong correlationSequence) =>
        new(
            new SemanticInputBindingId("test-trigger"),
            sourceId,
            NcsTime.Zero,
            1m,
            SemanticInputKind.Observation,
            ObservationQuality.Good,
            1,
            correlationSequence);

    private static BooleanSensoryAdapter CreateBooleanAdapter(
        NeuronId trueSource,
        NeuronId falseSource,
        NeuronId unknownSource) =>
        new(new BooleanSensoryBinding(
            new SemanticInputBindingId("virtual-level"),
            SensoryBindingMode.LevelWithReconciliation,
            trueSource,
            falseSource,
            unknownSource));

    private static ActionIntent CreateIntent(
        string intentId,
        string bindingId,
        ResourceId resourceId,
        NcsTime timestamp,
        ulong sourceSequence) =>
        new(
            new ActionIntentId(intentId),
            new ActionBindingId(bindingId),
            "MoveAxis",
            resourceId,
            string.Empty,
            timestamp,
            sourceSequence,
            sourceSequence,
            new NetworkVersion("m4-tests"),
            0);

    private static string CanonicalArbitration(
        IEnumerable<ArbitrationDecision> decisions) =>
        string.Join(
            ";",
            decisions
                .OrderBy(static decision => decision.Intent.Id.Value, StringComparer.Ordinal)
                .Select(static decision =>
                    $"{decision.Intent.Id.Value}:{decision.Status}:{decision.ReasonCode}"));

    private static NetworkDefinition CreateNetwork(
        IEnumerable<NeuronDefinition> neurons,
        IEnumerable<SynapseDefinition> synapses) =>
        new(new NetworkVersion("m4-tests"), neurons, synapses);

    private sealed record ActionScenario(
        ClosedLoopSimulation Loop,
        VirtualActionExecutor Executor,
        NeuronId Trigger,
        NeuronId CompletedFeedback,
        NeuronId FailedFeedback,
        NeuronId CompletionAck,
        NeuronId FailureAck);

    private sealed record AllowedScenarioResult(
        string IntentSignature,
        string SafetySignature,
        string OutcomeSignature,
        string FinalSnapshot);
}
