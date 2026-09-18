using Ganglion.Core;

namespace Ganglion.Runtime;

public sealed class ReferenceRuntime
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

    private void RunCore(NcsTime? inclusiveLimit)
    {
        while (Fault is null && scheduler.TryPeek(out var next))
        {
            if (inclusiveLimit is { } limit && next.Timestamp > limit) break;

            PrepareTimestamp(next.Timestamp);
            CurrentMicrostep = next.Microstep;

            if (next.Microstep > configuration.MaxMicrostepsPerTimestamp)
            {
                SetPropagationCycleFault(next);
                break;
            }

            if (next.Kind == ScheduledEventKind.SynapticDelivery)
            {
                ProcessDeliveryBatch(next);
                continue;
            }

            if (!scheduler.TryDequeue(out var scheduledEvent)) throw new InvalidOperationException("Scheduler lost its head event.");
            if (!CountProcessedEvent(scheduledEvent)) break;

            switch (scheduledEvent.Kind)
            {
                case ScheduledEventKind.ExternalSpike:
                    RecordTrace(
                        RuntimeTraceKind.ExternalInput,
                        scheduledEvent.Timestamp,
                        scheduledEvent.Microstep,
                        scheduledEvent.Sequence,
                        scheduledEvent.SourceId,
                        scheduledEvent.TargetId,
                        scheduledEvent.Spike.Strength,
                        scheduledEvent.Spike.CauseSequence,
                        scheduledEvent.Spike.CorrelationSequence,
                        null,
                        false,
                        false,
                        null);
                    ScheduleOutgoing(scheduledEvent.Spike);
                    break;

                case ScheduledEventKind.TemporalWakeup:
                    ProcessTemporalWakeup(scheduledEvent);
                    break;

                case ScheduledEventKind.SpikeEmission:
                    generatedSpikes.Add(scheduledEvent.Spike);
                    RecordTrace(
                        RuntimeTraceKind.SpikeEmission,
                        scheduledEvent.Timestamp,
                        scheduledEvent.Microstep,
                        scheduledEvent.Spike.Sequence,
                        scheduledEvent.Spike.SourceId,
                        scheduledEvent.Spike.SourceId,
                        scheduledEvent.Spike.Strength,
                        scheduledEvent.Spike.CauseSequence,
                        scheduledEvent.Spike.CorrelationSequence,
                        null,
                        true,
                        false,
                        null);
                    ScheduleOutgoing(scheduledEvent.Spike);
                    break;

                default:
                    throw new InvalidOperationException($"Unexpected event kind '{scheduledEvent.Kind}'.");
            }
        }
    }

    private void ProcessDeliveryBatch(ScheduledEvent first)
    {
        var batch = new List<ScheduledEvent>();

        while (scheduler.TryPeek(out var candidate) &&
               candidate.Kind == ScheduledEventKind.SynapticDelivery &&
               candidate.Timestamp == first.Timestamp &&
               candidate.Microstep == first.Microstep &&
               candidate.TargetId == first.TargetId)
        {
            if (!scheduler.TryDequeue(out var item)) throw new InvalidOperationException("Scheduler lost a batched delivery.");
            if (!CountProcessedEvent(item)) return;

            RecordTrace(
                RuntimeTraceKind.SynapticDelivery,
                item.Timestamp,
                item.Microstep,
                item.Sequence,
                item.SourceId,
                item.TargetId,
                item.Contribution,
                item.Spike.Sequence,
                item.Spike.CorrelationSequence,
                item.SynapseId,
                false,
                false,
                null);

            batch.Add(item);
        }

        if (batch.Count == 0 || Fault is not null) return;

        var definition = definitions[first.TargetId];
        var previousState = states[first.TargetId];

        decimal inputSum = 0m;
        foreach (var item in batch)
        {
            inputSum = checked(inputSum + item.Contribution);
        }

        var batchCauses = batch
            .Select(static item => item.Spike.Sequence)
            .Distinct()
            .OrderBy(static sequence => sequence)
            .ToArray();

        var correlationSequence = batch.Min(static item => item.Spike.CorrelationSequence);

        switch (definition.Kind)
        {
            case NeuronKind.Accumulator:
                ProcessAccumulatorBatch(
                    definition,
                    previousState,
                    inputSum,
                    batchCauses,
                    correlationSequence);
                break;

            case NeuronKind.LeakyAccumulator:
                ProcessLeakyAccumulatorBatch(
                    definition,
                    previousState,
                    inputSum,
                    batchCauses,
                    correlationSequence);
                break;

            case NeuronKind.ResettableTimeout:
                ProcessResettableTimeoutBatch(
                    definition,
                    previousState,
                    inputSum,
                    batchCauses,
                    correlationSequence,
                    batch);
                break;

            case NeuronKind.SetResetLatch:
                ProcessSetResetLatchBatch(
                    definition,
                    previousState,
                    inputSum,
                    batchCauses,
                    correlationSequence);
                break;

            default:
                throw new InvalidOperationException($"Unsupported neuron kind '{definition.Kind}'.");
        }
    }

    private void ProcessAccumulatorBatch(
        NeuronDefinition definition,
        NeuronState previousState,
        decimal inputSum,
        ulong[] batchCauses,
        ulong correlationSequence)
    {
        var refractory = CurrentTime < previousState.RefractoryUntil;
        var potentialAfterIntegration = previousState.Potential;
        var fired = false;
        var contributors = causalContributors[definition.Id];

        if (!refractory)
        {
            potentialAfterIntegration = checked(previousState.Potential + inputSum);
            fired = potentialAfterIntegration >= definition.Threshold;

            foreach (var cause in batchCauses)
            {
                contributors.Add(cause);
            }
        }

        ulong? primaryCause = batchCauses.Length == 0 ? null : batchCauses[0];

        if (fired)
        {
            if (definition.ResetPolicy != ResetPolicy.ResetToZero)
            {
                throw new NotSupportedException(
                    $"Reset policy '{definition.ResetPolicy}' is not implemented by semantic version {SemanticVersion}.");
            }

            var firingCauses = contributors.ToArray();
            primaryCause = firingCauses.Length == 0 ? primaryCause : firingCauses[0];

            states[definition.Id] = new NeuronState(
                0m,
                CurrentTime + definition.RefractoryDuration,
                CurrentTime,
                previousState.Generation,
                previousState.LeakAnchorAt);

            EmitSpike(definition.Id, firingCauses, correlationSequence);
            contributors.Clear();
        }
        else
        {
            states[definition.Id] = previousState with
            {
                Potential = potentialAfterIntegration,
                LastEvaluatedAt = CurrentTime,
            };
        }

        RecordEvaluation(new NeuronEvaluationRecord(
            definition.Id,
            CurrentTime,
            CurrentMicrostep,
            previousState.Potential,
            inputSum,
            potentialAfterIntegration,
            fired,
            refractory,
            primaryCause,
            correlationSequence,
            definition.Kind));
    }

    private void ProcessLeakyAccumulatorBatch(
        NeuronDefinition definition,
        NeuronState previousState,
        decimal inputSum,
        ulong[] batchCauses,
        ulong correlationSequence)
    {
        var elapsed = CurrentTime - previousState.LeakAnchorAt;
        if (elapsed < NcsTime.Zero)
        {
            throw new InvalidOperationException(
                $"Leaky neuron '{definition.Id}' has a leak anchor in the future.");
        }

        var leakQuanta =
            elapsed.Nanoseconds / definition.LeakInterval.Nanoseconds;

        var leakMagnitude = checked(
            definition.LeakAmount * leakQuanta);

        var potentialAfterLeak = previousState.Potential;

        if (potentialAfterLeak > 0m)
        {
            potentialAfterLeak =
                leakMagnitude >= potentialAfterLeak
                    ? 0m
                    : checked(potentialAfterLeak - leakMagnitude);
        }
        else if (potentialAfterLeak < 0m)
        {
            var magnitude = decimal.Negate(potentialAfterLeak);
            potentialAfterLeak =
                leakMagnitude >= magnitude
                    ? 0m
                    : checked(potentialAfterLeak + leakMagnitude);
        }

        var anchorAdvanceNanoseconds = checked(
            leakQuanta * definition.LeakInterval.Nanoseconds);

        var nextLeakAnchor =
            previousState.LeakAnchorAt +
            new NcsTime(anchorAdvanceNanoseconds);

        var refractory =
            CurrentTime < previousState.RefractoryUntil;

        var contributors =
            causalContributors[definition.Id];

        if (previousState.Potential != 0m &&
            potentialAfterLeak == 0m)
        {
            contributors.Clear();
        }

        var potentialAfterIntegration = potentialAfterLeak;
        var fired = false;

        if (!refractory)
        {
            potentialAfterIntegration =
                checked(potentialAfterLeak + inputSum);

            foreach (var cause in batchCauses)
            {
                contributors.Add(cause);
            }

            fired =
                potentialAfterIntegration >= definition.Threshold;
        }

        ulong? primaryCause =
            batchCauses.Length == 0 ? null : batchCauses[0];

        if (fired)
        {
            if (definition.ResetPolicy != ResetPolicy.ResetToZero)
            {
                throw new NotSupportedException(
                    $"Reset policy '{definition.ResetPolicy}' is not implemented by semantic version {SemanticVersion}.");
            }

            var firingCauses = contributors.ToArray();
            primaryCause =
                firingCauses.Length == 0
                    ? primaryCause
                    : firingCauses[0];

            states[definition.Id] = new NeuronState(
                0m,
                CurrentTime + definition.RefractoryDuration,
                CurrentTime,
                previousState.Generation,
                CurrentTime);

            EmitSpike(
                definition.Id,
                firingCauses,
                correlationSequence);

            contributors.Clear();
        }
        else
        {
            states[definition.Id] = previousState with
            {
                Potential = potentialAfterIntegration,
                LastEvaluatedAt = CurrentTime,
                LeakAnchorAt = nextLeakAnchor,
            };
        }

        RecordEvaluation(new NeuronEvaluationRecord(
            definition.Id,
            CurrentTime,
            CurrentMicrostep,
            previousState.Potential,
            inputSum,
            potentialAfterIntegration,
            fired,
            refractory,
            primaryCause,
            correlationSequence,
            definition.Kind));
    }

    private void ProcessResettableTimeoutBatch(
        NeuronDefinition definition,
        NeuronState previousState,
        decimal inputSum,
        ulong[] batchCauses,
        ulong correlationSequence,
        IReadOnlyList<ScheduledEvent> batch)
    {
        var nextGeneration = checked(previousState.Generation + 1);
        states[definition.Id] = previousState with
        {
            Potential = 0m,
            LastEvaluatedAt = CurrentTime,
            Generation = nextGeneration,
        };

        var contributors = causalContributors[definition.Id];
        contributors.Clear();
        foreach (var cause in batchCauses)
        {
            contributors.Add(cause);
        }

        var representative = batch.OrderBy(static item => item.Spike.Sequence).First().Spike;
        var wakeupSequence = AllocateSequence();

        scheduler.Enqueue(new ScheduledEvent(
            wakeupSequence,
            CurrentTime + definition.TemporalDuration,
            0,
            RuntimePhase.NeuronEvaluation,
            ScheduledEventKind.TemporalWakeup,
            definition.Id,
            definition.Id,
            representative,
            0m,
            null,
            nextGeneration));

        RecordEvaluation(new NeuronEvaluationRecord(
            definition.Id,
            CurrentTime,
            CurrentMicrostep,
            previousState.Potential,
            inputSum,
            0m,
            false,
            false,
            batchCauses.Length == 0 ? null : batchCauses[0],
            correlationSequence,
            definition.Kind));
    }

    private void ProcessSetResetLatchBatch(
        NeuronDefinition definition,
        NeuronState previousState,
        decimal inputSum,
        ulong[] batchCauses,
        ulong correlationSequence)
    {
        var nextPotential = previousState.Potential;
        var contributors = causalContributors[definition.Id];

        if (inputSum > 0m)
        {
            nextPotential = definition.Threshold;
        }
        else if (inputSum < 0m)
        {
            nextPotential = 0m;
            contributors.Clear();
        }

        var fired = previousState.Potential < definition.Threshold &&
                    nextPotential >= definition.Threshold;

        states[definition.Id] = previousState with
        {
            Potential = nextPotential,
            LastEvaluatedAt = CurrentTime,
        };

        if (fired)
        {
            contributors.Clear();
            foreach (var cause in batchCauses)
            {
                contributors.Add(cause);
            }

            EmitSpike(definition.Id, contributors, correlationSequence);
        }

        RecordEvaluation(new NeuronEvaluationRecord(
            definition.Id,
            CurrentTime,
            CurrentMicrostep,
            previousState.Potential,
            inputSum,
            nextPotential,
            fired,
            false,
            batchCauses.Length == 0 ? null : batchCauses[0],
            correlationSequence,
            definition.Kind));
    }

    private void ProcessTemporalWakeup(ScheduledEvent scheduledEvent)
    {
        var definition = definitions[scheduledEvent.TargetId];

        if (definition.Kind != NeuronKind.ResettableTimeout)
        {
            throw new InvalidOperationException($"Temporal wakeup targeted non-temporal neuron '{definition.Id}'.");
        }

        var previousState = states[definition.Id];
        var stale = scheduledEvent.Generation != previousState.Generation;

        RecordTrace(
            RuntimeTraceKind.TemporalWakeup,
            scheduledEvent.Timestamp,
            scheduledEvent.Microstep,
            scheduledEvent.Sequence,
            scheduledEvent.SourceId,
            scheduledEvent.TargetId,
            0m,
            scheduledEvent.Spike.Sequence,
            scheduledEvent.Spike.CorrelationSequence,
            null,
            !stale,
            stale,
            null);

        ulong? primaryCause = scheduledEvent.Spike.Sequence;

        if (!stale)
        {
            states[definition.Id] = previousState with { LastEvaluatedAt = CurrentTime };

            var contributors = causalContributors[definition.Id];
            var causes = contributors.Count == 0
                ? [scheduledEvent.Spike.Sequence]
                : contributors.ToArray();

            primaryCause = causes[0];
            EmitSpike(definition.Id, causes, scheduledEvent.Spike.CorrelationSequence);
            contributors.Clear();
        }

        RecordEvaluation(new NeuronEvaluationRecord(
            definition.Id,
            CurrentTime,
            CurrentMicrostep,
            previousState.Potential,
            0m,
            previousState.Potential,
            !stale,
            false,
            primaryCause,
            scheduledEvent.Spike.CorrelationSequence,
            definition.Kind,
            stale));
    }

    private void RecordEvaluation(NeuronEvaluationRecord evaluation)
    {
        evaluations.Add(evaluation);

        RecordTrace(
            RuntimeTraceKind.NeuronEvaluation,
            evaluation.Timestamp,
            evaluation.Microstep,
            null,
            null,
            evaluation.NeuronId,
            evaluation.InputSum,
            evaluation.CauseSequence,
            evaluation.CorrelationSequence,
            null,
            evaluation.Fired,
            evaluation.IgnoredByRefractory || evaluation.IgnoredAsStaleTemporalWakeup,
            null);
    }

    private void EmitSpike(
        NeuronId sourceId,
        IEnumerable<ulong> causeSequences,
        ulong correlationSequence)
    {
        var orderedCauses = causeSequences
            .Distinct()
            .OrderBy(static sequence => sequence)
            .ToArray();

        var spikeSequence = AllocateSequence();
        var primaryCause = orderedCauses.Length == 0
            ? (ulong?)null
            : orderedCauses[0];

        var spike = new Spike(
            spikeSequence,
            sourceId,
            CurrentTime,
            CurrentMicrostep,
            1m,
            primaryCause,
            correlationSequence);

        knownSpikes.Add(spike.Sequence, spike);
        spikeCausality.Add(new SpikeCausalityRecord(
            spike.Sequence,
            sourceId,
            CurrentTime,
            correlationSequence,
            orderedCauses));

        scheduler.Enqueue(new ScheduledEvent(
            spikeSequence,
            CurrentTime,
            CurrentMicrostep,
            RuntimePhase.SpikeEmission,
            ScheduledEventKind.SpikeEmission,
            sourceId,
            sourceId,
            spike,
            0m,
            null));
    }

    private void ScheduleOutgoing(Spike spike)
    {
        if (Fault is not null || !outgoing.TryGetValue(spike.SourceId, out var synapses)) return;

        foreach (var synapse in synapses)
        {
            NcsTime deliveryTime;
            uint deliveryMicrostep;

            if (synapse.Delay == NcsTime.Zero)
            {
                if (spike.Microstep == uint.MaxValue)
                {
                    SetPropagationCycleFault(
                        spike.Timestamp,
                        uint.MaxValue,
                        synapse.TargetNeuronId,
                        spike.Sequence,
                        spike.CorrelationSequence,
                        "Zero-delay propagation exceeded the microstep numeric range.");
                    return;
                }

                deliveryTime = spike.Timestamp;
                deliveryMicrostep = spike.Microstep + 1;
            }
            else
            {
                deliveryTime = spike.Timestamp + synapse.Delay;
                deliveryMicrostep = 0;
            }

            var eventSequence = AllocateSequence();
            scheduler.Enqueue(new ScheduledEvent(
                eventSequence,
                deliveryTime,
                deliveryMicrostep,
                RuntimePhase.SynapticDelivery,
                ScheduledEventKind.SynapticDelivery,
                synapse.TargetNeuronId,
                spike.SourceId,
                spike,
                checked(spike.Strength * synapse.Weight),
                synapse.Id));
        }
    }

    private void PrepareTimestamp(NcsTime timestamp)
    {
        if (timestamp < CurrentTime) throw new InvalidOperationException("Scheduler attempted to move logical time backwards.");
        if (timestamp == CurrentTime) return;

        CurrentTime = timestamp;
        CurrentMicrostep = 0;
        eventsProcessedAtCurrentTimestamp = 0;
        hasProcessedEventAtCurrentTimestamp = false;
    }

    private bool CountProcessedEvent(ScheduledEvent scheduledEvent)
    {
        hasProcessedEventAtCurrentTimestamp = true;
        eventsProcessedAtCurrentTimestamp++;

        if (eventsProcessedAtCurrentTimestamp <= configuration.MaxEventsPerTimestamp) return true;

        SetPropagationCycleFault(
            scheduledEvent.Timestamp,
            scheduledEvent.Microstep,
            scheduledEvent.TargetId,
            scheduledEvent.Spike.Sequence,
            scheduledEvent.Spike.CorrelationSequence,
            $"Events at timestamp exceeded configured limit {configuration.MaxEventsPerTimestamp}.");
        return false;
    }

    private ulong AllocateSequence()
    {
        if (nextSequence == ulong.MaxValue) throw new OverflowException("Deterministic execution sequence exhausted.");
        return nextSequence++;
    }

    private void RecordTrace(
        RuntimeTraceKind kind,
        NcsTime timestamp,
        uint microstep,
        ulong? eventSequence,
        NeuronId? sourceId,
        NeuronId? targetId,
        decimal value,
        ulong? causeSequence,
        ulong correlationSequence,
        SynapseId? synapseId,
        bool fired,
        bool ignored,
        string? message)
    {
        trace.Add(new RuntimeTraceRecord(
            nextTraceIndex++,
            kind,
            timestamp,
            microstep,
            eventSequence,
            sourceId,
            targetId,
            value,
            causeSequence,
            correlationSequence,
            synapseId,
            fired,
            ignored,
            message));
    }

    private void SetPropagationCycleFault(ScheduledEvent scheduledEvent) =>
        SetPropagationCycleFault(
            scheduledEvent.Timestamp,
            scheduledEvent.Microstep,
            scheduledEvent.TargetId,
            scheduledEvent.Spike.Sequence,
            scheduledEvent.Spike.CorrelationSequence,
            $"Microstep {scheduledEvent.Microstep} exceeded configured limit {configuration.MaxMicrostepsPerTimestamp}.");

    private void SetPropagationCycleFault(
        NcsTime timestamp,
        uint microstep,
        NeuronId? neuronId,
        ulong? spikeSequence,
        ulong correlationSequence,
        string message)
    {
        if (Fault is not null) return;

        Fault = new PropagationCycleFault(
            timestamp,
            microstep,
            neuronId,
            spikeSequence,
            correlationSequence,
            network.Version,
            message);

        RecordTrace(
            RuntimeTraceKind.Fault,
            timestamp,
            microstep,
            spikeSequence,
            null,
            neuronId,
            0m,
            spikeSequence,
            correlationSequence,
            null,
            false,
            false,
            message);
    }
}
