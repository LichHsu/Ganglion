namespace Ganglion.Core;

public enum ResetPolicy
{
    ResetToZero = 0,
}

public enum NeuronKind
{
    Accumulator = 0,
    ResettableTimeout = 1,
    SetResetLatch = 2,
}

public sealed record NeuronDefinition(
    NeuronId Id,
    decimal Threshold,
    NcsTime RefractoryDuration,
    ResetPolicy ResetPolicy = ResetPolicy.ResetToZero,
    NeuronKind Kind = NeuronKind.Accumulator,
    NcsTime TemporalDuration = default)
{
    public NeuronDefinition(NeuronId id, decimal threshold)
        : this(id, threshold, NcsTime.Zero, ResetPolicy.ResetToZero, NeuronKind.Accumulator, NcsTime.Zero)
    {
    }

    public static NeuronDefinition ResettableTimeout(NeuronId id, NcsTime duration) =>
        new(id, 1m, NcsTime.Zero, ResetPolicy.ResetToZero, NeuronKind.ResettableTimeout, duration);

    public static NeuronDefinition SetResetLatch(NeuronId id) =>
        new(id, 1m, NcsTime.Zero, ResetPolicy.ResetToZero, NeuronKind.SetResetLatch, NcsTime.Zero);
}

public sealed record SynapseDefinition(
    SynapseId Id,
    NeuronId SourceNeuronId,
    NeuronId TargetNeuronId,
    decimal Weight,
    NcsTime Delay,
    bool Enabled = true);

public readonly record struct NeuronState(
    decimal Potential,
    NcsTime RefractoryUntil,
    NcsTime LastEvaluatedAt,
    ulong Generation = 0)
{
    public static NeuronState Initial => new(0m, NcsTime.Zero, NcsTime.Zero, 0);
}
