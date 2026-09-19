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

namespace Ganglion.Runtime.Tests;

internal sealed record VendorConformanceSignalDefinition(
    HardwareBooleanChannelBinding Binding,
    bool InitialValue,
    ObservationQuality InitialQuality,
    ulong? InitialCorrelationSequence = null);

internal interface IVendorAdapterConformanceHarness
{
    IVendorAdapter Adapter { get; }

    int ExternalCreateCount { get; }

    IReadOnlyList<ActionDispatchReceipt>
        Executions { get; }

    void SetBoolean(
        HardwareSignalId signalId,
        bool value,
        ObservationQuality quality,
        NcsTime logicalTimestamp,
        ulong? correlationSequence = null);
}

internal delegate IVendorAdapterConformanceHarness
    VendorAdapterConformanceHarnessFactory(
        IEnumerable<VendorConformanceSignalDefinition>
            definitions);

internal static class VendorAdapterConformanceSuite
{
    public static void ContractIdentityAndBindings(
        VendorAdapterConformanceHarnessFactory create)
    {
        var harness =
            create(
                [
                    Signal(
                        "z",
                        "ConformanceZ",
                        false),
                    Signal(
                        "a",
                        "ConformanceA",
                        true),
                ]);

        var adapter =
            harness.Adapter;

        Assert.Equal(
            "1",
            VendorAdapterContract.Version);
        Assert.False(
            string.IsNullOrWhiteSpace(
                adapter.Descriptor.AdapterId));
        Assert.False(
            string.IsNullOrWhiteSpace(
                adapter.Descriptor.DisplayName));
        Assert.Equal(
            VendorAdapterContract.Version,
            adapter.Descriptor.ContractVersion);
        Assert.Equal(
            VendorConnectionState.Disconnected,
            adapter.ConnectionState);
        Assert.Equal(
            [
                "a",
                "z",
            ],
            adapter.HardwareBindings
                .Select(
                    static binding =>
                        binding.SignalId.Value)
                .ToArray());
    }

    public static void ConnectReturnsCanonicalAuthoritativeSnapshot(
        VendorAdapterConformanceHarnessFactory create)
    {
        var harness =
            create(
                [
                    Signal(
                        "z",
                        "ConformanceSnapshotZ",
                        false,
                        ObservationQuality.Bad,
                        2),
                    Signal(
                        "a",
                        "ConformanceSnapshotA",
                        true,
                        ObservationQuality.Good,
                        1),
                ]);

        var snapshot =
            harness.Adapter.Connect(
                new VendorConnectionRequest(
                    1,
                    NcsTime.FromMilliseconds(
                        10)));

        Assert.Equal(
            VendorConnectionState.Connected,
            harness.Adapter.ConnectionState);
        Assert.Equal(
            1UL,
            snapshot.ConnectionGeneration);
        Assert.Equal(
            1UL,
            snapshot.Sequence);
        Assert.Equal(
            NcsTime.FromMilliseconds(
                10),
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
        Assert.Equal(
            [
                ObservationQuality.Good,
                ObservationQuality.Bad,
            ],
            snapshot.Values
                .Select(
                    static value =>
                        value.Quality)
                .ToArray());
        Assert.Equal(
            [
                1UL,
                2UL,
            ],
            snapshot.Values
                .Select(
                    static value =>
                        value.CorrelationSequence)
                .ToArray());
    }

    public static void DisconnectedMutationAppearsOnlyInSnapshot(
        VendorAdapterConformanceHarnessFactory create)
    {
        var harness =
            create(
                [
                    Signal(
                        "sensor",
                        "ConformanceDisconnected",
                        false),
                ]);

        harness.SetBoolean(
            new HardwareSignalId(
                "sensor"),
            true,
            ObservationQuality.Good,
            NcsTime.FromMilliseconds(
                5),
            41);

        Assert.False(
            harness.Adapter.TryReceiveIncremental(
                out _));

        var snapshot =
            harness.Adapter.Connect(
                new VendorConnectionRequest(
                    1,
                    NcsTime.FromMilliseconds(
                        6)));

        var value =
            Assert.Single(
                snapshot.Values);

        Assert.True(
            value.Value);
        Assert.Equal(
            ObservationQuality.Good,
            value.Quality);
        Assert.Equal(
            41UL,
            value.CorrelationSequence);
    }

    public static void ConnectedMutationProducesExactNextFrame(
        VendorAdapterConformanceHarnessFactory create)
    {
        var harness =
            create(
                [
                    Signal(
                        "sensor",
                        "ConformanceIncremental",
                        false),
                ]);

        harness.Adapter.Connect(
            new VendorConnectionRequest(
                1,
                NcsTime.Zero));

        harness.SetBoolean(
            new HardwareSignalId(
                "sensor"),
            true,
            ObservationQuality.Unknown,
            NcsTime.FromMilliseconds(
                7),
            77);

        Assert.True(
            harness.Adapter.TryReceiveIncremental(
                out var frame));

        Assert.Equal(
            1UL,
            frame.ConnectionGeneration);
        Assert.Equal(
            2UL,
            frame.Sequence);
        Assert.Equal(
            NcsTime.FromMilliseconds(
                7),
            frame.LogicalTimestamp);
        Assert.Equal(
            new HardwareSignalId(
                "sensor"),
            frame.SignalId);
        Assert.True(
            frame.Value);
        Assert.Equal(
            ObservationQuality.Unknown,
            frame.Quality);
        Assert.Equal(
            77UL,
            frame.CorrelationSequence);

        Assert.False(
            harness.Adapter.TryReceiveIncremental(
                out _));
    }

    public static void IncrementalQueueIsDeterministicAndNonBlocking(
        VendorAdapterConformanceHarnessFactory create)
    {
        var harness =
            create(
                [
                    Signal(
                        "a",
                        "ConformanceQueueA",
                        false),
                    Signal(
                        "b",
                        "ConformanceQueueB",
                        false),
                ]);

        harness.Adapter.Connect(
            new VendorConnectionRequest(
                1,
                NcsTime.Zero));

        harness.SetBoolean(
            new HardwareSignalId(
                "b"),
            true,
            ObservationQuality.Good,
            NcsTime.FromMilliseconds(
                1));

        harness.SetBoolean(
            new HardwareSignalId(
                "a"),
            true,
            ObservationQuality.Good,
            NcsTime.FromMilliseconds(
                2));

        Assert.True(
            harness.Adapter.TryReceiveIncremental(
                out var first));
        Assert.True(
            harness.Adapter.TryReceiveIncremental(
                out var second));
        Assert.False(
            harness.Adapter.TryReceiveIncremental(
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

    public static void ReconnectRequiresNewGenerationAndDropsOldQueue(
        VendorAdapterConformanceHarnessFactory create)
    {
        var harness =
            create(
                [
                    Signal(
                        "sensor",
                        "ConformanceReconnect",
                        false),
                ]);

        harness.Adapter.Connect(
            new VendorConnectionRequest(
                1,
                NcsTime.Zero));

        harness.SetBoolean(
            new HardwareSignalId(
                "sensor"),
            true,
            ObservationQuality.Good,
            NcsTime.FromMilliseconds(
                1));

        harness.Adapter.Disconnect();

        Assert.Equal(
            VendorConnectionState.Disconnected,
            harness.Adapter.ConnectionState);

        Assert.ThrowsAny<Exception>(
            () => harness.Adapter.Connect(
                new VendorConnectionRequest(
                    1,
                    NcsTime.FromMilliseconds(
                        2))));

        Assert.ThrowsAny<Exception>(
            () => harness.Adapter.Connect(
                new VendorConnectionRequest(
                    0,
                    NcsTime.FromMilliseconds(
                        2))));

        var snapshot =
            harness.Adapter.Connect(
                new VendorConnectionRequest(
                    2,
                    NcsTime.FromMilliseconds(
                        3)));

        Assert.Equal(
            2UL,
            snapshot.ConnectionGeneration);
        Assert.Equal(
            1UL,
            snapshot.Sequence);
        Assert.True(
            Assert.Single(
                snapshot.Values)
                .Value);
        Assert.False(
            harness.Adapter.TryReceiveIncremental(
                out _));
    }

    public static void OutputIsAcceptedByHardwareGateway(
        VendorAdapterConformanceHarnessFactory create)
    {
        var harness =
            create(
                [
                    Signal(
                        "sensor",
                        "ConformanceGateway",
                        false),
                ]);

        var gateway =
            new HardwareSensoryGateway(
                harness.Adapter.HardwareBindings);

        var snapshot =
            harness.Adapter.Connect(
                new VendorConnectionRequest(
                    1,
                    NcsTime.Zero));

        gateway.BeginConnection(
            1);

        Assert.Equal(
            HardwareIngressStatus.Accepted,
            gateway.ApplySnapshot(
                snapshot).Status);

        harness.SetBoolean(
            new HardwareSignalId(
                "sensor"),
            true,
            ObservationQuality.Good,
            NcsTime.FromMilliseconds(
                1),
            5);

        Assert.True(
            harness.Adapter.TryReceiveIncremental(
                out var frame));

        var result =
            gateway.AcceptIncremental(
                frame);

        Assert.Equal(
            HardwareIngressStatus.Accepted,
            result.Status);

        var input =
            Assert.Single(
                result.SemanticInputs);

        Assert.Equal(
            new NeuronId(
                "ConformanceGateway::SensorTrue"),
            input.SourceNeuronId);
        Assert.Equal(
            SemanticInputKind.Observation,
            input.Kind);
    }

    public static void DispatchOrRecoverIsIdempotent(
        VendorAdapterConformanceHarnessFactory create)
    {
        var harness =
            create([]);

        var intent =
            Intent(
                "recover");

        var first =
            harness.Adapter.DispatchOrRecover(
                intent);

        var second =
            harness.Adapter.DispatchOrRecover(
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
            harness.ExternalCreateCount);
        Assert.Single(
            harness.Executions);
    }

    public static void ReconciliationDistinguishesOwnedAndMissingExecution(
        VendorAdapterConformanceHarnessFactory create)
    {
        var harness =
            create([]);

        var intent =
            Intent(
                "reconcile");

        var resolution =
            harness.Adapter.DispatchOrRecover(
                intent);

        var known =
            harness.Adapter.Reconcile(
                new ActionExecutionReconciliationRequest(
                    resolution.Receipt.ExecutionId,
                    intent,
                    null,
                    null));

        Assert.Equal(
            ActionExecutionReconciliationDisposition.Confirmed,
            known.Disposition);
        Assert.Equal(
            resolution.Receipt.ExecutionId,
            known.ExecutionId);

        var missing =
            harness.Adapter.Reconcile(
                new ActionExecutionReconciliationRequest(
                    new ActionExecutionId(
                        "missing"),
                    Intent(
                        "missing"),
                    null,
                    null));

        Assert.Equal(
            ActionExecutionReconciliationDisposition.Missing,
            missing.Disposition);
        Assert.Empty(
            missing.Outcomes);
    }

    public static void ProductionCompositionUsesOnlyVendorContract(
        VendorAdapterConformanceHarnessFactory create)
    {
        var module =
            "ConformanceProduction";

        var deployment =
            CompileDeployment(
                Program(
                    module));

        var harness =
            create(
                [
                    Signal(
                        "sensor",
                        module,
                        true),
                ]);

        var store =
            new MemoryCheckpointStore();

        var host =
            NewHost(
                deployment,
                harness.Adapter,
                store,
                module);

        Assert.Equal(
            ProductionHostState.Ready,
            host.Start().State);

        var snapshot =
            harness.Adapter.Connect(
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
            harness.ExternalCreateCount);
    }

    public static void IdenticalAdaptersProduceEquivalentEvidence(
        VendorAdapterConformanceHarnessFactory create)
    {
        var definitions =
            new[]
            {
                Signal(
                    "b",
                    "ConformanceStableB",
                    false),
                Signal(
                    "a",
                    "ConformanceStableA",
                    true),
            };

        var left =
            create(
                definitions);
        var right =
            create(
                definitions);

        var request =
            new VendorConnectionRequest(
                1,
                NcsTime.FromMilliseconds(
                    4));

        Assert.Equal(
            SnapshotSignature(
                left.Adapter.Connect(
                    request)),
            SnapshotSignature(
                right.Adapter.Connect(
                    request)));

        foreach (var harness in
                 new[]
                 {
                     left,
                     right,
                 })
        {
            harness.SetBoolean(
                new HardwareSignalId(
                    "b"),
                true,
                ObservationQuality.Good,
                NcsTime.FromMilliseconds(
                    5),
                7);
        }

        Assert.True(
            left.Adapter.TryReceiveIncremental(
                out var leftFrame));
        Assert.True(
            right.Adapter.TryReceiveIncremental(
                out var rightFrame));

        Assert.Equal(
            leftFrame,
            rightFrame);

        var intent =
            Intent(
                "stable");

        var leftReceipt =
            left.Adapter.DispatchOrRecover(
                intent);
        var rightReceipt =
            right.Adapter.DispatchOrRecover(
                intent);

        Assert.Equal(
            leftReceipt,
            rightReceipt);

        var leftReconciliation =
            left.Adapter.Reconcile(
                new ActionExecutionReconciliationRequest(
                    leftReceipt.Receipt.ExecutionId,
                    intent,
                    null,
                    null));

        var rightReconciliation =
            right.Adapter.Reconcile(
                new ActionExecutionReconciliationRequest(
                    rightReceipt.Receipt.ExecutionId,
                    intent,
                    null,
                    null));

        Assert.Equal(
            ReconciliationSignature(
                leftReconciliation),
            ReconciliationSignature(
                rightReconciliation));
        Assert.Equal(
            left.ExternalCreateCount,
            right.ExternalCreateCount);
    }

    private static VendorConformanceSignalDefinition Signal(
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
                $"conformance:intent:{suffix}"),
            new ActionBindingId(
                $"conformance:binding:{suffix}"),
            "Move",
            new ResourceId(
                "Axis"),
            "Target=1",
            NcsTime.Zero,
            1,
            42,
            new NetworkVersion(
                "vendor-conformance"),
            0);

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
                FeedbackBinding(
                    module)),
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
                    "vendor-conformance-policy"),
                ["Permit"]));

    private static SafetyContextSnapshot AllowedContext() =>
        new(
            "vendor-conformance-context",
            NcsTime.Zero,
            NcsTime.FromMilliseconds(
                1000),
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
                            "vendor-conformance.ganglion",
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
        public byte[]? Bytes
        {
            get;
            private set;
        }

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
