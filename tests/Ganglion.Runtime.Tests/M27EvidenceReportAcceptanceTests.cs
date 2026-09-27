using System.Text;
using Ganglion.Analysis;
using Ganglion.Authoring;
using Ganglion.Cli;
using Ganglion.LogSchema;
using Ganglion.LogVerifier;

namespace Ganglion.Runtime.Tests;

public sealed class M27EvidenceReportAcceptanceTests
{
    [Fact]
    public void M27U_ReportReconciliationIsDeterministicAndPreservesNegativeEvidence()
    {
        var scenario = Scenario();
        var log = BuildLog(scenario.Pattern);

        var first = DesignExecutionReconciler.ReconcileReport(
            scenario.Profile, log, scenario.PatternBytes);
        var second = DesignExecutionReconciler.ReconcileReport(
            scenario.Profile, log, scenario.PatternBytes);

        Assert.True(first.Success);
        Assert.True(second.Success);

        var firstReport = Assert.IsType<DesignExecutionEvidenceReport>(first.Report);
        var secondReport = Assert.IsType<DesignExecutionEvidenceReport>(second.Report);

        Assert.Equal(
            DesignExecutionEvidenceReportSerializer.Serialize(firstReport),
            DesignExecutionEvidenceReportSerializer.Serialize(secondReport));
        Assert.Equal(
            DesignExecutionEvidenceReportSerializer.SerializeText(firstReport),
            DesignExecutionEvidenceReportSerializer.SerializeText(secondReport));

        Assert.All(
            firstReport.EntityEvidence,
            static item =>
                Assert.Equal(
                    DesignExecutionObservationState.NotObservedInEvidence,
                    item.ObservationState));
        Assert.All(
            firstReport.OperationEvidence,
            static item =>
                Assert.Equal(
                    DesignExecutionObservationState.NotObservedInEvidence,
                    item.ObservationState));
    }

    [Fact]
    public void M27U_IdentityFailureProducesNoPartialReport()
    {
        var scenario = Scenario();
        var validLog = BuildLog(scenario.Pattern);

        var integrityFailure = DesignExecutionReconciler.ReconcileReport(
            scenario.Profile,
            validLog[..^1],
            scenario.PatternBytes);

        Assert.False(integrityFailure.Success);
        Assert.Equal(
            DesignExecutionIdentityFailureKind.IntegrityFailure,
            integrityFailure.Identity.FailureKind);
        Assert.Null(integrityFailure.Report);

        var wrongTargetLog = BuildLog(
            scenario.Pattern,
            "different-artifact-version");

        var targetFailure = DesignExecutionReconciler.ReconcileReport(
            scenario.Profile,
            wrongTargetLog,
            scenario.PatternBytes);

        Assert.False(targetFailure.Success);
        Assert.Equal(
            DesignExecutionIdentityFailureKind.LogTargetIdentityMismatch,
            targetFailure.Identity.FailureKind);
        Assert.Null(targetFailure.Report);
    }

    [Fact]
    public void M27U_ProcedureAndConditionRemainOutsideEvidenceContract()
    {
        var scenario = Scenario();
        var result = DesignExecutionReconciler.ReconcileReport(
            scenario.Profile,
            BuildLog(scenario.Pattern),
            scenario.PatternBytes);

        var report = Assert.IsType<DesignExecutionEvidenceReport>(result.Report);
        var json = DesignExecutionEvidenceReportSerializer.Serialize(report);

        Assert.DoesNotContain("Cell::CanMove", json, StringComparison.Ordinal);
        Assert.DoesNotContain("Cell::Run", json, StringComparison.Ordinal);
        Assert.DoesNotContain("procedure", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("condition", json, StringComparison.OrdinalIgnoreCase);

        Assert.All(
            report.EntityEvidence,
            static item =>
                Assert.Equal(
                    DesignExecutionEntityKind.Observation,
                    item.Kind));
    }

    [Fact]
    public void M27U_GenericFailureStillProducesReportAndNotEvaluatedRules()
    {
        var scenario = Scenario();
        var log = BuildLog(
            scenario.Pattern,
            null,
            [
                Spec(
                    ExecutionLogRecordType.ActionIntentProduced,
                    10,
                    ("intentId", "unknown-intent"),
                    ("bindingId", "unknown-binding")),
            ]);

        var result = DesignExecutionReconciler.ReconcileReport(
            scenario.Profile,
            log,
            scenario.PatternBytes);

        Assert.True(result.Success);
        var report = Assert.IsType<DesignExecutionEvidenceReport>(result.Report);
        Assert.Equal(VerificationStatus.Fail, report.Verification.GenericStatus);
        Assert.Equal(VerificationStatus.NotEvaluated, report.Verification.PatternStatus);
        Assert.All(
            report.AnalysisRuleEvidence,
            static item =>
                Assert.Equal(
                    AnalysisRuleVerificationState.NotEvaluated,
                    item.VerificationState));
    }

    private static TestScenario Scenario()
    {
        var source = new SourceText("Cell.ganglion", ProjectText());
        var generated = GanglionProjectGenerator.Generate(source);
        var project = GanglionProjectParser.Parse(source);
        var patternFile = Assert.Single(
            generated.Files,
            static file => file.FileName.EndsWith(".gngp", StringComparison.Ordinal));
        var pattern = AnalysisPatternArtifactSerializer.Deserialize(patternFile.Content);
        var profileResult = CapabilityUsageAnalyzer.AnalyzeValidatedProjectV1(
            new ValidatedProjectCapabilityInput(project, generated.Artifact, pattern));

        Assert.True(profileResult.Success);

        return new TestScenario(
            Assert.IsType<CapabilityUsageReport>(profileResult.Report),
            pattern,
            AnalysisPatternArtifactSerializer.SerializeUtf8(pattern));
    }

    private static byte[] BuildLog(
        AnalysisPatternArtifact pattern,
        params LogSpec[] middle) =>
        BuildLog(pattern, null, middle);

    private static byte[] BuildLog(
        AnalysisPatternArtifact pattern,
        string? artifactVersionOverride,
        IReadOnlyList<LogSpec>? middle = null)
    {
        var specs = new List<LogSpec>
        {
            Spec(
                ExecutionLogRecordType.SessionStarted,
                null,
                ("profile", "m27-report")),
            Spec(
                ExecutionLogRecordType.ArtifactActivated,
                0,
                ("artifactFileDigest", pattern.TargetArtifactFileDigest),
                ("artifactVersion", artifactVersionOverride ?? pattern.TargetArtifactVersion),
                ("networkVersion", pattern.TargetNetworkVersion)),
        };

        if (middle is not null)
        {
            specs.AddRange(middle);
        }

        specs.Add(Spec(ExecutionLogRecordType.SessionStopped, 100));

        var builder = new StringBuilder();
        var previous = ExecutionLogSchema.ZeroHash;
        ulong sequence = 1;

        foreach (var spec in specs)
        {
            var record = ExecutionLogCanonical.Create(
                sequence,
                spec.RecordType,
                spec.LogicalTimestamp,
                spec.Attributes,
                previous);
            builder.Append(ExecutionLogCanonical.Serialize(record));
            builder.Append('\n');
            previous = record.RecordHash;
            sequence++;
        }

        return Encoding.UTF8.GetBytes(builder.ToString());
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
                        new KeyValuePair<string, string>(item.Key, item.Value))
                .ToArray());

    private static string ProjectText() =>
        """
        ganglion project 1;

        equipment Cell {
            role Axis;
            observation level Ready on Axis;
            condition CanMove from Ready;
            operation Move on Axis
                intent "Move"
                resource "Axis"
                payload "Target=1";

            procedure Run {
                invoke Move;
                await CanMove;
                complete;
            }
        }

        analysis 1 "Cell.acceptance" {
            rule "no-faults" Forbid {
                match FaultRaised {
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
