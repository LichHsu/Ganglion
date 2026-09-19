using Ganglion.Core;

namespace Ganglion.Runtime;

public sealed partial class ReferenceRuntime
{
    public const string SemanticVersion = "0.4";
    public const string SnapshotFormatVersion = "2";

    private readonly NetworkDefinition network;
    private readonly RuntimeConfiguration configuration;
    private readonly DeterministicScheduler scheduler = new();
    private readonly Dictionary<NeuronId, NeuronDefinition> definitions;
    private readonly Dictionary<NeuronId, NeuronState> states;
    private readonly Dictionary<NeuronId, SynapseDefinition[]> outgoing;
    private readonly Dictionary<NeuronId, SortedSet<ulong>> causalContributors;
    private readonly Dictionary<ulong, Spike> knownSpikes = [];
    private readonly List<SpikeCausalityRecord> spikeCausality = [];
    private readonly List<Spike> generatedSpikes = [];
    private readonly List<NeuronEvaluationRecord> evaluations = [];
    private readonly List<RuntimeTraceRecord> trace = [];

    private ulong nextSequence = 1;
    private ulong nextTraceIndex = 1;
    private ulong eventsProcessedAtCurrentTimestamp;
    private bool hasProcessedEventAtCurrentTimestamp;

    public ReferenceRuntime(NetworkDefinition network, RuntimeConfiguration? configuration = null)
    {
        this.network = network ?? throw new ArgumentNullException(nameof(network));
        this.configuration = configuration ?? new RuntimeConfiguration();

        if (this.configuration.MaxEventsPerTimestamp == 0)
        {
            throw new ArgumentOutOfRangeException(nameof(configuration), "MaxEventsPerTimestamp must be greater than zero.");
        }

        definitions = network.Neurons.ToDictionary(static neuron => neuron.Id);
        states = network.Neurons.ToDictionary(static neuron => neuron.Id, static _ => NeuronState.Initial);
        causalContributors = network.Neurons.ToDictionary(
            static neuron => neuron.Id,
            static _ => new SortedSet<ulong>());

        outgoing = network.Synapses
            .Where(static synapse => synapse.Enabled)
            .GroupBy(static synapse => synapse.SourceNeuronId)
            .ToDictionary(
                static group => group.Key,
                static group => group
                    .OrderBy(static synapse => synapse.TargetNeuronId.Value, StringComparer.Ordinal)
                    .ThenBy(static synapse => synapse.Id.Value, StringComparer.Ordinal)
                    .ToArray());
    }

    public NcsTime CurrentTime { get; private set; } = NcsTime.Zero;
    public uint CurrentMicrostep { get; private set; }
    public SemanticFault? Fault { get; private set; }
    public bool IsFaulted => Fault is not null;
    public IReadOnlyList<Spike> GeneratedSpikes => generatedSpikes;
    public IReadOnlyList<NeuronEvaluationRecord> Evaluations => evaluations;
    public IReadOnlyList<RuntimeTraceRecord> Trace => trace;
    public IReadOnlyList<SpikeCausalityRecord> SpikeCausality => spikeCausality;

    public NeuronState GetState(NeuronId neuronId)
    {
        if (!states.TryGetValue(neuronId, out var state))
        {
            throw new KeyNotFoundException($"Unknown neuron '{neuronId}'.");
        }

        return state;
    }

    public Spike GetSpike(ulong sequence)
    {
        if (!knownSpikes.TryGetValue(sequence, out var spike))
        {
            throw new KeyNotFoundException($"Unknown spike sequence '{sequence}'.");
        }

        return spike;
    }

    public bool TryGetSpike(ulong sequence, out Spike spike) =>
        knownSpikes.TryGetValue(sequence, out spike);

    public Spike InjectExternalSpike(
        NeuronId sourceId,
        decimal strength,
        NcsTime timestamp,
        ulong? correlationSequence = null)
    {
        if (Fault is not null) throw new InvalidOperationException("Cannot inject input into a faulted runtime.");
        if (!definitions.ContainsKey(sourceId)) throw new ArgumentException($"Unknown source neuron '{sourceId}'.", nameof(sourceId));
        if (timestamp < CurrentTime) throw new ArgumentOutOfRangeException(nameof(timestamp), "Input timestamp cannot precede committed logical time.");
        if (timestamp == CurrentTime && hasProcessedEventAtCurrentTimestamp) throw new InvalidOperationException("Cannot inject an event into a timestamp whose execution has already begun.");

        var spikeSequence = AllocateSequence();
        var spike = new Spike(
            spikeSequence,
            sourceId,
            timestamp,
            0,
            strength,
            null,
            correlationSequence ?? spikeSequence);

        knownSpikes.Add(spike.Sequence, spike);
        scheduler.Enqueue(new ScheduledEvent(
            spikeSequence,
            timestamp,
            0,
            RuntimePhase.ExternalInput,
            ScheduledEventKind.ExternalSpike,
            sourceId,
            sourceId,
            spike,
            0m,
            null));

        return spike;
    }

    public void RunUntilIdle() => RunCore(null);

    public bool TryGetNextScheduledTime(out NcsTime timestamp)
    {
        if (scheduler.TryPeek(out var next))
        {
            timestamp = next.Timestamp;
            return true;
        }

        timestamp = default;
        return false;
    }

    public bool RunNextTimestamp()
    {
        if (!scheduler.TryPeek(out var next))
        {
            return false;
        }

        RunCore(next.Timestamp);
        return true;
    }

    public void RunUntil(NcsTime inclusiveTime)
    {
        if (inclusiveTime < CurrentTime)
        {
            throw new ArgumentOutOfRangeException(nameof(inclusiveTime), "Cannot move logical time backwards.");
        }

        RunCore(inclusiveTime);

        if (Fault is null && CurrentTime < inclusiveTime)
        {
            CurrentTime = inclusiveTime;
            CurrentMicrostep = 0;
            eventsProcessedAtCurrentTimestamp = 0;
            hasProcessedEventAtCurrentTimestamp = false;
        }
    }

    public RuntimeSnapshot CreateSnapshot()
    {
        if (Fault is not null)
        {
            throw new InvalidOperationException("Semantic version 0.4 does not create restart snapshots from a faulted runtime.");
        }

        var pendingEvents = scheduler.SnapshotOrdered()
            .Select(static item => new PendingEventSnapshot(
                item.Sequence,
                item.Timestamp,
                item.Microstep,
                item.Phase,
                item.Kind,
                item.TargetId,
                item.SourceId,
                item.Spike,
                item.Contribution,
                item.SynapseId,
                item.Generation))
            .ToArray();

        var stateSnapshots = states
            .OrderBy(static pair => pair.Key.Value, StringComparer.Ordinal)
            .Select(static pair => new NeuronStateSnapshot(pair.Key, pair.Value))
            .ToArray();

        var provenanceSnapshots = causalContributors
            .OrderBy(static pair => pair.Key.Value, StringComparer.Ordinal)
            .Select(static pair => new NeuronProvenanceSnapshot(pair.Key, pair.Value.ToArray()))
            .ToArray();

        var causalitySnapshots = spikeCausality
            .Select(static item => item with { CauseSequences = item.CauseSequences.ToArray() })
            .ToArray();

        return new RuntimeSnapshot(
            SnapshotFormatVersion,
            SemanticVersion,
            network.Version,
            CurrentTime,
            CurrentMicrostep,
            nextSequence,
            eventsProcessedAtCurrentTimestamp,
            hasProcessedEventAtCurrentTimestamp,
            configuration with { },
            stateSnapshots,
            pendingEvents,
            provenanceSnapshots,
            knownSpikes.Values.OrderBy(static spike => spike.Sequence).ToArray(),
            causalitySnapshots,
            generatedSpikes.ToArray(),
            evaluations.ToArray(),
            trace.ToArray(),
            nextTraceIndex);
    }

    public static ReferenceRuntime Restore(
        NetworkDefinition network,
        RuntimeSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(network);
        ArgumentNullException.ThrowIfNull(snapshot);

        if (!string.Equals(snapshot.FormatVersion, SnapshotFormatVersion, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"Snapshot format version '{snapshot.FormatVersion}' does not match runtime format '{SnapshotFormatVersion}'.");
        }

        if (!string.Equals(snapshot.SemanticVersion, SemanticVersion, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"Snapshot semantic version '{snapshot.SemanticVersion}' does not match runtime '{SemanticVersion}'.");
        }

        if (snapshot.NetworkVersion != network.Version)
        {
            throw new InvalidOperationException(
                $"Snapshot network version '{snapshot.NetworkVersion}' does not match network '{network.Version}'.");
        }

        if (snapshot.NextSequence == 0 || snapshot.NextTraceIndex == 0)
        {
            throw new InvalidOperationException("Snapshot deterministic counters must be non-zero.");
        }

        var runtime = new ReferenceRuntime(network, snapshot.Configuration with { });

        var restoredStateIds = new HashSet<NeuronId>();
        foreach (var item in snapshot.NeuronStates)
        {
            if (!runtime.states.ContainsKey(item.NeuronId))
            {
                throw new InvalidOperationException($"Snapshot contains unknown neuron state '{item.NeuronId}'.");
            }

            if (!restoredStateIds.Add(item.NeuronId))
            {
                throw new InvalidOperationException($"Snapshot contains duplicate neuron state '{item.NeuronId}'.");
            }

            runtime.states[item.NeuronId] = item.State;
        }

        if (restoredStateIds.Count != runtime.states.Count)
        {
            throw new InvalidOperationException("Snapshot does not contain every neuron state.");
        }

        foreach (var contributors in runtime.causalContributors.Values)
        {
            contributors.Clear();
        }

        var restoredProvenanceIds = new HashSet<NeuronId>();
        foreach (var item in snapshot.Provenance)
        {
            if (!runtime.causalContributors.TryGetValue(item.NeuronId, out var contributors))
            {
                throw new InvalidOperationException($"Snapshot contains unknown provenance neuron '{item.NeuronId}'.");
            }

            if (!restoredProvenanceIds.Add(item.NeuronId))
            {
                throw new InvalidOperationException($"Snapshot contains duplicate provenance neuron '{item.NeuronId}'.");
            }

            foreach (var sequence in item.CauseSequences)
            {
                contributors.Add(sequence);
            }
        }

        if (restoredProvenanceIds.Count != runtime.causalContributors.Count)
        {
            throw new InvalidOperationException("Snapshot does not contain every neuron provenance entry.");
        }

        var restoredEvents = snapshot.PendingEvents.Select(item =>
        {
            if (!runtime.definitions.ContainsKey(item.TargetId) ||
                !runtime.definitions.ContainsKey(item.SourceId))
            {
                throw new InvalidOperationException(
                    $"Snapshot pending event '{item.Sequence}' references an unknown neuron.");
            }

            return new ScheduledEvent(
                item.Sequence,
                item.Timestamp,
                item.Microstep,
                item.Phase,
                item.Kind,
                item.TargetId,
                item.SourceId,
                item.Spike,
                item.Contribution,
                item.SynapseId,
                item.Generation);
        }).ToArray();

        runtime.scheduler.Restore(restoredEvents);

        foreach (var spike in snapshot.KnownSpikes.OrderBy(static spike => spike.Sequence))
        {
            if (!runtime.knownSpikes.TryAdd(spike.Sequence, spike))
            {
                throw new InvalidOperationException($"Snapshot contains duplicate spike sequence '{spike.Sequence}'.");
            }
        }

        runtime.spikeCausality.AddRange(
            snapshot.SpikeCausality.Select(static item =>
                item with { CauseSequences = item.CauseSequences.ToArray() }));
        runtime.generatedSpikes.AddRange(snapshot.GeneratedSpikes);
        runtime.evaluations.AddRange(snapshot.Evaluations);
        runtime.trace.AddRange(snapshot.Trace);

        runtime.CurrentTime = snapshot.CurrentTime;
        runtime.CurrentMicrostep = snapshot.CurrentMicrostep;
        runtime.nextSequence = snapshot.NextSequence;
        runtime.eventsProcessedAtCurrentTimestamp = snapshot.EventsProcessedAtCurrentTimestamp;
        runtime.hasProcessedEventAtCurrentTimestamp = snapshot.HasProcessedEventAtCurrentTimestamp;
        runtime.nextTraceIndex = snapshot.NextTraceIndex;

        return runtime;
    }
}
