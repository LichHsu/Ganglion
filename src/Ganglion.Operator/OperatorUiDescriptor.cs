using System.Text.Json;
using System.Text.Json.Serialization;

namespace Ganglion.Operator;

public static class OperatorUiDescriptorContract
{
    public const int SchemaVersion = 1;
}

public sealed record OperatorUiDescriptor(
    int SchemaVersion,
    string ArtifactVersion,
    string EquipmentDefinitionVersion,
    OperatorUiEquipment Equipment);

public sealed record OperatorUiEquipment(
    string Name,
    IReadOnlyList<OperatorUiRole> Roles,
    IReadOnlyList<OperatorUiObservation> Observations,
    IReadOnlyList<OperatorUiCondition> Conditions,
    IReadOnlyList<OperatorUiOperation> Operations);

public sealed record OperatorUiRole(
    string Id);

public sealed record OperatorUiObservation(
    string Id,
    string RoleId,
    string Semantics);

public sealed record OperatorUiCondition(
    string Id,
    string SourceObservationId);

public sealed record OperatorUiOperation(
    string Id,
    string RoleId,
    string IntentType,
    string Resource,
    string Payload,
    int Priority);

public static class OperatorUiDescriptorLoader
{
    private static readonly JsonSerializerOptions Options =
        new()
        {
            PropertyNamingPolicy =
                JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = false,
            UnmappedMemberHandling =
                JsonUnmappedMemberHandling.Disallow,
        };

    public static OperatorUiDescriptor Load(
        string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(
            path);

        return Deserialize(
            File.ReadAllText(
                path));
    }

    public static OperatorUiDescriptor Deserialize(
        string json)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(
            json);

        OperatorUiDescriptor descriptor;

        try
        {
            descriptor =
                JsonSerializer.Deserialize<OperatorUiDescriptor>(
                    json,
                    Options)
                ?? throw new InvalidDataException(
                    "Operator UI descriptor deserialized to null.");
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException(
                "Operator UI descriptor must be valid schema-1 JSON.",
                exception);
        }

        Validate(
            descriptor);

        return descriptor;
    }

    private static void Validate(
        OperatorUiDescriptor descriptor)
    {
        if (descriptor.SchemaVersion !=
            OperatorUiDescriptorContract.SchemaVersion)
        {
            throw new InvalidDataException(
                $"Unsupported operator UI schema '{descriptor.SchemaVersion}'.");
        }

        Require(
            descriptor.ArtifactVersion,
            "artifactVersion");

        Require(
            descriptor.EquipmentDefinitionVersion,
            "equipmentDefinitionVersion");

        ArgumentNullException.ThrowIfNull(
            descriptor.Equipment);

        Require(
            descriptor.Equipment.Name,
            "equipment.name");

        ValidateUnique(
            descriptor.Equipment.Roles
                .Select(
                    static item => item.Id),
            "role");

        ValidateUnique(
            descriptor.Equipment.Observations
                .Select(
                    static item => item.Id),
            "observation");

        ValidateUnique(
            descriptor.Equipment.Conditions
                .Select(
                    static item => item.Id),
            "condition");

        ValidateUnique(
            descriptor.Equipment.Operations
                .Select(
                    static item => item.Id),
            "operation");

        var roles =
            descriptor.Equipment.Roles
                .Select(
                    static item => item.Id)
                .ToHashSet(
                    StringComparer.Ordinal);

        var observations =
            descriptor.Equipment.Observations
                .Select(
                    static item => item.Id)
                .ToHashSet(
                    StringComparer.Ordinal);

        foreach (var role in
                 descriptor.Equipment.Roles)
        {
            Require(
                role.Id,
                "role.id");
        }

        foreach (var observation in
                 descriptor.Equipment.Observations)
        {
            Require(
                observation.Id,
                "observation.id");
            Require(
                observation.RoleId,
                "observation.roleId");
            Require(
                observation.Semantics,
                "observation.semantics");

            if (!roles.Contains(
                    observation.RoleId))
            {
                throw new InvalidDataException(
                    $"Operator UI observation '{observation.Id}' references unknown role '{observation.RoleId}'.");
            }

            if (!string.Equals(
                    observation.Semantics,
                    "Level",
                    StringComparison.Ordinal) &&
                !string.Equals(
                    observation.Semantics,
                    "Edge",
                    StringComparison.Ordinal))
            {
                throw new InvalidDataException(
                    $"Operator UI observation '{observation.Id}' has unsupported semantics '{observation.Semantics}'.");
            }
        }

        foreach (var condition in
                 descriptor.Equipment.Conditions)
        {
            Require(
                condition.Id,
                "condition.id");
            Require(
                condition.SourceObservationId,
                "condition.sourceObservationId");

            if (!observations.Contains(
                    condition.SourceObservationId))
            {
                throw new InvalidDataException(
                    $"Operator UI condition '{condition.Id}' references unknown observation '{condition.SourceObservationId}'.");
            }
        }

        foreach (var operation in
                 descriptor.Equipment.Operations)
        {
            Require(
                operation.Id,
                "operation.id");
            Require(
                operation.RoleId,
                "operation.roleId");
            Require(
                operation.IntentType,
                "operation.intentType");
            Require(
                operation.Resource,
                "operation.resource");
            Require(
                operation.Payload,
                "operation.payload");

            if (!roles.Contains(
                    operation.RoleId))
            {
                throw new InvalidDataException(
                    $"Operator UI operation '{operation.Id}' references unknown role '{operation.RoleId}'.");
            }
        }
    }

    private static void ValidateUnique(
        IEnumerable<string> values,
        string kind)
    {
        var seen =
            new HashSet<string>(
                StringComparer.Ordinal);

        foreach (var value in values)
        {
            Require(
                value,
                $"{kind}.id");

            if (!seen.Add(
                    value))
            {
                throw new InvalidDataException(
                    $"Duplicate operator UI {kind} '{value}'.");
            }
        }
    }

    private static void Require(
        string value,
        string name)
    {
        if (string.IsNullOrWhiteSpace(
                value))
        {
            throw new InvalidDataException(
                $"Operator UI descriptor '{name}' must be non-empty.");
        }
    }
}
