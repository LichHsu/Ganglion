using System.Text;
using Ganglion.Analysis;
using Ganglion.Authoring;
using Ganglion.Cli;
using Ganglion.Compiler;
using Ganglion.LogSchema;
using Ganglion.LogVerifier;

namespace Ganglion.Runtime.Tests;

public sealed class M27ObservationReconciliationTests
{
    [Fact]
    public void M27JKL_ObservationEvidenceUsesExactInputBindingAndCanonicalSequences()
    {
        var scenario =
            Scenario();

        var ready =
            Assert.Single(
                scenario.Generated.Artifact
                    .EquipmentProjection!
                    .Observations,
                static item =>
                    item.ObservationId.Value ==
                    "Cell::Ready");

        var started =
            Assert.Single(
                scenario.Generated.Artifact
                    .EquipmentProjection!
                    .Observations,
                static item =>
                    item.ObservationId.Value ==
                    "Cell::Started");

        var operation =
            Assert.Single(
                scenario.Generated.Artifact
                    .EquipmentProjection!
                    .Operations,
                static item =>
                    item.OperationId.Value ==
                    "Cell::Move");

        var log =
            BuildLog(
                scenario.Pattern,
                Spec(
                    ExecutionLogRecordType.SemanticInputAccepted,
                    10,
                    ("bindingId",
                        ready.BindingId.Value)),
                Spec(
                    ExecutionLogRecordType.FeedbackInputAccepted,
                    11,
                    ("bindingId",
                        started.BindingId.Value)),
                Spec(
                    ExecutionLogRecordType.SemanticInputAccepted,
                    12,
                    ("bindingId",
                        ready.BindingId.Value)),
                Spec(
                    ExecutionLogRecordType.SemanticInputAccepted,
                    13,
                    ("bindingId",
                        operation.InvocationBindingId.Value)));

        var result =
            DesignExecutionReconciler
                .ReconcileObservations(
                    scenario.Profile,
                    log,
                    scenario.PatternBytes);

        Assert.True(
            result.Success);
        Assert.True(
            result.Identity.Success);

        Assert.Equal(
            [
                "Cell::Ready",
                "Cell::Started",
            ],
            result.EntityEvidence
                .Select(
                    static item =>
                        item.EntityId));

        var readyEvidence =
            Assert.Single(
                result.EntityEvidence,
                static item =>
                    item.EntityId ==
                    "Cell::Ready");

        Assert.Equal(
            DesignExecutionEvidenceAvailability.Complete,
            readyEvidence.EvidenceAvailability);
        Assert.Equal(
            DesignExecutionObservationState.Observed,
            readyEvidence.ObservationState);
        Assert.Equal(
            [
                3UL,
                5UL,
            ],
            readyEvidence.RecordSequences);

        var startedEvidence =
            Assert.Single(
                result.EntityEvidence,
                static item =>
                    item.EntityId ==
                    "Cell::Started");

        Assert.Equal(
            DesignExecutionEvidenceAvailability.Complete,
            startedEvidence.EvidenceAvailability);
        Assert.Equal(
            DesignExecutionObservationState.NotObservedInEvidence,
            startedEvidence.ObservationState);
        Assert.Empty(
            startedEvidence.RecordSequences);
    }

    [Fact]
    public void M27J_ObservationEvidenceHasNoNameSignalOrUnknownBindingFallback()
    {
        var scenario =
            Scenario();

        var log =
            BuildLog(
                scenario.Pattern,
                Spec(
                    ExecutionLogRecordType.SemanticInputAccepted,
                    10,
                    ("bindingId",
                        "Cell::Ready")),
                Spec(
                    ExecutionLogRecordType.SemanticInputAccepted,
                    11,
                    ("bindingId",
                        "axis-ready")),
                Spec(
                    ExecutionLogRecordType.SemanticInputAccepted,
                    12,
                    ("bindingId",
                        "unknown-binding")));

        var result =
            DesignExecutionReconciler
                .ReconcileObservations(
                    scenario.Profile,
                    log,
                    scenario.PatternBytes);

        Assert.True(
            result.Success);
        Assert.All(
            result.EntityEvidence,
            static item =>
            {
                Assert.Equal(
                    DesignExecutionObservationState.NotObservedInEvidence,
                    item.ObservationState);
                Assert.Empty(
                    item.RecordSequences);
            });
    }

    [Fact]
    public void M27J_OnlySemanticInputAcceptedCountsAsObservationEvidence()
    {
        var scenario =
            Scenario();

        var ready =
            Assert.Single(
                scenario.Generated.Artifact
                    .EquipmentProjection!
                    .Observations,
                static item =>
                    item.ObservationId.Value ==
                    "Cell::Ready");

        var log =
            BuildLog(
                scenario.Pattern,
                Spec(
                    ExecutionLogRecordType.FeedbackInputAccepted,
                    10,
                    ("bindingId",
                        ready.BindingId.Value)));

        var result =
            DesignExecutionReconciler
                .ReconcileObservations(
                    scenario.Profile,
                    log,
                    scenario.PatternBytes);

        var evidence =
            Assert.Single(
                result.EntityEvidence,
                static item =>
                    item.EntityId ==
                    "Cell::Ready");

        Assert.Equal(
            DesignExecutionObservationState.NotObservedInEvidence,
            evidence.ObservationState);
        Assert.Empty(
            evidence.RecordSequences);
    }

    [Fact]
    public void M27K_UnrelatedGenericFailurePreservesDirectObservationEvidence()
    {
        var scenario =
            Scenario();

        var ready =
            Assert.Single(
                scenario.Generated.Artifact
                    .EquipmentProjection!
                    .Observations,
                static item =>
                    item.ObservationId.Value ==
                    "Cell::Ready");

        var log =
            BuildLog(
                scenario.Pattern,
                Spec(
                    ExecutionLogRecordType.SessionStarted,
                    1,
                    ("profile",
                        "duplicate")),
                Spec(
                    ExecutionLogRecordType.SemanticInputAccepted,
                    10,
                    ("bindingId",
                        ready.BindingId.Value)));

        var result =
            DesignExecutionReconciler
                .ReconcileObservations(
                    scenario.Profile,
                    log,
                    scenario.PatternBytes);

        Assert.True(
            result.Success);
        Assert.Equal(
            VerificationStatus.Fail,
            result.Identity.Verification.GenericStatus);
        Assert.Equal(
            VerificationStatus.NotEvaluated,
            result.Identity.Verification.PatternStatus);

        var evidence =
            Assert.Single(
                result.EntityEvidence,
                static item =>
                    item.EntityId ==
                    "Cell::Ready");

        Assert.Equal(
            DesignExecutionObservationState.Observed,
            evidence.ObservationState);
        Assert.Single(
            evidence.RecordSequences);
    }

    [Fact]
    public void M27F_IdentityFailureProducesNoObservationEvidence()
    {
        var scenario =
            Scenario();

        var ready =
            Assert.Single(
                scenario.Generated.Artifact
                    .EquipmentProjection!
                    .Observations,
                static item =>
                    item.ObservationId.Value ==
                    "Cell::Ready");

        var log =
            BuildLog(
                scenario.Pattern,
                artifactVersionOverride:
                    "different-artifact-version",
                middle:
                [
                    Spec(
                        ExecutionLogRecordType.SemanticInputAccepted,
                        10,
                        ("bindingId",
                            ready.BindingId.Value)),
                ]);

        var result =
            DesignExecutionReconciler
                .ReconcileObservations(
                    scenario.Profile,
                    log,
                    scenario.PatternBytes);

        Assert.False(
            result.Success);
        Assert.Equal(
            DesignExecutionIdentityFailureKind.LogTargetIdentityMismatch,
            result.Identity.FailureKind);
        Assert.Empty(
            result.EntityEvidence);
    }

    [Fact]
    public void M27L_ObservationEvidenceIsDeterministicAcrossRepeatedReconciliation()
    {
        var scenario =
            Scenario();

        var ready =
            Assert.Single(
                scenario.Generated.Artifact
                    .EquipmentProjection!
                    .Observations,
                static item =>
                    item.ObservationId.Value ==
                    "Cell::Ready");

        var log =
            BuildLog(
                scenario.Pattern,
                Spec(
                    ExecutionLogRecordType.SemanticInputAccepted,
                    10,
                    ("bindingId",
                        ready.BindingId.Value)),
                Spec(
                    ExecutionLogRecordType.SemanticInputAccepted,
                    20,
                    ("bindingId",
                        ready.BindingId.Value)));

        var first =
            DesignExecutionReconciler
                .ReconcileObservations(
                    scenario.Profile,
                    log,
                    scenario.PatternBytes);

        var second =
            DesignExecutionReconciler
                .ReconcileObservations(
                    scenario.Profile,
                    log,
                    scenario.PatternBytes);

        Assert.Equal(
            ObservationSignature(
                first),
            ObservationSignature(
                second));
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
            generated,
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
                        "m27-observation")),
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

        return SerializeLog(
            specs);
    }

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

    private static string[] ObservationSignature(
        DesignExecutionObservationReconciliationResult result) =>
        result.EntityEvidence
            .Select(
                static item =>
                    $"{item.Kind}:{item.EntityId}:{item.EvidenceAvailability}:{item.ObservationState}:{string.Join(",", item.RecordSequences)}")
            .ToArray();

    private static string ProjectText() =>
        """
        ganglion project 1;

        equipment Cell {
            role Axis;
            observation level Ready on Axis;
            observation edge Started on Axis;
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
        }
        """;

    private sealed record TestScenario(
        GeneratedEquipmentProject Generated,
        CapabilityUsageReport Profile,
        AnalysisPatternArtifact Pattern,
        byte[] PatternBytes);

    private sealed record LogSpec(
        ExecutionLogRecordType RecordType,
        long? LogicalTimestamp,
        IReadOnlyList<KeyValuePair<string, string>> Attributes);
}
