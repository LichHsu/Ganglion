using System.Text;
using Ganglion.Adapters;
using Ganglion.Authoring;
using Ganglion.Compiler;
using Ganglion.Control;
using Ganglion.Core;
using Ganglion.Equipment;
using Ganglion.Hardware;
using Ganglion.Hosting;
using Ganglion.Recovery;
using Ganglion.Safety;

namespace Ganglion.Runtime.Tests;

public sealed class M25ProcedureRecoveryTests
{
    private const string Source =
        """
        ganglion 2;

        equipment Cell {
            role Axis;
            observation level ReadySignal on Axis;
            condition Ready from ReadySignal;

            operation Move on Axis
                intent "Move"
                resource "Axis"
                payload "In";

            procedure Waiter {
                invoke Move;
                await within 5000000000 Ready;
                complete;
            }

            procedure Once {
                invoke Move;
                complete;
            }
        }
        """;

    [Fact]
    public void M25U_ProcedureStepDeadlineAndLastInvocationRoundTripThroughRecoveryCheckpoint()
    {
        var artifact =
            Load();
        var dispatcher =
            new ReferenceRecoverableHardwareDispatcher();
        var original =
            CreateSession(
                artifact,
                dispatcher);

        var started =
            original.StartProcedure(
                new ProcedureDefinitionId(
                    "Cell::Waiter"),
                1);

        var waiting =
            original.AdvanceProcedure(
                started.InstanceId,
                NcsTime.Zero);

        Assert.Equal(
            ProcedureInstanceState.Waiting,
            waiting.Instance.State);
        Assert.Equal(
            1,
            waiting.Instance.CurrentStepIndex);
        Assert.Equal(
            5_000_000_000,
            waiting.Instance.WaitDeadlineLogicalNanoseconds);
        Assert.NotNull(
            waiting.Instance.LastOperationInvocationId);

        var checkpoint =
            ActionLifecycleRecoveryCheckpointJson.Deserialize(
                ActionLifecycleRecoveryCheckpointJson.Serialize(
                    original.CreateRecoveryCheckpoint()));

        var restored =
            GanglionLifecycleControlSession
                .RestoreForReconciliation(
                    artifact,
                    checkpoint,
                    SafetyKernel(),
                    dispatcher,
                    Feedback());

        Assert.Equal(
            ActionLifecycleReconciliationStatus.Completed,
            restored.Reconcile().Status);

        var restoredSnapshot =
            restored.DescribeProcedure(
                started.InstanceId);

        Assert.Equal(
            waiting.Instance,
            restoredSnapshot);

        var completed =
            restored.AdvanceProcedure(
                started.InstanceId,
                new NcsTime(
                    5_000_000_000),
                new Dictionary<
                    ConditionId,
                    ProcedureConditionState>
                {
                    [new ConditionId(
                        "Cell::Ready")] =
                        ProcedureConditionState.Satisfied,
                });

        Assert.Equal(
            ProcedureInstanceState.Completed,
            completed.Instance.State);
        Assert.Empty(
            completed.NewOperationInvocations);
    }

    [Fact]
    public void M25V_StaleCheckpointReplayDoesNotDuplicatePreviouslyDispatchedAction()
    {
        var artifact =
            Load();
        var dispatcher =
            new ReferenceRecoverableHardwareDispatcher();
        var original =
            CreateSession(
                artifact,
                dispatcher);

        var started =
            original.StartProcedure(
                new ProcedureDefinitionId(
                    "Cell::Once"),
                2);

        var firstAdvance =
            original.AdvanceProcedure(
                started.InstanceId,
                NcsTime.Zero);

        Assert.Single(
            firstAdvance.NewOperationInvocations);
        Assert.Equal(
            ProcedureInstanceState.Completed,
            firstAdvance.Instance.State);

        var staleCheckpoint =
            original.CreateRecoveryCheckpoint();

        var firstRun =
            original.RunUntilQuiescent(
                AllowedContext());

        Assert.Equal(
            ControlSessionState.Active,
            firstRun.State);
        Assert.Equal(
            1,
            dispatcher.ExternalCreateCount);

        var restored =
            GanglionLifecycleControlSession
                .RestoreForReconciliation(
                    artifact,
                    staleCheckpoint,
                    SafetyKernel(),
                    dispatcher,
                    Feedback());

        Assert.Equal(
            ActionLifecycleReconciliationStatus.Completed,
            restored.Reconcile().Status);

        var restoredState =
            restored.DescribeProcedure(
                started.InstanceId);

        Assert.Equal(
            firstAdvance.Instance,
            restoredState);

        var replayRun =
            restored.RunUntilQuiescent(
                AllowedContext());

        Assert.Equal(
            ControlSessionState.Reconciling,
            replayRun.State);
        Assert.Equal(
            1,
            dispatcher.ExternalCreateCount);
        Assert.Single(
            restored.ExecutionLedger);
    }

    [Fact]
    public void M25W_AmbiguousRecoveryFailsClosedWithoutAdvancingProcedure()
    {
        var artifact =
            Load();
        var external =
            new ReferenceRecoverableHardwareDispatcher();
        var original =
            CreateSession(
                artifact,
                external);

        var started =
            original.StartProcedure(
                new ProcedureDefinitionId(
                    "Cell::Waiter"),
                3);

        var waiting =
            original.AdvanceProcedure(
                started.InstanceId,
                NcsTime.Zero);

        original.RunUntilQuiescent(
            AllowedContext());

        var checkpoint =
            original.CreateRecoveryCheckpoint();

        var restored =
            GanglionLifecycleControlSession
                .RestoreForReconciliation(
                    artifact,
                    checkpoint,
                    SafetyKernel(),
                    new AmbiguousDispatcher(
                        external),
                    Feedback());

        var before =
            restored.DescribeProcedure(
                started.InstanceId);

        var reconciliation =
            restored.Reconcile();

        Assert.Equal(
            ActionLifecycleReconciliationStatus.Faulted,
            reconciliation.Status);
        Assert.Equal(
            LifecycleControlFaultKind.ExecutionAmbiguousDuringReconciliation,
            reconciliation.Fault!.Kind);
        Assert.Equal(
            ControlSessionState.Faulted,
            restored.State);
        Assert.Equal(
            before,
            restored.DescribeProcedure(
                started.InstanceId));
        Assert.Equal(
            waiting.Instance,
            before);

        Assert.Throws<InvalidOperationException>(
            () =>
                restored.AdvanceProcedure(
                    started.InstanceId,
                    NcsTime.Zero,
                    new Dictionary<
                        ConditionId,
                        ProcedureConditionState>
                    {
                        [new ConditionId(
                            "Cell::Ready")] =
                            ProcedureConditionState.Satisfied,
                    }));

        Assert.Equal(
            1,
            external.ExternalCreateCount);
    }

    [Fact]
    public void M25W_CorruptProcedureCheckpointIsRejectedBeforeReconciliation()
    {
        var artifact =
            Load();
        var dispatcher =
            new ReferenceRecoverableHardwareDispatcher();
        var original =
            CreateSession(
                artifact,
                dispatcher);

        var started =
            original.StartProcedure(
                new ProcedureDefinitionId(
                    "Cell::Waiter"),
                4);

        var waiting =
            original.AdvanceProcedure(
                started.InstanceId,
                NcsTime.Zero);

        var checkpoint =
            original.CreateRecoveryCheckpoint();

        var procedure =
            Assert.IsType<ProcedureRuntimeCheckpoint>(
                checkpoint.RuntimeSessionCheckpoint
                    .Procedure);

        var active =
            Assert.IsType<ProcedureInstanceSnapshot>(
                procedure.ActiveInstance);

        var corrupt =
            checkpoint with
            {
                RuntimeSessionCheckpoint =
                    checkpoint.RuntimeSessionCheckpoint with
                    {
                        Procedure =
                            procedure with
                            {
                                ActiveInstance =
                                    active with
                                    {
                                        CurrentStepIndex = 0,
                                    },
                            },
                    },
            };

        Assert.Equal(
            ProcedureInstanceState.Waiting,
            waiting.Instance.State);

        Assert.Throws<InvalidOperationException>(
            () =>
                GanglionLifecycleControlSession
                    .RestoreForReconciliation(
                        artifact,
                        corrupt,
                        SafetyKernel(),
                        dispatcher,
                        Feedback()));

        Assert.Equal(
            0,
            dispatcher.ExternalCreateCount);
    }

    private static GanglionLifecycleControlSession
        CreateSession(
            ValidatedRuntimeArtifact artifact,
            ReferenceRecoverableHardwareDispatcher dispatcher) =>
        new(
            artifact,
            SafetyKernel(),
            dispatcher,
            Feedback());

    private static ValidatedRuntimeArtifact Load()
    {
        var result =
            GanglionCompiler.CompileEquipmentArtifact(
                new GanglionCompilation(
                    [
                        new SourceText(
                            "m25-recovery.ganglion",
                            Source),
                    ]));

        Assert.True(
            result.Success,
            string.Join(
                Environment.NewLine,
                result.Diagnostics.Select(
                    static diagnostic =>
                        $"{diagnostic.Code}: {diagnostic.Message}")));

        var artifact =
            Assert.IsType<CompiledGanglionArtifact>(
                result.Artifact);

        return RuntimeArtifactLoader.Load(
            Encoding.UTF8.GetBytes(
                CanonicalArtifactSerializer.Serialize(
                    artifact)));
    }

    private static ReferenceSafetyKernel SafetyKernel() =>
        new(
            new SafetyPolicy(
                new SafetyPolicyVersion(
                    "m25-recovery-policy"),
                ["Permit"]));

    private static SafetyContextSnapshot AllowedContext() =>
        new(
            "m25-recovery-context",
            NcsTime.Zero,
            NcsTime.FromMilliseconds(
                1000),
            [
                new SafetyFact(
                    "Permit",
                    true),
            ]);

    private sealed class AmbiguousDispatcher(
        ReferenceRecoverableHardwareDispatcher inner)
        : IRecoverableActionDispatcher
    {
        public ActionDispatchReceipt Dispatch(
            ActionIntent authorizedIntent) =>
            inner.Dispatch(
                authorizedIntent);

        public ActionDispatchResolution DispatchOrRecover(
            ActionIntent authorizedIntent) =>
            inner.DispatchOrRecover(
                authorizedIntent);

        public ActionExecutionReconciliationResult Reconcile(
            ActionExecutionReconciliationRequest request) =>
            new(
                request.ExecutionId,
                ActionExecutionReconciliationDisposition.Ambiguous,
                []);
    }

    private static OutcomeFeedbackAdapter Feedback() =>
        new(
            new OutcomeFeedbackBinding(
                new SemanticInputBindingId(
                    "m25-recovery-feedback"),
                AcceptedSourceNeuronId:
                    new NeuronId(
                        "Cell::Move::$operation:invoke"),
                StartedSourceNeuronId:
                    new NeuronId(
                        "Cell::Move::$operation:invoke"),
                CompletedSourceNeuronId:
                    new NeuronId(
                        "Cell::Move::$operation:invoke"),
                FailedSourceNeuronId:
                    new NeuronId(
                        "Cell::Move::$operation:invoke"),
                CancelledSourceNeuronId:
                    new NeuronId(
                        "Cell::Move::$operation:invoke")));
}
