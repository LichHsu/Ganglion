using System.Text;
using Ganglion.Adapters;
using Ganglion.Authoring;
using Ganglion.Compiler;
using Ganglion.Control;
using Ganglion.Core;
using Ganglion.Hosting;
using Ganglion.Recovery;
using Ganglion.Runtime;
using Ganglion.Safety;

namespace Ganglion.Runtime.Tests;

public sealed class RestartRecoveryTests
{
    [Fact]
    public void M13A_RecoveryCheckpointRoundTripIsDeterministic()
    {
        var fixture =
            PendingFixture("RoundTripRecovery");

        var checkpoint =
            fixture.Session.CreateRecoveryCheckpoint();

        var json =
            ActionLifecycleRecoveryCheckpointJson.Serialize(
                checkpoint);

        var restored =
            ActionLifecycleRecoveryCheckpointJson.Deserialize(
                json);

        Assert.Equal(
            json,
            ActionLifecycleRecoveryCheckpointJson.Serialize(
                restored));
        Assert.Single(
            restored.ExecutionLedger);
        Assert.Empty(
            restored.AcceptedOutcomes);
        Assert.Equal(
            GanglionLifecycleControlSession.RecoveryContractVersion,
            restored.RecoveryContractVersion);
    }

    [Fact]
    public void M13B_RestoreEntersHardReconciliationBarrier()
    {
        var fixture =
            PendingFixture("Barrier");

        var checkpoint =
            fixture.Session.CreateRecoveryCheckpoint();

        var restored =
            Restore(
                fixture.Artifact,
                checkpoint,
                fixture.Dispatcher,
                "Barrier");

        Assert.Equal(
            ControlSessionState.Reconciling,
            restored.State);

        Assert.Throws<InvalidOperationException>(
            () => restored.Submit(
                Input(
                    "Barrier::Input",
                    NcsTime.FromMilliseconds(1),
                    2)));

        Assert.Throws<InvalidOperationException>(
            () => restored.RunUntilQuiescent(
                AllowedContext()));

        Assert.Throws<InvalidOperationException>(
            () => restored.RunNextTimestamp(
                AllowedContext()));

        Assert.Empty(
            fixture.Dispatcher.DispatchOrRecoverInvocations);
    }

    [Fact]
    public void M13C_TerminalOnlyCheckpointReconcilesWithoutExternalQuery()
    {
        var fixture =
            PendingFixture("TerminalOnly");

        var terminal =
            Outcome(
                fixture.Receipt,
                ActionOutcomeStatus.Completed,
                NcsTime.FromMilliseconds(1));

        Assert.Equal(
            ActionOutcomeIngressStatus.Accepted,
            fixture.Session.SubmitOutcome(
                terminal).Status);

        var checkpoint =
            fixture.Session.CreateRecoveryCheckpoint();

        var restored =
            Restore(
                fixture.Artifact,
                checkpoint,
                fixture.Dispatcher,
                "TerminalOnly");

        var result =
            restored.Reconcile();

        Assert.Equal(
            ActionLifecycleReconciliationStatus.Completed,
            result.Status);
        Assert.Equal(
            ControlSessionState.Active,
            restored.State);
        Assert.Empty(
            fixture.Dispatcher.ReconcileRequests);
    }

    [Fact]
    public void M13D_ConfirmedPendingExecutionRemainsBlocked()
    {
        var fixture =
            PendingFixture("StillPending");

        var restored =
            Restore(
                fixture.Artifact,
                fixture.Session.CreateRecoveryCheckpoint(),
                fixture.Dispatcher,
                "StillPending");

        var result =
            restored.Reconcile();

        Assert.Equal(
            ActionLifecycleReconciliationStatus.Pending,
            result.Status);
        Assert.Equal(
            ControlSessionState.Reconciling,
            restored.State);
        Assert.Single(
            result.QueriedExecutionIds);
        Assert.Single(
            fixture.Dispatcher.ReconcileRequests);
    }

    [Fact]
    public void M13E_TerminalReconciliationEvidenceActivatesSession()
    {
        var fixture =
            PendingFixture("TerminalEvidence");

        fixture.Dispatcher.SetOutcomes(
            fixture.Receipt.ExecutionId,
            [
                Outcome(
                    fixture.Receipt,
                    ActionOutcomeStatus.Completed,
                    NcsTime.FromMilliseconds(5)),
            ]);

        var restored =
            Restore(
                fixture.Artifact,
                fixture.Session.CreateRecoveryCheckpoint(),
                fixture.Dispatcher,
                "TerminalEvidence");

        var result =
            restored.Reconcile();

        Assert.Equal(
            ActionLifecycleReconciliationStatus.Completed,
            result.Status);
        Assert.Equal(
            ControlSessionState.Active,
            restored.State);
        Assert.Single(
            result.AcceptedOutcomes);
        Assert.Single(
            result.FeedbackInputs);
        Assert.True(
            restored.TryGetNextScheduledTime(
                out var next));
        Assert.Equal(
            NcsTime.FromMilliseconds(5),
            next);
    }

    [Fact]
    public void M13F_MissingExecutionFailsClosed()
    {
        var fixture =
            PendingFixture("MissingRecovery");

        fixture.Dispatcher.SetDisposition(
            fixture.Receipt.ExecutionId,
            ActionExecutionReconciliationDisposition.Missing);

        var restored =
            Restore(
                fixture.Artifact,
                fixture.Session.CreateRecoveryCheckpoint(),
                fixture.Dispatcher,
                "MissingRecovery");

        var result =
            restored.Reconcile();

        Assert.Equal(
            ActionLifecycleReconciliationStatus.Faulted,
            result.Status);
        Assert.Equal(
            LifecycleControlFaultKind.ExecutionMissingDuringReconciliation,
            result.Fault!.Kind);
        Assert.Equal(
            ControlSessionState.Faulted,
            restored.State);
        Assert.Empty(
            fixture.Dispatcher.DispatchOrRecoverInvocations);
    }

    [Fact]
    public void M13G_AmbiguousExecutionFailsClosed()
    {
        var fixture =
            PendingFixture("AmbiguousRecovery");

        fixture.Dispatcher.SetDisposition(
            fixture.Receipt.ExecutionId,
            ActionExecutionReconciliationDisposition.Ambiguous);

        var restored =
            Restore(
                fixture.Artifact,
                fixture.Session.CreateRecoveryCheckpoint(),
                fixture.Dispatcher,
                "AmbiguousRecovery");

        var result =
            restored.Reconcile();

        Assert.Equal(
            LifecycleControlFaultKind.ExecutionAmbiguousDuringReconciliation,
            result.Fault!.Kind);
        Assert.Equal(
            ControlSessionState.Faulted,
            restored.State);
    }

    [Fact]
    public void M13H_InvalidReconciliationIdentityFaults()
    {
        var fixture =
            PendingFixture("InvalidEvidence");

        fixture.Dispatcher.ResultFactory =
            request =>
                new ActionExecutionReconciliationResult(
                    new ActionExecutionId(
                        "wrong-execution"),
                    ActionExecutionReconciliationDisposition.Confirmed,
                    []);

        var restored =
            Restore(
                fixture.Artifact,
                fixture.Session.CreateRecoveryCheckpoint(),
                fixture.Dispatcher,
                "InvalidEvidence");

        var result =
            restored.Reconcile();

        Assert.Equal(
            LifecycleControlFaultKind.InvalidReconciliationEvidence,
            result.Fault!.Kind);
        Assert.Empty(
            restored.FeedbackHistory);
    }

    [Fact]
    public void M13I_KnownOutcomeCanCompleteReconciliationDirectly()
    {
        var fixture =
            PendingFixture("DirectOutcome");

        var restored =
            Restore(
                fixture.Artifact,
                fixture.Session.CreateRecoveryCheckpoint(),
                fixture.Dispatcher,
                "DirectOutcome");

        var ingress =
            restored.SubmitOutcome(
                Outcome(
                    fixture.Receipt,
                    ActionOutcomeStatus.Completed,
                    NcsTime.FromMilliseconds(3)));

        Assert.Equal(
            ActionOutcomeIngressStatus.Accepted,
            ingress.Status);
        Assert.Equal(
            ControlSessionState.Active,
            restored.State);

        var unknown =
            new GanglionLifecycleControlSession(
                fixture.Artifact,
                SafetyKernel(),
                fixture.Dispatcher,
                FeedbackTo(
                    "DirectOutcome::Outcome"));

        var unknownOutcome =
            new ActionOutcome(
                new ActionOutcomeId("unknown/outcome"),
                new ActionExecutionId("unknown"),
                new ActionIntentId("unknown"),
                ActionOutcomeStatus.Completed,
                NcsTime.FromMilliseconds(1),
                1);

        var unknownIngress =
            unknown.SubmitOutcome(
                unknownOutcome);

        Assert.Equal(
            ActionOutcomeIngressStatus.Faulted,
            unknownIngress.Status);
        Assert.Equal(
            LifecycleControlFaultKind.UnknownExecution,
            unknownIngress.Fault!.Kind);
    }

    [Fact]
    public void M13J_StaleCheckpointReplayAdoptsExistingExecution()
    {
        var module = "StaleReplay";
        var artifact =
            Load(module);
        var dispatcher =
            new RecoverableDispatcher();

        var original =
            CreateSession(
                artifact,
                dispatcher,
                module);

        original.Submit(
            Input(
                $"{module}::Input",
                NcsTime.Zero,
                7));

        var staleCheckpoint =
            original.CreateRecoveryCheckpoint();

        var originalRun =
            original.RunUntilQuiescent(
                AllowedContext());

        Assert.Equal(
            ControlSessionState.Active,
            originalRun.State);
        Assert.Equal(
            1,
            dispatcher.ExternalCreateCount);
        Assert.Single(
            original.ExecutionLedger);

        var restored =
            Restore(
                artifact,
                staleCheckpoint,
                dispatcher,
                module);

        Assert.Equal(
            ActionLifecycleReconciliationStatus.Completed,
            restored.Reconcile().Status);

        var replay =
            restored.RunUntilQuiescent(
                AllowedContext());

        Assert.Equal(
            1,
            dispatcher.ExternalCreateCount);
        Assert.Single(
            dispatcher.DispatchOrRecoverInvocations);
        Assert.Equal(
            ControlSessionState.Reconciling,
            replay.State);

        var adopted =
            Assert.Single(
                restored.ExecutionLedger);

        Assert.Equal(
            Assert.Single(
                original.ExecutionLedger)
                .ExecutionId,
            adopted.ExecutionId);
    }

    [Fact]
    public void M13K_ExistingReplayBlocksLaterRuntimeUntilTerminal()
    {
        var fixture =
            StaleReplayFixture("ReplayBarrier");

        Assert.Equal(
            ControlSessionState.Reconciling,
            fixture.Restored.State);

        Assert.Throws<InvalidOperationException>(
            () => fixture.Restored.RunUntilQuiescent(
                AllowedContext()));

        fixture.Dispatcher.SetOutcomes(
            fixture.Receipt.ExecutionId,
            [
                Outcome(
                    fixture.Receipt,
                    ActionOutcomeStatus.Completed,
                    NcsTime.FromMilliseconds(4)),
            ]);

        var reconciliation =
            fixture.Restored.Reconcile();

        Assert.Equal(
            ActionLifecycleReconciliationStatus.Completed,
            reconciliation.Status);
        Assert.Equal(
            ControlSessionState.Active,
            fixture.Restored.State);
    }

    [Fact]
    public void M13L_NewPostRestoreIntentCreatesExactlyOneExecution()
    {
        var module = "CreatedAfterRestore";
        var artifact =
            Load(module);
        var dispatcher =
            new RecoverableDispatcher();

        var original =
            CreateSession(
                artifact,
                dispatcher,
                module);

        original.Submit(
            Input(
                $"{module}::Input",
                NcsTime.Zero,
                1));

        var checkpoint =
            original.CreateRecoveryCheckpoint();

        var restored =
            Restore(
                artifact,
                checkpoint,
                dispatcher,
                module);

        Assert.Equal(
            ActionLifecycleReconciliationStatus.Completed,
            restored.Reconcile().Status);

        var run =
            restored.RunUntilQuiescent(
                AllowedContext());

        Assert.Equal(
            ControlSessionState.Active,
            run.State);
        Assert.Equal(
            1,
            dispatcher.ExternalCreateCount);
        Assert.Single(
            dispatcher.DispatchOrRecoverInvocations);
        Assert.Single(
            restored.ExecutionLedger);
    }

    [Fact]
    public void M13M_HistoricalDuplicateRemainsIdempotent()
    {
        var fixture =
            PendingFixture("HistoricalDuplicate");

        var accepted =
            Outcome(
                fixture.Receipt,
                ActionOutcomeStatus.Accepted,
                NcsTime.FromMilliseconds(1));

        Assert.Equal(
            ActionOutcomeIngressStatus.Accepted,
            fixture.Session.SubmitOutcome(
                accepted).Status);

        var restored =
            Restore(
                fixture.Artifact,
                fixture.Session.CreateRecoveryCheckpoint(),
                fixture.Dispatcher,
                "HistoricalDuplicate");

        var duplicate =
            restored.SubmitOutcome(
                accepted);

        Assert.Equal(
            ActionOutcomeIngressStatus.DuplicateIgnored,
            duplicate.Status);
        Assert.Single(
            restored.OutcomeHistory);
        Assert.Empty(
            restored.FeedbackHistory);
    }

    [Fact]
    public void M13N_ConflictingHistoricalDuplicateFaults()
    {
        var fixture =
            PendingFixture("HistoricalConflict");

        var accepted =
            Outcome(
                fixture.Receipt,
                ActionOutcomeStatus.Accepted,
                NcsTime.FromMilliseconds(1));

        fixture.Session.SubmitOutcome(
            accepted);

        var restored =
            Restore(
                fixture.Artifact,
                fixture.Session.CreateRecoveryCheckpoint(),
                fixture.Dispatcher,
                "HistoricalConflict");

        var ingress =
            restored.SubmitOutcome(
                accepted with
                {
                    Detail = "different",
                });

        Assert.Equal(
            ActionOutcomeIngressStatus.Faulted,
            ingress.Status);
        Assert.Equal(
            LifecycleControlFaultKind.ConflictingDuplicateOutcome,
            ingress.Fault!.Kind);
    }

    [Fact]
    public void M13O_CheckpointTamperingIsRejectedBeforeReconciliation()
    {
        var fixture =
            PendingFixture("Tamper");

        var checkpoint =
            fixture.Session.CreateRecoveryCheckpoint();

        Assert.Throws<InvalidOperationException>(
            () => Restore(
                fixture.Artifact,
                checkpoint with
                {
                    RecoveryContractVersion = "999",
                },
                fixture.Dispatcher,
                "Tamper"));

        var entry =
            Assert.Single(
                checkpoint.ExecutionLedger);

        Assert.Throws<InvalidOperationException>(
            () => Restore(
                fixture.Artifact,
                checkpoint with
                {
                    ExecutionLedger =
                    [
                        entry,
                        entry,
                    ],
                },
                fixture.Dispatcher,
                "Tamper"));

        var unknownOutcome =
            new ActionOutcome(
                new ActionOutcomeId(
                    "unknown/outcome"),
                new ActionExecutionId(
                    "unknown-execution"),
                entry.Intent.Id,
                ActionOutcomeStatus.Accepted,
                NcsTime.FromMilliseconds(1),
                entry.Intent.CorrelationSequence);

        Assert.Throws<InvalidOperationException>(
            () => Restore(
                fixture.Artifact,
                checkpoint with
                {
                    AcceptedOutcomes =
                    [
                        unknownOutcome,
                    ],
                },
                fixture.Dispatcher,
                "Tamper"));

        Assert.Throws<InvalidOperationException>(
            () => Restore(
                fixture.Artifact,
                checkpoint with
                {
                    ExecutionLedger =
                    [
                        entry with
                        {
                            LastStatus =
                                ActionOutcomeStatus.Completed,
                            LastOutcomeTimestamp =
                                NcsTime.FromMilliseconds(1),
                            Terminal = true,
                        },
                    ],
                },
                fixture.Dispatcher,
                "Tamper"));
    }

    [Fact]
    public void M13P_ReconcileQueriesInOrdinalExecutionOrder()
    {
        var artifact =
            LoadFromSource(
                MultipleActionsProgram());

        var dispatcher =
            new RecoverableDispatcher();

        var session =
            CreateSession(
                artifact,
                dispatcher,
                "MultiRecovery");

        session.Submit(
            Input(
                "MultiRecovery::Input",
                NcsTime.Zero,
                1));

        session.RunUntilQuiescent(
            AllowedContext());

        Assert.Equal(
            2,
            session.ExecutionLedger.Count);

        var restored =
            Restore(
                artifact,
                session.CreateRecoveryCheckpoint(),
                dispatcher,
                "MultiRecovery");

        var result =
            restored.Reconcile();

        Assert.Equal(
            ActionLifecycleReconciliationStatus.Pending,
            result.Status);

        var queried =
            dispatcher.ReconcileRequests
                .Select(
                    static item =>
                        item.ExecutionId.Value)
                .ToArray();

        Assert.Equal(
            queried
                .OrderBy(
                    static value =>
                        value,
                    StringComparer.Ordinal)
                .ToArray(),
            queried);
    }

    [Fact]
    public void M13Q_ReconciliationIsCallerDrivenOnly()
    {
        var fixture =
            PendingFixture("CallerDriven");

        var restored =
            Restore(
                fixture.Artifact,
                fixture.Session.CreateRecoveryCheckpoint(),
                fixture.Dispatcher,
                "CallerDriven");

        var result =
            restored.Reconcile();

        Assert.Equal(
            ActionLifecycleReconciliationStatus.Pending,
            result.Status);
        Assert.Single(
            fixture.Dispatcher.ReconcileRequests);

        _ = restored.State;
        _ = restored.ExecutionLedger;
        _ = restored.OutcomeHistory;

        Assert.Single(
            fixture.Dispatcher.ReconcileRequests);

        restored.Reconcile();

        Assert.Equal(
            2,
            fixture.Dispatcher.ReconcileRequests.Count);
    }

    [Fact]
    public void M13R_RecoveredFeedbackWaitsForNormalRuntimeStepping()
    {
        var fixture =
            PendingFixture("RecoveredFeedback");

        fixture.Dispatcher.SetOutcomes(
            fixture.Receipt.ExecutionId,
            [
                Outcome(
                    fixture.Receipt,
                    ActionOutcomeStatus.Completed,
                    NcsTime.FromMilliseconds(9)),
            ]);

        var restored =
            Restore(
                fixture.Artifact,
                fixture.Session.CreateRecoveryCheckpoint(),
                fixture.Dispatcher,
                "RecoveredFeedback");

        var reconciliation =
            restored.Reconcile();

        Assert.Equal(
            ActionLifecycleReconciliationStatus.Completed,
            reconciliation.Status);
        Assert.Equal(
            NcsTime.Zero,
            restored.CurrentTime);
        Assert.True(
            restored.TryGetNextScheduledTime(
                out var next));
        Assert.Equal(
            NcsTime.FromMilliseconds(9),
            next);

        restored.RunUntilQuiescent(
            AllowedContext());

        Assert.Equal(
            NcsTime.FromMilliseconds(9),
            restored.CurrentTime);
    }

    [Fact]
    public void M13S_RecoveryIsDeterministic()
    {
        var fixture =
            PendingFixture("RecoveryStable");

        var checkpointJson =
            ActionLifecycleRecoveryCheckpointJson.Serialize(
                fixture.Session.CreateRecoveryCheckpoint());

        var leftDispatcher =
            RecoverableDispatcher.FromExternalState(
                fixture.Dispatcher);

        var rightDispatcher =
            RecoverableDispatcher.FromExternalState(
                fixture.Dispatcher);

        var leftReceipt =
            Assert.Single(
                fixture.Session.DispatchHistory);

        var terminal =
            Outcome(
                leftReceipt,
                ActionOutcomeStatus.Completed,
                NcsTime.FromMilliseconds(6));

        leftDispatcher.SetOutcomes(
            leftReceipt.ExecutionId,
            [terminal]);
        rightDispatcher.SetOutcomes(
            leftReceipt.ExecutionId,
            [terminal]);

        var left =
            Restore(
                fixture.Artifact,
                ActionLifecycleRecoveryCheckpointJson.Deserialize(
                    checkpointJson),
                leftDispatcher,
                "RecoveryStable");

        var right =
            Restore(
                fixture.Artifact,
                ActionLifecycleRecoveryCheckpointJson.Deserialize(
                    checkpointJson),
                rightDispatcher,
                "RecoveryStable");

        var leftResult =
            left.Reconcile();
        var rightResult =
            right.Reconcile();

        Assert.Equal(
            ReconciliationSignature(
                leftResult),
            ReconciliationSignature(
                rightResult));

        Assert.Equal(
            LedgerSignature(left),
            LedgerSignature(right));

        Assert.Equal(
            ActionLifecycleRecoveryCheckpointJson.Serialize(
                left.CreateRecoveryCheckpoint()),
            ActionLifecycleRecoveryCheckpointJson.Serialize(
                right.CreateRecoveryCheckpoint()));
    }

    [Fact]
    public void M13T_VersionDependencyAndRegressionGate()
    {
        Assert.Equal(
            "1",
            GanglionLifecycleControlSession.RecoveryContractVersion);
        Assert.Equal(
            1,
            ActionLifecycleRecoveryCheckpointJson.FormatVersion);
        Assert.Equal(
            "1",
            GanglionLifecycleControlSession.ContractVersion);
        Assert.Equal(
            "1",
            GanglionRuntimeSession.ContractVersion);
        Assert.Equal(
            "0.4",
            ReferenceRuntime.SemanticVersion);

        var recoveryReferences =
            typeof(ActionLifecycleRecoveryCheckpointJson)
                .Assembly
                .GetReferencedAssemblies()
                .Select(
                    static item =>
                        item.Name)
                .ToArray();

        foreach (var forbidden in new[]
                 {
                     "Ganglion.Safety",
                     "Ganglion.Simulation",
                     "Ganglion.Cli",
                 })
        {
            Assert.DoesNotContain(
                forbidden,
                recoveryReferences);
        }
    }

    private static PendingRecoveryFixture
        PendingFixture(
            string module)
    {
        var artifact =
            Load(module);

        var dispatcher =
            new RecoverableDispatcher();

        var session =
            CreateSession(
                artifact,
                dispatcher,
                module);

        session.Submit(
            Input(
                $"{module}::Input",
                NcsTime.Zero,
                1));

        session.RunUntilQuiescent(
            AllowedContext());

        return new PendingRecoveryFixture(
            artifact,
            dispatcher,
            session,
            Assert.Single(
                session.DispatchHistory));
    }

    private static StaleReplayRecoveryFixture
        StaleReplayFixture(
            string module)
    {
        var artifact =
            Load(module);

        var dispatcher =
            new RecoverableDispatcher();

        var original =
            CreateSession(
                artifact,
                dispatcher,
                module);

        original.Submit(
            Input(
                $"{module}::Input",
                NcsTime.Zero,
                1));

        var checkpoint =
            original.CreateRecoveryCheckpoint();

        original.RunUntilQuiescent(
            AllowedContext());

        var receipt =
            Assert.Single(
                original.DispatchHistory);

        var restored =
            Restore(
                artifact,
                checkpoint,
                dispatcher,
                module);

        Assert.Equal(
            ActionLifecycleReconciliationStatus.Completed,
            restored.Reconcile().Status);

        restored.RunUntilQuiescent(
            AllowedContext());

        return new StaleReplayRecoveryFixture(
            artifact,
            dispatcher,
            restored,
            receipt);
    }

    private static GanglionLifecycleControlSession
        CreateSession(
            ValidatedRuntimeArtifact artifact,
            IActionDispatcher dispatcher,
            string module) =>
        new(
            artifact,
            SafetyKernel(),
            dispatcher,
            FeedbackTo(
                $"{module}::Outcome"));

    private static GanglionLifecycleControlSession
        Restore(
            ValidatedRuntimeArtifact artifact,
            ActionLifecycleRecoveryCheckpoint checkpoint,
            IRecoverableActionDispatcher dispatcher,
            string module) =>
        GanglionLifecycleControlSession
            .RestoreForReconciliation(
                artifact,
                checkpoint,
                SafetyKernel(),
                dispatcher,
                FeedbackTo(
                    $"{module}::Outcome"));

    private static ReferenceSafetyKernel SafetyKernel() =>
        new(
            new SafetyPolicy(
                new SafetyPolicyVersion(
                    "recovery-policy"),
                ["Permit"]));

    private static SafetyContextSnapshot AllowedContext() =>
        new(
            "recovery-context",
            NcsTime.Zero,
            NcsTime.FromMilliseconds(1000),
            [
                new SafetyFact(
                    "Permit",
                    true),
            ]);

    private static OutcomeFeedbackAdapter FeedbackTo(
        string sourceNeuronId) =>
        new(
            new OutcomeFeedbackBinding(
                new SemanticInputBindingId(
                    "recovery-feedback"),
                AcceptedSourceNeuronId:
                    new NeuronId(
                        sourceNeuronId),
                StartedSourceNeuronId:
                    new NeuronId(
                        sourceNeuronId),
                CompletedSourceNeuronId:
                    new NeuronId(
                        sourceNeuronId),
                FailedSourceNeuronId:
                    new NeuronId(
                        sourceNeuronId),
                CancelledSourceNeuronId:
                    new NeuronId(
                        sourceNeuronId)));

    private static SemanticInput Input(
        string sourceNeuronId,
        NcsTime timestamp,
        ulong correlation) =>
        new(
            new SemanticInputBindingId(
                "recovery-input"),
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
        NcsTime timestamp) =>
        new(
            new ActionOutcomeId(
                $"{receipt.ExecutionId.Value}/{status.ToString().ToLowerInvariant()}"),
            receipt.ExecutionId,
            receipt.IntentId,
            status,
            timestamp,
            receipt.CorrelationSequence);

    private static ValidatedRuntimeArtifact Load(
        string module) =>
        LoadFromSource(
            Program(module));

    private static ValidatedRuntimeArtifact LoadFromSource(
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
                            "m13.ganglion",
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
            input pulse Outcome;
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

    private static string MultipleActionsProgram() =>
        """
        ganglion 1;
        module MultiRecovery {
            input pulse Input;
            input pulse Outcome;
            neuron Output accumulator threshold 1.0;
            connect input_output:
                Input -> Output
                weight 1.0
                delay 0ms;
            action Zeta
                from Output
                intent "Zeta"
                resource "ToolZ"
                payload "Z";
            action Alpha
                from Output
                intent "Alpha"
                resource "ToolA"
                payload "A";
        }
        """;

    private static string ReconciliationSignature(
        ActionLifecycleReconciliationResult result) =>
        string.Join(
            "|",
            result.Status,
            string.Join(
                ",",
                result.QueriedExecutionIds.Select(
                    static item =>
                        item.Value)),
            string.Join(
                ",",
                result.AcceptedOutcomes.Select(
                    static item =>
                        item.Id.Value)),
            string.Join(
                ",",
                result.FeedbackInputs.Select(
                    static item =>
                        $"{item.SourceNeuronId.Value}:{item.LogicalTimestamp.Nanoseconds}")),
            result.Fault?.Kind.ToString() ??
            "");

    private static string LedgerSignature(
        GanglionLifecycleControlSession session) =>
        string.Join(
            "\n",
            session.ExecutionLedger.Select(
                static item =>
                    $"{item.ExecutionId.Value}|{item.Intent.Id.Value}|{item.LastStatus}|{item.LastOutcomeTimestamp?.Nanoseconds}|{item.Terminal}"));

    private sealed record PendingRecoveryFixture(
        ValidatedRuntimeArtifact Artifact,
        RecoverableDispatcher Dispatcher,
        GanglionLifecycleControlSession Session,
        ActionDispatchReceipt Receipt);

    private sealed record StaleReplayRecoveryFixture(
        ValidatedRuntimeArtifact Artifact,
        RecoverableDispatcher Dispatcher,
        GanglionLifecycleControlSession Restored,
        ActionDispatchReceipt Receipt);

    private sealed class RecoverableDispatcher
        : IRecoverableActionDispatcher
    {
        private readonly Dictionary<ActionIntentId,
            ActionDispatchReceipt> byIntent = [];

        private readonly Dictionary<ActionExecutionId,
            ActionDispatchReceipt> byExecution = [];

        private readonly Dictionary<ActionExecutionId,
            ActionExecutionReconciliationDisposition>
            dispositions = [];

        private readonly Dictionary<ActionExecutionId,
            IReadOnlyList<ActionOutcome>>
            outcomes = [];

        public int ExternalCreateCount { get; private set; }

        public List<ActionIntent> DispatchInvocations { get; } = [];

        public List<ActionIntent> DispatchOrRecoverInvocations { get; } = [];

        public List<ActionExecutionReconciliationRequest>
            ReconcileRequests { get; } = [];

        public Func<ActionExecutionReconciliationRequest,
            ActionExecutionReconciliationResult>?
            ResultFactory { get; set; }

        public ActionDispatchReceipt Dispatch(
            ActionIntent authorizedIntent)
        {
            DispatchInvocations.Add(
                authorizedIntent);

            if (byIntent.ContainsKey(
                    authorizedIntent.Id))
            {
                throw new InvalidOperationException(
                    "Fresh dispatch attempted to create an existing intent.");
            }

            return Create(
                authorizedIntent);
        }

        public ActionDispatchResolution DispatchOrRecover(
            ActionIntent authorizedIntent)
        {
            DispatchOrRecoverInvocations.Add(
                authorizedIntent);

            if (byIntent.TryGetValue(
                    authorizedIntent.Id,
                    out var existing))
            {
                return new ActionDispatchResolution(
                    ActionDispatchResolutionKind.Existing,
                    existing);
            }

            return new ActionDispatchResolution(
                ActionDispatchResolutionKind.Created,
                Create(
                    authorizedIntent));
        }

        public ActionExecutionReconciliationResult Reconcile(
            ActionExecutionReconciliationRequest request)
        {
            ReconcileRequests.Add(
                request);

            if (ResultFactory is not null)
            {
                return ResultFactory(
                    request);
            }

            if (!byExecution.ContainsKey(
                    request.ExecutionId))
            {
                return new ActionExecutionReconciliationResult(
                    request.ExecutionId,
                    ActionExecutionReconciliationDisposition.Missing,
                    []);
            }

            var disposition =
                dispositions.TryGetValue(
                    request.ExecutionId,
                    out var configured)
                    ? configured
                    : ActionExecutionReconciliationDisposition.Confirmed;

            var executionOutcomes =
                outcomes.TryGetValue(
                    request.ExecutionId,
                    out var configuredOutcomes)
                    ? configuredOutcomes
                    : [];

            return new ActionExecutionReconciliationResult(
                request.ExecutionId,
                disposition,
                executionOutcomes);
        }

        public void SetDisposition(
            ActionExecutionId executionId,
            ActionExecutionReconciliationDisposition disposition) =>
            dispositions[executionId] =
                disposition;

        public void SetOutcomes(
            ActionExecutionId executionId,
            IReadOnlyList<ActionOutcome> value) =>
            outcomes[executionId] =
                value.ToArray();

        public static RecoverableDispatcher FromExternalState(
            RecoverableDispatcher source)
        {
            var copy =
                new RecoverableDispatcher();

            foreach (var pair in source.byIntent)
            {
                copy.byIntent.Add(
                    pair.Key,
                    pair.Value);
            }

            foreach (var pair in source.byExecution)
            {
                copy.byExecution.Add(
                    pair.Key,
                    pair.Value);
            }

            copy.ExternalCreateCount =
                source.ExternalCreateCount;

            return copy;
        }

        private ActionDispatchReceipt Create(
            ActionIntent intent)
        {
            var receipt =
                new ActionDispatchReceipt(
                    new ActionExecutionId(
                        $"{intent.Id.Value}/execution"),
                    intent.Id,
                    intent.CorrelationSequence);

            byIntent.Add(
                intent.Id,
                receipt);
            byExecution.Add(
                receipt.ExecutionId,
                receipt);

            ExternalCreateCount++;

            return receipt;
        }
    }
}
