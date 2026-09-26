using System.Globalization;

namespace Ganglion.Equipment;

public readonly record struct EquipmentDefinitionVersion(string Value)
    : IComparable<EquipmentDefinitionVersion>
{
    public int CompareTo(EquipmentDefinitionVersion other) =>
        string.CompareOrdinal(Value, other.Value);

    public override string ToString() => Value;
}

public readonly record struct EquipmentRoleId(string Value)
    : IComparable<EquipmentRoleId>
{
    public int CompareTo(EquipmentRoleId other) =>
        string.CompareOrdinal(Value, other.Value);

    public override string ToString() => Value;
}

public readonly record struct ObservationId(string Value)
    : IComparable<ObservationId>
{
    public int CompareTo(ObservationId other) =>
        string.CompareOrdinal(Value, other.Value);

    public override string ToString() => Value;
}

public readonly record struct ConditionId(string Value)
    : IComparable<ConditionId>
{
    public int CompareTo(ConditionId other) =>
        string.CompareOrdinal(Value, other.Value);

    public override string ToString() => Value;
}

public readonly record struct OperationId(string Value)
    : IComparable<OperationId>
{
    public int CompareTo(OperationId other) =>
        string.CompareOrdinal(Value, other.Value);

    public override string ToString() => Value;
}

public readonly record struct OperationInvocationId(string Value)
    : IComparable<OperationInvocationId>
{
    public static OperationInvocationId FromRootSpike(
        OperationId operationId,
        ulong rootSpikeSequence)
    {
        if (string.IsNullOrWhiteSpace(operationId.Value))
        {
            throw new ArgumentException(
                "Operation ID must be non-empty.",
                nameof(operationId));
        }

        if (rootSpikeSequence == 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(rootSpikeSequence),
                "Root spike sequence must be greater than zero.");
        }

        return new OperationInvocationId(
            $"{operationId.Value}@{rootSpikeSequence.ToString("D20", CultureInfo.InvariantCulture)}");
    }

    public int CompareTo(OperationInvocationId other) =>
        string.CompareOrdinal(Value, other.Value);

    public override string ToString() => Value;
}


public readonly record struct ProcedureDefinitionId(string Value)
    : IComparable<ProcedureDefinitionId>
{
    public int CompareTo(ProcedureDefinitionId other) =>
        string.CompareOrdinal(Value, other.Value);

    public override string ToString() => Value;
}

public readonly record struct ProcedureInstanceId(string Value)
    : IComparable<ProcedureInstanceId>
{
    public static ProcedureInstanceId FromActivation(
        ProcedureDefinitionId procedureId,
        ulong activationSequence)
    {
        if (string.IsNullOrWhiteSpace(procedureId.Value))
        {
            throw new ArgumentException(
                "Procedure definition ID must be non-empty.",
                nameof(procedureId));
        }

        if (activationSequence == 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(activationSequence),
                "Activation sequence must be greater than zero.");
        }

        return new ProcedureInstanceId(
            $"{procedureId.Value}@{activationSequence.ToString("D20", CultureInfo.InvariantCulture)}");
    }

    public int CompareTo(ProcedureInstanceId other) =>
        string.CompareOrdinal(Value, other.Value);

    public override string ToString() => Value;
}
