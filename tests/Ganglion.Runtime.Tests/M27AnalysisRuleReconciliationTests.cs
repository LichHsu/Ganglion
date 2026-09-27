using System.Text;
using Ganglion.Analysis;
using Ganglion.Authoring;
using Ganglion.Cli;
using Ganglion.LogSchema;
using Ganglion.LogVerifier;

namespace Ganglion.Runtime.Tests;

public sealed class M27AnalysisRuleReconciliationTests
{
    [Fact]
    public void M27QST_AnalysisRulesReuseExactM19RuleFindings()
    {
        var scenario =
            Scenario();

        var log =
            BuildLog(
                scenario.Pattern);

        var result =
            DesignExecutionReconciler
                .ReconcileAnalysisRules(
                    scenario.Profile,
                    log,
                    scenario.PatternBytes);

        Assert.True(result.Success);
        Assert.Equal(
            VerificationStatus.Fail,
            result.Identity.Verification.PatternStatus);

        var passing =
            Assert.Single(
                result.AnalysisRuleEvidence,
                static item =>
                    item.RuleId ==
                    "no-faults");

        Assert.Equal(
            AnalysisRuleVerificationState.Pass,
            passing.VerificationState);
        Assert.Empty(passing.Findings);

        var failing =
            Assert.Single(
                result.AnalysisRuleEvidence,
                static item =>
                    item.RuleId ==
                    "no-stop");

        Assert.Equal(
            AnalysisRuleVerificationState.Fail,
            failing.VerificationState);

        var finding =
            Assert.Single(
                failing.Findings);

        Assert.Equal(
            LogVerificationCodes.PatternForbid,
            finding.Code);
        Assert.Equal(
            3UL,
            finding.RecordSequence);
        Assert.Null(
            finding.RelatedRecordSequence);
        Assert.Equal(
            "ForbiddenRecordObserved",
            finding.MessageKey);
    }

    [Fact]
    public void M27R_GenericFailureMakesEveryAnalysisRuleNotEvaluated()
    {
        var scenario =
            Scenario();

        var log =
            BuildLog(
                scenario.Pattern,
                Spec(
                    ExecutionLogRecordType.ActionIntentProduced,
                    10,
                    ("intentId", "unknown-intent"),
                    ("bindingId", "unknown-binding")));

        var result =
            DesignExecutionReconciler
                .ReconcileAnalysisRules(
                    scenario.Profile,
                    log,
                    scenario.PatternBytes);

        Assert.True(result.Success);
        Assert.Equal(
            VerificationStatus.Fail,
            result.Identity.Verification.GenericStatus);
        Assert.Equal(
            VerificationStatus.NotEvaluated,
            result.Identity.Verification.PatternStatus);

        Assert.Equal(
            2,
            result.AnalysisRuleEvidence.Count);
        Assert.All(
            result.AnalysisRuleEvidence,
            static item =>
            {
                Assert.Equal(
                    AnalysisRuleVerificationState.NotEvaluated,
                    item.VerificationState);
                Assert.Empty(
                    item.Findings);
            });
    }

    [Fact]
    public void M27Q_RuleAssociationDoesNotFallbackAcrossRuleIds()
    {
        var scenario =
            Scenario();

        var log =
            BuildLog(
                scenario.Pattern);

        var result =
            DesignExecutionReconciler
                .ReconcileAnalysisRules(
                    scenario.Profile,
                    log,
                    scenario.PatternBytes);

        var noFaults =
            Assert.Single(
                result.AnalysisRuleEvidence,
                static item =>
                    item.RuleId ==
                    "no-faults");

        Assert.Equal(
            AnalysisRuleVerificationState.Pass,
            noFaults.VerificationState);
        Assert.Empty(
            noFaults.Findings);

        var noStop =
            Assert.Single(
                result.AnalysisRuleEvidence,
                static item =>
                    item.RuleId ==
                    "no-stop");

        Assert.Equal(
            AnalysisRuleVerificationState.Fail,
            noStop.VerificationState);
        Assert.All(
            noStop.Findings,
            static finding =>
                Assert.Equal(
                    LogVerificationCodes.PatternForbid,
                    finding.Code));
    }

    [Fact]
    public void M27F_IdentityFailureProducesNoAnalysisRuleEvidence()
    {
        var scenario =
            Scenario();

        var log =
            BuildLog(
                scenario.Pattern,
                artifactVersionOverride:
                    "different-artifact-version",
                middle:
                    []);

        var result =
            DesignExecutionReconciler
                .ReconcileAnalysisRules(
                    scenario.Profile,
                    log,
                    scenario.PatternBytes);

        Assert.False(
            result.Success);
        Assert.Equal(
            DesignExecutionIdentityFailureKind.LogTargetIdentityMismatch,
            result.Identity.FailureKind);
        Assert.Empty(
            result.AnalysisRuleEvidence);
    }

    [Fact]
    public void M27QST_AnalysisRuleEvidenceIsDeterministic()
    {
        var scenario =
            Scenario();

        var log =
            BuildLog(
                scenario.Pattern);

        var first =
            DesignExecutionReconciler
                .ReconcileAnalysisRules(
                    scenario.Profile,
                    log,
                    scenario.PatternBytes);

        var second =
            DesignExecutionReconciler
                .ReconcileAnalysisRules(
                    scenario.Profile,
                    log,
                    scenario.PatternBytes);

        Assert.Equal(
            Signature(first),
            Signature(second));
    }

    private static TestScenario Scenario()
    {
        var source =
            new SourceText(
                "Cell.ganglion",
                ProjectText());

        var generated =
            GanglionProjectGenerator.Generate(
                source);

        var project =
            GanglionProjectParser.Parse(
                source);

        var patternFile =
            Assert.Single(
                generated.Files,
                static file =>
                    file.FileName.EndsWith(
                        ".gngp",
                        StringComparison.Ordinal));

        var pattern =
            AnalysisPatternArtifactSerializer
                .Deserialize(
                    patternFile.Content);

        var profileResult =
            CapabilityUsageAnalyzer
                .AnalyzeValidatedProjectV1(
                    new ValidatedProjectCapabilityInput(
                        project,
                        generated.Artifact,
                        pattern));

        Assert.True(
            profileResult.Success);

        return new TestScenario(
            Assert.IsType<CapabilityUsageReport>(
                profileResult.Report),
            pattern,
            AnalysisPatternArtifactSerializer
                .SerializeUtf8(
                    pattern));
    }

    private static byte[] BuildLog(
        AnalysisPatternArtifact pattern,
        params LogSpec[] middle) =>
        BuildLog(
            pattern,
            null,
            middle);

    private static byte[] BuildLog(
        AnalysisPatternArtifact pattern,
        string? artifactVersionOverride,
        IReadOnlyList<LogSpec> middle)
    {
        var specs =
            new List<LogSpec>
            {
                Spec(
                    ExecutionLogRecordType.SessionStarted,
                    null,
                    ("profile",
                        "m27-analysis-rule")),
                Spec(
                    ExecutionLogRecordType.ArtifactActivated,
                    0,
                    ("artifactFileDigest",
                        pattern.TargetArtifactFileDigest),
                    ("artifactVersion",
                        artifactVersionOverride ??
                        pattern.TargetArtifactVersion),
                    ("networkVersion",
                        pattern.TargetNetworkVersion)),
            };

        specs.AddRange(
            middle);

        specs.Add(
            Spec(
                ExecutionLogRecordType.SessionStopped,
                100));

        var builder =
            new StringBuilder();

        var previous =
            ExecutionLogSchema.ZeroHash;

        ulong sequence =
            1;

        foreach (var spec in specs)
        {
            var record =
                ExecutionLogCanonical.Create(
                    sequence,
                    spec.RecordType,
                    spec.LogicalTimestamp,
                    spec.Attributes,
                    previous);

            builder.Append(
                ExecutionLogCanonical.Serialize(
                    record));
            builder.Append(
                '\n');

            previous =
                record.RecordHash;
            sequence++;
        }

        return Encoding.UTF8.GetBytes(
            builder.ToString());
    }

    private static LogSpec Spec(
        ExecutionLogRecordType type,
        long? logicalTimestamp,
        params (string Key, string Value)[] attributes) =>
        new(
            type,
            logicalTimestamp,
            attributes
                .Select(
                    static item =>
                        new KeyValuePair<string, string>(
                            item.Key,
                            item.Value))
                .ToArray());

    private static string[] Signature(
        DesignExecutionAnalysisRuleReconciliationResult result) =>
        result.AnalysisRuleEvidence
            .Select(
                static rule =>
                    $"{rule.RuleId}:{rule.VerificationState}:{string.Join("|", rule.Findings.Select(static finding => $"{finding.Code}:{finding.RecordSequence}:{finding.RelatedRecordSequence}:{finding.MessageKey}"))}")
            .ToArray();

    private static string ProjectText() =>
        """
        ganglion project 1;

        equipment Cell {
            role Axis;

            operation Move on Axis
                intent "Move"
                resource "Axis"
                payload "Target=1";
        }

        analysis 1 "Cell.acceptance" {
            rule "no-faults" Forbid {
                match FaultRaised {
                }
            }

            rule "no-stop" Forbid {
                match SessionStopped {
                }
            }
        }
        """;

    private sealed record TestScenario(
        CapabilityUsageReport Profile,
        AnalysisPatternArtifact Pattern,
        byte[] PatternBytes);

    private sealed record LogSpec(
        ExecutionLogRecordType RecordType,
        long? LogicalTimestamp,
        IReadOnlyList<KeyValuePair<string, string>> Attributes);
}
