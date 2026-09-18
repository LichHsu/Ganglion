using Ganglion.Core;

namespace Ganglion.Runtime;

public enum RuntimeTraceKind
{
    ExternalInput = 0,
    SynapticDelivery = 1,
    NeuronEvaluation = 2,
    TemporalWakeup = 3,
    SpikeEmission = 4,
    Fault = 5,
}

public readonly record struct RuntimeTraceRecord(
    ulong TraceIndex,
    RuntimeTraceKind Kind,
    NcsTime Timestamp,
    uint Microstep,
    ulong? EventSequence,
    NeuronId? SourceId,
    NeuronId? TargetId,
    decimal Value,
    ulong? CauseSequence,
    ulong CorrelationSequence,
    SynapseId? SynapseId,
    bool Fired,
    bool Ignored,
    string? Message);

public readonly record struct SpikeCausalityRecord(
    ulong SpikeSequence,
    NeuronId SourceId,
    NcsTime Timestamp,
    ulong CorrelationSequence,
    ulong[] CauseSequences);
