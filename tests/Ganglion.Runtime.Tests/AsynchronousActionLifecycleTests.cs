using System.Text;
using Ganglion.Adapters;
using Ganglion.Authoring;
using Ganglion.Compiler;
using Ganglion.Control;
using Ganglion.Core;
using Ganglion.Hosting;
using Ganglion.Safety;

namespace Ganglion.Runtime.Tests;

public sealed class AsynchronousActionLifecycleTests
{
    [Fact]
    public void M12A_AllowedIntentDispatchesExactlyOnce()
    {
        var dispatcher =
            new RecordingDispatcher();

        var session =
            Create(
                "Dispatch",
                dispatcher,
                FeedbackTo(
                    "Dispatch::Accepted"));

        session.Submit(
            Input(
                "Dispatch::Input",
                NcsTime.Zero,
                1));

        var run =
            session.RunUntilQuiescent(
                AllowedContext());

        Assert.Equal(
            ControlSessionState.Active,
            run.State);
        Assert.Single(
            dispatcher.Invocations);
        Assert.Single(
            session.DispatchHistory);

        var entry =
            Assert.Single(
                session.ExecutionLedger);

        Assert.Null(
            entry.LastStatus);
        Assert.False(
            entry.Terminal);
        Assert.Empty(
            session.OutcomeHistory);
    }

    [Fact]
    public void M12B_SafetyDenialDoesNotDispatch()
    {
        var dispatcher =
            new RecordingDispatcher();

        var session =
            Create(
                "DeniedLifecycle",
                dispatcher,
                FeedbackTo(
                    "DeniedLifecycle::Accepted"));

        session.Submit(
            Input(
                "DeniedLifecycle::Input",
                NcsTime.Zero,
                1));

        session.RunUntilQuiescent(
            DeniedContext());

        Assert.Empty(
            dispatcher.Invocations);
        Assert.Empty(
            session.ExecutionLedger);

        var decision =
            Assert.Single(
                session.SafetyHistory);

        Assert.False(
            decision.Allowed);
    }

    [Fact]
    public void M12C_ResourceRejectionDoesNotDispatch()
    {
        var dispatcher =
            new RecordingDispatcher();

        var session =
            CreateFromSource(
                ConflictProgram(),
                dispatcher,
                FeedbackTo(
                    "AsyncConflict::Accepted"));

        session.Submit(
            Input(
                "AsyncConflict::Input",
                NcsTime.Zero,
                1));

        session.RunUntilQuiescent(
            AllowedContext());

        Assert.Equal(
            2,
            session.ArbitrationHistory.Count);
        Assert.Single(
            dispatcher.Invocations);
        Assert.Single(
            session.ExecutionLedger);
    }

    [Fact]
    public void M12D_RuntimeQuiescesWithPendingExecution()
    {
        var dispatcher =
            new RecordingDispatcher();

        var session =
            Create(
                "Pending",
                dispatcher,
                FeedbackTo(
                    "Pending::Accepted"));

        session.Submit(
            Input(
                "Pending::Input",
                NcsTime.Zero,
                1));

        var run =
            session.RunUntilQuiescent(
                AllowedContext());

        Assert.Equal(
            ControlSessionState.Active,
            run.State);
        Assert.Single(
            session.ExecutionLedger);
        Assert.False(
            session.TryGetNextScheduledTime(
                out _));
    }

    [Fact]
    public void M12E_AcceptedOutcomeUpdatesLedgerAndFeedback()
    {
        var session =
            DispatchedSession(
                "AcceptedLifecycle",
                out var receipt);

        var outcome =
            Outcome(
                receipt,
                ActionOutcomeStatus.Accepted,
                NcsTime.FromMilliseconds(1));

        var ingress =
            session.SubmitOutcome(
                outcome);

        Assert.Equal(
            ActionOutcomeIngressStatus.Accepted,
            ingress.Status);
        Assert.NotNull(
            ingress.FeedbackInput);

        var entry =
            Assert.Single(
                session.ExecutionLedger);

        Assert.Equal(
            ActionOutcomeStatus.Accepted,
            entry.LastStatus);
        Assert.False(
            entry.Terminal);
        Assert.Single(
            session.OutcomeHistory);
        Assert.Single(
            session.FeedbackHistory);
    }

    [Fact]
    public void M12F_AcceptedStartedCompletedBecomesTerminal()
    {
        var session =
            DispatchedSession(
                "Lifecycle",
                out var receipt);

        AssertAccepted(
            session.SubmitOutcome(
                Outcome(
                    receipt,
                    ActionOutcomeStatus.Accepted,
                    NcsTime.FromMilliseconds(1))));

        AssertAccepted(
            session.SubmitOutcome(
                Outcome(
                    receipt,
                    ActionOutcomeStatus.Started,
                    NcsTime.FromMilliseconds(2))));

        AssertAccepted(
            session.SubmitOutcome(
                Outcome(
                    receipt,
                    ActionOutcomeStatus.Completed,
                    NcsTime.FromMilliseconds(3))));

        var entry =
            Assert.Single(
                session.ExecutionLedger);

        Assert.Equal(
            ActionOutcomeStatus.Completed,
            entry.LastStatus);
        Assert.True(
            entry.Terminal);
        Assert.Equal(
            3,
            session.OutcomeHistory.Count);
    }

    [Theory]
    [InlineData(ActionOutcomeStatus.Started)]
    [InlineData(ActionOutcomeStatus.Completed)]
    [InlineData(ActionOutcomeStatus.Failed)]
    [InlineData(ActionOutcomeStatus.Cancelled)]
    public void M12G_IntermediateStatusesMayBeOmitted(
        ActionOutcomeStatus firstStatus)
    {
        var session =
            DispatchedSession(
                $"Omit{firstStatus}",
                out var receipt);

        var ingress =
            session.SubmitOutcome(
                Outcome(
                    receipt,
                    firstStatus,
                    NcsTime.FromMilliseconds(1)));

        AssertAccepted(ingress);

        var entry =
            Assert.Single(
                session.ExecutionLedger);

        Assert.Equal(
            firstStatus,
            entry.LastStatus);
    }

    [Fact]
    public void M12H_UnknownExecutionFaults()
    {
        var session =
            DispatchedSession(
                "Unknown",
                out var receipt);

        var outcome =
            Outcome(
                receipt with
                {
                    ExecutionId =
                        new ActionExecutionId(
                            "unknown-execution"),
                },
                ActionOutcomeStatus.Accepted,
                NcsTime.FromMilliseconds(1));

        var ingress =
            session.SubmitOutcome(
                outcome);

        Assert.Equal(
            ActionOutcomeIngressStatus.Faulted,
            ingress.Status);
        Assert.Equal(
            LifecycleControlFaultKind.UnknownExecution,
            ingress.Fault!.Kind);
        Assert.Empty(
            session.FeedbackHistory);
    }

    [Fact]
    public void M12I_IntentOrCorrelationMismatchFaults()
    {
        var session =
            DispatchedSession(
                "Mismatch",
                out var receipt);

        var wrongIntent =
            Outcome(
                receipt,
                ActionOutcomeStatus.Accepted,
                NcsTime.FromMilliseconds(1))
            with
            {
                IntentId =
                    new ActionIntentId(
                        "wrong"),
            };

        var ingress =
            session.SubmitOutcome(
                wrongIntent);

        Assert.Equal(
            LifecycleControlFaultKind.InvalidActionOutcome,
            ingress.Fault!.Kind);
    }

    [Fact]
    public void M12J_IllegalLifecycleRegressionFaults()
    {
        var session =
            DispatchedSession(
                "Regression",
                out var receipt);

        AssertAccepted(
            session.SubmitOutcome(
                Outcome(
                    receipt,
                    ActionOutcomeStatus.Started,
                    NcsTime.FromMilliseconds(1))));

        var ingress =
            session.SubmitOutcome(
                Outcome(
                    receipt,
                    ActionOutcomeStatus.Accepted,
                    NcsTime.FromMilliseconds(2)));

        Assert.Equal(
            LifecycleControlFaultKind.InvalidActionOutcome,
            ingress.Fault!.Kind);
    }

    [Fact]
    public void M12K_NonFutureRuntimeTimestampFaults()
    {
        var session =
            DispatchedSession(
                "NonFutureAsync",
                out var receipt);

        var ingress =
            session.SubmitOutcome(
                Outcome(
                    receipt,
                    ActionOutcomeStatus.Accepted,
                    NcsTime.Zero));

        Assert.Equal(
            LifecycleControlFaultKind.InvalidActionOutcome,
            ingress.Fault!.Kind);
    }

    [Fact]
    public void M12L_PerExecutionTimestampRegressionFaults()
    {
        var session =
            DispatchedSession(
                "TimeRegression",
                out var receipt);

        AssertAccepted(
            session.SubmitOutcome(
                Outcome(
                    receipt,
                    ActionOutcomeStatus.Accepted,
                    NcsTime.FromMilliseconds(2))));

        var ingress =
            session.SubmitOutcome(
                Outcome(
                    receipt,
                    ActionOutcomeStatus.Started,
                    NcsTime.FromMilliseconds(1)));

        Assert.Equal(
            LifecycleControlFaultKind.InvalidActionOutcome,
            ingress.Fault!.Kind);
    }

    [Fact]
    public void M12M_ExactDuplicateIsIdempotent()
    {
        var session =
            DispatchedSession(
                "DuplicateAsync",
                out var receipt);

        var outcome =
            Outcome(
                receipt,
                ActionOutcomeStatus.Accepted,
                NcsTime.FromMilliseconds(1));

        AssertAccepted(
            session.SubmitOutcome(
                outcome));

        var duplicate =
            session.SubmitOutcome(
                outcome);

        Assert.Equal(
            ActionOutcomeIngressStatus.DuplicateIgnored,
            duplicate.Status);
        Assert.Single(
            session.OutcomeHistory);
        Assert.Single(
            session.FeedbackHistory);
    }

    [Fact]
    public void M12N_ConflictingDuplicateFaults()
    {
        var session =
            DispatchedSession(
                "ConflictDuplicate",
                out var receipt);

        var outcome =
            Outcome(
                receipt,
                ActionOutcomeStatus.Accepted,
                NcsTime.FromMilliseconds(1));

        AssertAccepted(
            session.SubmitOutcome(
                outcome));

        var conflicting =
            outcome with
            {
                Detail = "different",
            };

        var ingress =
            session.SubmitOutcome(
                conflicting);

        Assert.Equal(
            LifecycleControlFaultKind.ConflictingDuplicateOutcome,
            ingress.Fault!.Kind);
    }

    [Fact]
    public void M12O_InvalidDispatchReceiptFaults()
    {
        var dispatcher =
            new RecordingDispatcher(
                intent =>
                    new ActionDispatchReceipt(
                        new ActionExecutionId(
                            ""),
                        intent.Id,
                        intent.CorrelationSequence));

        var session =
            Create(
                "BadReceipt",
                dispatcher,
                FeedbackTo(
                    "BadReceipt::Accepted"));

        session.Submit(
            Input(
                "BadReceipt::Input",
                NcsTime.Zero,
                1));

        var run =
            session.RunUntilQuiescent(
                AllowedContext());

        Assert.Equal(
            ControlSessionState.Faulted,
            run.State);
        Assert.Equal(
            LifecycleControlFaultKind.InvalidDispatchReceipt,
            run.Fault!.Kind);
        Assert.Empty(
            session.ExecutionLedger);
    }

    [Fact]
    public void M12P_MultipleExecutionsRemainIndependent()
    {
        var dispatcher =
            new RecordingDispatcher();

        var session =
            CreateFromSource(
                IndependentActionsProgram(),
                dispatcher,
                FeedbackTo(
                    "Independent::Accepted"));

        session.Submit(
            Input(
                "Independent::Input",
                NcsTime.Zero,
                1));

        session.RunUntilQuiescent(
            AllowedContext());

        Assert.Equal(
            2,
            session.ExecutionLedger.Count);

        var first =
            session.DispatchHistory[0];
        var second =
            session.DispatchHistory[1];

        AssertAccepted(
            session.SubmitOutcome(
                Outcome(
                    first,
                    ActionOutcomeStatus.Completed,
                    NcsTime.FromMilliseconds(1))));

        var ledger =
            session.ExecutionLedger.ToDictionary(
                static item =>
                    item.ExecutionId);

        Assert.True(
            ledger[first.ExecutionId]
                .Terminal);
        Assert.Null(
            ledger[second.ExecutionId]
                .LastStatus);
    }

    [Fact]
    public void M12Q_FeedbackReentersNormalRuntimeScheduling()
    {
        var session =
            DispatchedSession(
                "FeedbackAsync",
                out var receipt);

        AssertAccepted(
            session.SubmitOutcome(
                Outcome(
                    receipt,
                    ActionOutcomeStatus.Accepted,
                    NcsTime.FromMilliseconds(5))));

        Assert.True(
            session.TryGetNextScheduledTime(
                out var next));
        Assert.Equal(
            NcsTime.FromMilliseconds(5),
            next);

        session.RunUntilQuiescent(
            AllowedContext());

        Assert.Equal(
            NcsTime.FromMilliseconds(5),
            session.CurrentTime);
    }

    [Fact]
    public void M12R_StopPreservesPendingEvidenceWithoutCancellation()
    {
        var session =
            DispatchedSession(
                "StopAsync",
                out _);

        session.Stop();
        session.Stop();

        Assert.Equal(
            ControlSessionState.Stopped,
            session.State);
        Assert.Single(
            session.ExecutionLedger);
        Assert.Empty(
            session.OutcomeHistory);
    }

    [Fact]
    public void M12S_LifecycleEvidenceIsDeterministic()
    {
        var bytes =
            CompileBytes(
                Program(
                    "StableAsync"));

        var leftDispatcher =
            new RecordingDispatcher();
        var rightDispatcher =
            new RecordingDispatcher();

        var left =
            CreateLoaded(
                RuntimeArtifactLoader.Load(
                    bytes),
                leftDispatcher,
                FeedbackTo(
                    "StableAsync::Accepted"));

        var right =
            CreateLoaded(
                RuntimeArtifactLoader.Load(
                    bytes),
                rightDispatcher,
                FeedbackTo(
                    "StableAsync::Accepted"));

        var input =
            Input(
                "StableAsync::Input",
                NcsTime.Zero,
                44);

        left.Submit(input);
        right.Submit(input);

        left.RunUntilQuiescent(
            AllowedContext());
        right.RunUntilQuiescent(
            AllowedContext());

        var leftReceipt =
            Assert.Single(
                left.DispatchHistory);
        var rightReceipt =
            Assert.Single(
                right.DispatchHistory);

        Assert.Equal(
            leftReceipt,
            rightReceipt);

        var leftOutcome =
            Outcome(
                leftReceipt,
                ActionOutcomeStatus.Accepted,
                NcsTime.FromMilliseconds(1));
        var rightOutcome =
            Outcome(
                rightReceipt,
                ActionOutcomeStatus.Accepted,
                NcsTime.FromMilliseconds(1));

        Assert.Equal(
            IngressSignature(
                left.SubmitOutcome(
                    leftOutcome)),
            IngressSignature(
                right.SubmitOutcome(
                    rightOutcome)));

        Assert.Equal(
            LedgerSignature(left),
            LedgerSignature(right));
    }

    [Fact]
    public void M12T_DependencyVersionRegressionGate()
    {
        Assert.Equal(
            "1",
            GanglionLifecycleControlSession.ContractVersion);
        Assert.Equal(
            "1",
            GanglionControlSession.ContractVersion);
        Assert.Equal(
            "1",
            GanglionRuntimeSession.ContractVersion);

        var references =
            typeof(GanglionLifecycleControlSession)
                .Assembly
                .GetReferencedAssemblies()
                .Select(static item => item.Name)
                .ToArray();

        Assert.DoesNotContain(
            "Ganglion.Simulation",
            references);
    }

    private static GanglionLifecycleControlSession
        DispatchedSession(
            string module,
            out ActionDispatchReceipt receipt)
    {
        var dispatcher =
            new RecordingDispatcher();

        var session =
            Create(
                module,
                dispatcher,
                FeedbackTo(
                    $"{module}::Accepted"));

        session.Submit(
            Input(
                $"{module}::Input",
                NcsTime.Zero,
                1));

        session.RunUntilQuiescent(
            AllowedContext());

        receipt =
            Assert.Single(
                session.DispatchHistory);

        return session;
    }

    private static GanglionLifecycleControlSession Create(
        string module,
        RecordingDispatcher dispatcher,
        OutcomeFeedbackAdapter feedback) =>
        CreateLoaded(
            RuntimeArtifactLoader.Load(
                CompileBytes(
                    Program(module))),
            dispatcher,
            feedback);

    private static GanglionLifecycleControlSession CreateFromSource(
        string source,
        RecordingDispatcher dispatcher,
        OutcomeFeedbackAdapter feedback) =>
        CreateLoaded(
            RuntimeArtifactLoader.Load(
                CompileBytes(source)),
            dispatcher,
            feedback);

    private static GanglionLifecycleControlSession CreateLoaded(
        ValidatedRuntimeArtifact artifact,
        RecordingDispatcher dispatcher,
        OutcomeFeedbackAdapter feedback) =>
        new(
            artifact,
            SafetyKernel(),
            dispatcher,
            feedback);

    private static ReferenceSafetyKernel SafetyKernel() =>
        new(
            new SafetyPolicy(
                new SafetyPolicyVersion(
                    "policy-1"),
                ["Permit"]));

    private static SafetyContextSnapshot AllowedContext() =>
        new(
            "context-1",
            NcsTime.Zero,
            NcsTime.FromMilliseconds(1000),
            [
                new SafetyFact(
                    "Permit",
                    true),
            ]);

    private static SafetyContextSnapshot DeniedContext() =>
        new(
            "context-denied",
            NcsTime.Zero,
            NcsTime.FromMilliseconds(1000),
            [
                new SafetyFact(
                    "Permit",
                    false),
            ]);

    private static OutcomeFeedbackAdapter FeedbackTo(
        string prefix) =>
        new(
            new OutcomeFeedbackBinding(
                new SemanticInputBindingId(
                    "async-feedback"),
                AcceptedSourceNeuronId:
                    new NeuronId(prefix),
                StartedSourceNeuronId:
                    new NeuronId(prefix),
                CompletedSourceNeuronId:
                    new NeuronId(prefix),
                FailedSourceNeuronId:
                    new NeuronId(prefix),
                CancelledSourceNeuronId:
                    new NeuronId(prefix)));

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

    private static ActionOutcome Outcome(
        ActionDispatchReceipt receipt,
        ActionOutcomeStatus status,
        NcsTime timestamp,
        string? detail = null) =>
        new(
            new ActionOutcomeId(
                $"{receipt.ExecutionId.Value}/{status.ToString().ToLowerInvariant()}"),
            receipt.ExecutionId,
            receipt.IntentId,
            status,
            timestamp,
            receipt.CorrelationSequence,
            detail);

    private static byte[] CompileBytes(
        string source)
    {
        var result =
            GanglionCompiler.Compile(
                new GanglionCompilation(
                    [
                        new SourceText(
                            "m12.ganglion",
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

    private static string Program(
        string module) =>
        $$"""
        ganglion 1;
        module {{module}} {
            input pulse Input;
            input pulse Accepted;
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
        module AsyncConflict {
            input pulse Input;
            input pulse Accepted;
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

    private static string IndependentActionsProgram() =>
        """
        ganglion 1;
        module Independent {
            input pulse Input;
            input pulse Accepted;
            neuron Output accumulator threshold 1.0;
            connect input_output:
                Input -> Output
                weight 1.0
                delay 0ms;
            action First
                from Output
                intent "First"
                resource "ToolA"
                payload "One";
            action Second
                from Output
                intent "Second"
                resource "ToolB"
                payload "Two";
        }
        """;

    private static void AssertAccepted(
        ActionOutcomeIngressResult result) =>
        Assert.Equal(
            ActionOutcomeIngressStatus.Accepted,
            result.Status);

    private static string IngressSignature(
        ActionOutcomeIngressResult result) =>
        string.Join(
            "|",
            result.Status,
            result.ExecutionId.Value,
            result.Outcome?.Id.Value ?? "",
            result.FeedbackInput?.SourceNeuronId.Value ?? "",
            result.Fault?.Kind.ToString() ?? "");

    private static string LedgerSignature(
        GanglionLifecycleControlSession session) =>
        string.Join(
            "\n",
            session.ExecutionLedger.Select(
                static entry =>
                    $"{entry.ExecutionId.Value}|{entry.Intent.Id.Value}|{entry.LastStatus}|{entry.LastOutcomeTimestamp?.Nanoseconds}|{entry.Terminal}"));

    private sealed class RecordingDispatcher
        : IActionDispatcher
    {
        private readonly Func<ActionIntent,
            ActionDispatchReceipt> factory;

        private readonly List<ActionIntent>
            invocations = [];

        public RecordingDispatcher(
            Func<ActionIntent,
                ActionDispatchReceipt>? factory = null)
        {
            this.factory =
                factory ??
                (intent =>
                    new ActionDispatchReceipt(
                        new ActionExecutionId(
                            $"{intent.Id.Value}/execution"),
                        intent.Id,
                        intent.CorrelationSequence));
        }

        public IReadOnlyList<ActionIntent>
            Invocations =>
            invocations;

        public ActionDispatchReceipt Dispatch(
            ActionIntent authorizedIntent)
        {
            invocations.Add(
                authorizedIntent);

            return factory(
                authorizedIntent);
        }
    }
}
