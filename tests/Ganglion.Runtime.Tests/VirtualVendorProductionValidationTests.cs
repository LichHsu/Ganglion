using System.Text;
using Ganglion.Adapters;
using Ganglion.Authoring;
using Ganglion.Compiler;
using Ganglion.Control;
using Ganglion.Core;
using Ganglion.Deployment;
using Ganglion.Hardware;
using Ganglion.Production;
using Ganglion.Safety;
using Ganglion.Vendors.Abstractions;
using Ganglion.Vendors.Virtual;

namespace Ganglion.Runtime.Tests;

public sealed class VirtualVendorProductionValidationTests
{
    private const int ExtendedSoakFrameCount = 1_024;
    private const int FramesPerGeneration = 256;

    [Fact]
    public void RawSequenceGapInjectedThroughVirtualVendorFaultsProductionBeforeDispatch()
    {
        var fixture =
            Fixture(
                "ValidationGap",
                initialValue: false);

        StartConnected(
            fixture);

        var raw =
            new HardwareBooleanIncrementalFrame(
                1,
                3,
                NcsTime.FromMilliseconds(1),
                new HardwareSignalId(
                    "sensor"),
                true,
                ObservationQuality.Bad,
                1001);

        fixture.Vendor.QueueRawIncrementalForFaultInjection(
            raw);

        Assert.True(
            fixture.Vendor.TryReceiveIncremental(
                out var received));
        Assert.Equal(
            raw,
            received);

        var result =
            fixture.Host.AcceptHardwareIncremental(
                received);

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
            fixture.Vendor.ExternalCreateCount);
    }

    [Fact]
    public void RawDuplicateAndStaleFramesPreserveExplicitProductionSemantics()
    {
        var fixture =
            Fixture(
                "ValidationDuplicate",
                initialValue: false);

        StartConnected(
            fixture);

        fixture.Vendor.SetBoolean(
            new HardwareSignalId(
                "sensor"),
            false,
            ObservationQuality.Good,
            NcsTime.FromMilliseconds(1),
            2001);

        Assert.True(
            fixture.Vendor.TryReceiveIncremental(
                out var acceptedFrame));

        Assert.Equal(
            HardwareIngressStatus.Accepted,
            fixture.Host.AcceptHardwareIncremental(
                acceptedFrame).Status);

        fixture.Vendor.QueueRawIncrementalForFaultInjection(
            acceptedFrame);

        Assert.True(
            fixture.Vendor.TryReceiveIncremental(
                out var duplicateFrame));

        Assert.Equal(
            HardwareIngressStatus.DuplicateIgnored,
            fixture.Host.AcceptHardwareIncremental(
                duplicateFrame).Status);

        var stale =
            new HardwareBooleanIncrementalFrame(
                0,
                999,
                NcsTime.FromMilliseconds(2),
                new HardwareSignalId(
                    "sensor"),
                true,
                ObservationQuality.Unknown,
                2002);

        fixture.Vendor.QueueRawIncrementalForFaultInjection(
            stale);

        Assert.True(
            fixture.Vendor.TryReceiveIncremental(
                out var staleFrame));

        Assert.Equal(
            HardwareIngressStatus.StaleIgnored,
            fixture.Host.AcceptHardwareIncremental(
                staleFrame).Status);

        Assert.Equal(
            ProductionHostState.Ready,
            fixture.Host.State);
        Assert.Null(
            fixture.Host.Fault);
        Assert.Equal(
            0,
            fixture.Vendor.ExternalCreateCount);

        var conflicting =
            new HardwareBooleanIncrementalFrame(
                acceptedFrame.ConnectionGeneration,
                acceptedFrame.Sequence,
                NcsTime.FromMilliseconds(3),
                acceptedFrame.SignalId,
                !acceptedFrame.Value,
                acceptedFrame.Quality,
                acceptedFrame.CorrelationSequence);

        fixture.Vendor.QueueRawIncrementalForFaultInjection(
            conflicting);

        Assert.True(
            fixture.Vendor.TryReceiveIncremental(
                out var conflictingFrame));

        var conflictResult =
            fixture.Host.AcceptHardwareIncremental(
                conflictingFrame);

        Assert.Equal(
            HardwareIngressStatus.Faulted,
            conflictResult.Status);
        Assert.Equal(
            HardwareGatewayFaultKind.ConflictingDuplicateFrame,
            conflictResult.Fault!.Kind);
        Assert.Equal(
            ProductionHostFaultKind.HardwareFault,
            fixture.Host.Fault!.Kind);
        Assert.Equal(
            0,
            fixture.Vendor.ExternalCreateCount);
    }

    [Fact]
    public void StaleCheckpointCrashWindowWithVirtualVendorDoesNotDuplicateExternalAction()
    {
        var module =
            "ValidationCrash";

        var deployment =
            CompileDeployment(
                ActionProgram(
                    module));

        var store =
            new DurableMemoryCheckpointStore();

        var vendor =
            Vendor(
                module,
                initialValue: true);

        var host =
            NewHost(
                deployment,
                vendor,
                store,
                module);

        Assert.Equal(
            ProductionHostState.Ready,
            host.Start().State);

        var snapshot =
            vendor.Connect(
                new VendorConnectionRequest(
                    1,
                    NcsTime.Zero));

        host.BeginHardwareConnection(
            1);

        Assert.Equal(
            HardwareIngressStatus.Accepted,
            host.ApplyHardwareSnapshot(
                snapshot).Status);

        var durableBeforeDispatch =
            store.Bytes!.ToArray();

        store.FailWrites = true;

        Assert.Throws<InvalidOperationException>(
            () => host.RunUntilQuiescent(
                AllowedContext()));

        Assert.Equal(
            1,
            vendor.ExternalCreateCount);
        Assert.Equal(
            durableBeforeDispatch,
            store.Bytes);
        Assert.Equal(
            ProductionHostFaultKind.CheckpointWriteFailure,
            host.Fault!.Kind);

        store.FailWrites = false;

        var restarted =
            NewHost(
                deployment,
                vendor,
                store,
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
                AllowedContext());

        Assert.Equal(
            ControlSessionState.Reconciling,
            replay.State);
        Assert.Equal(
            ProductionHostState.Recovering,
            restarted.State);
        Assert.Equal(
            1,
            vendor.ExternalCreateCount);

        var receipt =
            Assert.Single(
                vendor.Executions);

        vendor.RecordOutcome(
            new ActionOutcome(
                new ActionOutcomeId(
                    $"{receipt.ExecutionId.Value}/completed"),
                receipt.ExecutionId,
                receipt.IntentId,
                ActionOutcomeStatus.Completed,
                NcsTime.FromMilliseconds(5),
                receipt.CorrelationSequence));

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
            vendor.ExternalCreateCount);
    }

    [Fact]
    public void ExtendedVirtualVendorProductionSoakIsByteDeterministicAcrossReconnects()
    {
        var module =
            "ValidationSoak";

        var deployment =
            CompileDeployment(
                SoakProgram(
                    module));

        var left =
            Fixture(
                module,
                deployment,
                initialValue: false);
        var right =
            Fixture(
                module,
                deployment,
                initialValue: false);

        RunExtendedSoak(
            left,
            ExtendedSoakFrameCount,
            FramesPerGeneration);

        RunExtendedSoak(
            right,
            ExtendedSoakFrameCount,
            FramesPerGeneration);

        Assert.Equal(
            ProductionHostState.Ready,
            left.Host.State);
        Assert.Equal(
            ProductionHostState.Ready,
            right.Host.State);
        Assert.Null(
            left.Host.Fault);
        Assert.Null(
            right.Host.Fault);
        Assert.Equal(
            0,
            left.Vendor.ExternalCreateCount);
        Assert.Equal(
            0,
            right.Vendor.ExternalCreateCount);
        Assert.Equal(
            left.Store.Bytes,
            right.Store.Bytes);
        Assert.Equal(
            HealthSignature(
                left.Host.Health),
            HealthSignature(
                right.Host.Health));
        Assert.True(
            left.Store.WriteCount >
            ExtendedSoakFrameCount * 2);
        Assert.Equal(
            left.Store.WriteCount,
            right.Store.WriteCount);
    }

    [Theory]
    [InlineData(11)]
    [InlineData(97)]
    [InlineData(65537)]
    public void BoundedDeterministicChaosIsReplayable(
        int seed)
    {
        const int stepCount =
            128;

        var module =
            $"ValidationChaos{seed}";

        var deployment =
            CompileDeployment(
                SoakProgram(
                    module));

        var left =
            Fixture(
                module,
                deployment,
                initialValue: false);

        var right =
            Fixture(
                module,
                deployment,
                initialValue: false);

        var leftEvidence =
            RunBoundedChaos(
                left,
                module,
                seed,
                stepCount);

        var rightEvidence =
            RunBoundedChaos(
                right,
                module,
                seed,
                stepCount);

        Assert.Equal(
            leftEvidence,
            rightEvidence);

        Assert.Equal(
            0,
            leftEvidence.ExternalCreateCount);
        Assert.Equal(
            ProductionHostState.Ready,
            leftEvidence.FinalState);
        Assert.NotNull(
            left.Store.Bytes);
        Assert.Equal(
            left.Store.Bytes,
            right.Store.Bytes);
    }

    private static ChaosEvidence RunBoundedChaos(
        HostFixture fixture,
        string module,
        int seed,
        int stepCount)
    {
        Assert.True(
            stepCount >= 6);

        var host =
            fixture.Host;

        Assert.Equal(
            ProductionHostState.Ready,
            host.Start().State);

        var generation =
            1UL;

        var logicalMilliseconds =
            0;

        var currentValue =
            false;

        ConnectAndAdmitSnapshot(
            host,
            fixture.Vendor,
            generation,
            logicalMilliseconds);

        Assert.Equal(
            ControlSessionState.Active,
            host.RunUntilQuiescent(
                AllowedContext()).State);

        HardwareBooleanIncrementalFrame?
            lastAcceptedFrame =
                null;

        var acceptedCount =
            0;

        var duplicateCount =
            0;

        var staleCount =
            0;

        var reconnectCount =
            0;

        var restartCount =
            0;

        var state =
            unchecked(
                (ulong)(uint)seed) +
            0x9E3779B97F4A7C15UL;

        for (var index = 0;
             index < stepCount;
             index++)
        {
            var operation =
                index < 6
                    ? index
                    : NextChaosValue(
                        ref state,
                        6);

            switch (operation)
            {
                case 0:
                case 1:
                {
                    logicalMilliseconds++;
                    currentValue =
                        !currentValue;

                    fixture.Vendor.SetBoolean(
                        new HardwareSignalId(
                            "sensor"),
                        currentValue,
                        ObservationQuality.Good,
                        NcsTime.FromMilliseconds(
                            logicalMilliseconds),
                        checked(
                            (ulong)(30_000 +
                                    index)));

                    Assert.True(
                        fixture.Vendor
                            .TryReceiveIncremental(
                                out var frame));

                    Assert.Equal(
                        HardwareIngressStatus.Accepted,
                        host.AcceptHardwareIncremental(
                            frame).Status);

                    Assert.Equal(
                        ControlSessionState.Active,
                        host.RunUntilQuiescent(
                            AllowedContext()).State);

                    lastAcceptedFrame =
                        frame;

                    acceptedCount++;

                    break;
                }

                case 2:
                {
                    if (lastAcceptedFrame is null)
                    {
                        index--;
                        continue;
                    }

                    fixture.Vendor
                        .QueueRawIncrementalForFaultInjection(
                            lastAcceptedFrame);

                    Assert.True(
                        fixture.Vendor
                            .TryReceiveIncremental(
                                out var duplicate));

                    Assert.Equal(
                        HardwareIngressStatus
                            .DuplicateIgnored,
                        host.AcceptHardwareIncremental(
                            duplicate).Status);

                    duplicateCount++;

                    break;
                }

                case 3:
                {
                    var staleGeneration =
                        generation == 1
                            ? 0UL
                            : generation - 1;

                    var stale =
                        new HardwareBooleanIncrementalFrame(
                            staleGeneration,
                            ulong.MaxValue,
                            NcsTime.FromMilliseconds(
                                logicalMilliseconds),
                            new HardwareSignalId(
                                "sensor"),
                            !currentValue,
                            ObservationQuality.Unknown,
                            checked(
                                (ulong)(40_000 +
                                        index)));

                    fixture.Vendor
                        .QueueRawIncrementalForFaultInjection(
                            stale);

                    Assert.True(
                        fixture.Vendor
                            .TryReceiveIncremental(
                                out var received));

                    Assert.Equal(
                        HardwareIngressStatus
                            .StaleIgnored,
                        host.AcceptHardwareIncremental(
                            received).Status);

                    staleCount++;

                    break;
                }

                case 4:
                {
                    host.DisconnectHardware();
                    fixture.Vendor.Disconnect();

                    logicalMilliseconds++;
                    currentValue =
                        !currentValue;

                    fixture.Vendor.SetBoolean(
                        new HardwareSignalId(
                            "sensor"),
                        currentValue,
                        ObservationQuality.Good,
                        NcsTime.FromMilliseconds(
                            logicalMilliseconds),
                        checked(
                            (ulong)(50_000 +
                                    index)));

                    Assert.False(
                        fixture.Vendor
                            .TryReceiveIncremental(
                                out _));

                    generation++;

                    ConnectAndAdmitSnapshot(
                        host,
                        fixture.Vendor,
                        generation,
                        logicalMilliseconds);

                    Assert.Equal(
                        ControlSessionState.Active,
                        host.RunUntilQuiescent(
                            AllowedContext()).State);

                    lastAcceptedFrame =
                        null;

                    reconnectCount++;

                    break;
                }

                case 5:
                {
                    host.DisconnectHardware();
                    fixture.Vendor.Disconnect();

                    host =
                        NewHost(
                            fixture.Deployment,
                            fixture.Vendor,
                            fixture.Store,
                            module);

                    Assert.Equal(
                        ProductionHostState.Recovering,
                        host.Start().State);

                    Assert.Equal(
                        ActionLifecycleReconciliationStatus
                            .Completed,
                        host.Reconcile().Status);

                    Assert.Equal(
                        ProductionHostState.Ready,
                        host.State);

                    generation++;
                    logicalMilliseconds++;

                    ConnectAndAdmitSnapshot(
                        host,
                        fixture.Vendor,
                        generation,
                        logicalMilliseconds);

                    Assert.Equal(
                        ControlSessionState.Active,
                        host.RunUntilQuiescent(
                            AllowedContext()).State);

                    lastAcceptedFrame =
                        null;

                    restartCount++;

                    break;
                }

                default:
                    throw new InvalidOperationException(
                        "Unsupported chaos operation.");
            }

            Assert.Equal(
                ProductionHostState.Ready,
                host.State);
            Assert.Null(
                host.Fault);
            Assert.Equal(
                0,
                fixture.Vendor.ExternalCreateCount);
        }

        Assert.True(
            acceptedCount > 0);
        Assert.True(
            duplicateCount > 0);
        Assert.True(
            staleCount > 0);
        Assert.True(
            reconnectCount > 0);
        Assert.True(
            restartCount > 0);

        return new ChaosEvidence(
            HealthSignature(
                host.Health),
            fixture.Store.WriteCount,
            fixture.Vendor.ExternalCreateCount,
            host.State,
            generation,
            logicalMilliseconds,
            acceptedCount,
            duplicateCount,
            staleCount,
            reconnectCount,
            restartCount);
    }

    private static int NextChaosValue(
        ref ulong state,
        int exclusiveMaximum)
    {
        state +=
            0x9E3779B97F4A7C15UL;

        var value =
            state;

        value =
            (value ^
             (value >> 30)) *
            0xBF58476D1CE4E5B9UL;

        value =
            (value ^
             (value >> 27)) *
            0x94D049BB133111EBUL;

        value ^=
            value >> 31;

        return checked(
            (int)(value %
                  (uint)exclusiveMaximum));
    }

    private static void RunExtendedSoak(
        HostFixture fixture,
        int frameCount,
        int framesPerGeneration)
    {
        Assert.True(
            frameCount > 0);
        Assert.True(
            framesPerGeneration > 0);

        Assert.Equal(
            ProductionHostState.Ready,
            fixture.Host.Start().State);

        var generation =
            1UL;

        var logicalMilliseconds =
            0;

        var currentValue =
            false;

        ConnectAndAdmitSnapshot(
            fixture,
            generation,
            logicalMilliseconds);

        fixture.Host.RunUntilQuiescent(
            AllowedContext());

        for (var index = 0;
             index < frameCount;
             index++)
        {
            if (index > 0 &&
                index % framesPerGeneration == 0)
            {
                fixture.Host.DisconnectHardware();
                fixture.Vendor.Disconnect();

                logicalMilliseconds++;

                currentValue =
                    !currentValue;

                fixture.Vendor.SetBoolean(
                    new HardwareSignalId(
                        "sensor"),
                    currentValue,
                    ObservationQuality.Good,
                    NcsTime.FromMilliseconds(
                        logicalMilliseconds),
                    checked((ulong)(10_000 + index)));

                Assert.False(
                    fixture.Vendor.TryReceiveIncremental(
                        out _));

                generation++;

                ConnectAndAdmitSnapshot(
                    fixture,
                    generation,
                    logicalMilliseconds);

                fixture.Host.RunUntilQuiescent(
                    AllowedContext());
            }

            logicalMilliseconds++;
            currentValue =
                !currentValue;

            fixture.Vendor.SetBoolean(
                new HardwareSignalId(
                    "sensor"),
                currentValue,
                ObservationQuality.Good,
                NcsTime.FromMilliseconds(
                    logicalMilliseconds),
                checked((ulong)(20_000 + index)));

            Assert.True(
                fixture.Vendor.TryReceiveIncremental(
                    out var frame));

            var ingress =
                fixture.Host.AcceptHardwareIncremental(
                    frame);

            Assert.Equal(
                HardwareIngressStatus.Accepted,
                ingress.Status);

            var run =
                fixture.Host.RunUntilQuiescent(
                    AllowedContext());

            Assert.Equal(
                ControlSessionState.Active,
                run.State);
        }
    }

    private static void StartConnected(
        HostFixture fixture)
    {
        Assert.Equal(
            ProductionHostState.Ready,
            fixture.Host.Start().State);

        ConnectAndAdmitSnapshot(
            fixture,
            1,
            0);
    }

    private static void ConnectAndAdmitSnapshot(
        HostFixture fixture,
        ulong generation,
        int logicalMilliseconds) =>
        ConnectAndAdmitSnapshot(
            fixture.Host,
            fixture.Vendor,
            generation,
            logicalMilliseconds);

    private static void ConnectAndAdmitSnapshot(
        GanglionProductionHost host,
        VirtualVendorAdapter vendor,
        ulong generation,
        int logicalMilliseconds)
    {
        var snapshot =
            vendor.Connect(
                new VendorConnectionRequest(
                    generation,
                    NcsTime.FromMilliseconds(
                        logicalMilliseconds)));

        host.BeginHardwareConnection(
            generation);

        Assert.Equal(
            HardwareIngressStatus.Accepted,
            host.ApplyHardwareSnapshot(
                snapshot).Status);
    }

    private static HostFixture Fixture(
        string module,
        DeploymentBytes? deployment = null,
        bool initialValue = false)
    {
        var actualDeployment =
            deployment ??
            CompileDeployment(
                ActionProgram(
                    module));

        var store =
            new DurableMemoryCheckpointStore();

        var vendor =
            Vendor(
                module,
                initialValue);

        return new HostFixture(
            actualDeployment,
            vendor,
            store,
            NewHost(
                actualDeployment,
                vendor,
                store,
                module));
    }

    private static VirtualVendorAdapter Vendor(
        string module,
        bool initialValue) =>
        new(
            [
                new VirtualBooleanSignalDefinition(
                    HardwareBinding(
                        module),
                    initialValue,
                    ObservationQuality.Good,
                    null),
            ]);

    private static GanglionProductionHost NewHost(
        DeploymentBytes deployment,
        VirtualVendorAdapter vendor,
        IRecoveryCheckpointStore store,
        string module) =>
        new(
            new ProductionHostDefinition(
                deployment.ArtifactBytes,
                deployment.ManifestBytes,
                vendor.HardwareBindings,
                FeedbackBinding(
                    module)),
            SafetyKernel(),
            vendor,
            store);

    private static HardwareBooleanChannelBinding HardwareBinding(
        string module) =>
        new(
            new HardwareSignalId(
                "sensor"),
            new BooleanSensoryBinding(
                new SemanticInputBindingId(
                    $"{module}::sensor"),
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
                    "validation-policy"),
                ["Permit"]));

    private static SafetyContextSnapshot AllowedContext() =>
        new(
            "validation-context",
            NcsTime.Zero,
            NcsTime.FromMilliseconds(
                1_000_000),
            [
                new SafetyFact(
                    "Permit",
                    true),
            ]);

    private static DeploymentBytes CompileDeployment(
        string source)
    {
        var compile =
            GanglionCompiler.Compile(
                new GanglionCompilation(
                    [
                        new SourceText(
                            "maintenance-validation.ganglion",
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

    private static string ActionProgram(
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
            neuron Sink accumulator threshold 1000000.0;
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

    private sealed record ChaosEvidence(
        string HealthSignature,
        int CheckpointWriteCount,
        int ExternalCreateCount,
        ProductionHostState FinalState,
        ulong FinalGeneration,
        int FinalLogicalMilliseconds,
        int AcceptedCount,
        int DuplicateCount,
        int StaleCount,
        int ReconnectCount,
        int RestartCount);

    private sealed record DeploymentBytes(
        byte[] ArtifactBytes,
        byte[] ManifestBytes);

    private sealed record HostFixture(
        DeploymentBytes Deployment,
        VirtualVendorAdapter Vendor,
        DurableMemoryCheckpointStore Store,
        GanglionProductionHost Host);

    private sealed class DurableMemoryCheckpointStore
        : IRecoveryCheckpointStore
    {
        public byte[]? Bytes { get; private set; }

        public int WriteCount { get; private set; }

        public bool FailWrites { get; set; }

        public byte[]? TryRead() =>
            Bytes?.ToArray();

        public void WriteAtomic(
            ReadOnlySpan<byte> bytes)
        {
            if (FailWrites)
            {
                throw new IOException(
                    "Configured validation write failure.");
            }

            Bytes =
                bytes.ToArray();

            WriteCount++;
        }
    }
}
