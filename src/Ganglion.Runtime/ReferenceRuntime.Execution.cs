using Ganglion.Core;

namespace Ganglion.Runtime;

public sealed partial class ReferenceRuntime
{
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
}
