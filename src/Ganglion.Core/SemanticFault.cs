namespace Ganglion.Core;

public abstract record SemanticFault(
    string FaultType,
    NcsTime Timestamp,
    uint Microstep,
    NeuronId? NeuronId,
    ulong? SpikeSequence,
    ulong CorrelationSequence,
    NetworkVersion NetworkVersion,
    string Message);

public sealed record PropagationCycleFault(
    NcsTime Timestamp,
    uint Microstep,
    NeuronId? NeuronId,
    ulong? SpikeSequence,
    ulong CorrelationSequence,
    NetworkVersion NetworkVersion,
    string Message)
    : SemanticFault(
        nameof(PropagationCycleFault),
        Timestamp,
        Microstep,
        NeuronId,
        SpikeSequence,
        CorrelationSequence,
        NetworkVersion,
        Message);
