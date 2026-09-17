using Ganglion.Core;

namespace Ganglion.Runtime;

public readonly record struct NeuronEvaluationRecord(
    NeuronId NeuronId,
    NcsTime Timestamp,
    uint Microstep,
    decimal PotentialBefore,
    decimal InputSum,
    decimal PotentialAfterIntegration,
    bool Fired,
    bool IgnoredByRefractory,
    ulong? CauseSequence,
    ulong CorrelationSequence,
    NeuronKind NeuronKind,
    bool IgnoredAsStaleTemporalWakeup = false);
