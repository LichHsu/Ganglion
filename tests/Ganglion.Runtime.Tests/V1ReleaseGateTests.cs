using System.Text;
using Ganglion.Adapters;
using Ganglion.Authoring;
using Ganglion.Cli;
using Ganglion.Compiler;
using Ganglion.Control;
using Ganglion.Core;
using Ganglion.Deployment;
using Ganglion.Hardware;
using Ganglion.Hosting;
using Ganglion.Production;
using Ganglion.Recovery;
using Ganglion.Release;
using Ganglion.Runtime;
using Ganglion.Safety;

namespace Ganglion.Runtime.Tests;

public sealed class V1ReleaseGateTests
{
    [Fact]
    public void M16A_ReleaseBaselineIsExactAndOwnedBySubsystems()
    {
        var baseline =
            GanglionReleaseInfo.Current;

        Assert.Equal(
            "1.0.0",
            baseline.ReleaseVersion);
        Assert.Equal(
            ReferenceRuntime.SemanticVersion,
            baseline.RuntimeSemanticVersion);
        Assert.Equal(
            ReferenceRuntime.SnapshotFormatVersion,
            baseline.SnapshotFormatVersion);
        Assert.Equal(
            GanglionCompiler.CompilerVersion,
            baseline.CompilerVersion);
        Assert.Equal(
            CanonicalArtifactSerializer.SchemaVersion,
            baseline.CompiledArtifactSchema);
        Assert.Equal(
            GanglionCompiler.AuthoringLanguageVersion,
            baseline.AuthoringLanguageVersion);
        Assert.Equal(
            GanglionCompiler.StandardLibraryVersion,
            baseline.StandardLibraryVersion);
        Assert.Equal(
            DeploymentManifestSerializer.SchemaVersion,
            baseline.DeploymentManifestSchema);
        Assert.Equal(
            GanglionCli.ToolVersion,
            baseline.CliVersion);
        Assert.Equal(
            GanglionRuntimeSession.ContractVersion,
            baseline.RuntimeSessionContractVersion);
        Assert.Equal(
            GanglionControlSession.ContractVersion,
            baseline.ControlSessionContractVersion);
        Assert.Equal(
            GanglionLifecycleControlSession.ContractVersion,
            baseline.ActionLifecycleContractVersion);
        Assert.Equal(
            GanglionLifecycleControlSession.RecoveryContractVersion,
            baseline.RecoveryContractVersion);
        Assert.Equal(
            ActionLifecycleRecoveryCheckpointJson.FormatVersion,
            baseline.RecoveryCheckpointFormatVersion);
        Assert.Equal(
            HardwareIntegrationContract.Version,
            baseline.HardwareIntegrationContractVersion);
        Assert.Equal(
            ProductionHostContract.Version,
            baseline.ProductionHostContractVersion);
    }

    [Fact]
    public void M16B_ReleaseBaselineJsonIsDeterministicAndCompact()
    {
        var left =
            GanglionReleaseInfo.Serialize();
        var right =
            GanglionReleaseInfo.Serialize();

        Assert.Equal(
            left,
            right);
        Assert.DoesNotContain(
            "\n",
            left,
            StringComparison.Ordinal);
        Assert.DoesNotContain(
            "\r",
            left,
            StringComparison.Ordinal);
        Assert.StartsWith(
            "{\"releaseVersion\":\"1.0.0\"",
            left,
            StringComparison.Ordinal);
    }

    [Fact]
    public void M16C_DefaultProductionLimitsAreExact()
    {
        var limits =
            new ProductionHostLimits();

        Assert.Equal(
            16_777_216,
            limits.MaxArtifactBytes);
        Assert.Equal(
            1_048_576,
            limits.MaxManifestBytes);
        Assert.Equal(
            67_108_864,
            limits.MaxRecoveryCheckpointBytes);
        Assert.Equal(
            4_096,
            limits.MaxHardwareBindings);
        Assert.Equal(
            4_096,
            limits.MaxTimestampStepsPerRun);

        Assert.All(
            new[]
            {
                limits.MaxArtifactBytes,
                limits.MaxManifestBytes,
                limits.MaxRecoveryCheckpointBytes,
                limits.MaxHardwareBindings,
                limits.MaxTimestampStepsPerRun,
            },
            static value =>
                Assert.True(value > 0));
    }

    [Fact]
    public void M16D_ArtifactLimitFailsBeforeActivationSideEffects()
    {
        var deployment =
            CompileDeployment(
                Program("ArtifactLimit"));

        var limits =
            new ProductionHostLimits(
                maxArtifactBytes:
                    deployment.ArtifactBytes.Length - 1);

        var fixture =
            Fixture(
                "ArtifactLimit",
                deployment,
                limits: limits);

        var health =
            fixture.Host.Start();

        Assert.Equal(
            ProductionHostState.Faulted,
            health.State);
        Assert.Equal(
            ProductionHostFaultKind.ResourceLimitExceeded,
            health.Fault!.Kind);
        Assert.Equal(
            0,
            fixture.Dispatcher.ExternalCreateCount);
        Assert.Equal(
            0,
            fixture.Store.WriteCount);
    }

    [Fact]
    public void M16E_ManifestAndBindingLimitsFailBeforeActivation()
    {
        var deployment =
            CompileDeployment(
                Program("ManifestLimit"));

        var manifestFixture =
            Fixture(
                "ManifestLimit",
                deployment,
                limits:
                    new ProductionHostLimits(
                        maxManifestBytes:
                            deployment.ManifestBytes.Length - 1));

        Assert.Equal(
            ProductionHostFaultKind.ResourceLimitExceeded,
            manifestFixture.Host.Start()
                .Fault!.Kind);
        Assert.Equal(
            0,
            manifestFixture.Store.WriteCount);

        var store =
            new DurableMemoryCheckpointStore();
        var dispatcher =
            new ReferenceRecoverableHardwareDispatcher();

        var bindingLimitedHost =
            new GanglionProductionHost(
                new ProductionHostDefinition(
                    deployment.ArtifactBytes,
                    deployment.ManifestBytes,
                    [
                        HardwareBinding(
                            "BindingLimit",
                            "sensor-a"),
                        HardwareBinding(
                            "BindingLimit",
                            "sensor-b"),
                    ],
                    FeedbackBinding(
                        "BindingLimit")),
                SafetyKernel(),
                dispatcher,
                store,
                limits:
                    new ProductionHostLimits(
                        maxHardwareBindings: 1));

        var bindingHealth =
            bindingLimitedHost.Start();

        Assert.Equal(
            ProductionHostFaultKind.ResourceLimitExceeded,
            bindingHealth.Fault!.Kind);
        Assert.Equal(
            0,
            dispatcher.ExternalCreateCount);
        Assert.Equal(
            0,
            store.WriteCount);
    }

    [Fact]
    public void M16F_OversizedRecoveryCheckpointFailsBeforeDeserialize()
    {
        var deployment =
            CompileDeployment(
                Program("CheckpointReadLimit"));

        var store =
            new DurableMemoryCheckpointStore
            {
                Bytes =
                    new byte[33],
            };

        var fixture =
            Fixture(
                "CheckpointReadLimit",
                deployment,
                store: store,
                limits:
                    new ProductionHostLimits(
                        maxRecoveryCheckpointBytes: 32));

        var health =
            fixture.Host.Start();

        Assert.Equal(
            ProductionHostFaultKind.ResourceLimitExceeded,
            health.Fault!.Kind);
        Assert.Equal(
            0,
            fixture.Dispatcher.ExternalCreateCount);
        Assert.Equal(
            0,
            store.WriteCount);
    }

    [Fact]
    public void M16G_OversizedGeneratedCheckpointIsNotWritten()
    {
        var fixture =
            Fixture(
                "CheckpointWriteLimit",
                limits:
                    new ProductionHostLimits(
                        maxRecoveryCheckpointBytes: 1));

        var health =
            fixture.Host.Start();

        Assert.Equal(
            ProductionHostState.Faulted,
            health.State);
        Assert.Equal(
            ProductionHostFaultKind.ResourceLimitExceeded,
            health.Fault!.Kind);
        Assert.Equal(
            0,
            fixture.Store.WriteCount);
        Assert.Null(
            fixture.Store.Bytes);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    public void M16H_TimestampStepLimitFailsBeforeRuntimeAdvance(
        int requestedSteps)
    {
        var fixture =
            Fixture(
                "StepLimit",
                limits:
                    new ProductionHostLimits(
                        maxTimestampStepsPerRun: 2));

        fixture.Host.Start();

        var before =
            fixture.Host.Health
                .CurrentLogicalTime;

        Assert.Throws<InvalidOperationException>(
            () => fixture.Host.RunUntilQuiescent(
                AllowedContext(),
                requestedSteps));

        Assert.Equal(
            ProductionHostFaultKind.ResourceLimitExceeded,
            fixture.Host.Fault!.Kind);
        Assert.Equal(
            before,
            fixture.Host.Health
                .CurrentLogicalTime);
        Assert.Equal(
            0,
            fixture.Dispatcher.ExternalCreateCount);
    }

    [Fact]
    public void M16I_SafetyDenialRemainsFailClosed()
    {
        var fixture =
            Fixture("SafetyDenied");

        AdmitInitialTrue(
            fixture);

        var result =
            fixture.Host.RunUntilQuiescent(
                DeniedContext());

        Assert.Equal(
            ControlSessionState.Active,
            result.State);
        Assert.Equal(
            0,
            fixture.Dispatcher.ExternalCreateCount);
        Assert.Equal(
            ProductionHostState.Ready,
            fixture.Host.State);
    }

    [Fact]
    public void M16J_HardwareSequenceGapFaultsBeforeDispatch()
    {
        var fixture =
            Fixture("GapHost");

        fixture.Host.Start();
        fixture.Host.BeginHardwareConnection(1);
        fixture.Host.ApplyHardwareSnapshot(
            Snapshot(
                1,
                10,
                NcsTime.Zero,
                false));

        var result =
            fixture.Host.AcceptHardwareIncremental(
                Incremental(
                    1,
                    12,
                    NcsTime.FromMilliseconds(1),
                    true));

        Assert.Equal(
            HardwareIngressStatus.Faulted,
            result.Status);
        Assert.Equal(
            HardwareGatewayFaultKind.SequenceGap,
            result.Fault!.Kind);
        Assert.Equal(
            ProductionHostFaultKind.HardwareFault,
            fixture.Host.Fault!.Kind);
        Assert.Equal(
            0,
            fixture.Dispatcher.ExternalCreateCount);
    }

    [Fact]
    public void M16K_StorageFaultInjectionIsFailStop()
    {
        var readFixture =
            Fixture("ReadFailure");

        readFixture.Store.FailReads = true;

        Assert.Equal(
            ProductionHostFaultKind.CheckpointReadFailure,
            readFixture.Host.Start()
                .Fault!.Kind);

        var writeFixture =
            Fixture("WriteFailure");

        writeFixture.Host.Start();
        writeFixture.Host.BeginHardwareConnection(1);
        writeFixture.Store.FailWrites = true;

        Assert.Throws<InvalidOperationException>(
            () => writeFixture.Host.ApplyHardwareSnapshot(
                Snapshot(
                    1,
                    10,
                    NcsTime.Zero,
                    true)));

        Assert.Equal(
            ProductionHostFaultKind.CheckpointWriteFailure,
            writeFixture.Host.Fault!.Kind);

        Assert.Throws<InvalidOperationException>(
            () => writeFixture.Host.RunUntilQuiescent(
                AllowedContext()));
    }

    [Fact]
    public void M16L_StaleCheckpointCrashWindowDoesNotDuplicateAction()
    {
        var scenario =
            CreateCrashWindow(
                "CrashNoDuplicate");

        Assert.Equal(
            1,
            scenario.Dispatcher.ExternalCreateCount);
        Assert.Equal(
            ProductionHostState.Faulted,
            scenario.CrashedHost.State);

        var restarted =
            RestartFromDurableCheckpoint(
                scenario);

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
                AllowedContext());

        Assert.Equal(
            1,
            scenario.Dispatcher.ExternalCreateCount);
        Assert.Equal(
            ProductionHostState.Recovering,
            restarted.State);
        Assert.Equal(
            ControlSessionState.Reconciling,
            replay.State);
    }

    [Fact]
    public void M16M_CrashWindowExecutionReconcilesToReady()
    {
        var scenario =
            CreateCrashWindow(
                "CrashReconcile");

        var restarted =
            RestartFromDurableCheckpoint(
                scenario);

        restarted.Start();
        restarted.Reconcile();
        restarted.RunUntilQuiescent(
            AllowedContext());

        var receipt =
            Assert.Single(
                scenario.Dispatcher.Executions);

        scenario.Dispatcher.RecordOutcome(
            Outcome(
                receipt,
                ActionOutcomeStatus.Completed,
                NcsTime.FromMilliseconds(5)));

        var reconciliation =
            restarted.Reconcile();

        Assert.Equal(
            ActionLifecycleReconciliationStatus.Completed,
            reconciliation.Status);
        Assert.Equal(
            ProductionHostState.Ready,
            restarted.State);
        Assert.Equal(
            1,
            scenario.Dispatcher.ExternalCreateCount);
    }

    [Fact]
    public void M16N_Deterministic256FrameSoakCompletes()
    {
        var fixture =
            SoakFixture(
                "Soak256");

        RunSoak(
            fixture,
            256);

        Assert.Equal(
            ProductionHostState.Ready,
            fixture.Host.State);
        Assert.Null(
            fixture.Host.Fault);
        Assert.NotNull(
            fixture.Store.Bytes);
        Assert.True(
            fixture.Store.WriteCount >=
            1 + 1 + (256 * 2));
    }

    [Fact]
    public void M16O_RepeatedSoakEndsWithByteIdenticalCheckpoint()
    {
        var deployment =
            CompileDeployment(
                SoakProgram(
                    "SoakStable"));

        var left =
            SoakFixture(
                "SoakStable",
                deployment);
        var right =
            SoakFixture(
                "SoakStable",
                deployment);

        RunSoak(
            left,
            256);
        RunSoak(
            right,
            256);

        Assert.Equal(
            left.Store.Bytes,
            right.Store.Bytes);
        Assert.Equal(
            HealthSignature(
                left.Host.Health),
            HealthSignature(
                right.Host.Health));
    }

    [Fact]
    public void M16P_RuntimePropagationProtectionRemainsSemantic()
    {
        var deployment =
            CompileDeployment(
                CycleProgram(
                    "V1Cycle"));

        var fixture =
            Fixture(
                "V1Cycle",
                deployment);

        AdmitInitialTrue(
            fixture);

        var result =
            fixture.Host.RunUntilQuiescent(
                AllowedContext());

        Assert.Equal(
            ControlSessionState.Faulted,
            result.State);
        Assert.Equal(
            ProductionHostFaultKind.ControlFault,
            fixture.Host.Fault!.Kind);
        Assert.Equal(
            "0.4",
            ReferenceRuntime.SemanticVersion);
    }

    [Fact]
    public void M16Q_DependencyDirectionAuditPasses()
    {
        var runtimeReferences =
            typeof(ReferenceRuntime)
                .Assembly
                .GetReferencedAssemblies()
                .Select(
                    static item =>
                        item.Name)
                .ToArray();

        foreach (var forbidden in new[]
                 {
                     "Ganglion.Release",
                     "Ganglion.Production",
                     "Ganglion.Hardware",
                     "Ganglion.Control",
                 })
        {
            Assert.DoesNotContain(
                forbidden,
                runtimeReferences);
        }

        var hardwareReferences =
            typeof(HardwareSensoryGateway)
                .Assembly
                .GetReferencedAssemblies()
                .Select(
                    static item =>
                        item.Name)
                .ToArray();

        foreach (var forbidden in new[]
                 {
                     "Ganglion.Runtime",
                     "Ganglion.Hosting",
                     "Ganglion.Control",
                     "Ganglion.Safety",
                     "Ganglion.Simulation",
                 })
        {
            Assert.DoesNotContain(
                forbidden,
                hardwareReferences);
        }

        var productionReferences =
            typeof(GanglionProductionHost)
                .Assembly
                .GetReferencedAssemblies()
                .Select(
                    static item =>
                        item.Name)
                .ToArray();

        foreach (var forbidden in new[]
                 {
                     "Ganglion.Compiler",
                     "Ganglion.Authoring",
                     "Ganglion.Simulation",
                     "Ganglion.Cli",
                     "Ganglion.Release",
                 })
        {
            Assert.DoesNotContain(
                forbidden,
                productionReferences);
        }
    }

    [Fact]
    public void M16R_CustomLimitsProduceDeterministicImmutableDecisions()
    {
        var deployment =
            CompileDeployment(
                Program("CustomLimits"));

        var custom =
            new ProductionHostLimits(
                maxArtifactBytes:
                    deployment.ArtifactBytes.Length - 1,
                maxManifestBytes:
                    deployment.ManifestBytes.Length + 1,
                maxRecoveryCheckpointBytes:
                    1_000_000,
                maxHardwareBindings: 8,
                maxTimestampStepsPerRun: 16);

        var left =
            Fixture(
                "CustomLimits",
                deployment,
                limits: custom);
        var right =
            Fixture(
                "CustomLimits",
                deployment,
                limits:
                    new ProductionHostLimits(
                        custom.MaxArtifactBytes,
                        custom.MaxManifestBytes,
                        custom.MaxRecoveryCheckpointBytes,
                        custom.MaxHardwareBindings,
                        custom.MaxTimestampStepsPerRun));

        Assert.Equal(
            ProductionHostFaultKind.ResourceLimitExceeded,
            left.Host.Start()
                .Fault!.Kind);
        Assert.Equal(
            left.Host.Health,
            right.Host.Start());

        var unrelated =
            custom with { };

        Assert.Equal(
            custom,
            unrelated);
        Assert.Equal(
            custom.MaxArtifactBytes,
            unrelated.MaxArtifactBytes);
    }

    [Fact]
    public void M16S_FullV1CleanLifecycleCompletes()
    {
        var fixture =
            Fixture("CleanV1");

        AdmitInitialTrue(
            fixture);

        var run =
            fixture.Host.RunUntilQuiescent(
                AllowedContext());

        Assert.Equal(
            ControlSessionState.Active,
            run.State);

        var receipt =
            Assert.Single(
                fixture.Dispatcher.Executions);

        var ingress =
            fixture.Host.SubmitOutcome(
                Outcome(
                    receipt,
                    ActionOutcomeStatus.Completed,
                    NcsTime.FromMilliseconds(2)));

        Assert.Equal(
            ActionOutcomeIngressStatus.Accepted,
            ingress.Status);

        var feedbackRun =
            fixture.Host.RunUntilQuiescent(
                AllowedContext());

        Assert.Equal(
            ControlSessionState.Active,
            feedbackRun.State);

        fixture.Host.Stop();

        Assert.Equal(
            ProductionHostState.Stopped,
            fixture.Host.State);
        Assert.Null(
            fixture.Host.Fault);
        Assert.NotNull(
            fixture.Store.Bytes);
        Assert.Equal(
            1,
            fixture.Dispatcher.ExternalCreateCount);
    }

    [Fact]
    public void M16T_FullReleaseMatrixMatchesV1()
    {
        var baseline =
            GanglionReleaseInfo.Current;

        Assert.Equal(
            "1.0.0",
            GanglionReleaseInfo.ReleaseVersion);
        Assert.Equal(
            "0.4",
            baseline.RuntimeSemanticVersion);
        Assert.Equal(
            "2",
            baseline.SnapshotFormatVersion);
        Assert.Equal(
            "1.2.0",
            baseline.CompilerVersion);
        Assert.Equal(
            2,
            baseline.CompiledArtifactSchema);
        Assert.Equal(
            "1",
            baseline.AuthoringLanguageVersion);
        Assert.Equal(
            "1",
            baseline.StandardLibraryVersion);
        Assert.Equal(
            1,
            baseline.DeploymentManifestSchema);
        Assert.Equal(
            "1.1.0",
            baseline.CliVersion);
        Assert.Equal(
            "1",
            baseline.RuntimeSessionContractVersion);
        Assert.Equal(
            "1",
            baseline.ControlSessionContractVersion);
        Assert.Equal(
            "1",
            baseline.ActionLifecycleContractVersion);
        Assert.Equal(
            "1",
            baseline.RecoveryContractVersion);
        Assert.Equal(
            1,
            baseline.RecoveryCheckpointFormatVersion);
        Assert.Equal(
            "1",
            baseline.HardwareIntegrationContractVersion);
        Assert.Equal(
            "1",
            baseline.ProductionHostContractVersion);
    }

    private static CrashWindowScenario CreateCrashWindow(
        string module)
    {
        var deployment =
            CompileDeployment(
                Program(module));

        var store =
            new DurableMemoryCheckpointStore();

        var dispatcher =
            new ReferenceRecoverableHardwareDispatcher();

        var host =
            NewHost(
                deployment,
                dispatcher,
                store,
                module);

        host.Start();
        host.BeginHardwareConnection(1);
        host.ApplyHardwareSnapshot(
            Snapshot(
                1,
                10,
                NcsTime.Zero,
                true));

        var durableBeforeDispatch =
            store.Bytes!.ToArray();

        store.FailWrites = true;

        Assert.Throws<InvalidOperationException>(
            () => host.RunUntilQuiescent(
                AllowedContext()));

        Assert.Equal(
            1,
            dispatcher.ExternalCreateCount);
        Assert.Equal(
            durableBeforeDispatch,
            store.Bytes);

        store.FailWrites = false;

        return new CrashWindowScenario(
            deployment,
            dispatcher,
            store,
            host);
    }

    private static GanglionProductionHost RestartFromDurableCheckpoint(
        CrashWindowScenario scenario) =>
        NewHost(
            scenario.Deployment,
            scenario.Dispatcher,
            scenario.Store,
            scenario.Module);

    private static void RunSoak(
        HostFixture fixture,
        int frameCount)
    {
        fixture.Host.Start();
        fixture.Host.BeginHardwareConnection(1);
        fixture.Host.ApplyHardwareSnapshot(
            Snapshot(
                1,
                10,
                NcsTime.Zero,
                false));

        fixture.Host.RunUntilQuiescent(
            AllowedContext());

        for (var index = 0;
             index < frameCount;
             index++)
        {
            var sequence =
                checked((ulong)(11 + index));

            var timestamp =
                NcsTime.FromMilliseconds(
                    index + 1);

            var result =
                fixture.Host.AcceptHardwareIncremental(
                    Incremental(
                        1,
                        sequence,
                        timestamp,
                        index % 2 == 0));

            Assert.Equal(
                HardwareIngressStatus.Accepted,
                result.Status);

            var run =
                fixture.Host.RunUntilQuiescent(
                    AllowedContext());

            Assert.Equal(
                ControlSessionState.Active,
                run.State);
        }
    }

    private static HostFixture SoakFixture(
        string module,
        DeploymentBytes? deployment = null) =>
        Fixture(
            module,
            deployment ??
            CompileDeployment(
                SoakProgram(module)));

    private static void AdmitInitialTrue(
        HostFixture fixture)
    {
        fixture.Host.Start();
        fixture.Host.BeginHardwareConnection(1);

        var snapshot =
            fixture.Host.ApplyHardwareSnapshot(
                Snapshot(
                    1,
                    10,
                    NcsTime.Zero,
                    true));

        Assert.Equal(
            HardwareIngressStatus.Accepted,
            snapshot.Status);
    }

    private static HostFixture Fixture(
        string module,
        DeploymentBytes? deployment = null,
        DurableMemoryCheckpointStore? store = null,
        ProductionHostLimits? limits = null)
    {
        var actualDeployment =
            deployment ??
            CompileDeployment(
                Program(module));

        var actualStore =
            store ??
            new DurableMemoryCheckpointStore();

        var dispatcher =
            new ReferenceRecoverableHardwareDispatcher();

        return new HostFixture(
            module,
            actualDeployment,
            dispatcher,
            actualStore,
            NewHost(
                actualDeployment,
                dispatcher,
                actualStore,
                module,
                limits));
    }

    private static GanglionProductionHost NewHost(
        DeploymentBytes deployment,
        IRecoverableActionDispatcher dispatcher,
        IRecoveryCheckpointStore store,
        string module,
        ProductionHostLimits? limits = null,
        ISafetyKernel? safetyKernel = null) =>
        new(
            new ProductionHostDefinition(
                deployment.ArtifactBytes,
                deployment.ManifestBytes,
                [
                    HardwareBinding(
                        module,
                        "sensor"),
                ],
                FeedbackBinding(
                    module)),
            safetyKernel ??
                SafetyKernel(),
            dispatcher,
            store,
            limits: limits);

    private static HardwareBooleanChannelBinding HardwareBinding(
        string module,
        string signalId) =>
        new(
            new HardwareSignalId(
                signalId),
            new BooleanSensoryBinding(
                new SemanticInputBindingId(
                    $"{module}::{signalId}"),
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
                    "v1-policy"),
                ["Permit"]));

    private static SafetyContextSnapshot AllowedContext() =>
        new(
            "v1-allowed",
            NcsTime.Zero,
            NcsTime.FromMilliseconds(10_000),
            [
                new SafetyFact(
                    "Permit",
                    true),
            ]);

    private static SafetyContextSnapshot DeniedContext() =>
        new(
            "v1-denied",
            NcsTime.Zero,
            NcsTime.FromMilliseconds(10_000),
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

    private static DeploymentBytes CompileDeployment(
        string source)
    {
        var compile =
            GanglionCompiler.Compile(
                new GanglionCompilation(
                    [
                        new SourceText(
                            "m16.ganglion",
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

    private static string SoakProgram(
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
            neuron Sink accumulator threshold 1000.0;
            connect sensor_true:
                SensorTrue -> Sink
                weight 1.0
                delay 0ms;
            connect sensor_false:
                SensorFalse -> Sink
                weight -1.0
                delay 0ms;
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
        string Module,
        DeploymentBytes Deployment,
        ReferenceRecoverableHardwareDispatcher Dispatcher,
        DurableMemoryCheckpointStore Store,
        GanglionProductionHost Host);

    private sealed record CrashWindowScenario(
        DeploymentBytes Deployment,
        ReferenceRecoverableHardwareDispatcher Dispatcher,
        DurableMemoryCheckpointStore Store,
        GanglionProductionHost CrashedHost)
    {
        public string Module =>
            RuntimeArtifactLoader.Load(
                Deployment.ArtifactBytes,
                Deployment.ManifestBytes)
            .ArtifactVersion.Split(
                ':',
                StringSplitOptions.RemoveEmptyEntries)
            .FirstOrDefault() ??
            throw new InvalidOperationException();
    }

    private sealed class DurableMemoryCheckpointStore
        : IRecoveryCheckpointStore
    {
        public byte[]? Bytes { get; set; }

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
