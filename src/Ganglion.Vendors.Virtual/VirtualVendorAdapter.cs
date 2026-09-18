using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using Ganglion.Adapters;
using Ganglion.Core;
using Ganglion.Hardware;
using Ganglion.Vendors.Abstractions;

namespace Ganglion.Vendors.Virtual;

public sealed class VirtualVendorAdapter
    : IVendorAdapter
{
    private static readonly VendorAdapterDescriptor StaticDescriptor =
        new(
            "virtual",
            "Ganglion Virtual Vendor",
            VendorAdapterContract.Version);

    private readonly Dictionary<HardwareSignalId, SignalState>
        signals = [];

    private readonly ReadOnlyCollection<HardwareBooleanChannelBinding>
        bindings;

    private readonly Queue<HardwareBooleanIncrementalFrame>
        pendingFrames = [];

    private readonly ReferenceRecoverableHardwareDispatcher
        dispatcher = new();

    private ulong highestGeneration;
    private ulong currentGeneration;
    private ulong currentSequence;

    public VirtualVendorAdapter(
        IEnumerable<VirtualBooleanSignalDefinition> definitions)
    {
        ArgumentNullException.ThrowIfNull(definitions);

        var copied =
            definitions.ToArray();

        foreach (var definition in copied)
        {
            ArgumentNullException.ThrowIfNull(
                definition);
            ArgumentNullException.ThrowIfNull(
                definition.Binding);
            ArgumentNullException.ThrowIfNull(
                definition.Binding.SemanticBinding);

            if (string.IsNullOrWhiteSpace(
                    definition.Binding.SignalId.Value))
            {
                throw new ArgumentException(
                    "Virtual Vendor signal ID must be non-empty.",
                    nameof(definitions));
            }

            if (!signals.TryAdd(
                    definition.Binding.SignalId,
                    new SignalState(
                        definition.Binding,
                        definition.InitialValue,
                        definition.InitialQuality,
                        definition.InitialCorrelationSequence)))
            {
                throw new ArgumentException(
                    $"Duplicate Virtual Vendor signal '{definition.Binding.SignalId.Value}'.",
                    nameof(definitions));
            }
        }

        bindings =
            Array.AsReadOnly(
                signals.Values
                    .Select(
                        static state =>
                            state.Binding)
                    .OrderBy(
                        static binding =>
                            binding.SignalId.Value,
                        StringComparer.Ordinal)
                    .ToArray());
    }

    public VendorAdapterDescriptor Descriptor =>
        StaticDescriptor;

    public IReadOnlyList<HardwareBooleanChannelBinding>
        HardwareBindings =>
        bindings;

    public VendorConnectionState ConnectionState
    {
        get;
        private set;
    } =
        VendorConnectionState.Disconnected;

    public int ExternalCreateCount =>
        dispatcher.ExternalCreateCount;

    public IReadOnlyList<ActionDispatchReceipt>
        Executions =>
        dispatcher.Executions;

    public HardwareBooleanSnapshotFrame Connect(
        VendorConnectionRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (ConnectionState ==
            VendorConnectionState.Connected)
        {
            throw new InvalidOperationException(
                "Virtual Vendor is already connected.");
        }

        if (request.ConnectionGeneration == 0 ||
            request.ConnectionGeneration <=
                highestGeneration)
        {
            throw new InvalidOperationException(
                "Virtual Vendor connection generation must be non-zero and strictly increasing.");
        }

        highestGeneration =
            request.ConnectionGeneration;
        currentGeneration =
            request.ConnectionGeneration;
        currentSequence = 1;

        pendingFrames.Clear();

        var values =
            signals.Values
                .OrderBy(
                    static state =>
                        state.Binding.SignalId.Value,
                    StringComparer.Ordinal)
                .Select(
                    static state =>
                        new HardwareBooleanSnapshotValue(
                            state.Binding.SignalId,
                            state.Value,
                            state.Quality,
                            state.CorrelationSequence))
                .ToArray();

        ConnectionState =
            VendorConnectionState.Connected;

        return new HardwareBooleanSnapshotFrame(
            currentGeneration,
            currentSequence,
            request.LogicalTimestamp,
            values);
    }

    public void Disconnect()
    {
        if (ConnectionState ==
            VendorConnectionState.Disconnected)
        {
            return;
        }

        ConnectionState =
            VendorConnectionState.Disconnected;
    }

    public void SetBoolean(
        HardwareSignalId signalId,
        bool value,
        ObservationQuality quality,
        NcsTime logicalTimestamp,
        ulong? correlationSequence = null)
    {
        if (!signals.TryGetValue(
                signalId,
                out var state))
        {
            throw new ArgumentException(
                $"Unknown Virtual Vendor signal '{signalId.Value}'.",
                nameof(signalId));
        }

        state.Value =
            value;
        state.Quality =
            quality;
        state.CorrelationSequence =
            correlationSequence;

        if (ConnectionState ==
            VendorConnectionState.Disconnected)
        {
            return;
        }

        if (currentSequence ==
            ulong.MaxValue)
        {
            throw new InvalidOperationException(
                "Virtual Vendor frame sequence overflow.");
        }

        currentSequence++;

        pendingFrames.Enqueue(
            new HardwareBooleanIncrementalFrame(
                currentGeneration,
                currentSequence,
                logicalTimestamp,
                signalId,
                value,
                quality,
                correlationSequence));
    }

    public void QueueRawIncrementalForFaultInjection(
        HardwareBooleanIncrementalFrame frame)
    {
        ArgumentNullException.ThrowIfNull(frame);

        if (ConnectionState !=
            VendorConnectionState.Connected)
        {
            throw new InvalidOperationException(
                "Virtual Vendor must be connected before raw frame injection.");
        }

        pendingFrames.Enqueue(
            frame);
    }

    public bool TryReceiveIncremental(
        [NotNullWhen(true)]
        out HardwareBooleanIncrementalFrame? frame)
    {
        if (pendingFrames.Count == 0)
        {
            frame = null;
            return false;
        }

        frame =
            pendingFrames.Dequeue();

        return true;
    }

    public ActionDispatchReceipt Dispatch(
        ActionIntent authorizedIntent) =>
        dispatcher.Dispatch(
            authorizedIntent);

    public ActionDispatchResolution DispatchOrRecover(
        ActionIntent authorizedIntent) =>
        dispatcher.DispatchOrRecover(
            authorizedIntent);

    public ActionExecutionReconciliationResult Reconcile(
        ActionExecutionReconciliationRequest request) =>
        dispatcher.Reconcile(
            request);

    public HardwareOutcomeRecordStatus RecordOutcome(
        ActionOutcome outcome) =>
        dispatcher.RecordOutcome(
            outcome);

    private sealed class SignalState(
        HardwareBooleanChannelBinding binding,
        bool value,
        ObservationQuality quality,
        ulong? correlationSequence)
    {
        public HardwareBooleanChannelBinding Binding { get; } =
            binding;

        public bool Value { get; set; } =
            value;

        public ObservationQuality Quality { get; set; } =
            quality;

        public ulong? CorrelationSequence { get; set; } =
            correlationSequence;
    }
}
