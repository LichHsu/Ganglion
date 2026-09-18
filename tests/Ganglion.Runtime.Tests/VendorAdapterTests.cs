using System.Text;
using Ganglion.Adapters;
using Ganglion.Authoring;
using Ganglion.Compiler;
using Ganglion.Control;
using Ganglion.Core;
using Ganglion.Deployment;
using Ganglion.Hardware;
using Ganglion.Production;
using Ganglion.Release;
using Ganglion.Safety;
using Ganglion.Vendors.Abstractions;
using Ganglion.Vendors.Virtual;

namespace Ganglion.Runtime.Tests;

public sealed class VendorAdapterTests
{
    [Fact]
    public void M17A_ContractIdentityIsStable()
    {
        IVendorAdapter vendor =
            Vendor(
                Signal(
                    "sensor-b",
                    "ModuleB",
                    false),
                Signal(
                    "sensor-a",
                    "ModuleA",
                    true));

        Assert.Equal(
            "1",
            VendorAdapterContract.Version);
        Assert.Equal(
            "virtual",
            vendor.Descriptor.AdapterId);
        Assert.Equal(
            "1",
            vendor.Descriptor.ContractVersion);
        Assert.False(
            string.IsNullOrWhiteSpace(
                vendor.Descriptor.DisplayName));
    }

    [Fact]
    public void M17B_BindingsAreCanonicalAndCopied()
    {
        var definitions =
            new List<VirtualBooleanSignalDefinition>
            {
                Signal(
                    "z",
                    "Z",
                    false),
                Signal(
                    "a",
                    "A",
                    true),
            };

        var vendor =
            Vendor(definitions);

        definitions.Clear();

        Assert.Equal(
            [
                "a",
                "z",
            ],
            vendor.HardwareBindings
                .Select(
                    static binding =>
                        binding.SignalId.Value)
                .ToArray());

        Assert.Equal(
            2,
            vendor.HardwareBindings.Count);
    }

    [Fact]
    public void M17C_ConnectProducesCanonicalAuthoritativeSnapshot()
    {
        var vendor =
            Vendor(
                Signal(
                    "z",
                    "Z",
                    false,
                    ObservationQuality.Bad,
                    2),
                Signal(
                    "a",
                    "A",
                    true,
                    ObservationQuality.Good,
                    1));

        var snapshot =
            vendor.Connect(
                new VendorConnectionRequest(
                    1,
                    NcsTime.FromMilliseconds(10)));

        Assert.Equal(
            1UL,
            snapshot.ConnectionGeneration);
        Assert.Equal(
            1UL,
            snapshot.Sequence);
        Assert.Equal(
            NcsTime.FromMilliseconds(10),
            snapshot.LogicalTimestamp);
        Assert.Equal(
            [
                "a",
                "z",
            ],
            snapshot.Values
                .Select(
                    static value =>
                        value.SignalId.Value)
                .ToArray());
        Assert.Equal(
            [
                true,
                false,
            ],
            snapshot.Values
                .Select(
                    static value =>
                        value.Value)
                .ToArray());
    }

    [Fact]
    public void M17D_DisconnectedMutationAppearsOnlyInReconnectSnapshot()
    {
        var vendor =
            Vendor(
                Signal(
                    "sensor",
                    "Device",
                    false));

        vendor.SetBoolean(
            new HardwareSignalId(
                "sensor"),
            true,
            ObservationQuality.Good,
            NcsTime.FromMilliseconds(5),
            41);

        Assert.False(
            vendor.TryReceiveIncremental(
                out _));

        var snapshot =
            vendor.Connect(
                new VendorConnectionRequest(
                    1,
                    NcsTime.FromMilliseconds(6)));

        var value =
            Assert.Single(
                snapshot.Values);

        Assert.True(
            value.Value);
        Assert.Equal(
            41UL,
            value.CorrelationSequence);
    }

    [Fact]
    public void M17E_ConnectedMutationProducesNextIncrementalFrame()
    {
        var vendor =
            Vendor(
                Signal(
                    "sensor",
                    "Device",
                    false));

        vendor.Connect(
            new VendorConnectionRequest(
                1,
                NcsTime.Zero));

        vendor.SetBoolean(
            new HardwareSignalId(
                "sensor"),
            true,
            ObservationQuality.Unknown,
            NcsTime.FromMilliseconds(7),
            77);

        Assert.True(
            vendor.TryReceiveIncremental(
                out var frame));

        Assert.Equal(
            1UL,
            frame.ConnectionGeneration);
        Assert.Equal(
            2UL,
            frame.Sequence);
        Assert.Equal(
            NcsTime.FromMilliseconds(7),
            frame.LogicalTimestamp);
        Assert.True(
            frame.Value);
        Assert.Equal(
            ObservationQuality.Unknown,
            frame.Quality);
        Assert.Equal(
            77UL,
            frame.CorrelationSequence);
    }

    [Fact]
    public void M17F_IncrementalQueueIsDeterministicAndNonBlocking()
    {
        var vendor =
            Vendor(
                Signal(
                    "a",
                    "A",
                    false),
                Signal(
                    "b",
                    "B",
                    false));

        vendor.Connect(
            new VendorConnectionRequest(
                1,
                NcsTime.Zero));

        vendor.SetBoolean(
            new HardwareSignalId("b"),
            true,
            ObservationQuality.Good,
            NcsTime.FromMilliseconds(1));

        vendor.SetBoolean(
            new HardwareSignalId("a"),
            true,
            ObservationQuality.Good,
            NcsTime.FromMilliseconds(2));

        Assert.True(
            vendor.TryReceiveIncremental(
                out var first));
        Assert.True(
            vendor.TryReceiveIncremental(
                out var second));
        Assert.False(
            vendor.TryReceiveIncremental(
                out var empty));

        Assert.Equal(
            "b",
            first.SignalId.Value);
        Assert.Equal(
            2UL,
            first.Sequence);
        Assert.Equal(
            "a",
            second.SignalId.Value);
        Assert.Equal(
            3UL,
            second.Sequence);
        Assert.Null(
            empty);
    }

    [Fact]
    public void M17G_UnknownSignalIsRejectedWithoutSequenceCorruption()
    {
        var vendor =
            Vendor(
                Signal(
                    "sensor",
                    "Device",
                    false));

        vendor.Connect(
            new VendorConnectionRequest(
                1,
                NcsTime.Zero));

        Assert.Throws<ArgumentException>(
            () => vendor.SetBoolean(
                new HardwareSignalId(
                    "missing"),
                true,
                ObservationQuality.Good,
                NcsTime.FromMilliseconds(1)));

        vendor.SetBoolean(
            new HardwareSignalId(
                "sensor"),
            true,
            ObservationQuality.Good,
            NcsTime.FromMilliseconds(2));

        Assert.True(
            vendor.TryReceiveIncremental(
                out var frame));

        Assert.Equal(
            2UL,
            frame.Sequence);
    }

    [Fact]
    public void M17H_ReconnectRequiresStrictlyNewerGeneration()
    {
        var vendor =
            Vendor(
                Signal(
                    "sensor",
                    "Device",
                    false));

        vendor.Connect(
            new VendorConnectionRequest(
                1,
                NcsTime.Zero));

        vendor.Disconnect();

        Assert.Throws<InvalidOperationException>(
            () => vendor.Connect(
                new VendorConnectionRequest(
                    1,
                    NcsTime.FromMilliseconds(1))));

        Assert.Throws<InvalidOperationException>(
            () => vendor.Connect(
                new VendorConnectionRequest(
                    0,
                    NcsTime.FromMilliseconds(1))));

        var snapshot =
            vendor.Connect(
                new VendorConnectionRequest(
                    2,
                    NcsTime.FromMilliseconds(2)));

        Assert.Equal(
            2UL,
            snapshot.ConnectionGeneration);
        Assert.Equal(
            1UL,
            snapshot.Sequence);
    }

    [Fact]
    public void M17I_OldQueuedFramesDoNotLeakAcrossReconnect()
    {
        var vendor =
            Vendor(
                Signal(
                    "sensor",
                    "Device",
                    false));

        vendor.Connect(
            new VendorConnectionRequest(
                1,
                NcsTime.Zero));

        vendor.SetBoolean(
            new HardwareSignalId(
                "sensor"),
            true,
            ObservationQuality.Good,
            NcsTime.FromMilliseconds(1));

        vendor.Disconnect();

        vendor.Connect(
            new VendorConnectionRequest(
                2,
                NcsTime.FromMilliseconds(2)));

        Assert.False(
            vendor.TryReceiveIncremental(
                out _));
    }

    [Fact]
    public void M17J_RawFrameFaultInjectionIsTransparent()
    {
        var vendor =
            Vendor(
                Signal(
                    "sensor",
                    "Device",
                    false));

        vendor.Connect(
            new VendorConnectionRequest(
                5,
                NcsTime.Zero));

        var raw =
            new HardwareBooleanIncrementalFrame(
                2,
                99,
                NcsTime.FromMilliseconds(3),
                new HardwareSignalId(
                    "sensor"),
                true,
                ObservationQuality.Bad,
                88);

        vendor.QueueRawIncrementalForFaultInjection(
            raw);

        Assert.True(
            vendor.TryReceiveIncremental(
                out var received));

        Assert.Equal(
            raw,
            received);
    }

    [Fact]
    public void M17K_FreshActionDispatchCreatesExactlyOnce()
    {
        var vendor =
            Vendor();

        var receipt =
            ((IVendorAdapter)vendor).Dispatch(
                Intent("fresh"));

        Assert.False(
            string.IsNullOrWhiteSpace(
                receipt.ExecutionId.Value));
        Assert.Equal(
            1,
            vendor.ExternalCreateCount);
        Assert.Single(
            vendor.Executions);
    }

    [Fact]
    public void M17L_DispatchOrRecoverIsIdempotent()
    {
        var vendor =
            Vendor();

        var intent =
            Intent("recover");

        var first =
            vendor.DispatchOrRecover(
                intent);
        var second =
            vendor.DispatchOrRecover(
                intent);

        Assert.Equal(
            ActionDispatchResolutionKind.Created,
            first.Kind);
        Assert.Equal(
            ActionDispatchResolutionKind.Existing,
            second.Kind);
        Assert.Equal(
            first.Receipt,
            second.Receipt);
        Assert.Equal(
            1,
            vendor.ExternalCreateCount);
    }

    [Fact]
    public void M17M_RecordedOutcomesReconcileInCanonicalOrder()
    {
        var vendor =
            Vendor();

        var intent =
            Intent("evidence");

        var receipt =
            vendor.Dispatch(
                intent);

        var completed =
            Outcome(
                receipt,
                "completed",
                ActionOutcomeStatus.Completed,
                NcsTime.FromMilliseconds(5));

        var accepted =
            Outcome(
                receipt,
                "accepted",
                ActionOutcomeStatus.Accepted,
                NcsTime.FromMilliseconds(1));

        vendor.RecordOutcome(
            completed);
        vendor.RecordOutcome(
            accepted);

        var result =
            vendor.Reconcile(
                new ActionExecutionReconciliationRequest(
                    receipt.ExecutionId,
                    intent,
                    null,
                    null));

        Assert.Equal(
            ActionExecutionReconciliationDisposition.Confirmed,
            result.Disposition);

        Assert.Equal(
            [
                accepted.Id,
                completed.Id,
            ],
            result.Outcomes
                .Select(
                    static outcome =>
                        outcome.Id)
                .ToArray());
    }

    [Fact]
    public void M17N_OutcomeDuplicateBehaviorIsExplicit()
    {
        var vendor =
            Vendor();

        var receipt =
            vendor.Dispatch(
                Intent("duplicate"));

        var outcome =
            Outcome(
                receipt,
                "accepted",
                ActionOutcomeStatus.Accepted,
                NcsTime.FromMilliseconds(1));

        Assert.Equal(
            HardwareOutcomeRecordStatus.Accepted,
            vendor.RecordOutcome(
                outcome));

        Assert.Equal(
            HardwareOutcomeRecordStatus.DuplicateIgnored,
            vendor.RecordOutcome(
                outcome));

        Assert.Throws<InvalidOperationException>(
            () => vendor.RecordOutcome(
                outcome with
                {
                    Detail = "changed",
                }));
    }

    [Fact]
    public void M17O_UnknownExecutionReconcilesMissing()
    {
        var vendor =
            Vendor();

        var intent =
            Intent("unknown");

        var result =
            vendor.Reconcile(
                new ActionExecutionReconciliationRequest(
                    new ActionExecutionId(
                        "missing"),
                    intent,
                    null,
                    null));

        Assert.Equal(
            ActionExecutionReconciliationDisposition.Missing,
            result.Disposition);
        Assert.Empty(
            result.Outcomes);
    }

    [Fact]
    public void M17P_M14GatewayAcceptsVirtualVendorFrames()
    {
        var vendor =
            Vendor(
                Signal(
                    "sensor",
                    "Device",
                    false));

        var gateway =
            new HardwareSensoryGateway(
                vendor.HardwareBindings);

        var snapshot =
            vendor.Connect(
                new VendorConnectionRequest(
                    1,
                    NcsTime.Zero));

        gateway.BeginConnection(
            1);

        var snapshotResult =
            gateway.ApplySnapshot(
                snapshot);

        Assert.Equal(
            HardwareIngressStatus.Accepted,
            snapshotResult.Status);

        vendor.SetBoolean(
            new HardwareSignalId(
                "sensor"),
            true,
            ObservationQuality.Good,
            NcsTime.FromMilliseconds(1),
            5);

        Assert.True(
            vendor.TryReceiveIncremental(
                out var frame));

        var incrementalResult =
            gateway.AcceptIncremental(
                frame);

        Assert.Equal(
            HardwareIngressStatus.Accepted,
            incrementalResult.Status);

        var input =
            Assert.Single(
                incrementalResult.SemanticInputs);

        Assert.Equal(
            new NeuronId(
                "Device::SensorTrue"),
            input.SourceNeuronId);
        Assert.Equal(
            SemanticInputKind.Observation,
            input.Kind);
    }

    [Fact]
    public void M17Q_ProductionCompositionUsesVendorInterfaceOnly()
    {
        var module =
            "VendorProduction";

        var deployment =
            CompileDeployment(
                Program(module));

        var concrete =
            Vendor(
                Signal(
                    "sensor",
                    module,
                    true));

        IVendorAdapter vendor =
            concrete;

        var store =
            new MemoryCheckpointStore();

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

        var result =
            host.RunUntilQuiescent(
                AllowedContext());

        Assert.Equal(
            ControlSessionState.Active,
            result.State);
        Assert.Equal(
            1,
            concrete.ExternalCreateCount);
    }

    [Fact]
    public void M17R_TwoVirtualVendorsAreDeterministic()
    {
        var definitions =
            new[]
            {
                Signal(
                    "b",
                    "StableB",
                    false),
                Signal(
                    "a",
                    "StableA",
                    true),
            };

        var left =
            Vendor(definitions);
        var right =
            Vendor(definitions);

        var request =
            new VendorConnectionRequest(
                1,
                NcsTime.FromMilliseconds(4));

        Assert.Equal(
            SnapshotSignature(
                left.Connect(request)),
            SnapshotSignature(
                right.Connect(request)));

        foreach (var vendor in new[]
                 {
                     left,
                     right,
                 })
        {
            vendor.SetBoolean(
                new HardwareSignalId(
                    "b"),
                true,
                ObservationQuality.Good,
                NcsTime.FromMilliseconds(5),
                7);
        }

        Assert.True(
            left.TryReceiveIncremental(
                out var leftFrame));
        Assert.True(
            right.TryReceiveIncremental(
                out var rightFrame));

        Assert.Equal(
            leftFrame,
            rightFrame);

        var intent =
            Intent("stable");

        var leftReceipt =
            left.DispatchOrRecover(
                intent);
        var rightReceipt =
            right.DispatchOrRecover(
                intent);

        Assert.Equal(
            leftReceipt,
            rightReceipt);

        var outcome =
            Outcome(
                leftReceipt.Receipt,
                "completed",
                ActionOutcomeStatus.Completed,
                NcsTime.FromMilliseconds(9));

        left.RecordOutcome(
            outcome);
        right.RecordOutcome(
            outcome);

        var requestLeft =
            new ActionExecutionReconciliationRequest(
                leftReceipt.Receipt.ExecutionId,
                intent,
                null,
                null);

        Assert.Equal(
            ReconciliationSignature(
                left.Reconcile(
                    requestLeft)),
            ReconciliationSignature(
                right.Reconcile(
                    requestLeft)));

        Assert.Equal(
            left.ExternalCreateCount,
            right.ExternalCreateCount);
    }

    [Fact]
    public void M17S_DependencyAndBackgroundBoundaryIsClean()
    {
        var abstractionReferences =
            typeof(IVendorAdapter)
                .Assembly
                .GetReferencedAssemblies()
                .Select(
                    static item =>
                        item.Name)
                .ToArray();

        var virtualReferences =
            typeof(VirtualVendorAdapter)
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
                     "Ganglion.Production",
                     "Ganglion.Simulation",
                     "Ganglion.Compiler",
                     "Ganglion.Authoring",
                     "Ganglion.Release",
                     "Ganglion.Cli",
                 })
        {
            Assert.DoesNotContain(
                forbidden,
                abstractionReferences);
            Assert.DoesNotContain(
                forbidden,
                virtualReferences);
        }
    }

    [Fact]
    public void M17T_VersionAndV1RegressionGate()
    {
        Assert.Equal(
            "1",
            VendorAdapterContract.Version);
        Assert.Equal(
            "1.0.0",
            GanglionReleaseInfo.ReleaseVersion);
        Assert.Equal(
            "0.4",
            GanglionReleaseInfo.Current
                .RuntimeSemanticVersion);
        Assert.Equal(
            "1",
            GanglionReleaseInfo.Current
                .HardwareIntegrationContractVersion);
        Assert.Equal(
            "1",
            GanglionReleaseInfo.Current
                .ProductionHostContractVersion);
    }

    private static string SnapshotSignature(
        HardwareBooleanSnapshotFrame snapshot) =>
        string.Join(
            "|",
            snapshot.ConnectionGeneration,
            snapshot.Sequence,
            snapshot.LogicalTimestamp.Nanoseconds,
            string.Join(
                ",",
                snapshot.Values.Select(
                    static value =>
                        $"{value.SignalId.Value}:{value.Value}:{value.Quality}:{value.CorrelationSequence}")));

    private static string ReconciliationSignature(
        ActionExecutionReconciliationResult result) =>
        string.Join(
            "|",
            result.ExecutionId.Value,
            result.Disposition,
            string.Join(
                ",",
                result.Outcomes.Select(
                    static outcome =>
                        $"{outcome.Id.Value}:{outcome.Status}:{outcome.LogicalTimestamp.Nanoseconds}:{outcome.CorrelationSequence}")));

    private static VirtualVendorAdapter Vendor(
        params VirtualBooleanSignalDefinition[] definitions) =>
        new(definitions);

    private static VirtualVendorAdapter Vendor(
        IEnumerable<VirtualBooleanSignalDefinition> definitions) =>
        new(definitions);

    private static VirtualBooleanSignalDefinition Signal(
        string signalId,
        string module,
        bool initialValue,
        ObservationQuality quality =
            ObservationQuality.Good,
        ulong? correlation = null) =>
        new(
            new HardwareBooleanChannelBinding(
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
                        $"{module}::SensorUnknown"))),
            initialValue,
            quality,
            correlation);

    private static ActionIntent Intent(
        string suffix) =>
        new(
            new ActionIntentId(
                $"intent:{suffix}"),
            new ActionBindingId(
                $"binding:{suffix}"),
            "Move",
            new ResourceId(
                "Axis"),
            "Target=1",
            NcsTime.Zero,
            1,
            42,
            new NetworkVersion(
                "vendor-tests"),
            0);

    private static ActionOutcome Outcome(
        ActionDispatchReceipt receipt,
        string suffix,
        ActionOutcomeStatus status,
        NcsTime timestamp) =>
        new(
            new ActionOutcomeId(
                $"{receipt.ExecutionId.Value}/{suffix}"),
            receipt.ExecutionId,
            receipt.IntentId,
            status,
            timestamp,
            receipt.CorrelationSequence);

    private static GanglionProductionHost NewHost(
        DeploymentBytes deployment,
        IVendorAdapter vendor,
        IRecoveryCheckpointStore store,
        string module) =>
        new(
            new ProductionHostDefinition(
                deployment.ArtifactBytes,
                deployment.ManifestBytes,
                vendor.HardwareBindings,
                FeedbackBinding(module)),
            SafetyKernel(),
            vendor,
            store);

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
                    "vendor-policy"),
                ["Permit"]));

    private static SafetyContextSnapshot AllowedContext() =>
        new(
            "vendor-context",
            NcsTime.Zero,
            NcsTime.FromMilliseconds(1000),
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
                            "m17.ganglion",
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

    private sealed record DeploymentBytes(
        byte[] ArtifactBytes,
        byte[] ManifestBytes);

    private sealed class MemoryCheckpointStore
        : IRecoveryCheckpointStore
    {
        public byte[]? Bytes { get; private set; }

        public byte[]? TryRead() =>
            Bytes?.ToArray();

        public void WriteAtomic(
            ReadOnlySpan<byte> bytes)
        {
            Bytes =
                bytes.ToArray();
        }
    }
}
