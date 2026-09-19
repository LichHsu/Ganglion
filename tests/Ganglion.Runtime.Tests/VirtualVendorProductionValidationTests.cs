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
        int logicalMilliseconds)
    {
        var snapshot =
            fixture.Vendor.Connect(
                new VendorConnectionRequest(
                    generation,
                    NcsTime.FromMilliseconds(
                        logicalMilliseconds)));

        fixture.Host.BeginHardwareConnection(
            generation);

        Assert.Equal(
            HardwareIngressStatus.Accepted,
            fixture.Host.ApplyHardwareSnapshot(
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
