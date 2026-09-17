namespace Ganglion.Core;

public enum ResetPolicy
{
    ResetToZero = 0,
}

public sealed record NeuronDefinition(
    NeuronId Id,
    decimal Threshold,
    NcsTime RefractoryDuration,
    ResetPolicy ResetPolicy = ResetPolicy.ResetToZero)
{
    public NeuronDefinition(NeuronId id, decimal threshold)
        : this(id, threshold, NcsTime.Zero, ResetPolicy.ResetToZero)
    {
    }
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
    NcsTime LastEvaluatedAt)
{
    public static NeuronState Initial => new(0m, NcsTime.Zero, NcsTime.Zero);
}
