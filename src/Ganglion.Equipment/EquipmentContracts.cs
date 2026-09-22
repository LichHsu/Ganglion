namespace Ganglion.Equipment;

public enum ObservationSemantics
{
    Edge = 0,
    Level = 1,
}

public sealed record EquipmentRole(
    EquipmentRoleId Id);

public sealed record Observation(
    ObservationId Id,
    EquipmentRoleId RoleId,
    ObservationSemantics Semantics);

public sealed record Condition(
    ConditionId Id,
    ObservationId SourceObservationId);

public sealed record Operation(
    OperationId Id,
    EquipmentRoleId TargetRoleId,
    string IntentType,
    string Resource,
    string Payload,
    int Priority);

public enum EquipmentSubjectKind
{
    Equipment = 0,
    Role = 1,
    Observation = 2,
    Condition = 3,
    Operation = 4,
}

public readonly record struct EquipmentSubjectRef(
    EquipmentSubjectKind Kind,
    string Value)
    : IComparable<EquipmentSubjectRef>
{
    public static EquipmentSubjectRef ForEquipment(
        string name) =>
        Create(
            EquipmentSubjectKind.Equipment,
            name,
            nameof(name));

    public static EquipmentSubjectRef From(
        EquipmentRoleId id) =>
        Create(
            EquipmentSubjectKind.Role,
            id.Value,
            nameof(id));

    public static EquipmentSubjectRef From(
        ObservationId id) =>
        Create(
            EquipmentSubjectKind.Observation,
            id.Value,
            nameof(id));

    public static EquipmentSubjectRef From(
        ConditionId id) =>
        Create(
            EquipmentSubjectKind.Condition,
            id.Value,
            nameof(id));

    public static EquipmentSubjectRef From(
        OperationId id) =>
        Create(
            EquipmentSubjectKind.Operation,
            id.Value,
            nameof(id));

    public int CompareTo(
        EquipmentSubjectRef other)
    {
        var kindComparison =
            Kind.CompareTo(other.Kind);

        return kindComparison != 0
            ? kindComparison
            : string.CompareOrdinal(
                Value,
                other.Value);
    }

    public override string ToString() =>
        $"{Kind}:{Value}";

    private static EquipmentSubjectRef Create(
        EquipmentSubjectKind kind,
        string value,
        string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException(
                "Equipment subject ID must be non-empty.",
                parameterName);
        }

        return new EquipmentSubjectRef(
            kind,
            value);
    }
}

public enum EquipmentRelationKind
{
    Contains = 0,
    Observes = 1,
    DerivesFrom = 2,
    Requires = 3,
    Targets = 4,
    Composes = 5,
}

public sealed record EquipmentRelation(
    EquipmentSubjectRef Source,
    EquipmentRelationKind Kind,
    EquipmentSubjectRef Target);

public sealed class EquipmentDefinition
{
    public EquipmentDefinition(
        string name,
        IEnumerable<EquipmentRole> roles,
        IEnumerable<Observation> observations,
        IEnumerable<Condition> conditions,
        IEnumerable<Operation> operations,
        IEnumerable<EquipmentRelation> relations)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException(
                "Equipment definition name must be non-empty.",
                nameof(name));
        }

        ArgumentNullException.ThrowIfNull(roles);
        ArgumentNullException.ThrowIfNull(observations);
        ArgumentNullException.ThrowIfNull(conditions);
        ArgumentNullException.ThrowIfNull(operations);
        ArgumentNullException.ThrowIfNull(relations);

        Name = name;
        Roles = Array.AsReadOnly(roles.ToArray());
        Observations = Array.AsReadOnly(observations.ToArray());
        Conditions = Array.AsReadOnly(conditions.ToArray());
        Operations = Array.AsReadOnly(operations.ToArray());
        Relations = Array.AsReadOnly(relations.ToArray());
    }

    public string Name { get; }
    public IReadOnlyList<EquipmentRole> Roles { get; }
    public IReadOnlyList<Observation> Observations { get; }
    public IReadOnlyList<Condition> Conditions { get; }
    public IReadOnlyList<Operation> Operations { get; }
    public IReadOnlyList<EquipmentRelation> Relations { get; }
}
