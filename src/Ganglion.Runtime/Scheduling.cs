using Ganglion.Core;

namespace Ganglion.Runtime;

public enum RuntimePhase : byte
{
    ExternalInput = 0,
    SynapticDelivery = 1,
    NeuronEvaluation = 2,
    SpikeEmission = 3,
    ActionIntent = 4,
    Observation = 5,
}

public enum ScheduledEventKind : byte
{
    ExternalSpike = 0,
    SynapticDelivery = 1,
    TemporalWakeup = 2,
    SpikeEmission = 3,
}

internal readonly record struct ScheduledEvent(
    ulong Sequence,
    NcsTime Timestamp,
    uint Microstep,
    RuntimePhase Phase,
    ScheduledEventKind Kind,
    NeuronId TargetId,
    NeuronId SourceId,
    Spike Spike,
    decimal Contribution,
    SynapseId? SynapseId,
    ulong Generation = 0);

internal readonly record struct SchedulerKey(
    NcsTime Timestamp,
    uint Microstep,
    RuntimePhase Phase,
    NeuronId TargetId,
    NeuronId SourceId,
    ulong Sequence) : IComparable<SchedulerKey>
{
    public int CompareTo(SchedulerKey other)
    {
        var result = Timestamp.CompareTo(other.Timestamp);
        if (result != 0) return result;
        result = Microstep.CompareTo(other.Microstep);
        if (result != 0) return result;
        result = Phase.CompareTo(other.Phase);
        if (result != 0) return result;
        result = TargetId.CompareTo(other.TargetId);
        if (result != 0) return result;
        result = SourceId.CompareTo(other.SourceId);
        if (result != 0) return result;
        return Sequence.CompareTo(other.Sequence);
    }
}

internal sealed class DeterministicScheduler
{
    private readonly PriorityQueue<ScheduledEvent, SchedulerKey> queue = new();

    public void Enqueue(ScheduledEvent scheduledEvent) =>
        queue.Enqueue(scheduledEvent, GetKey(scheduledEvent));

    public bool TryPeek(out ScheduledEvent scheduledEvent) =>
        queue.TryPeek(out scheduledEvent, out _);

    public bool TryDequeue(out ScheduledEvent scheduledEvent) =>
        queue.TryDequeue(out scheduledEvent, out _);

    public ScheduledEvent[] SnapshotOrdered() =>
        queue.UnorderedItems
            .Select(static item => item.Element)
            .OrderBy(static item => item, ScheduledEventComparer.Instance)
            .ToArray();

    public void Restore(IEnumerable<ScheduledEvent> scheduledEvents)
    {
        ArgumentNullException.ThrowIfNull(scheduledEvents);

        queue.Clear();
        foreach (var scheduledEvent in scheduledEvents)
        {
            Enqueue(scheduledEvent);
        }
    }

    private static SchedulerKey GetKey(ScheduledEvent scheduledEvent) =>
        new(
            scheduledEvent.Timestamp,
            scheduledEvent.Microstep,
            scheduledEvent.Phase,
            scheduledEvent.TargetId,
            scheduledEvent.SourceId,
            scheduledEvent.Sequence);

    private sealed class ScheduledEventComparer : IComparer<ScheduledEvent>
    {
        public static ScheduledEventComparer Instance { get; } = new();

        public int Compare(ScheduledEvent x, ScheduledEvent y) =>
            GetKey(x).CompareTo(GetKey(y));
    }
}
