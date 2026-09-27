using System.Globalization;
using Ganglion.Analysis;
using Ganglion.Authoring;

namespace Ganglion.WebApi;

public sealed record ProjectDiagnosticDto(
    string Code,
    string Severity,
    string Message,
    int Start,
    int Length);

public sealed record ProjectBuildDto(
    long Revision,
    string EquipmentName,
    string ArtifactVersion,
    string EquipmentDefinitionVersion,
    IReadOnlyList<string> Files);

public sealed record ProjectStatusDto(
    string Path,
    long Revision,
    bool Dirty,
    bool Valid,
    string BuildState,
    string EquipmentName,
    IReadOnlyList<ProjectDiagnosticDto> Diagnostics,
    ProjectBuildDto? Build);

public sealed record ProjectCapabilitiesDto(
    long Revision,
    bool Valid,
    IReadOnlyList<ProjectDiagnosticDto> Diagnostics,
    CapabilityUsageReport? Report);

public sealed record EquipmentObservationDto(
    string Name,
    string RoleName,
    string Semantics);

public sealed record EquipmentConditionDto(
    string Name,
    string ObservationName);

public sealed record EquipmentOperationDto(
    string Name,
    string RoleName,
    string IntentType,
    string Resource,
    string Payload,
    int Priority);

public sealed record EquipmentSectionDto(
    string Name,
    IReadOnlyList<string> Roles,
    IReadOnlyList<EquipmentObservationDto> Observations,
    IReadOnlyList<EquipmentConditionDto> Conditions,
    IReadOnlyList<EquipmentOperationDto> Operations);

public sealed record DeploymentObservationDto(
    string ObservationName,
    string SignalId,
    bool InitialValue,
    string InitialQuality,
    ulong? InitialCorrelationSequence);

public sealed record SafetyContextDto(
    string ContextVersion,
    long ObservedAtNanoseconds,
    long ValidUntilNanoseconds,
    string OperatingMode,
    IReadOnlyDictionary<string, bool> Facts);

public sealed record SafetyPolicyDto(
    string PolicyVersion,
    IReadOnlyList<string> RequiredTrueFacts,
    SafetyContextDto Context);

public sealed record LocalHostDto(
    ulong ConnectionGeneration,
    long InitialLogicalTimeNanoseconds,
    int MaxTimestampStepsPerRun,
    string ControlPipeName);

public sealed record DeploymentSectionDto(
    string VendorAdapterId,
    IReadOnlyList<DeploymentObservationDto> Observations,
    SafetyPolicyDto Safety,
    LocalHostDto Local);

public sealed record AnalysisMatchDto(
    string RecordType,
    IReadOnlyDictionary<string, string> Attributes);

public sealed record AnalysisRuleDto(
    string Id,
    string Kind,
    AnalysisMatchDto? Match,
    AnalysisMatchDto? Prerequisite,
    AnalysisMatchDto? Target,
    AnalysisMatchDto? Trigger,
    AnalysisMatchDto? Begin,
    AnalysisMatchDto? End,
    IReadOnlyList<string>? CorrelateBy,
    int? Minimum,
    int? MaximumCount,
    long? MaxLogicalNanoseconds,
    int? MaximumOpen);

public sealed record AnalysisSectionDto(
    int SourceVersion,
    string ProfileId,
    IReadOnlyList<AnalysisRuleDto> Rules);

public sealed record SaveAsRequest(
    string Path);

public sealed record LiveObservationRequest(
    string ObservationId,
    bool Value,
    string Quality = "Good");

public sealed record LiveOperationRequest(
    string OperationId);

public sealed record LiveOutcomeRequest(
    string ExecutionId,
    string Status);

internal static class ProjectDtoMapper
{
    private static readonly SourceSpan EmptySpan =
        new(0, 0);

    public static EquipmentSectionDto Equipment(
        EquipmentSyntax equipment) =>
        new(
            equipment.Name,
            equipment.Declarations
                .OfType<EquipmentRoleDeclarationSyntax>()
                .Select(static item => item.Name)
                .ToArray(),
            equipment.Declarations
                .OfType<EquipmentObservationDeclarationSyntax>()
                .Select(static item =>
                    new EquipmentObservationDto(
                        item.Name,
                        item.RoleName,
                        item.Mode.ToString()))
                .ToArray(),
            equipment.Declarations
                .OfType<EquipmentConditionDeclarationSyntax>()
                .Select(static item =>
                    new EquipmentConditionDto(
                        item.Name,
                        item.ObservationName))
                .ToArray(),
            equipment.Declarations
                .OfType<EquipmentOperationDeclarationSyntax>()
                .Select(static item =>
                    new EquipmentOperationDto(
                        item.Name,
                        item.RoleName,
                        item.IntentType,
                        item.Resource,
                        item.Payload,
                        int.TryParse(
                            item.PriorityText,
                            NumberStyles.Integer,
                            CultureInfo.InvariantCulture,
                            out var priority)
                                ? priority
                                : 0))
                .ToArray());

    public static EquipmentSyntax Equipment(
        EquipmentSectionDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);
        ArgumentNullException.ThrowIfNull(dto.Roles);
        ArgumentNullException.ThrowIfNull(dto.Observations);
        ArgumentNullException.ThrowIfNull(dto.Conditions);
        ArgumentNullException.ThrowIfNull(dto.Operations);

        var declarations =
            new List<EquipmentDeclarationSyntax>();

        declarations.AddRange(
            dto.Roles.Select(
                static role =>
                    new EquipmentRoleDeclarationSyntax(
                        role,
                        EmptySpan)));

        declarations.AddRange(
            dto.Observations.Select(
                observation =>
                    new EquipmentObservationDeclarationSyntax(
                        observation.Name,
                        ParseObservationMode(
                            observation.Semantics),
                        observation.RoleName,
                        EmptySpan)));

        declarations.AddRange(
            dto.Conditions.Select(
                static condition =>
                    new EquipmentConditionDeclarationSyntax(
                        condition.Name,
                        condition.ObservationName,
                        EmptySpan)));

        declarations.AddRange(
            dto.Operations.Select(
                static operation =>
                    new EquipmentOperationDeclarationSyntax(
                        operation.Name,
                        operation.RoleName,
                        operation.IntentType,
                        operation.Resource,
                        operation.Payload,
                        operation.Priority.ToString(
                            CultureInfo.InvariantCulture),
                        EmptySpan)));

        return new EquipmentSyntax(
            dto.Name,
            declarations,
            EmptySpan);
    }

    public static DeploymentSectionDto? Deployment(
        ProjectDeploymentSyntax? deployment)
    {
        if (deployment is null ||
            deployment.Safety?.Context is not
                { } context ||
            deployment.Local is not
                { } local)
        {
            return null;
        }

        return new DeploymentSectionDto(
            deployment.VendorAdapterId,
            deployment.Observations.Select(
                static item =>
                    new DeploymentObservationDto(
                        item.ObservationName,
                        item.SignalId,
                        item.InitialValue,
                        item.InitialQuality,
                        item.InitialCorrelationSequence))
                .ToArray(),
            new SafetyPolicyDto(
                deployment.Safety.PolicyVersion,
                deployment.Safety.RequiredTrueFacts.ToArray(),
                new SafetyContextDto(
                    context.ContextVersion,
                    context.ObservedAtNanoseconds,
                    context.ValidUntilNanoseconds,
                    context.OperatingMode,
                    context.Facts
                        .OrderBy(
                            static item =>
                                item.Key,
                            StringComparer.Ordinal)
                        .ToDictionary(
                            static item =>
                                item.Key,
                            static item =>
                                item.Value,
                            StringComparer.Ordinal))),
            new LocalHostDto(
                local.ConnectionGeneration,
                local.InitialLogicalTimeNanoseconds,
                local.MaxTimestampStepsPerRun,
                local.ControlPipeName));
    }

    public static ProjectDeploymentSyntax Deployment(
        DeploymentSectionDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);
        ArgumentNullException.ThrowIfNull(dto.Observations);
        ArgumentNullException.ThrowIfNull(dto.Safety);
        ArgumentNullException.ThrowIfNull(dto.Safety.RequiredTrueFacts);
        ArgumentNullException.ThrowIfNull(dto.Safety.Context);
        ArgumentNullException.ThrowIfNull(dto.Safety.Context.Facts);
        ArgumentNullException.ThrowIfNull(dto.Local);

        return new ProjectDeploymentSyntax(
            dto.VendorAdapterId,
            dto.Observations.Select(
                static item =>
                    new ProjectObservationBindingSyntax(
                        item.ObservationName,
                        item.SignalId,
                        item.InitialValue,
                        item.InitialQuality,
                        item.InitialCorrelationSequence,
                        EmptySpan))
                .ToArray(),
            new ProjectSafetySyntax(
                dto.Safety.PolicyVersion,
                dto.Safety.RequiredTrueFacts.ToArray(),
                new ProjectSafetyContextSyntax(
                    dto.Safety.Context.ContextVersion,
                    dto.Safety.Context.ObservedAtNanoseconds,
                    dto.Safety.Context.ValidUntilNanoseconds,
                    dto.Safety.Context.OperatingMode,
                    dto.Safety.Context.Facts
                        .OrderBy(
                            static item =>
                                item.Key,
                            StringComparer.Ordinal)
                        .ToDictionary(
                            static item =>
                                item.Key,
                            static item =>
                                item.Value,
                            StringComparer.Ordinal),
                    EmptySpan),
                EmptySpan),
            new ProjectLocalHostSyntax(
                dto.Local.ConnectionGeneration,
                dto.Local.InitialLogicalTimeNanoseconds,
                dto.Local.MaxTimestampStepsPerRun,
                dto.Local.ControlPipeName,
                EmptySpan),
            EmptySpan);
    }

    public static AnalysisSectionDto? Analysis(
        ProjectAnalysisSyntax? analysis) =>
        analysis is null
            ? null
            : new AnalysisSectionDto(
                analysis.SourceVersion,
                analysis.ProfileId,
                analysis.Rules.Select(
                    static rule =>
                        new AnalysisRuleDto(
                            rule.Id,
                            rule.Kind,
                            Match(rule.Match),
                            Match(rule.Prerequisite),
                            Match(rule.Target),
                            Match(rule.Trigger),
                            Match(rule.Begin),
                            Match(rule.End),
                            rule.CorrelateBy?.ToArray(),
                            rule.Minimum,
                            rule.MaximumCount,
                            rule.MaxLogicalNanoseconds,
                            rule.MaximumOpen))
                    .ToArray());

    public static ProjectAnalysisSyntax Analysis(
        AnalysisSectionDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);
        ArgumentNullException.ThrowIfNull(dto.Rules);

        foreach (var rule in dto.Rules)
        {
            ArgumentNullException.ThrowIfNull(rule);
            ArgumentNullException.ThrowIfNull(rule.Id);
            ArgumentNullException.ThrowIfNull(rule.Kind);

            ValidateMatch(rule.Match);
            ValidateMatch(rule.Prerequisite);
            ValidateMatch(rule.Target);
            ValidateMatch(rule.Trigger);
            ValidateMatch(rule.Begin);
            ValidateMatch(rule.End);
        }

        return new ProjectAnalysisSyntax(
            dto.SourceVersion,
            dto.ProfileId,
            dto.Rules.Select(
                static rule =>
                    new ProjectAnalysisRuleSyntax(
                        rule.Id,
                        rule.Kind,
                        Match(rule.Match),
                        Match(rule.Prerequisite),
                        Match(rule.Target),
                        Match(rule.Trigger),
                        Match(rule.Begin),
                        Match(rule.End),
                        rule.CorrelateBy?.ToArray(),
                        rule.Minimum,
                        rule.MaximumCount,
                        rule.MaxLogicalNanoseconds,
                        rule.MaximumOpen,
                        EmptySpan))
                .ToArray(),
            EmptySpan);
    }

    private static AnalysisMatchDto? Match(
        ProjectAnalysisMatchSyntax? match) =>
        match is null
            ? null
            : new AnalysisMatchDto(
                match.RecordType,
                match.Attributes
                    .OrderBy(
                        static item =>
                            item.Key,
                        StringComparer.Ordinal)
                    .ToDictionary(
                        static item =>
                            item.Key,
                        static item =>
                            item.Value,
                        StringComparer.Ordinal));

    private static ProjectAnalysisMatchSyntax? Match(
        AnalysisMatchDto? match) =>
        match is null
            ? null
            : new ProjectAnalysisMatchSyntax(
                match.RecordType,
                match.Attributes
                    .OrderBy(
                        static item =>
                            item.Key,
                        StringComparer.Ordinal)
                    .ToDictionary(
                        static item =>
                            item.Key,
                        static item =>
                            item.Value,
                        StringComparer.Ordinal),
                EmptySpan);

    private static void ValidateMatch(
        AnalysisMatchDto? match)
    {
        if (match is null)
        {
            return;
        }

        ArgumentNullException.ThrowIfNull(
            match.RecordType);

        ArgumentNullException.ThrowIfNull(
            match.Attributes);
    }

    private static EquipmentObservationModeSyntax
        ParseObservationMode(
            string value)
    {
        if (Enum.TryParse<
                EquipmentObservationModeSyntax>(
                value,
                ignoreCase: true,
                out var result))
        {
            return result;
        }

        throw new InvalidDataException(
            $"Unsupported Observation semantics '{value}'.");
    }
}
