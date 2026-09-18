using Ganglion.Adapters;

namespace Ganglion.Hardware;

public sealed class HardwareSensoryGateway
{
    private readonly Dictionary<
        HardwareSignalId,
        Channel> channels;

    private ulong highestGeneration;
    private ulong currentGeneration;
    private ulong? lastSequence;
    private HardwareBooleanIncrementalFrame?
        lastIncrementalFrame;
    private bool lastAcceptedWasIncremental;

    public HardwareSensoryGateway(
        IEnumerable<HardwareBooleanChannelBinding>
            bindings)
    {
        ArgumentNullException.ThrowIfNull(bindings);

        channels = new Dictionary<
            HardwareSignalId,
            Channel>();

        foreach (var binding in bindings)
        {
            ArgumentNullException.ThrowIfNull(
                binding);
            ArgumentNullException.ThrowIfNull(
                binding.SemanticBinding);

            if (string.IsNullOrWhiteSpace(
                    binding.SignalId.Value))
            {
                throw new ArgumentException(
                    "Hardware signal ID must be non-empty.",
                    nameof(bindings));
            }

            if (!channels.TryAdd(
                    binding.SignalId,
                    new Channel(
                        binding,
                        new BooleanSensoryAdapter(
                            binding.SemanticBinding))))
            {
                throw new ArgumentException(
                    $"Duplicate hardware signal ID '{binding.SignalId.Value}'.",
                    nameof(bindings));
            }
        }
    }

    public HardwareConnectionState State
    {
        get;
        private set;
    } =
        HardwareConnectionState.Disconnected;

    public ulong CurrentGeneration =>
        currentGeneration;

    public ulong HighestGeneration =>
        highestGeneration;

    public ulong? LastAcceptedSequence =>
        lastSequence;

    public HardwareGatewayFault? Fault
    {
        get;
        private set;
    }

    public void BeginConnection(
        ulong generation)
    {
        if (generation == 0 ||
            generation <= highestGeneration)
        {
            SetFault(
                HardwareGatewayFaultKind.InvalidConnectionGeneration,
                generation);
            return;
        }

        if (State is
            HardwareConnectionState.Ready or
            HardwareConnectionState.Synchronizing)
        {
            throw new InvalidOperationException(
                "Disconnect the current hardware generation before beginning a new one.");
        }

        highestGeneration =
            generation;
        currentGeneration =
            generation;
        lastSequence =
            null;
        lastIncrementalFrame =
            null;
        lastAcceptedWasIncremental =
            false;
        Fault =
            null;
        State =
            HardwareConnectionState.Synchronizing;
    }

    public void Disconnect()
    {
        if (State ==
            HardwareConnectionState.Faulted)
        {
            return;
        }

        State =
            HardwareConnectionState.Disconnected;
        lastIncrementalFrame =
            null;
        lastAcceptedWasIncremental =
            false;
    }

    public HardwareIngressResult ApplySnapshot(
        HardwareBooleanSnapshotFrame frame)
    {
        ArgumentNullException.ThrowIfNull(frame);

        if (State !=
            HardwareConnectionState.Synchronizing)
        {
            return Faulted(
                HardwareGatewayFaultKind.SnapshotRequired,
                frame.ConnectionGeneration,
                frame.Sequence);
        }

        if (frame.ConnectionGeneration !=
            currentGeneration)
        {
            return Faulted(
                HardwareGatewayFaultKind.SnapshotGenerationMismatch,
                frame.ConnectionGeneration,
                frame.Sequence);
        }

        if (frame.Values is null)
        {
            return Faulted(
                HardwareGatewayFaultKind.IncompleteSnapshot,
                frame.ConnectionGeneration,
                frame.Sequence);
        }

        var duplicate =
            frame.Values
                .GroupBy(
                    static value =>
                        value.SignalId)
                .Where(
                    static group =>
                        group.Count() > 1)
                .Select(
                    static group =>
                        group.Key)
                .OrderBy(
                    static id =>
                        id.Value,
                    StringComparer.Ordinal)
                .FirstOrDefault();

        if (!string.IsNullOrEmpty(
                duplicate.Value))
        {
            return Faulted(
                HardwareGatewayFaultKind.DuplicateSnapshotSignal,
                frame.ConnectionGeneration,
                frame.Sequence,
                duplicate);
        }

        var unknown =
            frame.Values
                .Select(
                    static value =>
                        value.SignalId)
                .Where(
                    id =>
                        !channels.ContainsKey(
                            id))
                .OrderBy(
                    static id =>
                        id.Value,
                    StringComparer.Ordinal)
                .FirstOrDefault();

        if (!string.IsNullOrEmpty(
                unknown.Value))
        {
            return Faulted(
                HardwareGatewayFaultKind.UnknownSignal,
                frame.ConnectionGeneration,
                frame.Sequence,
                unknown);
        }

        var valuesBySignal =
            frame.Values.ToDictionary(
                static value =>
                    value.SignalId);

        var missing =
            channels.Values
                .Where(
                    static channel =>
                        channel.Binding.SemanticBinding.Mode ==
                        SensoryBindingMode.LevelWithReconciliation)
                .Select(
                    static channel =>
                        channel.Binding.SignalId)
                .Where(
                    id =>
                        !valuesBySignal.ContainsKey(
                            id))
                .OrderBy(
                    static id =>
                        id.Value,
                    StringComparer.Ordinal)
                .FirstOrDefault();

        if (!string.IsNullOrEmpty(
                missing.Value))
        {
            return Faulted(
                HardwareGatewayFaultKind.IncompleteSnapshot,
                frame.ConnectionGeneration,
                frame.Sequence,
                missing);
        }

        var inputs =
            new List<SemanticInput>();

        foreach (var pair in valuesBySignal
                     .OrderBy(
                         static pair =>
                             pair.Key.Value,
                         StringComparer.Ordinal))
        {
            var channel =
                channels[pair.Key];

            if (channel.Binding.SemanticBinding.Mode !=
                SensoryBindingMode.LevelWithReconciliation)
            {
                continue;
            }

            var value =
                pair.Value;

            inputs.Add(
                channel.Adapter.Encode(
                    new BooleanObservation(
                        value.Value,
                        value.Quality,
                        frame.LogicalTimestamp,
                        currentGeneration,
                        IsReconciliation: true,
                        value.CorrelationSequence)));
        }

        lastSequence =
            frame.Sequence;
        lastIncrementalFrame =
            null;
        lastAcceptedWasIncremental =
            false;
        Fault =
            null;
        State =
            HardwareConnectionState.Ready;

        return Accepted(inputs);
    }

    public HardwareIngressResult AcceptIncremental(
        HardwareBooleanIncrementalFrame frame)
    {
        ArgumentNullException.ThrowIfNull(frame);

        if (State !=
            HardwareConnectionState.Ready)
        {
            return Faulted(
                HardwareGatewayFaultKind.SnapshotRequired,
                frame.ConnectionGeneration,
                frame.Sequence,
                frame.SignalId);
        }

        if (frame.ConnectionGeneration <
            currentGeneration)
        {
            return new HardwareIngressResult(
                HardwareIngressStatus.StaleIgnored,
                [],
                null);
        }

        if (frame.ConnectionGeneration >
            currentGeneration)
        {
            return Faulted(
                HardwareGatewayFaultKind.GenerationMismatch,
                frame.ConnectionGeneration,
                frame.Sequence,
                frame.SignalId);
        }

        var acceptedSequence =
            lastSequence ??
            throw new InvalidOperationException(
                "Ready hardware gateway has no accepted snapshot sequence.");

        if (frame.Sequence <
            acceptedSequence)
        {
            return new HardwareIngressResult(
                HardwareIngressStatus.StaleIgnored,
                [],
                null);
        }

        if (frame.Sequence ==
            acceptedSequence)
        {
            if (lastAcceptedWasIncremental &&
                lastIncrementalFrame ==
                frame)
            {
                return new HardwareIngressResult(
                    HardwareIngressStatus.DuplicateIgnored,
                    [],
                    null);
            }

            return Faulted(
                HardwareGatewayFaultKind.ConflictingDuplicateFrame,
                frame.ConnectionGeneration,
                frame.Sequence,
                frame.SignalId);
        }

        if (acceptedSequence ==
            ulong.MaxValue)
        {
            return Faulted(
                HardwareGatewayFaultKind.SequenceOverflow,
                frame.ConnectionGeneration,
                frame.Sequence,
                frame.SignalId);
        }

        var expected =
            acceptedSequence + 1;

        if (frame.Sequence !=
            expected)
        {
            return Faulted(
                HardwareGatewayFaultKind.SequenceGap,
                frame.ConnectionGeneration,
                frame.Sequence,
                frame.SignalId);
        }

        if (!channels.TryGetValue(
                frame.SignalId,
                out var channel))
        {
            return Faulted(
                HardwareGatewayFaultKind.UnknownSignal,
                frame.ConnectionGeneration,
                frame.Sequence,
                frame.SignalId);
        }

        var input =
            channel.Adapter.Encode(
                new BooleanObservation(
                    frame.Value,
                    frame.Quality,
                    frame.LogicalTimestamp,
                    currentGeneration,
                    IsReconciliation: false,
                    frame.CorrelationSequence));

        lastSequence =
            frame.Sequence;
        lastIncrementalFrame =
            frame;
        lastAcceptedWasIncremental =
            true;

        return Accepted(
            [input]);
    }

    private HardwareIngressResult Faulted(
        HardwareGatewayFaultKind kind,
        ulong generation,
        ulong? sequence = null,
        HardwareSignalId? signalId = null)
    {
        var fault =
            SetFault(
                kind,
                generation,
                sequence,
                signalId);

        return new HardwareIngressResult(
            HardwareIngressStatus.Faulted,
            [],
            fault);
    }

    private HardwareGatewayFault SetFault(
        HardwareGatewayFaultKind kind,
        ulong generation,
        ulong? sequence = null,
        HardwareSignalId? signalId = null)
    {
        Fault ??=
            new HardwareGatewayFault(
                kind,
                generation,
                sequence,
                signalId);

        State =
            HardwareConnectionState.Faulted;

        return Fault;
    }

    private static HardwareIngressResult Accepted(
        IReadOnlyList<SemanticInput> inputs) =>
        new(
            HardwareIngressStatus.Accepted,
            inputs.ToArray(),
            null);

    private sealed record Channel(
        HardwareBooleanChannelBinding Binding,
        BooleanSensoryAdapter Adapter);
}
