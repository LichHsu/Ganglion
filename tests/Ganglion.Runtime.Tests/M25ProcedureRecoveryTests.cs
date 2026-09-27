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

        var staleCheckpoint =
            original.CreateRecoveryCheckpoint();

        var firstAdvance =
            original.AdvanceProcedure(
                started.InstanceId,
                NcsTime.Zero);

        Assert.Single(
            firstAdvance.NewOperationInvocations);
        Assert.Equal(
            ProcedureInstanceState.Completed,
            firstAdvance.Instance.State);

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

        var restoredStart =
            restored.DescribeProcedure(
                started.InstanceId);

        Assert.Equal(
            ProcedureInstanceState.Created,
            restoredStart.State);
        Assert.Equal(
            0,
            restoredStart.CurrentStepIndex);

        var replayAdvance =
            restored.AdvanceProcedure(
                started.InstanceId,
                NcsTime.Zero);

        Assert.Single(
            replayAdvance.NewOperationInvocations);
        Assert.Equal(
            firstAdvance.NewOperationInvocations[0]
                .InvocationId,
            replayAdvance.NewOperationInvocations[0]
                .InvocationId);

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
