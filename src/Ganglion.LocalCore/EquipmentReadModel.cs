using System.Text.Json;
using System.Text.Json.Serialization;

namespace Ganglion.LocalCore;

public static class GanglionEquipmentReadModelContract
{
    public const int SchemaVersion = 1;
}

public enum GanglionLocalReadConnectionState
{
    Owner = 0,
    Connected = 1,
    Stale = 2,
    Disconnected = 3,
}

public enum GanglionEquipmentEvidenceState
{
    Unavailable = 0,
    Current = 1,
    Historical = 2,
    Stale = 3,
}

public enum GanglionReadObservationSemantics
{
    Edge = 0,
    Level = 1,
}

public enum GanglionReadObservationQuality
{
    Good = 0,
    Unknown = 1,
    Bad = 2,
}

public sealed record GanglionEquipmentReadModel(
    GanglionLocalReadConnectionState ConnectionState,
    bool IsStale,
    GanglionEquipmentDescription? Description);

public sealed record GanglionEquipmentDescription(
    int SchemaVersion,
    bool Available,
    string? ArtifactVersion,
    string? EquipmentDefinitionVersion,
    GanglionEquipmentReadDefinition? Equipment,
    GanglionHostReadStatus Host,
    GanglionSafetyReadStatus Safety,
    GanglionRecentOperationReadModel? RecentOperation,
    GanglionRecentOutcomeReadModel? RecentOutcome);

public sealed record GanglionEquipmentReadDefinition(
    string Name,
    IReadOnlyList<GanglionEquipmentRoleReadModel> Roles,
    IReadOnlyList<GanglionObservationReadModel> Observations,
    IReadOnlyList<GanglionConditionReadModel> Conditions,
    IReadOnlyList<GanglionOperationReadModel> Operations);

public sealed record GanglionEquipmentRoleReadModel(
    string Id);

public sealed record GanglionObservationReadModel(
    string Id,
    string RoleId,
    GanglionReadObservationSemantics Semantics,
    GanglionEquipmentEvidenceState EvidenceState,
    bool? Value,
    GanglionReadObservationQuality? Quality,
    long? LogicalTimestampNanoseconds,
    ulong? ConnectionGeneration,
    ulong? CorrelationSequence);

public sealed record GanglionConditionReadModel(
    string Id,
    string SourceObservationId,
    GanglionEquipmentEvidenceState EvidenceState,
    bool? Value,
    GanglionReadObservationQuality? Quality);

public sealed record GanglionOperationReadModel(
    string Id,
    string RoleId,
    string IntentType,
    string Resource,
    string Payload,
    int Priority);

public sealed record GanglionHostReadStatus(
    string State,
    string? ControlState,
    string? HardwareState,
    long? LogicalTimeNanoseconds,
    int PendingExecutionCount,
    string? FaultKind,
    string LogRootHash);

public sealed record GanglionSafetyReadStatus(
    string? ContextVersion,
    long? ObservedAtNanoseconds,
    long? ValidUntilNanoseconds,
    string? OperatingMode,
    IReadOnlyDictionary<string, bool> Facts);

public sealed record GanglionRecentOperationReadModel(
    string OperationId,
    string OperationInvocationId,
    long LogicalTimestampNanoseconds,
    ulong? CorrelationSequence);

public sealed record GanglionRecentOutcomeReadModel(
    string ExecutionId,
    string IntentId,
    string Status,
    long LogicalTimestampNanoseconds,
    ulong? CorrelationSequence);

internal static class GanglionEquipmentReadModelJson
{
    private static readonly JsonSerializerOptions Options =
        CreateOptions();

    public static string Serialize(
        GanglionEquipmentDescription description)
    {
        ArgumentNullException.ThrowIfNull(
            description);

        return JsonSerializer.Serialize(
            description,
            Options);
    }

    public static GanglionEquipmentDescription Deserialize(
        string json)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(
            json);

        try
        {
            var result =
                JsonSerializer.Deserialize<GanglionEquipmentDescription>(
                    json,
                    Options)
                ?? throw new InvalidDataException(
                    "Equipment description deserialized to null.");

            if (result.SchemaVersion !=
                GanglionEquipmentReadModelContract.SchemaVersion)
            {
                throw new InvalidDataException(
                    $"Unsupported Equipment read-model schema '{result.SchemaVersion}'.");
            }

            var canonical =
                Serialize(
                    result);

            if (!string.Equals(
                    json,
                    canonical,
                    StringComparison.Ordinal))
            {
                throw new InvalidDataException(
                    "Equipment description JSON is not canonical.");
            }

            return result;
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException(
                "Equipment description must be valid canonical read-model JSON.",
                exception);
        }
    }

    private static JsonSerializerOptions CreateOptions()
    {
        var options =
            new JsonSerializerOptions
            {
                PropertyNamingPolicy =
                    JsonNamingPolicy.CamelCase,
                PropertyNameCaseInsensitive =
                    false,
                UnmappedMemberHandling =
                    JsonUnmappedMemberHandling.Disallow,
                WriteIndented =
                    false,
            };

        options.Converters.Add(
            new JsonStringEnumConverter());

        return options;
    }
}
