using System.Text;
using Ganglion.Analysis;
using Ganglion.Authoring;
using Ganglion.Cli;
using Ganglion.Compiler;
using Ganglion.LogSchema;
using Ganglion.LogVerifier;

namespace Ganglion.Runtime.Tests;

public sealed class M27OperationReconciliationTests
{
    [Fact]
    public void M27MN_OperationEvidenceUsesExactActionBindingAndExplicitLifecycleIds()
    {
        var scenario =
            Scenario();

        var move =
            Operation(
                scenario,
                "Cell::Move");

        var bindingId =
            Assert.Single(
                move.ActionBindingIds)
            .Value;

        var log =
            BuildLog(
                scenario.Pattern,
                Spec(
                    ExecutionLogRecordType.ActionIntentProduced,
                    10,
                    ("intentId", "intent-1"),
                    ("bindingId", bindingId)),
                Spec(
                    ExecutionLogRecordType.ArbitrationDecision,
                    11,
                    ("intentId", "intent-1"),
                    ("status", "Selected")),
                Spec(
                    ExecutionLogRecordType.SafetyDecision,
                    12,
                    ("intentId", "intent-1"),
                    ("allowed", "true")),
                Spec(
                    ExecutionLogRecordType.ActionDispatched,
                    13,
                    ("intentId", "intent-1"),
                    ("executionId", "exec-1"),
                    ("correlationSequence", "7")),
                Spec(
                    ExecutionLogRecordType.ActionOutcomeAccepted,
                    14,
                    ("intentId", "intent-1"),
                    ("executionId", "exec-1"),
                    ("correlationSequence", "7"),
                    ("status", "Accepted")),
                Spec(
                    ExecutionLogRecordType.ActionOutcomeAccepted,
                    15,
                    ("intentId", "intent-1"),
                    ("executionId", "exec-1"),
                    ("correlationSequence", "7"),
                    ("status", "Completed")));

        var result =
            DesignExecutionReconciler
                .ReconcileOperations(
                    scenario.Profile,
                    log,
                    scenario.PatternBytes);

        Assert.True(
            result.Success);
        Assert.Equal(
            VerificationStatus.Pass,
            result.Identity.Verification.GenericStatus);

        var observed =
            Assert.Single(
                result.OperationEvidence,
                static item =>
                    item.OperationId ==
                    "Cell::Move");

        Assert.Equal(
            DesignExecutionEvidenceAvailability.Complete,
            observed.EvidenceAvailability);
        Assert.Equal(
            DesignExecutionObservationState.Observed,
            observed.ObservationState);

        var intent =
            Assert.Single(
                observed.IntentEvidence);

        Assert.Equal(
            "intent-1",
            intent.IntentId);
        Assert.Equal(
            3UL,
            intent.ProducedRecordSequence);
        Assert.Equal(
            [4UL],
            intent.ArbitrationRecordSequences);
        Assert.Equal(
            [5UL],
            intent.SafetyRecordSequences);
        Assert.Equal(
            [6UL],
            intent.DispatchRecordSequences);
        Assert.Equal(
            [
                7UL,
                8UL,
            ],
            intent.OutcomeRecordSequences);

        var absent =
            Assert.Single(
                result.OperationEvidence,
                static item =>
                    item.OperationId ==
                    "Cell::Grip");

        Assert.Equal(
            DesignExecutionObservationState.NotObservedInEvidence,
            absent.ObservationState);
        Assert.Empty(
            absent.IntentEvidence);
    }

    [Fact]
    public void M27MP_OperationBindingDoesNotFallbackToNameResourceOrPayload()
    {
        var scenario =
            Scenario();

        var log =
            BuildLog(
                scenario.Pattern,
                Spec(
                    ExecutionLogRecordType.ActionIntentProduced,
                    10,
                    ("intentId", "by-name"),
                    ("bindingId", "Cell::Move")),
                Spec(
                    ExecutionLogRecordType.ActionIntentProduced,
                    11,
                    ("intentId", "by-resource"),
                    ("bindingId", "Axis")),
                Spec(
                    ExecutionLogRecordType.ActionIntentProduced,
                    12,
                    ("intentId", "by-payload"),
                    ("bindingId", "Target=1")));

        var result =
            DesignExecutionReconciler
                .ReconcileOperations(
                    scenario.Profile,
                    log,
                    scenario.PatternBytes);

        Assert.True(
            result.Success);
        Assert.Equal(
            VerificationStatus.Fail,
            result.Identity.Verification.GenericStatus);

        Assert.All(
            result.OperationEvidence,
            static item =>
            {
                Assert.Equal(
                    DesignExecutionObservationState.NotObservedInEvidence,
                    item.ObservationState);
                Assert.Empty(
                    item.IntentEvidence);
            });
    }

    [Fact]
    public void M27N_OutcomeRequiresExplicitIntentAndDispatchedExecutionIdentity()
    {
        var scenario =
            Scenario();

        var move =
            Operation(
                scenario,
                "Cell::Move");

        var bindingId =
            Assert.Single(
                move.ActionBindingIds)
            .Value;

        var log =
            BuildLog(
                scenario.Pattern,
                Spec(
                    ExecutionLogRecordType.ActionIntentProduced,
                    10,
                    ("intentId", "intent-1"),
                    ("bindingId", bindingId)),
                Spec(
                    ExecutionLogRecordType.ArbitrationDecision,
                    11,
                    ("intentId", "intent-1"),
                    ("status", "Selected")),
                Spec(
                    ExecutionLogRecordType.SafetyDecision,
                    12,
                    ("intentId", "intent-1"),
                    ("allowed", "true")),
                Spec(
                    ExecutionLogRecordType.ActionDispatched,
                    13,
                    ("intentId", "intent-1"),
                    ("executionId", "exec-1"),
                    ("correlationSequence", "7")),
                Spec(
                    ExecutionLogRecordType.ActionOutcomeAccepted,
                    14,
                    ("intentId", "intent-1"),
                    ("executionId", "other-exec"),
                    ("correlationSequence", "7"),
                    ("status", "Completed")),
                Spec(
                    ExecutionLogRecordType.ActionOutcomeAccepted,
                    15,
                    ("intentId", "other-intent"),
                    ("executionId", "exec-1"),
                    ("correlationSequence", "7"),
                    ("status", "Completed")));

        var result =
            DesignExecutionReconciler
                .ReconcileOperations(
                    scenario.Profile,
                    log,
                    scenario.PatternBytes);

        Assert.True(
            result.Success);
        Assert.Equal(
            VerificationStatus.Fail,
            result.Identity.Verification.GenericStatus);

        var intent =
            Assert.Single(
                Assert.Single(
                    result.OperationEvidence,
                    static item =>
                        item.OperationId ==
                        "Cell::Move")
                .IntentEvidence);

        Assert.Equal(
            [6UL],
            intent.DispatchRecordSequences);
        Assert.Empty(
            intent.OutcomeRecordSequences);
    }

    [Fact]
    public void M27N_DuplicateIntentGenericFailurePreservesImmutableProducedFacts()
    {
        var scenario =
            Scenario();

        var move =
            Operation(
                scenario,
                "Cell::Move");

        var bindingId =
            Assert.Single(
                move.ActionBindingIds)
            .Value;

        var log =
            BuildLog(
                scenario.Pattern,
                Spec(
                    ExecutionLogRecordType.ActionIntentProduced,
                    10,
                    ("intentId", "duplicate"),
                    ("bindingId", bindingId)),
                Spec(
                    ExecutionLogRecordType.ActionIntentProduced,
                    11,
                    ("intentId", "duplicate"),
                    ("bindingId", bindingId)),
                Spec(
                    ExecutionLogRecordType.ArbitrationDecision,
                    12,
                    ("intentId", "duplicate"),
                    ("status", "Rejected")));

        var result =
            DesignExecutionReconciler
                .ReconcileOperations(
                    scenario.Profile,
                    log,
                    scenario.PatternBytes);

        Assert.True(
            result.Success);
        Assert.Equal(
            VerificationStatus.Fail,
            result.Identity.Verification.GenericStatus);

        var intents =
            Assert.Single(
                    result.OperationEvidence,
                    static item =>
                        item.OperationId ==
                        "Cell::Move")
                .IntentEvidence;

        Assert.Equal(
            2,
            intents.Count);
        Assert.Equal(
            [
                3UL,
                4UL,
            ],
            intents.Select(
                static item =>
                    item.ProducedRecordSequence));
        Assert.All(
            intents,
            static item =>
                Assert.Equal(
                    [5UL],
                    item.ArbitrationRecordSequences));
    }

    [Fact]
    public void M27O_LifecycleStatusesAreNotFilteredOrReinterpreted()
    {
        var scenario =
            Scenario();

        var move =
            Operation(
                scenario,
                "Cell::Move");

        var bindingId =
            Assert.Single(
                move.ActionBindingIds)
            .Value;

        var log =
            BuildLog(
                scenario.Pattern,
                Spec(
                    ExecutionLogRecordType.ActionIntentProduced,
                    10,
                    ("intentId", "intent-1"),
                    ("bindingId", bindingId)),
                Spec(
                    ExecutionLogRecordType.ArbitrationDecision,
                    11,
                    ("intentId", "intent-1"),
                    ("status", "Rejected")),
                Spec(
                    ExecutionLogRecordType.SafetyDecision,
                    12,
                    ("intentId", "intent-1"),
                    ("allowed", "false")));

        var result =
            DesignExecutionReconciler
                .ReconcileOperations(
                    scenario.Profile,
                    log,
                    scenario.PatternBytes);

        var intent =
            Assert.Single(
                Assert.Single(
                    result.OperationEvidence,
                    static item =>
                        item.OperationId ==
                        "Cell::Move")
                .IntentEvidence);

        Assert.Equal(
            [4UL],
            intent.ArbitrationRecordSequences);
        Assert.Equal(
            [5UL],
            intent.SafetyRecordSequences);
        Assert.Empty(
            intent.DispatchRecordSequences);
        Assert.Empty(
            intent.OutcomeRecordSequences);
    }

    [Fact]
    public void M27F_IdentityFailureProducesNoOperationEvidence()
    {
        var scenario =
            Scenario();

        var move =
            Operation(
                scenario,
                "Cell::Move");

        var bindingId =
            Assert.Single(
                move.ActionBindingIds)
            .Value;

        var log =
            BuildLog(
                scenario.Pattern,
                artifactVersionOverride:
                    "different-artifact-version",
                middle:
                [
                    Spec(
                        ExecutionLogRecordType.ActionIntentProduced,
                        10,
                        ("intentId", "intent-1"),
                        ("bindingId", bindingId)),
                ]);

        var result =
            DesignExecutionReconciler
                .ReconcileOperations(
                    scenario.Profile,
                    log,
                    scenario.PatternBytes);

        Assert.False(
            result.Success);
        Assert.Equal(
            DesignExecutionIdentityFailureKind.LogTargetIdentityMismatch,
            result.Identity.FailureKind);
        Assert.Empty(
            result.OperationEvidence);
    }

    [Fact]
    public void M27MN_OperationEvidenceIsDeterministic()
    {
        var scenario =
            Scenario();

        var move =
            Operation(
                scenario,
                "Cell::Move");

        var bindingId =
            Assert.Single(
                move.ActionBindingIds)
            .Value;

        var log =
            BuildLog(
                scenario.Pattern,
                Spec(
                    ExecutionLogRecordType.ActionIntentProduced,
                    10,
                    ("intentId", "intent-1"),
                    ("bindingId", bindingId)),
                Spec(
                    ExecutionLogRecordType.SafetyDecision,
                    12,
                    ("intentId", "intent-1"),
                    ("allowed", "false")),
                Spec(
                    ExecutionLogRecordType.ArbitrationDecision,
                    11,
                    ("intentId", "intent-1"),
                    ("status", "Rejected")));

        var first =
            DesignExecutionReconciler
                .ReconcileOperations(
                    scenario.Profile,
                    log,
                    scenario.PatternBytes);

        var second =
            DesignExecutionReconciler
                .ReconcileOperations(
                    scenario.Profile,
                    log,
                    scenario.PatternBytes);

        Assert.Equal(
            OperationSignature(
                first),
            OperationSignature(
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

    private static EquipmentOperationProjection Operation(
        TestScenario scenario,
        string operationId) =>
        Assert.Single(
            scenario.Generated.Artifact
                .EquipmentProjection!
                .Operations,
            item =>
                item.OperationId.Value ==
                operationId);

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
                        "m27-operation")),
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

    private static string[] OperationSignature(
        DesignExecutionOperationReconciliationResult result) =>
        result.OperationEvidence
            .Select(
                static operation =>
                    $"{operation.OperationId}:{operation.EvidenceAvailability}:{operation.ObservationState}:{string.Join("|", operation.IntentEvidence.Select(static intent => $"{intent.IntentId}:{intent.ProducedRecordSequence}:{string.Join(",", intent.ArbitrationRecordSequences)}:{string.Join(",", intent.SafetyRecordSequences)}:{string.Join(",", intent.DispatchRecordSequences)}:{string.Join(",", intent.OutcomeRecordSequences)}"))}")
            .ToArray();

    private static string ProjectText() =>
        """
        ganglion project 1;

        equipment Cell {
            role Axis;
            role Clamp;

            operation Move on Axis
                intent "Move"
                resource "Axis"
                payload "Target=1";

            operation Grip on Clamp
                intent "Grip"
                resource "Clamp"
                payload "Close";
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
