using System.Text.Json;
using System.Text.Json.Serialization;

namespace Ganglion.Cli;

public sealed record EquipmentPilotSeedDocument(
    int SchemaVersion,
    EquipmentPilotSeedEquipment Equipment,
    IReadOnlyList<EquipmentPilotSeedVirtualSignal> VirtualSignals,
    EquipmentPilotSeedSafety Safety,
    EquipmentPilotSeedLocalHost LocalHost,
    EquipmentPilotSeedAnalysis Analysis);

public sealed record EquipmentPilotSeedEquipment(
    string Name,
    IReadOnlyList<EquipmentPilotSeedRole> Roles,
    IReadOnlyList<EquipmentPilotSeedObservation> Observations,
    IReadOnlyList<EquipmentPilotSeedCondition> Conditions,
    IReadOnlyList<EquipmentPilotSeedOperation> Operations);

public sealed record EquipmentPilotSeedRole(
    string Id);

public sealed record EquipmentPilotSeedObservation(
    string Id,
    string RoleId,
    string Mode);

public sealed record EquipmentPilotSeedCondition(
    string Id,
    string SourceObservationId);

public sealed record EquipmentPilotSeedOperation(
    string Id,
    string RoleId,
    string IntentType,
    string Resource,
    string Payload,
    int Priority);

public sealed record EquipmentPilotSeedVirtualSignal(
    string ObservationId,
    string SignalId,
    bool InitialValue,
    string InitialQuality,
    ulong? InitialCorrelationSequence);

public sealed record EquipmentPilotSeedSafety(
    string PolicyVersion,
    IReadOnlyList<string> RequiredTrueFacts,
    string ContextVersion,
    long ObservedAtNanoseconds,
    long ValidUntilNanoseconds,
    string OperatingMode,
    IReadOnlyDictionary<string, bool> Facts);

public sealed record EquipmentPilotSeedLocalHost(
    ulong ConnectionGeneration,
    long InitialLogicalTimeNanoseconds,
    int MaxTimestampStepsPerRun,
    string ControlPipeName);

public sealed record EquipmentPilotSeedAnalysis(
    int SourceVersion,
    string ProfileId,
    IReadOnlyList<JsonElement> Rules);

public static class EquipmentPilotSeedSerializer
{
    public const int SchemaVersion = 1;
    public const int AnalysisSourceVersion = 1;

    private static readonly JsonSerializerOptions Options =
        new()
        {
            PropertyNamingPolicy =
                JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = false,
            UnmappedMemberHandling =
                JsonUnmappedMemberHandling.Disallow,
            WriteIndented = true,
        };

    public static EquipmentPilotSeedDocument CreateTemplate(
        string equipmentName)
    {
        if (!IsAuthoringIdentifier(
                equipmentName))
        {
            throw new ArgumentException(
                "Equipment name must be a valid Ganglion identifier.",
                nameof(equipmentName));
        }

        var prefix =
            equipmentName.ToLowerInvariant();

        return new EquipmentPilotSeedDocument(
            SchemaVersion,
            new EquipmentPilotSeedEquipment(
                equipmentName,
                [],
                [],
                [],
                []),
            [],
            new EquipmentPilotSeedSafety(
                $"{prefix}-safety-1",
                [],
                $"{prefix}-context-1",
                0,
                long.MaxValue,
                "Simulation",
                new SortedDictionary<string, bool>(
                    StringComparer.Ordinal)),
            new EquipmentPilotSeedLocalHost(
                1,
                0,
                4096,
                "ganglion-local"),
            new EquipmentPilotSeedAnalysis(
                AnalysisSourceVersion,
                $"{equipmentName}.acceptance",
                []));
    }

    public static EquipmentPilotSeedDocument Deserialize(
        string json)
    {
        ArgumentNullException.ThrowIfNull(json);

        EquipmentPilotSeedDocument seed;

        try
        {
            seed =
                JsonSerializer.Deserialize<EquipmentPilotSeedDocument>(
                    json,
                    Options)
                ?? throw new InvalidDataException(
                    "Equipment Pilot Seed deserialized to null.");
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException(
                "Equipment Pilot Seed must be valid strict Seed v1 JSON.",
                exception);
        }

        Validate(seed);
        return Normalize(seed);
    }

    public static string Serialize(
        EquipmentPilotSeedDocument seed)
    {
        ArgumentNullException.ThrowIfNull(seed);

        Validate(seed);

        var normalized =
            Normalize(seed);

        return JsonSerializer.Serialize(
                   normalized,
                   Options)
               .Replace(
                   "\r\n",
                   "\n",
                   StringComparison.Ordinal) +
               "\n";
    }

    public static void Validate(
        EquipmentPilotSeedDocument seed)
    {
        ArgumentNullException.ThrowIfNull(seed);

        if (seed.SchemaVersion !=
            SchemaVersion)
        {
            Invalid(
                $"Unsupported Equipment Pilot Seed schemaVersion '{seed.SchemaVersion}'.");
        }

        var equipment =
            seed.Equipment ??
            throw new InvalidDataException(
                "Seed equipment is required.");

        if (!IsAuthoringIdentifier(
                equipment.Name))
        {
            Invalid(
                "equipment.name must be a valid Ganglion identifier.");
        }

        RequireCollection(
            equipment.Roles,
            "equipment.roles");
        RequireCollection(
            equipment.Observations,
            "equipment.observations");
        RequireCollection(
            equipment.Conditions,
            "equipment.conditions");
        RequireCollection(
            equipment.Operations,
            "equipment.operations");

        var roleIds =
            ValidateIds(
                equipment.Roles,
                static role => role.Id,
                equipment.Name,
                "equipment.roles");

        var observationIds =
            ValidateIds(
                equipment.Observations,
                static observation => observation.Id,
                equipment.Name,
                "equipment.observations");

        ValidateIds(
            equipment.Conditions,
            static condition => condition.Id,
            equipment.Name,
            "equipment.conditions");

        ValidateIds(
            equipment.Operations,
            static operation => operation.Id,
            equipment.Name,
            "equipment.operations");

        foreach (var observation in
                 equipment.Observations)
        {
            RequireReference(
                observation.RoleId,
                roleIds,
                "equipment.observations[].roleId");

            if (observation.Mode is not
                ("level" or "edge"))
            {
                Invalid(
                    "equipment.observations[].mode must be 'level' or 'edge'.");
            }
        }

        foreach (var condition in
                 equipment.Conditions)
        {
            RequireReference(
                condition.SourceObservationId,
                observationIds,
                "equipment.conditions[].sourceObservationId");
        }

        foreach (var operation in
                 equipment.Operations)
        {
            RequireReference(
                operation.RoleId,
                roleIds,
                "equipment.operations[].roleId");
            RequireNonEmpty(
                operation.IntentType,
                "equipment.operations[].intentType");
            RequireNonEmpty(
                operation.Resource,
                "equipment.operations[].resource");

            if (operation.Payload is null)
            {
                Invalid(
                    "equipment.operations[].payload is required.");
            }
        }

        RequireCollection(
            seed.VirtualSignals,
            "virtualSignals");

        var virtualObservationIds =
            new HashSet<string>(
                StringComparer.Ordinal);
        var signalIds =
            new HashSet<string>(
                StringComparer.Ordinal);

        foreach (var signal in
                 seed.VirtualSignals)
        {
            RequireReference(
                signal.ObservationId,
                observationIds,
                "virtualSignals[].observationId");
            RequireNonEmpty(
                signal.SignalId,
                "virtualSignals[].signalId");

            if (!virtualObservationIds.Add(
                    signal.ObservationId))
            {
                Invalid(
                    $"virtualSignals contains duplicate observationId '{signal.ObservationId}'.");
            }

            if (!signalIds.Add(
                    signal.SignalId))
            {
                Invalid(
                    $"virtualSignals contains duplicate signalId '{signal.SignalId}'.");
            }

            if (signal.InitialQuality is not
                ("Good" or "Unknown" or "Bad"))
            {
                Invalid(
                    "virtualSignals[].initialQuality must be 'Good', 'Unknown', or 'Bad'.");
            }
        }

        var safety =
            seed.Safety ??
            throw new InvalidDataException(
                "Seed safety is required.");

        RequireNonEmpty(
            safety.PolicyVersion,
            "safety.policyVersion");
        RequireCollection(
            safety.RequiredTrueFacts,
            "safety.requiredTrueFacts");
        RequireNonEmpty(
            safety.ContextVersion,
            "safety.contextVersion");
        RequireNonEmpty(
            safety.OperatingMode,
            "safety.operatingMode");

        if (safety.ValidUntilNanoseconds <
            safety.ObservedAtNanoseconds)
        {
            Invalid(
                "safety.validUntilNanoseconds must be greater than or equal to safety.observedAtNanoseconds.");
        }

        var requiredFacts =
            new HashSet<string>(
                StringComparer.Ordinal);

        foreach (var fact in
                 safety.RequiredTrueFacts)
        {
            RequireNonEmpty(
                fact,
                "safety.requiredTrueFacts[]");

            if (!requiredFacts.Add(fact))
            {
                Invalid(
                    $"safety.requiredTrueFacts contains duplicate fact '{fact}'.");
            }
        }

        var safetyFacts =
            safety.Facts ??
            throw new InvalidDataException(
                "safety.facts is required.");

        foreach (var fact in
                 safetyFacts.Keys)
        {
            RequireNonEmpty(
                fact,
                "safety.facts property name");
        }

        var localHost =
            seed.LocalHost ??
            throw new InvalidDataException(
                "Seed localHost is required.");

        if (localHost.ConnectionGeneration == 0)
        {
            Invalid(
                "localHost.connectionGeneration must be non-zero.");
        }

        if (localHost.MaxTimestampStepsPerRun <= 0)
        {
            Invalid(
                "localHost.maxTimestampStepsPerRun must be greater than zero.");
        }

        RequireNonEmpty(
            localHost.ControlPipeName,
            "localHost.controlPipeName");

        var analysis =
            seed.Analysis ??
            throw new InvalidDataException(
                "Seed analysis is required.");

        if (analysis.SourceVersion !=
            AnalysisSourceVersion)
        {
            Invalid(
                $"Unsupported analysis.sourceVersion '{analysis.SourceVersion}'.");
        }

        RequireNonEmpty(
            analysis.ProfileId,
            "analysis.profileId");
        RequireCollection(
            analysis.Rules,
            "analysis.rules");

        foreach (var rule in
                 analysis.Rules)
        {
            if (rule.ValueKind !=
                JsonValueKind.Object)
            {
                Invalid(
                    "analysis.rules[] must be an M19 Analysis Source v1 rule object.");
            }
        }
    }

    private static EquipmentPilotSeedDocument Normalize(
        EquipmentPilotSeedDocument seed) =>
        seed with
        {
            Equipment =
                seed.Equipment with
                {
                    Roles =
                        seed.Equipment.Roles
                            .OrderBy(
                                static item =>
                                    item.Id,
                                StringComparer.Ordinal)
                            .ToArray(),
                    Observations =
                        seed.Equipment.Observations
                            .OrderBy(
                                static item =>
                                    item.Id,
                                StringComparer.Ordinal)
                            .ToArray(),
                    Conditions =
                        seed.Equipment.Conditions
                            .OrderBy(
                                static item =>
                                    item.Id,
                                StringComparer.Ordinal)
                            .ToArray(),
                    Operations =
                        seed.Equipment.Operations
                            .OrderBy(
                                static item =>
                                    item.Id,
                                StringComparer.Ordinal)
                            .ToArray(),
                },
            VirtualSignals =
                seed.VirtualSignals
                    .OrderBy(
                        static item =>
                            item.ObservationId,
                        StringComparer.Ordinal)
                    .ThenBy(
                        static item =>
                            item.SignalId,
                        StringComparer.Ordinal)
                    .ToArray(),
            Safety =
                seed.Safety with
                {
                    RequiredTrueFacts =
                        seed.Safety.RequiredTrueFacts
                            .OrderBy(
                                static item => item,
                                StringComparer.Ordinal)
                            .ToArray(),
                    Facts =
                        NormalizeFacts(
                            seed.Safety.Facts),
                },
        };

    private static IReadOnlyDictionary<string, bool> NormalizeFacts(
        IReadOnlyDictionary<string, bool> facts)
    {
        var normalized =
            new SortedDictionary<string, bool>(
                StringComparer.Ordinal);

        foreach (var pair in facts)
        {
            normalized.Add(
                pair.Key,
                pair.Value);
        }

        return normalized;
    }

    private static HashSet<string> ValidateIds<T>(
        IReadOnlyList<T> values,
        Func<T, string> selector,
        string equipmentName,
        string path)
    {
        var result =
            new HashSet<string>(
                StringComparer.Ordinal);

        foreach (var value in values)
        {
            var id =
                selector(value);

            ValidateCanonicalId(
                id,
                equipmentName,
                $"{path}[].id");

            if (!result.Add(id))
            {
                Invalid(
                    $"{path} contains duplicate id '{id}'.");
            }
        }

        return result;
    }

    private static void ValidateCanonicalId(
        string id,
        string equipmentName,
        string path)
    {
        RequireNonEmpty(
            id,
            path);

        var prefix =
            equipmentName + "::";

        if (!id.StartsWith(
                prefix,
                StringComparison.Ordinal))
        {
            Invalid(
                $"{path} must use canonical Equipment subject form '{equipmentName}::<id>'.");
        }

        var localName =
            id[prefix.Length..];

        if (!IsAuthoringIdentifier(
                localName))
        {
            Invalid(
                $"{path} contains an invalid local Equipment identifier.");
        }
    }

    private static void RequireReference(
        string value,
        IReadOnlySet<string> known,
        string path)
    {
        RequireNonEmpty(
            value,
            path);

        if (!known.Contains(value))
        {
            Invalid(
                $"{path} references unknown canonical Equipment subject '{value}'.");
        }
    }

    private static void RequireCollection<T>(
        IReadOnlyList<T>? values,
        string path)
    {
        if (values is null)
        {
            Invalid(
                $"{path} is required.");
        }
    }

    private static void RequireNonEmpty(
        string? value,
        string path)
    {
        if (string.IsNullOrWhiteSpace(
                value))
        {
            Invalid(
                $"{path} must be non-empty.");
        }
    }

    private static bool IsAuthoringIdentifier(
        string? value)
    {
        if (string.IsNullOrEmpty(
                value) ||
            !IsIdentifierStart(
                value[0]))
        {
            return false;
        }

        for (var index = 1;
             index < value.Length;
             index++)
        {
            if (!IsIdentifierPart(
                    value[index]))
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsIdentifierStart(
        char ch) =>
        ch == '_' ||
        (ch <= 127 &&
         char.IsLetter(ch));

    private static bool IsIdentifierPart(
        char ch) =>
        ch == '_' ||
        (ch <= 127 &&
         char.IsLetterOrDigit(ch));

    private static void Invalid(
        string message) =>
        throw new InvalidDataException(
            message);
}
