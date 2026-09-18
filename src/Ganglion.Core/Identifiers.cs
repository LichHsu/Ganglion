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

public readonly record struct SemanticInputBindingId(string Value) : IComparable<SemanticInputBindingId>
{
    public int CompareTo(SemanticInputBindingId other) => string.CompareOrdinal(Value, other.Value);
    public override string ToString() => Value;
}

public readonly record struct ActionBindingId(string Value) : IComparable<ActionBindingId>
{
    public int CompareTo(ActionBindingId other) => string.CompareOrdinal(Value, other.Value);
    public override string ToString() => Value;
}

public readonly record struct ActionIntentId(string Value) : IComparable<ActionIntentId>
{
    public int CompareTo(ActionIntentId other) => string.CompareOrdinal(Value, other.Value);
    public override string ToString() => Value;
}

public readonly record struct ResourceId(string Value) : IComparable<ResourceId>
{
    public int CompareTo(ResourceId other) => string.CompareOrdinal(Value, other.Value);
    public override string ToString() => Value;
}

public readonly record struct ActionExecutionId(string Value) : IComparable<ActionExecutionId>
{
    public int CompareTo(ActionExecutionId other) => string.CompareOrdinal(Value, other.Value);
    public override string ToString() => Value;
}

public readonly record struct ActionOutcomeId(string Value) : IComparable<ActionOutcomeId>
{
    public int CompareTo(ActionOutcomeId other) => string.CompareOrdinal(Value, other.Value);
    public override string ToString() => Value;
}
