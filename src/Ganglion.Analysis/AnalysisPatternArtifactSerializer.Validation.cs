using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Ganglion.Deployment;
using Ganglion.LogSchema;

namespace Ganglion.Analysis;

public static partial class AnalysisPatternArtifactSerializer
{
    private static void ValidateArtifact(
        AnalysisPatternArtifact artifact,
        bool validatePatternHash)
    {
        if (artifact.SchemaVersion !=
            AnalysisPatternVersions.ArtifactSchemaVersion)
        {
            throw new InvalidOperationException(
                "Unsupported analysis pattern artifact schema version.");
        }

        if (artifact.SourceVersion !=
            AnalysisPatternVersions.SourceVersion)
        {
            throw new InvalidOperationException(
                "Unsupported analysis pattern source version.");
        }

        if (string.IsNullOrWhiteSpace(
                artifact.ProfileId))
        {
            throw new InvalidOperationException(
                "Analysis profile ID must be non-empty.");
        }

        ValidateHash(
            artifact.TargetArtifactFileDigest,
            "target artifact digest");

        if (string.IsNullOrWhiteSpace(
                artifact.TargetArtifactVersion) ||
            string.IsNullOrWhiteSpace(
                artifact.TargetNetworkVersion))
        {
            throw new InvalidOperationException(
                "Analysis pattern target identity must be complete.");
        }

        var embedded =
            DecodeEmbeddedArtifact(
                artifact);

        var inspection =
            DeploymentArtifactInspector.Inspect(
                embedded);

        if (!inspection.IsValid ||
            inspection.Artifact is null)
        {
            throw new InvalidOperationException(
                "Embedded target artifact is invalid, noncanonical, or incompatible.");
        }

        if (!string.Equals(
                inspection.ArtifactFileDigest.Value,
                artifact.TargetArtifactFileDigest,
                StringComparison.Ordinal) ||
            !string.Equals(
                inspection.Artifact.ArtifactVersion.Value,
                artifact.TargetArtifactVersion,
                StringComparison.Ordinal) ||
            !string.Equals(
                inspection.Artifact.Network.Version.Value,
                artifact.TargetNetworkVersion,
                StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "Embedded target artifact identity does not match analysis pattern target identity.");
        }

        ValidateRules(
            artifact.Rules);

        if (validatePatternHash)
        {
            ValidateHash(
                artifact.PatternArtifactVersion,
                "pattern artifact version");

            var computed =
                ComputePatternArtifactVersion(
                    artifact);

            if (!string.Equals(
                    computed,
                    artifact.PatternArtifactVersion,
                    StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    "Analysis pattern artifact hash does not match canonical content.");
            }
        }
    }

    internal static void ValidateRules(
        IReadOnlyList<AnalysisRule> rules)
    {
        ArgumentNullException.ThrowIfNull(
            rules);

        var ids =
            new HashSet<string>(
                StringComparer.Ordinal);

        foreach (var rule in
                 rules)
        {
            if (string.IsNullOrWhiteSpace(
                    rule.Id) ||
                !ids.Add(
                    rule.Id))
            {
                throw new InvalidOperationException(
                    "Analysis rule IDs must be non-empty and unique.");
            }

            var correlation =
                NormalizeCorrelation(
                    rule.CorrelateBy);

            switch (rule.Kind)
            {
                case AnalysisRuleKind.Forbid:
                    Require(
                        rule.Match is not null,
                        "Forbid requires match.");
                    break;

                case AnalysisRuleKind.RequireCount:
                    Require(
                        rule.Match is not null,
                        "RequireCount requires match.");
                    Require(
                        rule.Minimum is >= 0,
                        "RequireCount minimum must be non-negative.");
                    Require(
                        rule.MaximumCount is null ||
                        rule.MaximumCount >= rule.Minimum,
                        "RequireCount maximum must be >= minimum.");
                    break;

                case AnalysisRuleKind.Before:
                    Require(
                        rule.Prerequisite is not null &&
                        rule.Target is not null,
                        "Before requires prerequisite and target.");
                    break;

                case AnalysisRuleKind.EventuallyAfter:
                    Require(
                        rule.Trigger is not null &&
                        rule.Target is not null,
                        "EventuallyAfter requires trigger and target.");
                    Require(
                        rule.MaxLogicalNanoseconds is null ||
                        rule.MaxLogicalNanoseconds >= 0,
                        "EventuallyAfter window must be non-negative.");
                    break;

                case AnalysisRuleKind.MaxOpen:
                    Require(
                        rule.Begin is not null &&
                        rule.End is not null,
                        "MaxOpen requires begin and end.");
                    Require(
                        rule.MaximumOpen is >= 0,
                        "MaxOpen maximum must be non-negative.");
                    break;

                default:
                    throw new InvalidOperationException(
                        "Unknown analysis rule kind.");
            }

            _ =
                correlation;
        }
    }

    private static string[] NormalizeCorrelation(
        IReadOnlyList<string>? values)
    {
        if (values is null ||
            values.Count == 0)
        {
            return [];
        }

        var result =
            values
                .Select(
                    value =>
                        string.IsNullOrWhiteSpace(
                            value)
                            ? throw new InvalidOperationException(
                                "Correlation keys must be non-empty.")
                            : value)
                .OrderBy(
                    static value =>
                        value,
                    StringComparer.Ordinal)
                .ToArray();

        if (result.Distinct(
                StringComparer.Ordinal)
            .Count() !=
            result.Length)
        {
            throw new InvalidOperationException(
                "Correlation keys must be unique.");
        }

        return result;
    }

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

    private static void ValidateHash(
        string value,
        string label)
    {
        if (string.IsNullOrWhiteSpace(
                value) ||
            !value.StartsWith(
                "sha256:",
                StringComparison.Ordinal) ||
            value.Length !=
                "sha256:".Length + 64 ||
            value[
                "sha256:".Length..]
            .Any(
                static character =>
                    !char.IsAsciiHexDigit(
                        character) ||
                    char.IsUpper(
                        character)))
        {
            throw new InvalidOperationException(
                $"Invalid {label}.");
        }
    }
}
