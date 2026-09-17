namespace Ganglion.Core;

public readonly record struct NetworkVersion(string Value) : IComparable<NetworkVersion>
{
    public int CompareTo(NetworkVersion other) => string.CompareOrdinal(Value, other.Value);
    public override string ToString() => Value;
}

public readonly record struct NeuronId(string Value) : IComparable<NeuronId>
{
    public int CompareTo(NeuronId other) => string.CompareOrdinal(Value, other.Value);
    public override string ToString() => Value;
}

public readonly record struct SynapseId(string Value) : IComparable<SynapseId>
{
    public int CompareTo(SynapseId other) => string.CompareOrdinal(Value, other.Value);
    public override string ToString() => Value;
}
