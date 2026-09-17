using Ganglion.Core;

namespace Ganglion.Runtime;

public sealed class ReferenceRuntime
{
    private readonly NetworkDefinition network;
    private readonly RuntimeConfiguration configuration;
    private readonly DeterministicScheduler scheduler = new();
    private readonly Dictionary<NeuronId, NeuronDefinition> definitions;
    private readonly Dictionary<NeuronId, NeuronState> states;
    private readonly Dictionary<NeuronId, SynapseDefinition[]> outgoing;
    private readonly List<Spike> generatedSpikes = [];
    private readonly List<NeuronEvaluationRecord> evaluations = [];

    private ulong nextSequence = 1;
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
        outgoing = network.Synapses.Where(static synapse => synapse.Enabled).GroupBy(static synapse => synapse.SourceNeuronId).ToDictionary(static group => group.Key, static group => group.OrderBy(static synapse => synapse.TargetNeuronId.Value, StringComparer.Ordinal).ThenBy(static synapse => synapse.Id.Value, StringComparer.Ordinal).ToArray());
    }

    public NcsTime CurrentTime { get; private set; } = NcsTime.Zero;
    public uint CurrentMicrostep { get; private set; }
    public SemanticFault? Fault { get; private set; }
    public bool IsFaulted => Fault is not null;
    public IReadOnlyList<Spike> GeneratedSpikes => generatedSpikes;
    public IReadOnlyList<NeuronEvaluationRecord> Evaluations => evaluations;

    public NeuronState GetState(NeuronId neuronId)
    {
        if (!states.TryGetValue(neuronId, out var state))
        {
            throw new KeyNotFoundException($"Unknown neuron '{neuronId}'.");
        }
        return state;
    }

    public Spike InjectExternalSpike(NeuronId sourceId, decimal strength, NcsTime timestamp, ulong? correlationSequence = null)
    {
        if (Fault is not null) throw new InvalidOperationException("Cannot inject input into a faulted runtime.");
        if (!definitions.ContainsKey(sourceId)) throw new ArgumentException($"Unknown source neuron '{sourceId}'.", nameof(sourceId));
        if (timestamp < CurrentTime) throw new ArgumentOutOfRangeException(nameof(timestamp), "Input timestamp cannot precede committed logical time.");
        if (timestamp == CurrentTime && hasProcessedEventAtCurrentTimestamp) throw new InvalidOperationException("Cannot inject an event into a timestamp whose execution has already begun.");

        var spikeSequence = AllocateSequence();
        var spike = new Spike(spikeSequence, sourceId, timestamp, 0, strength, null, correlationSequence ?? spikeSequence);
        scheduler.Enqueue(new ScheduledEvent(spikeSequence, timestamp, 0, RuntimePhase.ExternalInput, ScheduledEventKind.ExternalSpike, sourceId, sourceId, spike, 0m, null));
        return spike;
    }

    public void RunUntilIdle()
    {
        while (Fault is null && scheduler.TryPeek(out var next))
        {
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
                    ScheduleOutgoing(scheduledEvent.Spike);
                    break;
                case ScheduledEventKind.SpikeEmission:
                    generatedSpikes.Add(scheduledEvent.Spike);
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
        while (scheduler.TryPeek(out var candidate) && candidate.Kind == ScheduledEventKind.SynapticDelivery && candidate.Timestamp == first.Timestamp && candidate.Microstep == first.Microstep && candidate.TargetId == first.TargetId)
        {
            if (!scheduler.TryDequeue(out var item)) throw new InvalidOperationException("Scheduler lost a batched delivery.");
            if (!CountProcessedEvent(item)) return;
            batch.Add(item);
        }

        if (batch.Count == 0 || Fault is not null) return;

        var definition = definitions[first.TargetId];
        var previousState = states[first.TargetId];
        decimal inputSum = 0m;
        foreach (var item in batch) inputSum = checked(inputSum + item.Contribution);

        var causeSequence = batch.Min(static item => item.Spike.Sequence);
        var correlationSequence = batch.Min(static item => item.Spike.CorrelationSequence);
        var refractory = CurrentTime < previousState.RefractoryUntil;
        var potentialAfterIntegration = previousState.Potential;
        var fired = false;

        if (!refractory)
        {
            potentialAfterIntegration = checked(previousState.Potential + inputSum);
            fired = potentialAfterIntegration >= definition.Threshold;
        }

        if (fired)
        {
            if (definition.ResetPolicy != ResetPolicy.ResetToZero) throw new NotSupportedException($"Reset policy '{definition.ResetPolicy}' is not implemented by v0.1.");
            states[first.TargetId] = new NeuronState(0m, CurrentTime + definition.RefractoryDuration, CurrentTime);
            var spikeSequence = AllocateSequence();
            var spike = new Spike(spikeSequence, first.TargetId, CurrentTime, CurrentMicrostep, 1m, causeSequence, correlationSequence);
            scheduler.Enqueue(new ScheduledEvent(spikeSequence, CurrentTime, CurrentMicrostep, RuntimePhase.SpikeEmission, ScheduledEventKind.SpikeEmission, first.TargetId, first.TargetId, spike, 0m, null));
        }
        else
        {
            states[first.TargetId] = previousState with { Potential = potentialAfterIntegration, LastEvaluatedAt = CurrentTime };
        }

        evaluations.Add(new NeuronEvaluationRecord(first.TargetId, CurrentTime, CurrentMicrostep, previousState.Potential, inputSum, potentialAfterIntegration, fired, refractory, causeSequence, correlationSequence));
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
                    SetPropagationCycleFault(spike.Timestamp, uint.MaxValue, synapse.TargetNeuronId, spike.Sequence, spike.CorrelationSequence, "Zero-delay propagation exceeded the microstep numeric range.");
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
            scheduler.Enqueue(new ScheduledEvent(eventSequence, deliveryTime, deliveryMicrostep, RuntimePhase.SynapticDelivery, ScheduledEventKind.SynapticDelivery, synapse.TargetNeuronId, spike.SourceId, spike, checked(spike.Strength * synapse.Weight), synapse.Id));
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
        SetPropagationCycleFault(scheduledEvent.Timestamp, scheduledEvent.Microstep, scheduledEvent.TargetId, scheduledEvent.Spike.Sequence, scheduledEvent.Spike.CorrelationSequence, $"Events at timestamp exceeded configured limit {configuration.MaxEventsPerTimestamp}.");
        return false;
    }

    private ulong AllocateSequence()
    {
        if (nextSequence == ulong.MaxValue) throw new OverflowException("Deterministic execution sequence exhausted.");
        return nextSequence++;
    }

    private void SetPropagationCycleFault(ScheduledEvent scheduledEvent) =>
        SetPropagationCycleFault(scheduledEvent.Timestamp, scheduledEvent.Microstep, scheduledEvent.TargetId, scheduledEvent.Spike.Sequence, scheduledEvent.Spike.CorrelationSequence, $"Microstep {scheduledEvent.Microstep} exceeded configured limit {configuration.MaxMicrostepsPerTimestamp}.");

    private void SetPropagationCycleFault(NcsTime timestamp, uint microstep, NeuronId? neuronId, ulong? spikeSequence, ulong correlationSequence, string message)
    {
        Fault ??= new PropagationCycleFault(timestamp, microstep, neuronId, spikeSequence, correlationSequence, network.Version, message);
    }
}
