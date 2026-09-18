using Ganglion.Core;

namespace Ganglion.Runtime;

public readonly record struct NeuronStateSnapshot(
    NeuronId NeuronId,
    NeuronState State);

public readonly record struct PendingEventSnapshot(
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
    ulong Generation);

public readonly record struct NeuronProvenanceSnapshot(
    NeuronId NeuronId,
    ulong[] CauseSequences);

public sealed record RuntimeSnapshot(
    string FormatVersion,
    string SemanticVersion,
    NetworkVersion NetworkVersion,
    NcsTime CurrentTime,
    uint CurrentMicrostep,
    ulong NextSequence,
    ulong EventsProcessedAtCurrentTimestamp,
    bool HasProcessedEventAtCurrentTimestamp,
    RuntimeConfiguration Configuration,
    NeuronStateSnapshot[] NeuronStates,
    PendingEventSnapshot[] PendingEvents,
    NeuronProvenanceSnapshot[] Provenance,
    Spike[] KnownSpikes,
    SpikeCausalityRecord[] SpikeCausality,
    Spike[] GeneratedSpikes,
    NeuronEvaluationRecord[] Evaluations,
    RuntimeTraceRecord[] Trace,
    ulong NextTraceIndex);
