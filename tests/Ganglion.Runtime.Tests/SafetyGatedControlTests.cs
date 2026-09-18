using System.Text;
using Ganglion.Adapters;
using Ganglion.Authoring;
using Ganglion.Compiler;
using Ganglion.Control;
using Ganglion.Core;
using Ganglion.Hosting;
using Ganglion.Safety;

namespace Ganglion.Runtime.Tests;

public sealed class SafetyGatedControlTests
{
    [Fact]
    public void M11A_AllowedIntentExecutesAndFeedbackReturnsToRuntime()
    {
        var loaded =
            Load(
                FeedbackProgram(
                    "Allowed",
                    feedbackLoopsToAction: false));

        var executor =
            CompletedExecutor(
                NcsTime.FromMilliseconds(1));

        var control =
            CreateControl(
                loaded,
                executor,
                FeedbackTo(
                    "Allowed::Done"));

        control.Submit(
            Input(
                "Allowed::Input",
                NcsTime.Zero,
                10));

        var result =
            control.RunUntilQuiescent(
                AllowedContext(
                    validUntil:
                        NcsTime.FromMilliseconds(100)));

        Assert.Equal(
            ControlSessionState.Active,
            result.State);
        Assert.Equal(
            NcsTime.FromMilliseconds(1),
            result.CurrentTime);
        Assert.Single(
            executor.Invocations);
        Assert.Single(
            control.SafetyHistory);
        Assert.True(
            control.SafetyHistory[0].Allowed);
        Assert.Single(
            control.OutcomeHistory);
        Assert.Single(
            control.FeedbackHistory);

        var feedback =
            control.FeedbackHistory[0];

        Assert.Equal(
            new NeuronId(
                "Allowed::Done"),
            feedback.SourceNeuronId);
        Assert.Equal(
            executor.Invocations[0]
                .CorrelationSequence,
            feedback.CorrelationSequence);
    }

    [Fact]
    public void M11B_DeniedSafetyNeverExecutes()
    {
        var loaded =
            Load(
                FeedbackProgram(
                    "Denied",
                    false));

        var executor =
            CompletedExecutor(
                NcsTime.FromMilliseconds(1));

        var control =
            CreateControl(
                loaded,
                executor,
                FeedbackTo(
                    "Denied::Done"));

        control.Submit(
            Input(
                "Denied::Input",
                NcsTime.Zero,
                1));

        var result =
            control.RunUntilQuiescent(
                DeniedContext());

        Assert.Equal(
            ControlSessionState.Active,
            result.State);
        Assert.Empty(
            executor.Invocations);

        var decision =
            Assert.Single(
                control.SafetyHistory);

        Assert.False(
            decision.Allowed);
        Assert.Contains(
            decision.Reasons,
            static reason =>
                reason.Code ==
                SafetyReasonCodes.RequiredFactFalse);
    }

    [Fact]
    public void M11C_MissingSafetyContextFailsClosed()
    {
        var loaded =
            Load(
                FeedbackProgram(
                    "Missing",
                    false));

        var executor =
            CompletedExecutor(
                NcsTime.FromMilliseconds(1));

        var control =
            CreateControl(
                loaded,
                executor,
                FeedbackTo(
                    "Missing::Done"));

        control.Submit(
            Input(
                "Missing::Input",
                NcsTime.Zero,
                1));

        control.RunUntilQuiescent(
            null);

        Assert.Empty(
            executor.Invocations);

        var decision =
            Assert.Single(
                control.SafetyHistory);

        Assert.Contains(
            decision.Reasons,
            static reason =>
                reason.Code ==
                SafetyReasonCodes.MissingContext);
    }

    [Fact]
    public void M11D_ResourceConflictIsOneArbitrationBatch()
    {
        var loaded =
            Load(
                ConflictProgram());

        var executor =
            CompletedExecutor(
                NcsTime.FromMilliseconds(1));

        var arbiter =
            new RecordingArbiter();

        var control =
            CreateControl(
                loaded,
                executor,
                FeedbackTo(
                    "Conflict::Done"),
                arbiter);

        control.Submit(
            Input(
                "Conflict::Input",
                NcsTime.Zero,
                1));

        control.RunUntilQuiescent(
            AllowedContext(
                NcsTime.FromMilliseconds(100)));

        Assert.Equal(
            1,
            arbiter.CallCount);
        Assert.Equal(
            2,
            Assert.Single(
                arbiter.BatchSizes));

        Assert.Equal(
            2,
            control.ArbitrationHistory.Count);
        Assert.Single(
            control.ArbitrationHistory,
            static decision =>
                decision.Status ==
                ArbitrationStatus.Selected);
        Assert.Single(
            control.ArbitrationHistory,
            static decision =>
                decision.Status ==
                ArbitrationStatus.Rejected);

        Assert.Single(
            control.SafetyHistory);
        Assert.Single(
            executor.Invocations);
    }

    [Fact]
    public void M11E_FutureOutcomeFeedbackUsesNormalScheduler()
    {
        var loaded =
            Load(
                FeedbackProgram(
                    "Future",
                    false));

        var executor =
            CompletedExecutor(
                NcsTime.FromMilliseconds(25));

        var control =
            CreateControl(
                loaded,
                executor,
                FeedbackTo(
                    "Future::Done"));

        control.Submit(
            Input(
                "Future::Input",
                NcsTime.Zero,
                99));

        var result =
            control.RunUntilQuiescent(
                AllowedContext(
                    NcsTime.FromMilliseconds(100)));

        Assert.Equal(
            NcsTime.FromMilliseconds(25),
            control.CurrentTime);
        Assert.Equal(
            2,
            result.Steps.Count);
        Assert.True(
            result.Steps[0]
                .RuntimeStep.Advanced);
        Assert.True(
            result.Steps[1]
                .RuntimeStep.Advanced);
        Assert.Single(
            result.Steps[0]
                .FeedbackInputs);
        Assert.Empty(
            result.Steps[1]
                .FeedbackInputs);
    }

    [Fact]
    public void M11F_WrongOutcomeIntentFaultsBeforeFeedback()
    {
        var loaded =
            Load(
                FeedbackProgram(
                    "WrongIntent",
                    false));

        var executor =
            new ScriptedExecutor(
                intent =>
                    [
                        Outcome(
                            intent with
                            {
                                Id =
                                    new ActionIntentId(
                                        "other"),
                            },
                            NcsTime.FromMilliseconds(1)),
                    ]);

        var control =
            CreateControl(
                loaded,
                executor,
                FeedbackTo(
                    "WrongIntent::Done"));

        control.Submit(
            Input(
                "WrongIntent::Input",
                NcsTime.Zero,
                1));

        var result =
            control.RunUntilQuiescent(
                AllowedContext(
                    NcsTime.FromMilliseconds(100)));

        Assert.Equal(
            ControlSessionState.Faulted,
            result.State);
        Assert.Equal(
            ControlFaultKind.InvalidExecutorOutcome,
            result.Fault!.Kind);
        Assert.Empty(
            control.FeedbackHistory);
    }

    [Fact]
    public void M11G_WrongOutcomeCorrelationFaultsBeforeFeedback()
    {
        var loaded =
            Load(
                FeedbackProgram(
                    "WrongCorrelation",
                    false));

        var executor =
            new ScriptedExecutor(
                intent =>
                    [
                        Outcome(
                            intent,
                            NcsTime.FromMilliseconds(1))
                        with
                        {
                            CorrelationSequence =
                                intent.CorrelationSequence + 1,
                        },
                    ]);

        var control =
            CreateControl(
                loaded,
                executor,
                FeedbackTo(
                    "WrongCorrelation::Done"));

        control.Submit(
            Input(
                "WrongCorrelation::Input",
                NcsTime.Zero,
                1));

        var result =
            control.RunUntilQuiescent(
                AllowedContext(
                    NcsTime.FromMilliseconds(100)));

        Assert.Equal(
            ControlFaultKind.InvalidExecutorOutcome,
            result.Fault!.Kind);
        Assert.Empty(
            control.FeedbackHistory);
    }

    [Fact]
    public void M11H_NonFutureOutcomeFaults()
    {
        var loaded =
            Load(
                FeedbackProgram(
                    "NonFuture",
                    false));

        var executor =
            new ScriptedExecutor(
                intent =>
                    [
                        Outcome(
                            intent,
                            NcsTime.Zero),
                    ]);

        var control =
            CreateControl(
                loaded,
                executor,
                FeedbackTo(
                    "NonFuture::Done"));

        control.Submit(
            Input(
                "NonFuture::Input",
                NcsTime.Zero,
                1));

        var result =
            control.RunUntilQuiescent(
                AllowedContext(
                    NcsTime.FromMilliseconds(100)));

        Assert.Equal(
            ControlFaultKind.InvalidExecutorOutcome,
            result.Fault!.Kind);
        Assert.Empty(
            control.FeedbackHistory);
    }

    [Fact]
    public void M11I_DuplicateOutcomeIdFaults()
    {
        var loaded =
            Load(
                FeedbackProgram(
                    "Duplicate",
                    false));

        var executor =
            new ScriptedExecutor(
                intent =>
                {
                    var one =
                        Outcome(
                            intent,
                            NcsTime.FromMilliseconds(1));

                    return
                    [
                        one,
                        one with
                        {
                            LogicalTimestamp =
                                NcsTime.FromMilliseconds(2),
                        },
                    ];
                });

        var control =
            CreateControl(
                loaded,
                executor,
                FeedbackTo(
                    "Duplicate::Done"));

        control.Submit(
            Input(
                "Duplicate::Input",
                NcsTime.Zero,
                1));

        var result =
            control.RunUntilQuiescent(
                AllowedContext(
                    NcsTime.FromMilliseconds(100)));

        Assert.Equal(
            ControlFaultKind.InvalidExecutorOutcome,
            result.Fault!.Kind);
        Assert.Empty(
            control.FeedbackHistory);
    }

    [Fact]
    public void M11J_RuntimeFaultStopsControlBeforeActuation()
    {
        var loaded =
            Load(
                CycleProgram());

        var executor =
            CompletedExecutor(
                NcsTime.FromMilliseconds(1));

        var control =
            CreateControl(
                loaded,
                executor,
                FeedbackTo(
                    "Cycle::Input"));

        control.Submit(
            Input(
                "Cycle::Input",
                NcsTime.Zero,
                1));

        var result =
            control.RunUntilQuiescent(
                AllowedContext(
                    NcsTime.FromMilliseconds(100)));

        Assert.Equal(
            ControlSessionState.Faulted,
            result.State);
        Assert.Equal(
            ControlFaultKind.RuntimeFault,
            result.Fault!.Kind);
        Assert.NotNull(
            result.Fault.RuntimeFault);
        Assert.Empty(
            executor.Invocations);
    }

    [Fact]
    public void M11K_QuiescenceGuardFaultsWithoutWallClockTimeout()
    {
        var loaded =
            Load(
                FeedbackProgram(
                    "Endless",
                    true));

        var executor =
            CompletedExecutor(
                NcsTime.FromMilliseconds(1));

        var control =
            CreateControl(
                loaded,
                executor,
                FeedbackTo(
                    "Endless::Input"));

        control.Submit(
            Input(
                "Endless::Input",
                NcsTime.Zero,
                1));

        var result =
            control.RunUntilQuiescent(
                AllowedContext(
                    NcsTime.FromMilliseconds(1000)),
                maxTimestampSteps: 3);

        Assert.Equal(
            ControlSessionState.Faulted,
            result.State);
        Assert.Equal(
            ControlFaultKind.ControlCycleLimitExceeded,
            result.Fault!.Kind);
        Assert.Equal(
            3,
            result.Steps.Count);
        Assert.Equal(
            3,
            executor.Invocations.Count);
    }

    [Fact]
    public void M11L_ControlEvidenceIsDeterministic()
    {
        var bytes =
            CompileBytes(
                FeedbackProgram(
                    "Stable",
                    false));

        var leftExecutor =
            CompletedExecutor(
                NcsTime.FromMilliseconds(2));
        var rightExecutor =
            CompletedExecutor(
                NcsTime.FromMilliseconds(2));

        var left =
            CreateControl(
                RuntimeArtifactLoader.Load(
                    bytes),
                leftExecutor,
                FeedbackTo(
                    "Stable::Done"));

        var right =
            CreateControl(
                RuntimeArtifactLoader.Load(
                    bytes),
                rightExecutor,
                FeedbackTo(
                    "Stable::Done"));

        var input =
            Input(
                "Stable::Input",
                NcsTime.FromMilliseconds(5),
                123);

        left.Submit(input);
        right.Submit(input);

        var context =
            AllowedContext(
                NcsTime.FromMilliseconds(100));

        var leftResult =
            left.RunUntilQuiescent(
                context);
        var rightResult =
            right.RunUntilQuiescent(
                context);

        Assert.Equal(
            ResultSignature(
                leftResult),
            ResultSignature(
                rightResult));

        Assert.Equal(
            HistorySignature(
                left),
            HistorySignature(
                right));
    }

    [Fact]
    public void M11M_StaleContextDeniesLaterFeedbackTriggeredIntent()
    {
        var loaded =
            Load(
                FeedbackProgram(
                    "Stale",
                    true));

        var executor =
            CompletedExecutor(
                NcsTime.FromMilliseconds(10));

        var control =
            CreateControl(
                loaded,
                executor,
                FeedbackTo(
                    "Stale::Input"));

        control.Submit(
            Input(
                "Stale::Input",
                NcsTime.Zero,
                1));

        var result =
            control.RunUntilQuiescent(
                AllowedContext(
                    NcsTime.FromMilliseconds(5)));

        Assert.Equal(
            ControlSessionState.Active,
            result.State);
        Assert.Single(
            executor.Invocations);
        Assert.Equal(
            2,
            control.SafetyHistory.Count);

        var later =
            control.SafetyHistory[1];

        Assert.False(
            later.Allowed);
        Assert.Contains(
            later.Reasons,
            static reason =>
                reason.Code ==
                SafetyReasonCodes.StaleContext);
    }

    [Fact]
    public void M11N_StopDoesNotActuateOrGenerateFeedback()
    {
        var loaded =
            Load(
                FeedbackProgram(
                    "StopControl",
                    false));

        var executor =
            CompletedExecutor(
                NcsTime.FromMilliseconds(1));

        var control =
            CreateControl(
                loaded,
                executor,
                FeedbackTo(
                    "StopControl::Done"));

        control.Stop();
        control.Stop();

        Assert.Equal(
            ControlSessionState.Stopped,
            control.State);
        Assert.Empty(
            executor.Invocations);
        Assert.Empty(
            control.OutcomeHistory);
        Assert.Empty(
            control.FeedbackHistory);

        Assert.Throws<InvalidOperationException>(
            () => control.Submit(
                Input(
                    "StopControl::Input",
                    NcsTime.Zero,
                    1)));

        Assert.Throws<InvalidOperationException>(
            () => control.RunUntilQuiescent(
                AllowedContext(
                    NcsTime.FromMilliseconds(100))));
    }

    [Fact]
    public void M11O_FeedbackAdmissionFailureIsFailStop()
    {
        var loaded =
            Load(
                FeedbackProgram(
                    "BadFeedback",
                    false));

        var executor =
            CompletedExecutor(
                NcsTime.FromMilliseconds(1));

        var control =
            CreateControl(
                loaded,
                executor,
                FeedbackTo(
                    "Missing::Neuron"));

        control.Submit(
            Input(
                "BadFeedback::Input",
                NcsTime.Zero,
                1));

        var result =
            control.RunUntilQuiescent(
                AllowedContext(
                    NcsTime.FromMilliseconds(100)));

        Assert.Equal(
            ControlSessionState.Faulted,
            result.State);
        Assert.Equal(
            ControlFaultKind.FeedbackFailure,
            result.Fault!.Kind);
        Assert.Empty(
            control.FeedbackHistory);
    }

    [Fact]
    public void M11P_ExactQuiescenceBoundaryDoesNotConsumeExtraStep()
    {
        var loaded =
            Load(
                FeedbackProgram(
                    "Boundary",
                    false));

        var executor =
            CompletedExecutor(
                NcsTime.FromMilliseconds(1));

        var control =
            CreateControl(
                loaded,
                executor,
                FeedbackTo(
                    "Boundary::Done"));

        control.Submit(
            Input(
                "Boundary::Input",
                NcsTime.Zero,
                1));

        var result =
            control.RunUntilQuiescent(
                AllowedContext(
                    NcsTime.FromMilliseconds(100)),
                maxTimestampSteps: 2);

        Assert.Equal(
            ControlSessionState.Active,
            result.State);
        Assert.Null(
            result.Fault);
        Assert.Equal(
            2,
            result.Steps.Count);
        Assert.False(
            control.TryGetNextScheduledTime(
                out _));
    }

    [Fact]
    public void M11Q_DependencyAndVersionGate()
    {
        Assert.Equal(
            "1",
            GanglionControlSession.ContractVersion);
        Assert.Equal(
            "1",
            GanglionRuntimeSession.ContractVersion);

        var references =
            typeof(GanglionControlSession)
                .Assembly
                .GetReferencedAssemblies()
                .Select(static item => item.Name)
                .ToArray();

        Assert.Contains(
            "Ganglion.Hosting",
            references);
        Assert.Contains(
            "Ganglion.Adapters",
            references);
        Assert.Contains(
            "Ganglion.Safety",
            references);
        Assert.Contains(
            "Ganglion.Core",
            references);

        foreach (var forbidden in new[]
                 {
                     "Ganglion.Simulation",
                     "Ganglion.Compiler",
                     "Ganglion.Authoring",
                     "Ganglion.Cli",
                 })
        {
            Assert.DoesNotContain(
                forbidden,
                references);
        }
    }

    [Fact]
    public void InvalidArbitrationResultFailsStop()
    {
        var loaded =
            Load(
                FeedbackProgram(
                    "BadArbiter",
                    false));

        var control =
            CreateControl(
                loaded,
                CompletedExecutor(
                    NcsTime.FromMilliseconds(1)),
                FeedbackTo(
                    "BadArbiter::Done"),
                new MissingDecisionArbiter());

        control.Submit(
            Input(
                "BadArbiter::Input",
                NcsTime.Zero,
                1));

        var result =
            control.RunUntilQuiescent(
                AllowedContext(
                    NcsTime.FromMilliseconds(100)));

        Assert.Equal(
            ControlFaultKind.ArbitrationFailure,
            result.Fault!.Kind);
    }

    [Fact]
    public void InvalidSafetyDecisionFailsStop()
    {
        var loaded =
            Load(
                FeedbackProgram(
                    "BadSafety",
                    false));

        var control =
            new GanglionControlSession(
                loaded,
                new WrongIntentSafetyKernel(),
                CompletedExecutor(
                    NcsTime.FromMilliseconds(1)),
                FeedbackTo(
                    "BadSafety::Done"));

        control.Submit(
            Input(
                "BadSafety::Input",
                NcsTime.Zero,
                1));

        var result =
            control.RunUntilQuiescent(
                AllowedContext(
                    NcsTime.FromMilliseconds(100)));

        Assert.Equal(
            ControlFaultKind.SafetyEvaluationFailure,
            result.Fault!.Kind);
    }

    private static GanglionControlSession CreateControl(
        ValidatedRuntimeArtifact artifact,
        ScriptedExecutor executor,
        OutcomeFeedbackAdapter feedback,
        IActionArbiter? arbiter = null) =>
        new(
            artifact,
            SafetyKernel(),
            executor,
            feedback,
            arbiter);

    private static ReferenceSafetyKernel SafetyKernel() =>
        new(
            new SafetyPolicy(
                new SafetyPolicyVersion(
                    "policy-1"),
                ["Permit"]));

    private static SafetyContextSnapshot AllowedContext(
        NcsTime validUntil) =>
        new(
            "context-1",
            NcsTime.Zero,
            validUntil,
            [
                new SafetyFact(
                    "Permit",
                    true),
            ]);

    private static SafetyContextSnapshot DeniedContext() =>
        new(
            "context-denied",
            NcsTime.Zero,
            NcsTime.FromMilliseconds(100),
            [
                new SafetyFact(
                    "Permit",
                    false),
            ]);

    private static OutcomeFeedbackAdapter FeedbackTo(
        string sourceNeuronId) =>
        new(
            new OutcomeFeedbackBinding(
                new SemanticInputBindingId(
                    "outcome-feedback"),
                CompletedSourceNeuronId:
                    new NeuronId(
                        sourceNeuronId)));

    private static ScriptedExecutor CompletedExecutor(
        NcsTime delay) =>
        new(
            intent =>
                [
                    Outcome(
                        intent,
                        intent.LogicalTimestamp +
                        delay),
                ]);

    private static ActionOutcome Outcome(
        ActionIntent intent,
        NcsTime timestamp)
    {
        var executionId =
            new ActionExecutionId(
                $"{intent.Id.Value}/execution");

        return new ActionOutcome(
            new ActionOutcomeId(
                $"{executionId.Value}/completed"),
            executionId,
            intent.Id,
            ActionOutcomeStatus.Completed,
            timestamp,
            intent.CorrelationSequence);
    }

    private static ValidatedRuntimeArtifact Load(
        string source) =>
        RuntimeArtifactLoader.Load(
            CompileBytes(source));

    private static byte[] CompileBytes(
        string source)
    {
        var result =
            GanglionCompiler.Compile(
                new GanglionCompilation(
                    [
                        new SourceText(
                            "m11.ganglion",
                            source),
                    ]));

        Assert.True(
            result.Success,
            string.Join(
                Environment.NewLine,
                result.Diagnostics.Select(
                    static diagnostic =>
                        $"{diagnostic.Code}: {diagnostic.Message}")));

        return Encoding.UTF8.GetBytes(
            CanonicalArtifactSerializer.Serialize(
                Assert.IsType<CompiledGanglionArtifact>(
                    result.Artifact)));
    }

    private static SemanticInput Input(
        string sourceNeuronId,
        NcsTime timestamp,
        ulong correlation) =>
        new(
            new SemanticInputBindingId(
                "test"),
            new NeuronId(
                sourceNeuronId),
            timestamp,
            1m,
            SemanticInputKind.Observation,
            ObservationQuality.Good,
            1,
            correlation);

    private static string FeedbackProgram(
        string module,
        bool feedbackLoopsToAction) =>
        feedbackLoopsToAction
            ? $$"""
              ganglion 1;
              module {{module}} {
                  input pulse Input;
                  neuron Output accumulator threshold 1.0;
                  connect input_output:
                      Input -> Output
                      weight 1.0
                      delay 0ms;
                  action Act
                      from Output
                      intent "Run"
                      resource "Tool"
                      payload "Payload";
              }
              """
            : $$"""
              ganglion 1;
              module {{module}} {
                  input pulse Input;
                  input pulse Done;
                  neuron Output accumulator threshold 1.0;
                  connect input_output:
                      Input -> Output
                      weight 1.0
                      delay 0ms;
                  action Act
                      from Output
                      intent "Run"
                      resource "Tool"
                      payload "Payload";
              }
              """;

    private static string ConflictProgram() =>
        """
        ganglion 1;
        module Conflict {
            input pulse Input;
            input pulse Done;
            neuron Output accumulator threshold 1.0;
            connect input_output:
                Input -> Output
                weight 1.0
                delay 0ms;
            action First
                from Output
                intent "First"
                resource "Tool"
                payload "One";
            action Second
                from Output
                intent "Second"
                resource "Tool"
                payload "Two";
        }
        """;

    private static string CycleProgram() =>
        """
        ganglion 1;
        module Cycle {
            input pulse Input;
            neuron A accumulator threshold 1.0;
            neuron B accumulator threshold 1.0;
            connect input_a:
                Input -> A
                weight 1.0
                delay 0ms;
            connect a_b:
                A -> B
                weight 1.0
                delay 0ms;
            connect b_a:
                B -> A
                weight 1.0
                delay 0ms;
        }
        """;

    private static string ResultSignature(
        ControlRunResult result) =>
        string.Join(
            "\n",
            [
                result.State.ToString(),
                result.CurrentTime.Nanoseconds.ToString(
                    System.Globalization.CultureInfo.InvariantCulture),
                result.Fault?.Kind.ToString() ??
                "none",
                .. result.Steps.Select(
                    StepSignature),
            ]);

    private static string StepSignature(
        ControlStep step) =>
        string.Join(
            "|",
            [
                step.State.ToString(),
                step.CurrentTime.Nanoseconds.ToString(
                    System.Globalization.CultureInfo.InvariantCulture),
                step.RuntimeStep.Advanced.ToString(),
                string.Join(
                    ",",
                    step.ArbitrationDecisions.Select(
                        static item =>
                            $"{item.Intent.Id.Value}:{item.Status}:{item.ReasonCode}")),
                string.Join(
                    ",",
                    step.SafetyDecisions.Select(
                        static item =>
                            $"{item.Id.Value}:{item.Allowed}:{item.IntentId.Value}")),
                string.Join(
                    ",",
                    step.ActionOutcomes.Select(
                        static item =>
                            $"{item.Id.Value}:{item.Status}:{item.LogicalTimestamp.Nanoseconds}:{item.CorrelationSequence}")),
                string.Join(
                    ",",
                    step.FeedbackInputs.Select(
                        static item =>
                            $"{item.SourceNeuronId.Value}:{item.LogicalTimestamp.Nanoseconds}:{item.CorrelationSequence}")),
                step.Fault?.Kind.ToString() ??
                "none",
            ]);

    private static string HistorySignature(
        GanglionControlSession control) =>
        string.Join(
            "\n",
            [
                string.Join(
                    "|",
                    control.GeneratedSpikes.Select(
                        static spike =>
                            $"{spike.Sequence}:{spike.SourceId.Value}:{spike.Timestamp.Nanoseconds}:{spike.CorrelationSequence}")),
                string.Join(
                    "|",
                    control.ArbitrationHistory.Select(
                        static item =>
                            $"{item.Intent.Id.Value}:{item.Status}")),
                string.Join(
                    "|",
                    control.SafetyHistory.Select(
                        static item =>
                            $"{item.Id.Value}:{item.Allowed}")),
                string.Join(
                    "|",
                    control.OutcomeHistory.Select(
                        static item =>
                            $"{item.Id.Value}:{item.LogicalTimestamp.Nanoseconds}")),
                string.Join(
                    "|",
                    control.FeedbackHistory.Select(
                        static item =>
                            $"{item.SourceNeuronId.Value}:{item.LogicalTimestamp.Nanoseconds}")),
            ]);

    private sealed class ScriptedExecutor(
        Func<ActionIntent, IReadOnlyList<ActionOutcome>>
            execute)
        : IActionExecutor
    {
        private readonly Func<ActionIntent,
            IReadOnlyList<ActionOutcome>>
            execute = execute;

        private readonly List<ActionIntent>
            invocations = [];

        public IReadOnlyList<ActionIntent>
            Invocations =>
            invocations;

        public IReadOnlyList<ActionOutcome> Execute(
            ActionIntent authorizedIntent)
        {
            invocations.Add(
                authorizedIntent);

            return execute(
                authorizedIntent);
        }
    }

    private sealed class RecordingArbiter
        : IActionArbiter
    {
        private readonly ExclusiveResourceArbiter
            inner = new();

        public int CallCount { get; private set; }

        public List<int> BatchSizes { get; } = [];

        public IReadOnlyList<ArbitrationDecision>
            Arbitrate(
                IEnumerable<ActionIntent> intents)
        {
            var materialized =
                intents.ToArray();

            CallCount++;
            BatchSizes.Add(
                materialized.Length);

            return inner.Arbitrate(
                materialized);
        }
    }

    private sealed class MissingDecisionArbiter
        : IActionArbiter
    {
        public IReadOnlyList<ArbitrationDecision>
            Arbitrate(
                IEnumerable<ActionIntent> intents) =>
            [];
    }

    private sealed class WrongIntentSafetyKernel
        : ISafetyKernel
    {
        public SafetyDecision Evaluate(
            ActionIntent intent,
            SafetyContextSnapshot? context) =>
            new(
                new SafetyDecisionId(
                    "wrong"),
                true,
                new ActionIntentId(
                    "other"),
                new SafetyPolicyVersion(
                    "policy"),
                context?.ContextVersion,
                []);
    }
}
