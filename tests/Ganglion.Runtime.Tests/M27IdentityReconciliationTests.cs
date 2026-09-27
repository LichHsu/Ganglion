using System.Text;
using Ganglion.Analysis;
using Ganglion.Authoring;
using Ganglion.Cli;
using Ganglion.Compiler;
using Ganglion.LogSchema;
using Ganglion.LogVerifier;

namespace Ganglion.Runtime.Tests;

public sealed class M27IdentityReconciliationTests
{
    [Fact]
    public void M27F_ExactProjectPatternAndLogIdentityReconciles()
    {
        var scenario =
            Scenario(
                "FaultRaised");

        var result =
            DesignExecutionReconciler
                .ReconcileIdentity(
                    scenario.Profile,
                    scenario.LogBytes,
                    scenario.PatternBytes);

        Assert.True(
            result.Success);
        Assert.Null(
            result.FailureKind);
        Assert.Equal(
            scenario.Pattern.TargetArtifactFileDigest,
            result.ArtifactFileDigest);
        Assert.Equal(
            scenario.Profile.ArtifactVersion,
            result.ArtifactVersion);
        Assert.Equal(
            scenario.Profile.NetworkVersion,
            result.NetworkVersion);
        Assert.NotNull(
            result.LogRootHash);
        Assert.Equal(
            VerificationStatus.Pass,
            result.Verification.IntegrityStatus);
        Assert.Equal(
            VerificationStatus.Pass,
            result.Verification.GenericStatus);
        Assert.Equal(
            VerificationStatus.Pass,
            result.Verification.PatternStatus);
    }

    [Fact]
    public void M27F_PatternFailureRemainsEvidenceAndDoesNotBlockIdentityReconciliation()
    {
        var scenario =
            Scenario(
                "SessionStopped");

        var result =
            DesignExecutionReconciler
                .ReconcileIdentity(
                    scenario.Profile,
                    scenario.LogBytes,
                    scenario.PatternBytes);

        Assert.True(
            result.Success);
        Assert.Equal(
            VerificationStatus.Pass,
            result.Verification.IntegrityStatus);
        Assert.Equal(
            VerificationStatus.Pass,
            result.Verification.GenericStatus);
        Assert.Equal(
            VerificationStatus.Fail,
            result.Verification.PatternStatus);
        Assert.Contains(
            result.Verification.Findings,
            static finding =>
                finding.Category ==
                    VerificationCategory.Pattern &&
                finding.RuleId ==
                    "rule-1");
    }

    [Fact]
    public void M27F_UnrelatedGenericFailureDoesNotEraseExactIdentity()
    {
        var scenario =
            Scenario(
                "FaultRaised",
                middle:
                [
                    Spec(
                        ExecutionLogRecordType.SessionStarted,
                        0,
                        ("profile", "duplicate")),
                ]);

        var result =
            DesignExecutionReconciler
                .ReconcileIdentity(
                    scenario.Profile,
                    scenario.LogBytes,
                    scenario.PatternBytes);

        Assert.True(
            result.Success);
        Assert.Equal(
            VerificationStatus.Pass,
            result.Verification.IntegrityStatus);
        Assert.Equal(
            VerificationStatus.Fail,
            result.Verification.GenericStatus);
        Assert.Equal(
            VerificationStatus.NotEvaluated,
            result.Verification.PatternStatus);
        Assert.DoesNotContain(
            result.Verification.Findings,
            static finding =>
                finding.Code ==
                    LogVerificationCodes.TargetArtifactMismatch);
    }

    [Fact]
    public void M27F_IntegrityFailureProducesNoReconciledIdentity()
    {
        var scenario =
            Scenario(
                "FaultRaised");

        var result =
            DesignExecutionReconciler
                .ReconcileIdentity(
                    scenario.Profile,
                    scenario.LogBytes[..^1],
                    scenario.PatternBytes);

        Assert.False(
            result.Success);
        Assert.Equal(
            DesignExecutionIdentityFailureKind.IntegrityFailure,
            result.FailureKind);
        Assert.Null(
            result.ArtifactFileDigest);
        Assert.Null(
            result.ArtifactVersion);
        Assert.Null(
            result.NetworkVersion);
        Assert.Null(
            result.LogRootHash);
        Assert.Equal(
            VerificationStatus.Fail,
            result.Verification.IntegrityStatus);
    }

    [Fact]
    public void M27G_ProjectProfileTargetMismatchHasNoNameOrPathFallback()
    {
        var scenario =
            Scenario(
                "FaultRaised");

        var mismatched =
            CapabilityUsageReport.Create(
                CapabilityCatalogV1.Current,
                CapabilityInputKind.ProjectV1,
                "different-artifact-version",
                scenario.Profile.NetworkVersion,
                scenario.Profile.EquipmentDefinitionVersion,
                scenario.Profile.Capabilities,
                scenario.Profile.Entities,
                scenario.Profile.Relationships,
                scenario.Profile.Metrics);

        var result =
            DesignExecutionReconciler
                .ReconcileIdentity(
                    mismatched,
                    scenario.LogBytes,
                    scenario.PatternBytes);

        Assert.False(
            result.Success);
        Assert.Equal(
            DesignExecutionIdentityFailureKind.CapabilityProfileTargetMismatch,
            result.FailureKind);
        Assert.Equal(
            VerificationStatus.Pass,
            result.Verification.IntegrityStatus);
        Assert.Equal(
            VerificationStatus.Pass,
            result.Verification.GenericStatus);
    }

    [Fact]
    public void M27G_LogTargetMismatchUsesSharedM19IdentityAuthority()
    {
        var scenario =
            Scenario(
                "FaultRaised");

        var wrongLog =
            BuildLog(
                scenario.Pattern,
                artifactVersionOverride:
                    "different-artifact-version");

        var result =
            DesignExecutionReconciler
                .ReconcileIdentity(
                    scenario.Profile,
                    wrongLog,
                    scenario.PatternBytes);

        Assert.False(
            result.Success);
        Assert.Equal(
            DesignExecutionIdentityFailureKind.LogTargetIdentityMismatch,
            result.FailureKind);

        var finding =
            Assert.Single(
                result.Verification.Findings,
                static finding =>
                    finding.Code ==
                    LogVerificationCodes.TargetArtifactMismatch);

        Assert.Equal(
            "target-artifact",
            finding.RuleId);
        Assert.Equal(
            VerificationStatus.Fail,
            result.Verification.GenericStatus);
        Assert.Equal(
            VerificationStatus.NotEvaluated,
            result.Verification.PatternStatus);
    }

    [Fact]
    public void M27G_MissingActivationCannotProduceAuthoritativeJoin()
    {
        var scenario =
            Scenario(
                "FaultRaised");

        var log =
            BuildLogWithoutActivation();

        var result =
            DesignExecutionReconciler
                .ReconcileIdentity(
                    scenario.Profile,
                    log,
                    scenario.PatternBytes);

        Assert.False(
            result.Success);
        Assert.Equal(
            DesignExecutionIdentityFailureKind.LogTargetIdentityMismatch,
            result.FailureKind);
        Assert.Contains(
            result.Verification.Findings,
            static finding =>
                finding.Code ==
                    LogVerificationCodes.InvalidActivation);
    }

    [Fact]
    public void M27F_InvalidPatternArtifactProducesNoIdentity()
    {
        var scenario =
            Scenario(
                "FaultRaised");

        var invalidPattern =
            scenario.PatternBytes
                .Concat(
                    new byte[]
                    {
                        (byte)'\n',
                    })
                .ToArray();

        var result =
            DesignExecutionReconciler
                .ReconcileIdentity(
                    scenario.Profile,
                    scenario.LogBytes,
                    invalidPattern);

        Assert.False(
            result.Success);
        Assert.Equal(
            DesignExecutionIdentityFailureKind.InvalidPatternArtifact,
            result.FailureKind);
        Assert.Equal(
            VerificationStatus.Fail,
            result.Verification.IntegrityStatus);
        Assert.Contains(
            result.Verification.Findings,
            static finding =>
                finding.RuleId ==
                    "pattern" &&
                finding.MessageKey ==
                    "InvalidPatternArtifact");
    }

    [Fact]
    public void M27A_NonProjectCapabilityProfileIsRejected()
    {
        var scenario =
            Scenario(
                "FaultRaised");

        var source =
            new SourceText(
                "equipment.ganglion",
                """
                ganglion 2;
                equipment Cell {
                    role Axis;
                }
                """);

        var equipment =
            CapabilityUsageAnalyzer
                .AnalyzeEquipmentV2(
                    new GanglionCompilation(
                        [source]));

        Assert.True(
            equipment.Success);

        var profile =
            Assert.IsType<CapabilityUsageReport>(
                equipment.Report);

        var result =
            DesignExecutionReconciler
                .ReconcileIdentity(
                    profile,
                    scenario.LogBytes,
                    scenario.PatternBytes);

        Assert.False(
            result.Success);
        Assert.Equal(
            DesignExecutionIdentityFailureKind.CapabilityProfileNotProject,
            result.FailureKind);
    }

    [Fact]
    public void M27E_SharedIdentityRefactorPreservesM19ReportDeterminism()
    {
        var scenario =
            Scenario(
                "FaultRaised");

        var first =
            StaticLogVerifier.Verify(
                scenario.LogBytes,
                scenario.PatternBytes);

        var second =
            StaticLogVerifier.Verify(
                scenario.LogBytes,
                scenario.PatternBytes);

        Assert.Equal(
            LogVerificationReportSerializer.Serialize(
                first),
            LogVerificationReportSerializer.Serialize(
                second));

        var references =
            typeof(DesignExecutionReconciler)
                .Assembly
                .GetReferencedAssemblies()
                .Select(
                    static item =>
                        item.Name ??
                        string.Empty)
                .ToArray();

        foreach (var forbidden in
                 new[]
                 {
                     "Ganglion.LocalHost",
                     "Ganglion.Production",
                     "Ganglion.Hosting",
                     "Ganglion.Runtime",
                     "Ganglion.Control",
                     "Ganglion.Safety",
                     "Ganglion.Hardware",
                     "Ganglion.Vendors.Abstractions",
                     "Ganglion.Vendors.Virtual",
                     "Ganglion.LocalCore",
                 })
        {
            Assert.DoesNotContain(
                forbidden,
                references);
        }
    }

    private static TestScenario Scenario(
        string forbiddenRecordType,
        IReadOnlyList<LogSpec>? middle = null)
    {
        var source =
            new SourceText(
                "Cell.ganglion",
                ProjectText(
                    forbiddenRecordType));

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

        var result =
            CapabilityUsageAnalyzer
                .AnalyzeValidatedProjectV1(
                    new ValidatedProjectCapabilityInput(
                        project,
                        generated.Artifact,
                        pattern));

        Assert.True(
            result.Success);

        var profile =
            Assert.IsType<CapabilityUsageReport>(
                result.Report);

        var patternBytes =
            AnalysisPatternArtifactSerializer
                .SerializeUtf8(
                    pattern);

        var log =
            BuildLog(
                pattern,
                middle:
                    middle);

        return new TestScenario(
            profile,
            pattern,
            patternBytes,
            log);
    }

    private static byte[] BuildLog(
        AnalysisPatternArtifact pattern,
        string? artifactVersionOverride = null,
        IReadOnlyList<LogSpec>? middle = null)
    {
        var records =
            new List<LogSpec>
            {
                Spec(
                    ExecutionLogRecordType.SessionStarted,
                    null,
                    ("profile", "m27")),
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

        if (middle is not null)
        {
            records.AddRange(
                middle);
        }

        records.Add(
            Spec(
                ExecutionLogRecordType.SessionStopped,
                0));

        return SerializeLog(
            records);
    }

    private static byte[] BuildLogWithoutActivation() =>
        SerializeLog(
            [
                Spec(
                    ExecutionLogRecordType.SessionStarted,
                    null,
                    ("profile", "m27")),
                Spec(
                    ExecutionLogRecordType.SessionStopped,
                    0),
            ]);

    private static byte[] SerializeLog(
        IReadOnlyList<LogSpec> specs)
    {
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

    private static string ProjectText(
        string forbiddenRecordType) =>
        $$"""
        ganglion project 1;

        equipment Cell {
            role Axis;
            observation level Ready on Axis;
            operation Move on Axis
                intent "Move"
                resource "Axis"
                payload "Target=1";
        }

        analysis 1 "Cell.acceptance" {
            rule "rule-1" Forbid {
                match {{forbiddenRecordType}} {
                }
            }
        }
        """;

    private sealed record TestScenario(
        CapabilityUsageReport Profile,
        AnalysisPatternArtifact Pattern,
        byte[] PatternBytes,
        byte[] LogBytes);

    private sealed record LogSpec(
        ExecutionLogRecordType RecordType,
        long? LogicalTimestamp,
        IReadOnlyList<KeyValuePair<string, string>> Attributes);
}
