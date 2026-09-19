using System.Text;
using Ganglion.Adapters;
using Ganglion.Authoring;
using Ganglion.Compiler;
using Ganglion.Control;
using Ganglion.Core;
using Ganglion.Deployment;
using Ganglion.Hardware;
using Ganglion.Hosting;
using Ganglion.Production;
using Ganglion.Recovery;
using Ganglion.Runtime;
using Ganglion.Safety;

namespace Ganglion.Runtime.Tests;

public sealed class ProductionHostTests
{
    [Fact]
    public void M15A_FreshStartupIsReadyAndPersistsInitialCheckpoint()
    {
        var fixture =
            Fixture("FreshHost");

        var health =
            fixture.Host.Start();

        Assert.Equal(
            ProductionHostState.Ready,
            health.State);
        Assert.Equal(
            1,
            fixture.Store.WriteCount);
        Assert.NotNull(
            fixture.Store.Bytes);
        Assert.Equal(
            0,
            fixture.Dispatcher.ExternalCreateCount);
        Assert.Equal(
            ControlSessionState.Active,
            health.ControlState);
        Assert.Equal(
            HardwareConnectionState.Disconnected,
            health.HardwareState);
    }

    [Fact]
    public void M15B_InvalidDeploymentFailsBeforeSideEffects()
    {
        var store =
            new MemoryCheckpointStore();

        var dispatcher =
            new ReferenceRecoverableHardwareDispatcher();

        var host =
            new GanglionProductionHost(
                new ProductionHostDefinition(
                    [1, 2, 3],
                    [4, 5, 6],
                    [],
                    FeedbackBinding("InvalidHost")),
                SafetyKernel(),
                dispatcher,
                store);

        var health =
            host.Start();

        Assert.Equal(
            ProductionHostState.Faulted,
            health.State);
        Assert.Equal(
            ProductionHostFaultKind.ActivationFailure,
            health.Fault!.Kind);
        Assert.Equal(
            0,
            store.WriteCount);
        Assert.Equal(
            0,
            dispatcher.ExternalCreateCount);
    }

    [Fact]
    public void M15C_RecoveryStartupEntersRecoveringWithoutImplicitSideEffect()
    {
        var fixture =
            PendingFixture("RecoveryStart");

        var creates =
            fixture.Dispatcher.ExternalCreateCount;

        var restarted =
            NewHost(
                fixture.Deployment,
                fixture.Dispatcher,
                fixture.Store,
                "RecoveryStart");

        var health =
            restarted.Start();

        Assert.Equal(
            ProductionHostState.Recovering,
            health.State);
        Assert.Equal(
            creates,
            fixture.Dispatcher.ExternalCreateCount);
        Assert.Equal(
            1,
            health.PendingExecutionCount);
    }

    [Fact]
    public void M15D_TerminalOnlyRecoveryBecomesReady()
    {
        var fixture =
            PendingFixture("TerminalRecovery");

        var receipt =
            Assert.Single(
                fixture.Dispatcher.Executions);

        fixture.Host.SubmitOutcome(
            Outcome(
                receipt,
                ActionOutcomeStatus.Completed,
                NcsTime.FromMilliseconds(5)));

        var writesBeforeRestart =
            fixture.Store.WriteCount;

        var restarted =
            NewHost(
                fixture.Deployment,
                fixture.Dispatcher,
                fixture.Store,
                "TerminalRecovery");

        Assert.Equal(
            ProductionHostState.Recovering,
            restarted.Start().State);

        var result =
            restarted.Reconcile();

        Assert.Equal(
            ActionLifecycleReconciliationStatus.Completed,
            result.Status);
        Assert.Equal(
            ProductionHostState.Ready,
            restarted.State);
        Assert.True(
            fixture.Store.WriteCount >
            writesBeforeRestart);
    }

    [Fact]
    public void M15E_PendingRecoveryPersistsAndStaysRecovering()
    {
        var fixture =
            PendingFixture("PendingRecovery");

        var restarted =
            NewHost(
                fixture.Deployment,
                fixture.Dispatcher,
                fixture.Store,
                "PendingRecovery");

        restarted.Start();

        var writesBefore =
            fixture.Store.WriteCount;

        var result =
            restarted.Reconcile();

        Assert.Equal(
            ActionLifecycleReconciliationStatus.Pending,
            result.Status);
        Assert.Equal(
            ProductionHostState.Recovering,
            restarted.State);
        Assert.Equal(
            writesBefore + 1,
            fixture.Store.WriteCount);
    }

    [Fact]
    public void M15F_MissingRecoveryEvidenceFaultsHost()
    {
        var fixture =
            PendingFixture("MissingHostRecovery");

        var emptyDispatcher =
            new ReferenceRecoverableHardwareDispatcher();

        var restarted =
            NewHost(
                fixture.Deployment,
                emptyDispatcher,
                fixture.Store,
                "MissingHostRecovery");

        restarted.Start();

        var result =
            restarted.Reconcile();

        Assert.Equal(
            ActionLifecycleReconciliationStatus.Faulted,
            result.Status);
        Assert.Equal(
            ProductionHostState.Faulted,
            restarted.State);
        Assert.Equal(
            ProductionHostFaultKind.RecoveryFailure,
            restarted.Fault!.Kind);
    }

    [Fact]
    public void M15G_ReconcilingLifecycleCanCreateCheckpoint()
    {
        var fixture =
            PendingFixture("CheckpointReconciling");

        var bytes =
            fixture.Store.Bytes ??
            throw new InvalidOperationException();

        var artifact =
            RuntimeArtifactLoader.Load(
                fixture.Deployment.ArtifactBytes,
                fixture.Deployment.ManifestBytes);

        var session =
            GanglionLifecycleControlSession
                .RestoreForReconciliation(
                    artifact,
                    ActionLifecycleRecoveryCheckpointJson.Deserialize(
                        bytes),
                    SafetyKernel(),
                    fixture.Dispatcher,
                    new OutcomeFeedbackAdapter(
                        FeedbackBinding(
                            "CheckpointReconciling")));

        Assert.Equal(
            ControlSessionState.Reconciling,
            session.State);

        var before =
            session.ExecutionLedger.ToArray();

        var checkpoint =
            session.CreateRecoveryCheckpoint();

        Assert.Equal(
            ControlSessionState.Reconciling,
            session.State);
        Assert.Equal(
            before,
            checkpoint.ExecutionLedger);
    }

    [Fact]
    public void M15H_HardwareSnapshotAdmissionPersistsBeforeReturn()
    {
        var fixture =
            Fixture("DurableSnapshot");

        fixture.Host.Start();
        fixture.Host.BeginHardwareConnection(1);

        var writesBefore =
            fixture.Store.WriteCount;

        var result =
            fixture.Host.ApplyHardwareSnapshot(
                Snapshot(
                    1,
                    10,
                    NcsTime.Zero,
                    true));

        Assert.Equal(
            HardwareIngressStatus.Accepted,
            result.Status);
        Assert.Equal(
            writesBefore + 1,
            fixture.Store.WriteCount);
        Assert.Equal(
            ProductionHostState.Ready,
            fixture.Host.State);
    }

    [Fact]
    public void M15I_HardwareProtocolFaultFaultsHostWithoutActuation()
    {
        var fixture =
            Fixture("HardwareFaultHost");

        fixture.Host.Start();
        fixture.Host.BeginHardwareConnection(1);

        var result =
            fixture.Host.AcceptHardwareIncremental(
                Incremental(
                    1,
                    1,
                    NcsTime.Zero,
                    true));

        Assert.Equal(
            HardwareIngressStatus.Faulted,
            result.Status);
        Assert.Equal(
            ProductionHostState.Faulted,
            fixture.Host.State);
        Assert.Equal(
            ProductionHostFaultKind.HardwareFault,
            fixture.Host.Fault!.Kind);
        Assert.Equal(
            0,
            fixture.Dispatcher.ExternalCreateCount);
    }

    [Fact]
    public void M15J_HardwareAdmissionDoesNotImplicitlyRunControl()
    {
        var fixture =
            Fixture("NoImplicitRun");

        fixture.Host.Start();
        fixture.Host.BeginHardwareConnection(1);

        fixture.Host.ApplyHardwareSnapshot(
            Snapshot(
                1,
                10,
                NcsTime.Zero,
                true));

        Assert.Equal(
            0,
            fixture.Dispatcher.ExternalCreateCount);

        fixture.Host.RunUntilQuiescent(
            AllowedContext());

        Assert.Equal(
            1,
            fixture.Dispatcher.ExternalCreateCount);
    }

    [Fact]
    public void M15K_RuntimeRunPersistsBeforeSuccess()
    {
        var fixture =
            Fixture("RunFence");

        fixture.Host.Start();
        fixture.Host.BeginHardwareConnection(1);
        fixture.Host.ApplyHardwareSnapshot(
            Snapshot(
                1,
                10,
                NcsTime.Zero,
                true));

        var writesBefore =
            fixture.Store.WriteCount;

        var result =
            fixture.Host.RunUntilQuiescent(
                AllowedContext());

        Assert.Equal(
            ControlSessionState.Active,
            result.State);
        Assert.Equal(
            writesBefore + 1,
            fixture.Store.WriteCount);
        Assert.Single(
            fixture.Dispatcher.Executions);
    }

    [Fact]
    public void M15L_ControlFaultPropagatesToHost()
    {
        var deployment =
            CompileDeployment(
                CycleProgram(
                    "CycleHost"));

        var store =
            new MemoryCheckpointStore();

        var dispatcher =
            new ReferenceRecoverableHardwareDispatcher();

        var host =
            NewHost(
                deployment,
                dispatcher,
                store,
                "CycleHost");

        host.Start();
        host.BeginHardwareConnection(1);
        host.ApplyHardwareSnapshot(
            Snapshot(
                1,
                10,
                NcsTime.Zero,
                true));

        var result =
            host.RunUntilQuiescent(
                AllowedContext());

        Assert.Equal(
            ControlSessionState.Faulted,
            result.State);
        Assert.Equal(
            ProductionHostState.Faulted,
            host.State);
        Assert.Equal(
            ProductionHostFaultKind.ControlFault,
            host.Fault!.Kind);
    }

    [Fact]
    public void M15M_OutcomeIngressPersists()
    {
        var fixture =
            PendingFixture("OutcomeFence");

        var receipt =
            Assert.Single(
                fixture.Dispatcher.Executions);

        var writesBefore =
            fixture.Store.WriteCount;

        var result =
            fixture.Host.SubmitOutcome(
                Outcome(
                    receipt,
                    ActionOutcomeStatus.Accepted,
                    NcsTime.FromMilliseconds(2)));

        Assert.Equal(
            ActionOutcomeIngressStatus.Accepted,
            result.Status);
        Assert.Equal(
            writesBefore + 1,
            fixture.Store.WriteCount);
    }

    [Fact]
    public void M15N_OutcomeMayFinishRecoveryAndBecomeReady()
    {
        var fixture =
            PendingFixture("OutcomeRecovery");

        var receipt =
            Assert.Single(
                fixture.Dispatcher.Executions);

        var restarted =
            NewHost(
                fixture.Deployment,
                fixture.Dispatcher,
                fixture.Store,
                "OutcomeRecovery");

        restarted.Start();

        var writesBefore =
            fixture.Store.WriteCount;

        var result =
            restarted.SubmitOutcome(
                Outcome(
                    receipt,
                    ActionOutcomeStatus.Completed,
                    NcsTime.FromMilliseconds(4)));

        Assert.Equal(
            ActionOutcomeIngressStatus.Accepted,
            result.Status);
        Assert.Equal(
            ProductionHostState.Ready,
            restarted.State);
        Assert.Equal(
            writesBefore + 1,
            fixture.Store.WriteCount);
    }

    [Fact]
    public void M15O_CheckpointWriteFailureIsFailStop()
    {
        var fixture =
            Fixture("WriteFailure");

        fixture.Host.Start();
        fixture.Host.BeginHardwareConnection(1);

        fixture.Store.FailWrites = true;

        Assert.Throws<InvalidOperationException>(
            () => fixture.Host.ApplyHardwareSnapshot(
                Snapshot(
                    1,
                    10,
                    NcsTime.Zero,
                    true)));

        Assert.Equal(
            ProductionHostState.Faulted,
            fixture.Host.State);
        Assert.Equal(
            ProductionHostFaultKind.CheckpointWriteFailure,
            fixture.Host.Fault!.Kind);

        Assert.Throws<InvalidOperationException>(
            () => fixture.Host.RunUntilQuiescent(
                AllowedContext()));
    }

    [Fact]
    public void M15P_FileCheckpointStoreRoundTripsAndOverwrites()
    {
        var directory =
            System.IO.Path.Combine(
                System.IO.Path.GetTempPath(),
                "ganglion-m15-file-store");

        if (Directory.Exists(
                directory))
        {
            Directory.Delete(
                directory,
                recursive: true);
        }

        try
        {
            var path =
                System.IO.Path.Combine(
                    directory,
                    "recovery.json");

            var store =
                new FileRecoveryCheckpointStore(
                    path);

            store.WriteAtomic(
                [1, 2, 3]);

            Assert.Equal(
                new byte[]
                {
                    1,
                    2,
                    3,
                },
                store.TryRead());

            store.WriteAtomic(
                [4, 5]);

            Assert.Equal(
                new byte[]
                {
                    4,
                    5,
                },
                store.TryRead());

            Assert.False(
                File.Exists(
                    store.TempPath));
        }
        finally
        {
            if (Directory.Exists(
                    directory))
            {
                Directory.Delete(
                    directory,
                    recursive: true);
            }
        }
    }

    [Fact]
    public void M15Q_GracefulStopPersistsWithoutNewActuation()
    {
        var fixture =
            PendingFixture("StopHost");

        var creates =
            fixture.Dispatcher.ExternalCreateCount;
        var writesBefore =
            fixture.Store.WriteCount;

        fixture.Host.Stop();
        fixture.Host.Stop();

        Assert.Equal(
            ProductionHostState.Stopped,
            fixture.Host.State);
        Assert.Equal(
            creates,
            fixture.Dispatcher.ExternalCreateCount);
        Assert.Equal(
            writesBefore + 1,
            fixture.Store.WriteCount);
        Assert.Empty(
            fixture.Dispatcher.Reconcile(
                new ActionExecutionReconciliationRequest(
                    Assert.Single(
                        fixture.Dispatcher.Executions)
                        .ExecutionId,
                    IntentFromCheckpoint(
                        fixture.Store.Bytes!),
                    null,
                    null))
                .Outcomes);
    }

    [Fact]
    public void M15R_HealthReadsArePassive()
    {
        var fixture =
            PendingFixture("PassiveHealth");

        var writes =
            fixture.Store.WriteCount;
        var creates =
            fixture.Dispatcher.ExternalCreateCount;
        var bytes =
            fixture.Store.Bytes!.ToArray();

        var first =
            fixture.Host.Health;
        var second =
            fixture.Host.Health;

        Assert.Equal(
            first,
            second);
        Assert.Equal(
            writes,
            fixture.Store.WriteCount);
        Assert.Equal(
            creates,
            fixture.Dispatcher.ExternalCreateCount);
        Assert.Equal(
            bytes,
            fixture.Store.Bytes);
    }

    [Fact]
    public void M15S_HostBehaviorAndCheckpointBytesAreDeterministic()
    {
        var deployment =
            CompileDeployment(
                Program(
                    "StableHost"));

        var left =
            Fixture(
                "StableHost",
                deployment);
        var right =
            Fixture(
                "StableHost",
                deployment);

        RunStableSequence(left);
        RunStableSequence(right);

        Assert.Equal(
            HealthSignature(
                left.Host.Health),
            HealthSignature(
                right.Host.Health));

        Assert.Equal(
            left.Store.Bytes,
            right.Store.Bytes);

        Assert.Equal(
            left.Dispatcher.Executions,
            right.Dispatcher.Executions);
    }

    [Fact]
    public void M15T_VersionDependencyAndRegressionGate()
    {
        Assert.Equal(
            "1",
            ProductionHostContract.Version);
        Assert.Equal(
            "1",
            HardwareIntegrationContract.Version);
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

        var references =
            typeof(GanglionProductionHost)
                .Assembly
                .GetReferencedAssemblies()
                .Select(
                    static item =>
                        item.Name)
                .ToArray();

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
    public void CrashAfterHardwareAdmissionReplaysPendingInputExactlyOnce()
    {
        var module =
            "CrashAfterAdmission";

        var fixture =
            Fixture(
                module);

        Assert.Equal(
            ProductionHostState.Ready,
            fixture.Host.Start().State);

        fixture.Host.BeginHardwareConnection(
            1);

        Assert.Equal(
            HardwareIngressStatus.Accepted,
            fixture.Host.ApplyHardwareSnapshot(
                Snapshot(
                    1,
                    10,
                    NcsTime.Zero,
                    true)).Status);

        Assert.Equal(
            0,
            fixture.Dispatcher.ExternalCreateCount);

        var restarted =
            NewHost(
                fixture.Deployment,
                fixture.Dispatcher,
                fixture.Store,
                module);

        Assert.Equal(
            ProductionHostState.Recovering,
            restarted.Start().State);

        Assert.Equal(
            ActionLifecycleReconciliationStatus.Completed,
            restarted.Reconcile().Status);

        Assert.Equal(
            ProductionHostState.Ready,
            restarted.State);

        var run =
            restarted.RunUntilQuiescent(
                AllowedContext());

        Assert.Equal(
            ControlSessionState.Active,
            run.State);
        Assert.Equal(
            ProductionHostState.Ready,
            restarted.State);
        Assert.Equal(
            1,
            fixture.Dispatcher.ExternalCreateCount);

        var secondRestart =
            NewHost(
                fixture.Deployment,
                fixture.Dispatcher,
                fixture.Store,
                module);

        Assert.Equal(
            ProductionHostState.Recovering,
            secondRestart.Start().State);

        Assert.Equal(
            ActionLifecycleReconciliationStatus.Pending,
            secondRestart.Reconcile().Status);
        Assert.Equal(
            1,
            fixture.Dispatcher.ExternalCreateCount);
    }

    [Fact]
    public void OutcomeCheckpointFenceFailureRecoversFromExternalTerminalEvidence()
    {
        var module =
            "OutcomeFenceCrash";

        var fixture =
            PendingFixture(
                module);

        var receipt =
            Assert.Single(
                fixture.Dispatcher.Executions);

        var completed =
            Outcome(
                receipt,
                ActionOutcomeStatus.Completed,
                NcsTime.FromMilliseconds(
                    5));

        Assert.Equal(
            HardwareOutcomeRecordStatus.Accepted,
            fixture.Dispatcher.RecordOutcome(
                completed));

        var durableBeforeOutcome =
            fixture.Store.Bytes!.ToArray();

        fixture.Store.FailWrites =
            true;

        Assert.Throws<InvalidOperationException>(
            () => fixture.Host.SubmitOutcome(
                completed));

        Assert.Equal(
            ProductionHostState.Faulted,
            fixture.Host.State);
        Assert.Equal(
            ProductionHostFaultKind.CheckpointWriteFailure,
            fixture.Host.Fault!.Kind);
        Assert.Equal(
            durableBeforeOutcome,
            fixture.Store.Bytes);
        Assert.Equal(
            1,
            fixture.Dispatcher.ExternalCreateCount);

        fixture.Store.FailWrites =
            false;

        var restarted =
            NewHost(
                fixture.Deployment,
                fixture.Dispatcher,
                fixture.Store,
                module);

        Assert.Equal(
            ProductionHostState.Recovering,
            restarted.Start().State);

        var reconciliation =
            restarted.Reconcile();

        Assert.Equal(
            ActionLifecycleReconciliationStatus.Completed,
            reconciliation.Status);
        Assert.Equal(
            ProductionHostState.Ready,
            restarted.State);
        Assert.Single(
            reconciliation.AcceptedOutcomes);
        Assert.Equal(
            completed,
            reconciliation.AcceptedOutcomes[0]);
        Assert.Equal(
            1,
            fixture.Dispatcher.ExternalCreateCount);

        var recovered =
            ActionLifecycleRecoveryCheckpointJson.Deserialize(
                fixture.Store.Bytes!);

        Assert.True(
            Assert.Single(
                recovered.ExecutionLedger)
                .Terminal);
        Assert.Single(
            recovered.AcceptedOutcomes);
    }

    [Fact]
    public void RepeatedCrashDuringPendingReconciliationIsIdempotent()
    {
        var module =
            "RepeatedRecoveryCrash";

        var fixture =
            PendingFixture(
                module);

        var firstRestart =
            NewHost(
                fixture.Deployment,
                fixture.Dispatcher,
                fixture.Store,
                module);

        Assert.Equal(
            ProductionHostState.Recovering,
            firstRestart.Start().State);
        Assert.Equal(
            ActionLifecycleReconciliationStatus.Pending,
            firstRestart.Reconcile().Status);

        var firstRecoveryBytes =
            fixture.Store.Bytes!.ToArray();

        Assert.Equal(
            1,
            fixture.Dispatcher.ExternalCreateCount);

        var secondRestart =
            NewHost(
                fixture.Deployment,
                fixture.Dispatcher,
                fixture.Store,
                module);

        Assert.Equal(
            ProductionHostState.Recovering,
            secondRestart.Start().State);
        Assert.Equal(
            ActionLifecycleReconciliationStatus.Pending,
            secondRestart.Reconcile().Status);

        Assert.Equal(
            firstRecoveryBytes,
            fixture.Store.Bytes);
        Assert.Equal(
            1,
            fixture.Dispatcher.ExternalCreateCount);
        Assert.Equal(
            1,
            secondRestart.Health.PendingExecutionCount);
    }

    [Fact]
    public void SafetyDenialRemainsNonDispatchingAcrossRestart()
    {
        var module =
            "SafetyCrash";

        var fixture =
            Fixture(
                module);

        fixture.Host.Start();
        fixture.Host.BeginHardwareConnection(
            1);

        Assert.Equal(
            HardwareIngressStatus.Accepted,
            fixture.Host.ApplyHardwareSnapshot(
                Snapshot(
                    1,
                    10,
                    NcsTime.Zero,
                    true)).Status);

        var run =
            fixture.Host.RunUntilQuiescent(
                DeniedContext());

        Assert.Equal(
            ControlSessionState.Active,
            run.State);
        Assert.Equal(
            0,
            fixture.Dispatcher.ExternalCreateCount);

        var restarted =
            NewHost(
                fixture.Deployment,
                fixture.Dispatcher,
                fixture.Store,
                module);

        Assert.Equal(
            ProductionHostState.Recovering,
            restarted.Start().State);
        Assert.Equal(
            ActionLifecycleReconciliationStatus.Completed,
            restarted.Reconcile().Status);
        Assert.Equal(
            ProductionHostState.Ready,
            restarted.State);

        var replay =
            restarted.RunUntilQuiescent(
                DeniedContext());

        Assert.Equal(
            ControlSessionState.Active,
            replay.State);
        Assert.Equal(
            0,
            fixture.Dispatcher.ExternalCreateCount);
    }

    private static HostFixture PendingFixture(
        string module)
    {
        var fixture =
            Fixture(module);

        fixture.Host.Start();
        fixture.Host.BeginHardwareConnection(1);
        fixture.Host.ApplyHardwareSnapshot(
            Snapshot(
                1,
                10,
                NcsTime.Zero,
                true));
        fixture.Host.RunUntilQuiescent(
            AllowedContext());

        Assert.Single(
            fixture.Dispatcher.Executions);

        return fixture;
    }

    private static HostFixture Fixture(
        string module,
        DeploymentBytes? deployment = null)
    {
        var actualDeployment =
            deployment ??
            CompileDeployment(
                Program(module));

        var store =
            new MemoryCheckpointStore();

        var dispatcher =
            new ReferenceRecoverableHardwareDispatcher();

        return new HostFixture(
            actualDeployment,
            dispatcher,
            store,
            NewHost(
                actualDeployment,
                dispatcher,
                store,
                module));
    }

    private static GanglionProductionHost NewHost(
        DeploymentBytes deployment,
        IRecoverableActionDispatcher dispatcher,
        IRecoveryCheckpointStore store,
        string module) =>
        new(
            new ProductionHostDefinition(
                deployment.ArtifactBytes,
                deployment.ManifestBytes,
                [
                    HardwareBinding(
                        module),
                ],
                FeedbackBinding(
                    module)),
            SafetyKernel(),
            dispatcher,
            store);

    private static HardwareBooleanChannelBinding HardwareBinding(
        string module) =>
        new(
            new HardwareSignalId(
                "sensor"),
            new BooleanSensoryBinding(
                new SemanticInputBindingId(
                    $"{module}::Sensor"),
                SensoryBindingMode.LevelWithReconciliation,
                new NeuronId(
                    $"{module}::SensorTrue"),
                new NeuronId(
                    $"{module}::SensorFalse"),
                new NeuronId(
                    $"{module}::SensorUnknown")));

    private static OutcomeFeedbackBinding FeedbackBinding(
        string module) =>
        new(
            new SemanticInputBindingId(
                $"{module}::OutcomeFeedback"),
            AcceptedSourceNeuronId:
                new NeuronId(
                    $"{module}::Outcome"),
            StartedSourceNeuronId:
                new NeuronId(
                    $"{module}::Outcome"),
            CompletedSourceNeuronId:
                new NeuronId(
                    $"{module}::Outcome"),
            FailedSourceNeuronId:
                new NeuronId(
                    $"{module}::Outcome"),
            CancelledSourceNeuronId:
                new NeuronId(
                    $"{module}::Outcome"));

    private static ReferenceSafetyKernel SafetyKernel() =>
        new(
            new SafetyPolicy(
                new SafetyPolicyVersion(
                    "production-policy"),
                ["Permit"]));

    private static SafetyContextSnapshot AllowedContext() =>
        new(
            "production-context",
            NcsTime.Zero,
            NcsTime.FromMilliseconds(1000),
            [
                new SafetyFact(
                    "Permit",
                    true),
            ]);

    private static SafetyContextSnapshot DeniedContext() =>
        new(
            "production-denied-context",
            NcsTime.Zero,
            NcsTime.FromMilliseconds(1000),
            [
                new SafetyFact(
                    "Permit",
                    false),
            ]);

    private static HardwareBooleanSnapshotFrame Snapshot(
        ulong generation,
        ulong sequence,
        NcsTime timestamp,
        bool value) =>
        new(
            generation,
            sequence,
            timestamp,
            [
                new HardwareBooleanSnapshotValue(
                    new HardwareSignalId(
                        "sensor"),
                    value,
                    ObservationQuality.Good,
                    99),
            ]);

    private static HardwareBooleanIncrementalFrame Incremental(
        ulong generation,
        ulong sequence,
        NcsTime timestamp,
        bool value) =>
        new(
            generation,
            sequence,
            timestamp,
            new HardwareSignalId(
                "sensor"),
            value,
            ObservationQuality.Good,
            99);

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

    private static ActionIntent IntentFromCheckpoint(
        byte[] bytes)
    {
        var checkpoint =
            ActionLifecycleRecoveryCheckpointJson.Deserialize(
                bytes);

        return Assert.Single(
            checkpoint.ExecutionLedger)
            .Intent;
    }

    private static DeploymentBytes CompileDeployment(
        string source)
    {
        var compile =
            GanglionCompiler.Compile(
                new GanglionCompilation(
                    [
                        new SourceText(
                            "m15.ganglion",
                            source),
                    ]));

        Assert.True(
            compile.Success,
            string.Join(
                Environment.NewLine,
                compile.Diagnostics.Select(
                    static diagnostic =>
                        $"{diagnostic.Code}: {diagnostic.Message}")));

        var artifact =
            Assert.IsType<CompiledGanglionArtifact>(
                compile.Artifact);

        var artifactBytes =
            Encoding.UTF8.GetBytes(
                CanonicalArtifactSerializer.Serialize(
                    artifact));

        var inspection =
            DeploymentArtifactInspector.Inspect(
                artifactBytes);

        Assert.True(
            inspection.IsValid);

        var manifestBytes =
            Encoding.UTF8.GetBytes(
                DeploymentManifestSerializer.Serialize(
                    DeploymentArtifactInspector.CreateManifest(
                        inspection)));

        return new DeploymentBytes(
            artifactBytes,
            manifestBytes);
    }

    private static string Program(
        string module) =>
        $$"""
        ganglion 1;
        module {{module}} {
            input bool Sensor mode level {
                true -> SensorTrue;
                false -> SensorFalse;
                unknown -> SensorUnknown;
            };
            input pulse Outcome;
            neuron Output accumulator threshold 1.0;
            connect sensor_output:
                SensorTrue -> Output
                weight 1.0
                delay 0ms;
            action Act
                from Output
                intent "Run"
                resource "Tool"
                payload "Payload";
        }
        """;

    private static string CycleProgram(
        string module) =>
        $$"""
        ganglion 1;
        module {{module}} {
            input bool Sensor mode level {
                true -> SensorTrue;
                false -> SensorFalse;
                unknown -> SensorUnknown;
            };
            input pulse Outcome;
            neuron A accumulator threshold 1.0;
            neuron B accumulator threshold 1.0;
            connect sensor_a:
                SensorTrue -> A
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

    private static void RunStableSequence(
        HostFixture fixture)
    {
        fixture.Host.Start();
        fixture.Host.BeginHardwareConnection(1);
        fixture.Host.ApplyHardwareSnapshot(
            Snapshot(
                1,
                10,
                NcsTime.Zero,
                true));
        fixture.Host.RunUntilQuiescent(
            AllowedContext());
    }

    private static string HealthSignature(
        ProductionHostHealth health) =>
        string.Join(
            "|",
            health.ContractVersion,
            health.State,
            health.ArtifactFileDigest,
            health.ArtifactVersion,
            health.NetworkVersion?.Value,
            health.ControlState,
            health.HardwareState,
            health.CurrentLogicalTime?.Nanoseconds,
            health.PendingExecutionCount,
            health.Fault?.Kind);

    private sealed record DeploymentBytes(
        byte[] ArtifactBytes,
        byte[] ManifestBytes);

    private sealed record HostFixture(
        DeploymentBytes Deployment,
        ReferenceRecoverableHardwareDispatcher Dispatcher,
        MemoryCheckpointStore Store,
        GanglionProductionHost Host);

    private sealed class MemoryCheckpointStore
        : IRecoveryCheckpointStore
    {
        public byte[]? Bytes { get; private set; }

        public int WriteCount { get; private set; }

        public bool FailWrites { get; set; }

        public bool FailReads { get; set; }

        public byte[]? TryRead()
        {
            if (FailReads)
            {
                throw new IOException(
                    "Configured read failure.");
            }

            return Bytes?.ToArray();
        }

        public void WriteAtomic(
            ReadOnlySpan<byte> bytes)
        {
            if (FailWrites)
            {
                throw new IOException(
                    "Configured write failure.");
            }

            Bytes =
                bytes.ToArray();
            WriteCount++;
        }
    }
}
