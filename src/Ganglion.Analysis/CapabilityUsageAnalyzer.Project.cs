using Ganglion.Authoring;
using Ganglion.Compiler;

namespace Ganglion.Analysis;

public sealed record ValidatedProjectCapabilityInput(
    GanglionProjectSyntax Project,
    CompiledGanglionArtifact Artifact,
    AnalysisPatternArtifact? AnalysisPattern = null);

public static partial class CapabilityUsageAnalyzer
{
    public static CapabilityUsageAnalysisResult AnalyzeValidatedProjectV1(
        ValidatedProjectCapabilityInput input)
    {
        ArgumentNullException.ThrowIfNull(
            input);

        ArgumentNullException.ThrowIfNull(
            input.Project);
        ArgumentNullException.ThrowIfNull(
            input.Artifact);

        var project =
            input.Project;

        if (project.Diagnostics.Any(
                static diagnostic =>
                    diagnostic.Severity ==
                    DiagnosticSeverity.Error))
        {
            return new CapabilityUsageAnalysisResult(
                project.Diagnostics,
                null);
        }

        if (project.ProjectFormatVersion !=
                GanglionProjectParser
                    .SupportedProjectFormatVersion ||
            project.Equipment is null)
        {
            throw new InvalidOperationException(
                "Validated Project capability input is missing supported Project v1 Equipment syntax.");
        }

        var artifact =
            input.Artifact;

        if (!string.Equals(
                artifact.AuthoringLanguageVersion,
                GanglionCompiler
                    .EquipmentAuthoringLanguageVersion,
                StringComparison.Ordinal) ||
            artifact.EquipmentDefinition is null ||
            artifact.EquipmentDefinitionVersion is null ||
            artifact.EquipmentProjection is null ||
            !string.Equals(
                artifact.EquipmentDefinition.Name,
                project.Equipment.Name,
                StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "Validated Project capability input artifact does not match Project Equipment.");
        }

        ValidateAnalysisPattern(
            project,
            artifact,
            input.AnalysisPattern);

        var occurrences =
            CreateOccurrenceMap(
                CapabilityInputKind.ProjectV1);

        CollectEquipmentOccurrences(
            project.Equipment,
            occurrences);

        CollectProjectOccurrences(
            project,
            occurrences);

        var entities =
            BuildEquipmentEntities(
                    project.Equipment)
                .Concat(
                    BuildProjectEntities(
                        project,
                        input.AnalysisPattern))
                .Append(
                    BuildNetworkEntity(
                        artifact,
                        verification: null))
                .ToArray();

        var relationships =
            BuildEquipmentRelationships(
                    project.Equipment)
                .Concat(
                    BuildProjectRelationships(
                        project,
                        input.AnalysisPattern))
                .ToArray();

        var metrics =
            BuildEquipmentMetrics(
                    project.Equipment)
                .Concat(
                    BuildProjectMetrics(
                        project))
                .Concat(
                    BuildExecutableMetrics(
                        artifact,
                        verification: null))
                .ToArray();

        var report =
            CapabilityUsageReport.Create(
                CapabilityCatalogV1.Current,
                CapabilityInputKind.ProjectV1,
                artifact.ArtifactVersion.Value,
                artifact.Network.Version.Value,
                artifact
                    .EquipmentDefinitionVersion
                    .Value
                    .Value,
                BuildAssessments(
                    CapabilityInputKind.ProjectV1,
                    occurrences),
                entities,
                relationships,
                metrics);

        return new CapabilityUsageAnalysisResult(
            project.Diagnostics,
            report);
    }

    private static void CollectProjectOccurrences(
        GanglionProjectSyntax project,
        IDictionary<string, List<string>> occurrences)
    {
        if (project.Deployment is
            { } deployment)
        {
            AddOccurrence(
                occurrences,
                CapabilityIds.ProjectDeployment,
                "deployment");

            if (string.Equals(
                    deployment.VendorAdapterId,
                    "virtual",
                    StringComparison.Ordinal))
            {
                AddOccurrence(
                    occurrences,
                    CapabilityIds
                        .ProjectDeploymentVirtualVendor,
                    "deployment::vendor::virtual");
            }

            foreach (var binding in
                     deployment.Observations)
            {
                AddOccurrence(
                    occurrences,
                    CapabilityIds
                        .ProjectDeploymentObservationBinding,
                    DeploymentBindingId(
                        project.Equipment!.Name,
                        binding.ObservationName));
            }

            if (deployment.Safety is
                { } safety)
            {
                AddOccurrence(
                    occurrences,
                    CapabilityIds
                        .ProjectDeploymentSafetyPolicy,
                    "deployment::safety");

                if (safety.Context is not null)
                {
                    AddOccurrence(
                        occurrences,
                        CapabilityIds
                            .ProjectDeploymentSafetyContext,
                        "deployment::safety::context");
                }
            }

            if (deployment.Local is not null)
            {
                AddOccurrence(
                    occurrences,
                    CapabilityIds
                        .ProjectDeploymentLocalHost,
                    "deployment::local");
            }
        }

        if (project.Analysis is
            { } analysis)
        {
            AddOccurrence(
                occurrences,
                CapabilityIds.ProjectAnalysis,
                AnalysisProfileEntityId(
                    analysis.ProfileId));

            foreach (var rule in
                     analysis.Rules)
            {
                AddOccurrence(
                    occurrences,
                    ProjectRuleCapabilityId(
                        rule.Kind),
                    AnalysisRuleEntityId(
                        analysis.ProfileId,
                        rule.Id));
            }
        }
    }

    private static CapabilityEntityProfile[] BuildProjectEntities(
        GanglionProjectSyntax project,
        AnalysisPatternArtifact? analysisPattern)
    {
        var entities =
            new List<CapabilityEntityProfile>();

        if (project.Deployment is
            { } deployment)
        {
            foreach (var binding in
                     deployment.Observations)
            {
                entities.Add(
                    new CapabilityEntityProfile(
                        CapabilityEntityKind
                            .DeploymentObservationBinding,
                        DeploymentBindingId(
                            project.Equipment!.Name,
                            binding.ObservationName),
                        []));
            }
        }

        if (analysisPattern is not null)
        {
            foreach (var rule in
                     analysisPattern.Rules)
            {
                entities.Add(
                    new CapabilityEntityProfile(
                        CapabilityEntityKind.AnalysisRule,
                        AnalysisRuleEntityId(
                            analysisPattern.ProfileId,
                            rule.Id),
                        []));
            }
        }

        return entities.ToArray();
    }

    private static CapabilityRelationship[] BuildProjectRelationships(
        GanglionProjectSyntax project,
        AnalysisPatternArtifact? analysisPattern)
    {
        var relationships =
            new List<CapabilityRelationship>();

        if (project.Deployment is
            { } deployment)
        {
            foreach (var binding in
                     deployment.Observations)
            {
                relationships.Add(
                    new CapabilityRelationship(
                        CapabilityRelationshipKind
                            .DeploymentBindsObservation,
                        DeploymentBindingId(
                            project.Equipment!.Name,
                            binding.ObservationName),
                        SubjectId(
                            project.Equipment.Name,
                            binding.ObservationName)));
            }
        }

        if (analysisPattern is not null)
        {
            foreach (var rule in
                     analysisPattern.Rules)
            {
                var ruleId =
                    AnalysisRuleEntityId(
                        analysisPattern.ProfileId,
                        rule.Id);

                foreach (var recordType in
                         RuleRecordTypes(
                             rule))
                {
                    relationships.Add(
                        new CapabilityRelationship(
                            CapabilityRelationshipKind
                                .AnalysisRuleMatchesRecordType,
                            ruleId,
                            recordType));
                }
            }
        }

        return relationships.ToArray();
    }

    private static CapabilityMetric[] BuildProjectMetrics(
        GanglionProjectSyntax project)
    {
        var analysis =
            project.Analysis;

        return
        [
            CountMetric(
                "project.deployment.observation-binding.count",
                project.Deployment?
                    .Observations
                    .Count ??
                0),
            CountMetric(
                "project.deployment.safety-required-fact.count",
                project.Deployment?
                    .Safety?
                    .RequiredTrueFacts
                    .Count ??
                0),
            CountMetric(
                "project.analysis.rule.count",
                analysis?
                    .Rules
                    .Count ??
                0),
            CountMetric(
                "project.analysis.rule.forbid.count",
                RuleCount(
                    analysis,
                    "Forbid")),
            CountMetric(
                "project.analysis.rule.require-count.count",
                RuleCount(
                    analysis,
                    "RequireCount")),
            CountMetric(
                "project.analysis.rule.before.count",
                RuleCount(
                    analysis,
                    "Before")),
            CountMetric(
                "project.analysis.rule.eventually-after.count",
                RuleCount(
                    analysis,
                    "EventuallyAfter")),
            CountMetric(
                "project.analysis.rule.max-open.count",
                RuleCount(
                    analysis,
                    "MaxOpen")),
        ];
    }

    private static void ValidateAnalysisPattern(
        GanglionProjectSyntax project,
        CompiledGanglionArtifact artifact,
        AnalysisPatternArtifact? pattern)
    {
        if (project.Analysis is null)
        {
            if (pattern is not null)
            {
                throw new InvalidOperationException(
                    "Project without Analysis must not provide an Analysis Pattern.");
            }

            return;
        }

        if (pattern is null)
        {
            throw new InvalidOperationException(
                "Validated Project with Analysis requires its compiled Analysis Pattern.");
        }

        if (!string.Equals(
                pattern.ProfileId,
                project.Analysis.ProfileId,
                StringComparison.Ordinal) ||
            !string.Equals(
                pattern.TargetArtifactVersion,
                artifact.ArtifactVersion.Value,
                StringComparison.Ordinal) ||
            !string.Equals(
                pattern.TargetNetworkVersion,
                artifact.Network.Version.Value,
                StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "Validated Project Analysis Pattern does not match Project or target artifact.");
        }

        var syntaxRules =
            project.Analysis.Rules
                .OrderBy(
                    static rule =>
                        rule.Id,
                    StringComparer.Ordinal)
                .Select(
                    static rule =>
                        (
                            rule.Id,
                            Kind:
                                ProjectRuleKind(
                                    rule.Kind)))
                .ToArray();

        var patternRules =
            pattern.Rules
                .OrderBy(
                    static rule =>
                        rule.Id,
                    StringComparer.Ordinal)
                .Select(
                    static rule =>
                        (
                            rule.Id,
                            rule.Kind))
                .ToArray();

        if (!syntaxRules.SequenceEqual(
                patternRules))
        {
            throw new InvalidOperationException(
                "Validated Project Analysis Pattern rule identity does not match Project Analysis.");
        }
    }

    private static IEnumerable<string> RuleRecordTypes(
        AnalysisRule rule)
    {
        return new[]
            {
                rule.Match,
                rule.Prerequisite,
                rule.Target,
                rule.Trigger,
                rule.Begin,
                rule.End,
            }
            .Where(
                static match =>
                    match is not null)
            .Select(
                static match =>
                    match!.RecordType.ToString())
            .Distinct(
                StringComparer.Ordinal)
            .OrderBy(
                static value =>
                    value,
                StringComparer.Ordinal);
    }

    private static int RuleCount(
        ProjectAnalysisSyntax? analysis,
        string kind) =>
        analysis?.Rules.Count(
            rule =>
                string.Equals(
                    rule.Kind,
                    kind,
                    StringComparison.Ordinal)) ??
        0;

    private static string ProjectRuleCapabilityId(
        string kind) =>
        kind switch
        {
            "Forbid" =>
                CapabilityIds
                    .ProjectAnalysisRuleForbid,
            "RequireCount" =>
                CapabilityIds
                    .ProjectAnalysisRuleRequireCount,
            "Before" =>
                CapabilityIds
                    .ProjectAnalysisRuleBefore,
            "EventuallyAfter" =>
                CapabilityIds
                    .ProjectAnalysisRuleEventuallyAfter,
            "MaxOpen" =>
                CapabilityIds
                    .ProjectAnalysisRuleMaxOpen,
            _ =>
                throw new InvalidOperationException(
                    $"Unsupported Project Analysis rule kind '{kind}'."),
        };

    private static AnalysisRuleKind ProjectRuleKind(
        string kind) =>
        kind switch
        {
            "Forbid" =>
                AnalysisRuleKind.Forbid,
            "RequireCount" =>
                AnalysisRuleKind.RequireCount,
            "Before" =>
                AnalysisRuleKind.Before,
            "EventuallyAfter" =>
                AnalysisRuleKind.EventuallyAfter,
            "MaxOpen" =>
                AnalysisRuleKind.MaxOpen,
            _ =>
                throw new InvalidOperationException(
                    $"Unsupported Project Analysis rule kind '{kind}'."),
        };

    private static string DeploymentBindingId(
        string equipmentName,
        string observationName) =>
        $"deployment::observation::{SubjectId(equipmentName, observationName)}";

    private static string AnalysisProfileEntityId(
        string profileId) =>
        $"analysis::{profileId}";

    private static string AnalysisRuleEntityId(
        string profileId,
        string ruleId) =>
        $"{AnalysisProfileEntityId(profileId)}::rule::{ruleId}";
}
