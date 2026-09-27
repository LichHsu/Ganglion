namespace Ganglion.Analysis;

public static class CapabilityUsageVersions
{
    public const int CatalogVersion = 1;
    public const int ReportContractVersion = 1;
}

public enum CapabilityInputKind
{
    AuthoringV1 = 0,
    EquipmentV2 = 1,
    ProjectV1 = 2,
}

public enum CapabilityEvidenceDomain
{
    AuthoringDeclaration = 0,
    ProcedureStep = 1,
    ProjectConfiguration = 2,
    ProjectAnalysisRule = 3,
}

public enum CapabilityApplicability
{
    Applicable = 0,
    NotApplicable = 1,
}

public enum CapabilityEvidenceAvailability
{
    Complete = 0,
    Unavailable = 1,
}

public enum CapabilityUsageState
{
    Used = 0,
    NotUsed = 1,
    Undetermined = 2,
}

public enum CapabilityEntityKind
{
    Module = 0,
    AuthoringSymbol = 1,
    Equipment = 2,
    Role = 3,
    Observation = 4,
    Condition = 5,
    Operation = 6,
    Procedure = 7,
    DeploymentObservationBinding = 8,
    AnalysisRule = 9,
    Network = 10,
}

public enum CapabilityRelationshipKind
{
    ModuleDependsOnModule = 0,
    ObservationOnRole = 1,
    ConditionFromObservation = 2,
    OperationOnRole = 3,
    ProcedureInvokesOperation = 4,
    ProcedureAwaitsCondition = 5,
    DeploymentBindsObservation = 6,
    AnalysisRuleMatchesRecordType = 7,
}

public enum CapabilityMetricUnit
{
    Count = 0,
    LogicalNanoseconds = 1,
}

public sealed record CapabilityDefinition(
    string Id,
    string Group,
    string DisplayName,
    IReadOnlyList<CapabilityInputKind> ApplicableInputKinds,
    CapabilityEvidenceDomain EvidenceDomain);

public sealed class CapabilityCatalog
{
    private CapabilityCatalog(
        int version,
        IReadOnlyList<CapabilityDefinition> capabilities)
    {
        Version = version;
        Capabilities = capabilities;
    }

    public int Version { get; }

    public IReadOnlyList<CapabilityDefinition> Capabilities { get; }

    public static CapabilityCatalog Create(
        int version,
        IEnumerable<CapabilityDefinition> capabilities)
    {
        if (version <= 0)
        {
            throw new InvalidOperationException(
                "Capability catalog version must be positive.");
        }

        ArgumentNullException.ThrowIfNull(
            capabilities);

        var normalized =
            capabilities
                .Select(
                    NormalizeDefinition)
                .OrderBy(
                    static item =>
                        item.Id,
                    StringComparer.Ordinal)
                .ToArray();

        if (normalized.Length == 0)
        {
            throw new InvalidOperationException(
                "Capability catalog must contain at least one capability.");
        }

        if (normalized
                .Select(
                    static item =>
                        item.Id)
                .Distinct(
                    StringComparer.Ordinal)
                .Count() !=
            normalized.Length)
        {
            throw new InvalidOperationException(
                "Capability catalog IDs must be unique.");
        }

        return new CapabilityCatalog(
            version,
            normalized);
    }

    public CapabilityDefinition Get(
        string capabilityId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(
            capabilityId);

        var match =
            Capabilities.FirstOrDefault(
                item =>
                    string.Equals(
                        item.Id,
                        capabilityId,
                        StringComparison.Ordinal));

        return match ??
            throw new InvalidOperationException(
                $"Unknown capability ID '{capabilityId}'.");
    }

    private static CapabilityDefinition NormalizeDefinition(
        CapabilityDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(
            definition);

        ValidateCapabilityId(
            definition.Id);

        if (string.IsNullOrWhiteSpace(
                definition.Group) ||
            string.IsNullOrWhiteSpace(
                definition.DisplayName))
        {
            throw new InvalidOperationException(
                "Capability group and display name must be non-empty.");
        }

        ArgumentNullException.ThrowIfNull(
            definition.ApplicableInputKinds);

        var inputKinds =
            definition.ApplicableInputKinds
                .Distinct()
                .OrderBy(
                    static value =>
                        value)
                .ToArray();

        if (inputKinds.Length == 0)
        {
            throw new InvalidOperationException(
                $"Capability '{definition.Id}' must apply to at least one input kind.");
        }

        if (inputKinds.Any(
                static value =>
                    !Enum.IsDefined(
                        value)))
        {
            throw new InvalidOperationException(
                $"Capability '{definition.Id}' has an unsupported input kind.");
        }

        if (!Enum.IsDefined(
                definition.EvidenceDomain))
        {
            throw new InvalidOperationException(
                $"Capability '{definition.Id}' has an unsupported evidence domain.");
        }

        return definition with
        {
            ApplicableInputKinds = inputKinds,
        };
    }

    private static void ValidateCapabilityId(
        string value)
    {
        if (string.IsNullOrWhiteSpace(
                value) ||
            !string.Equals(
                value,
                value.Trim(),
                StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "Capability ID must be non-empty and canonical.");
        }

        var segments =
            value.Split(
                '.',
                StringSplitOptions.None);

        if (segments.Length < 2 ||
            segments.Any(
                static segment =>
                    segment.Length == 0 ||
                    !char.IsAsciiLetter(
                        segment[0]) ||
                    char.IsUpper(
                        segment[0]) ||
                    segment.Any(
                        static character =>
                            !((character >= 'a' &&
                               character <= 'z') ||
                              char.IsAsciiDigit(
                                  character) ||
                              character == '-'))))
        {
            throw new InvalidOperationException(
                $"Capability ID '{value}' must be lowercase dotted ASCII identity.");
        }
    }
}

public sealed record CapabilityAssessment
{
    public CapabilityAssessment(
        string capabilityId,
        CapabilityApplicability applicability,
        CapabilityEvidenceAvailability evidenceAvailability,
        CapabilityUsageState usage,
        int occurrenceCount,
        IReadOnlyList<string>? evidenceSubjects = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(
            capabilityId);

        if (!Enum.IsDefined(
                applicability) ||
            !Enum.IsDefined(
                evidenceAvailability) ||
            !Enum.IsDefined(
                usage))
        {
            throw new InvalidOperationException(
                "Capability assessment contains an unsupported enum value.");
        }

        if (occurrenceCount < 0)
        {
            throw new InvalidOperationException(
                "Capability occurrence count must be non-negative.");
        }

        switch (usage)
        {
            case CapabilityUsageState.Used:
                Require(
                    applicability ==
                        CapabilityApplicability.Applicable &&
                    evidenceAvailability ==
                        CapabilityEvidenceAvailability.Complete &&
                    occurrenceCount > 0,
                    "Used requires Applicable + Complete evidence + occurrence count > 0.");
                break;

            case CapabilityUsageState.NotUsed:
                Require(
                    applicability ==
                        CapabilityApplicability.Applicable &&
                    evidenceAvailability ==
                        CapabilityEvidenceAvailability.Complete &&
                    occurrenceCount == 0,
                    "NotUsed requires Applicable + Complete evidence + occurrence count == 0.");
                break;

            case CapabilityUsageState.Undetermined:
                Require(
                    applicability ==
                        CapabilityApplicability.NotApplicable ||
                    evidenceAvailability ==
                        CapabilityEvidenceAvailability.Unavailable,
                    "Undetermined requires NotApplicable or Unavailable evidence.");
                break;

            default:
                throw new InvalidOperationException(
                    "Unsupported capability usage state.");
        }

        var subjects =
            (evidenceSubjects ?? [])
                .Select(
                    subject =>
                        string.IsNullOrWhiteSpace(
                            subject)
                            ? throw new InvalidOperationException(
                                "Capability evidence subject IDs must be non-empty.")
                            : subject)
                .Distinct(
                    StringComparer.Ordinal)
                .OrderBy(
                    static subject =>
                        subject,
                    StringComparer.Ordinal)
                .ToArray();

        if (usage !=
                CapabilityUsageState.Used &&
            subjects.Length != 0)
        {
            throw new InvalidOperationException(
                "Only Used capability assessments may carry evidence subjects.");
        }

        CapabilityId = capabilityId;
        Applicability = applicability;
        EvidenceAvailability =
            evidenceAvailability;
        Usage = usage;
        OccurrenceCount =
            occurrenceCount;
        EvidenceSubjects =
            subjects;
    }

    public string CapabilityId { get; }

    public CapabilityApplicability Applicability { get; }

    public CapabilityEvidenceAvailability EvidenceAvailability { get; }

    public CapabilityUsageState Usage { get; }

    public int OccurrenceCount { get; }

    public IReadOnlyList<string> EvidenceSubjects { get; }

    private static void Require(
        bool condition,
        string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(
                message);
        }
    }
}

public sealed record CapabilityMetric(
    string Id,
    long Value,
    CapabilityMetricUnit Unit);

public sealed record CapabilityEntityProfile(
    CapabilityEntityKind Kind,
    string Id,
    IReadOnlyList<CapabilityMetric> Metrics);

public sealed record CapabilityRelationship(
    CapabilityRelationshipKind Kind,
    string SourceId,
    string TargetId,
    int? Position = null);

public sealed class CapabilityUsageReport
{
    private CapabilityUsageReport(
        int reportContractVersion,
        int capabilityCatalogVersion,
        CapabilityInputKind inputKind,
        string artifactVersion,
        string networkVersion,
        string? equipmentDefinitionVersion,
        IReadOnlyList<CapabilityAssessment> capabilities,
        IReadOnlyList<CapabilityEntityProfile> entities,
        IReadOnlyList<CapabilityRelationship> relationships,
        IReadOnlyList<CapabilityMetric> metrics)
    {
        ReportContractVersion =
            reportContractVersion;
        CapabilityCatalogVersion =
            capabilityCatalogVersion;
        InputKind = inputKind;
        ArtifactVersion = artifactVersion;
        NetworkVersion = networkVersion;
        EquipmentDefinitionVersion =
            equipmentDefinitionVersion;
        Capabilities = capabilities;
        Entities = entities;
        Relationships = relationships;
        Metrics = metrics;
    }

    public int ReportContractVersion { get; }

    public int CapabilityCatalogVersion { get; }

    public CapabilityInputKind InputKind { get; }

    public string ArtifactVersion { get; }

    public string NetworkVersion { get; }

    public string? EquipmentDefinitionVersion { get; }

    public IReadOnlyList<CapabilityAssessment> Capabilities { get; }

    public IReadOnlyList<CapabilityEntityProfile> Entities { get; }

    public IReadOnlyList<CapabilityRelationship> Relationships { get; }

    public IReadOnlyList<CapabilityMetric> Metrics { get; }

    public static CapabilityUsageReport Create(
        CapabilityCatalog catalog,
        CapabilityInputKind inputKind,
        string artifactVersion,
        string networkVersion,
        string? equipmentDefinitionVersion,
        IEnumerable<CapabilityAssessment> capabilities,
        IEnumerable<CapabilityEntityProfile>? entities = null,
        IEnumerable<CapabilityRelationship>? relationships = null,
        IEnumerable<CapabilityMetric>? metrics = null)
    {
        ArgumentNullException.ThrowIfNull(
            catalog);

        if (catalog.Version !=
            CapabilityUsageVersions.CatalogVersion)
        {
            throw new InvalidOperationException(
                "Unsupported Capability Catalog version.");
        }

        if (!Enum.IsDefined(
                inputKind))
        {
            throw new InvalidOperationException(
                "Unsupported Capability Usage input kind.");
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(
            artifactVersion);
        ArgumentException.ThrowIfNullOrWhiteSpace(
            networkVersion);
        ArgumentNullException.ThrowIfNull(
            capabilities);

        if (inputKind !=
                CapabilityInputKind.AuthoringV1 &&
            string.IsNullOrWhiteSpace(
                equipmentDefinitionVersion))
        {
            throw new InvalidOperationException(
                "Equipment and Project reports require EquipmentDefinitionVersion.");
        }

        if (inputKind ==
                CapabilityInputKind.AuthoringV1 &&
            equipmentDefinitionVersion is not null)
        {
            throw new InvalidOperationException(
                "Authoring v1 reports do not carry EquipmentDefinitionVersion.");
        }

        var normalizedCapabilities =
            capabilities
                .OrderBy(
                    static item =>
                        item.CapabilityId,
                    StringComparer.Ordinal)
                .ToArray();

        var expectedIds =
            catalog.Capabilities
                .Select(
                    static item =>
                        item.Id)
                .ToArray();

        var actualIds =
            normalizedCapabilities
                .Select(
                    static item =>
                        item.CapabilityId)
                .ToArray();

        if (!expectedIds.SequenceEqual(
                actualIds,
                StringComparer.Ordinal))
        {
            throw new InvalidOperationException(
                "Capability Usage Report must contain exactly one assessment for every catalog capability.");
        }

        var normalizedEntities =
            NormalizeEntities(
                entities ?? []);

        var normalizedRelationships =
            NormalizeRelationships(
                relationships ?? []);

        var normalizedMetrics =
            NormalizeMetrics(
                metrics ?? []);

        return new CapabilityUsageReport(
            CapabilityUsageVersions
                .ReportContractVersion,
            catalog.Version,
            inputKind,
            artifactVersion,
            networkVersion,
            equipmentDefinitionVersion,
            normalizedCapabilities,
            normalizedEntities,
            normalizedRelationships,
            normalizedMetrics);
    }

    private static CapabilityEntityProfile[] NormalizeEntities(
        IEnumerable<CapabilityEntityProfile> entities)
    {
        var normalized =
            entities
                .Select(
                    entity =>
                    {
                        ArgumentNullException.ThrowIfNull(
                            entity);

                        if (!Enum.IsDefined(
                                entity.Kind) ||
                            string.IsNullOrWhiteSpace(
                                entity.Id))
                        {
                            throw new InvalidOperationException(
                                "Capability entity must have a supported kind and non-empty ID.");
                        }

                        ArgumentNullException.ThrowIfNull(
                            entity.Metrics);

                        return entity with
                        {
                            Metrics =
                                NormalizeMetrics(
                                    entity.Metrics),
                        };
                    })
                .OrderBy(
                    static item =>
                        item.Kind)
                .ThenBy(
                    static item =>
                        item.Id,
                    StringComparer.Ordinal)
                .ToArray();

        if (normalized
                .Select(
                    static item =>
                        (item.Kind, item.Id))
                .Distinct()
                .Count() !=
            normalized.Length)
        {
            throw new InvalidOperationException(
                "Capability entity identities must be unique by kind and ID.");
        }

        return normalized;
    }

    private static CapabilityRelationship[] NormalizeRelationships(
        IEnumerable<CapabilityRelationship> relationships)
    {
        return relationships
            .Select(
                relationship =>
                {
                    ArgumentNullException.ThrowIfNull(
                        relationship);

                    if (!Enum.IsDefined(
                            relationship.Kind) ||
                        string.IsNullOrWhiteSpace(
                            relationship.SourceId) ||
                        string.IsNullOrWhiteSpace(
                            relationship.TargetId) ||
                        relationship.Position < 0)
                    {
                        throw new InvalidOperationException(
                            "Capability relationship is invalid.");
                    }

                    return relationship;
                })
            .OrderBy(
                static item =>
                    item.Kind)
            .ThenBy(
                static item =>
                    item.SourceId,
                StringComparer.Ordinal)
            .ThenBy(
                static item =>
                    item.TargetId,
                StringComparer.Ordinal)
            .ThenBy(
                static item =>
                    item.Position)
            .ToArray();
    }

    private static CapabilityMetric[] NormalizeMetrics(
        IEnumerable<CapabilityMetric> metrics)
    {
        var normalized =
            metrics
                .Select(
                    metric =>
                    {
                        ArgumentNullException.ThrowIfNull(
                            metric);

                        if (string.IsNullOrWhiteSpace(
                                metric.Id) ||
                            metric.Value < 0 ||
                            !Enum.IsDefined(
                                metric.Unit))
                        {
                            throw new InvalidOperationException(
                                "Capability metric is invalid.");
                        }

                        return metric;
                    })
                .OrderBy(
                    static item =>
                        item.Id,
                    StringComparer.Ordinal)
                .ToArray();

        if (normalized
                .Select(
                    static item =>
                        item.Id)
                .Distinct(
                    StringComparer.Ordinal)
                .Count() !=
            normalized.Length)
        {
            throw new InvalidOperationException(
                "Capability metric IDs must be unique within their scope.");
        }

        return normalized;
    }
}
