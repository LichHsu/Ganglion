using Ganglion.Core;

namespace Ganglion.Runtime;

public sealed partial class ReferenceRuntime
{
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
