namespace Ganglion.Core;

public readonly record struct Spike(
    ulong Sequence,
    NeuronId SourceId,
    NcsTime Timestamp,
    uint Microstep,
    decimal Strength,
    ulong? CauseSequence,
    ulong CorrelationSequence);
