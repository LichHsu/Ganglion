using System.Text;
using Ganglion.Analysis;
using Ganglion.Authoring;
using Ganglion.Cli;
using Ganglion.LogSchema;
using Ganglion.LogVerifier;

namespace Ganglion.Runtime.Tests;

public sealed class M27ObservationEvidenceTests
{
    [Fact]
    public void M27JK_ObservationUsesExactInputBindingIdentity()
    {
        var scenario =
            Scenario();

        var ready =
            Projection(
                scenario,
                "Cell::Ready");

        var log =
            ReadLog(
                BuildLog(
                    scenario.Pattern,
                    Spec(
                        ExecutionLogRecordType.SemanticInputAccepted,
                        10,
                        ("bindingId", ready.BindingId.Value))));

        var evidence =
            DesignExecutionReconciler
                .BuildObservationEvidence(
                    scenario.Profile,
                    scenario.Pattern,
                    log);

        var observed =
            Assert.Single(
                evidence,
                static item =>
                    item.EntityId ==
                    "Cell::Ready");

        Assert.Equal(
            DesignExecutionEvidenceAvailability.Complete,
            observed.EvidenceAvailability);
        Assert.Equal(
            DesignExecutionObservationState.Observed,
            observed.ObservationState);
        Assert.Single(
            observed.RecordSequences);

        var absent =
            Assert.Single(
                evidence,
                static item =>
                    item.EntityId ==
                    "Cell::Started");

        Assert.Equal(
            DesignExecutionEvidenceAvailability.Complete,
            absent.EvidenceAvailability);
        Assert.Equal(
            DesignExecutionObservationState.NotObservedInEvidence,
            absent.ObservationState);
        Assert.Empty(
            absent.RecordSequences);
    }

    [Fact]
    public void M27L_MultipleDirectObservationRecordsRemainAscendingAndDistinct()
    {
        var scenario =
            Scenario();

        var ready =
            Projection(
                scenario,
                "Cell::Ready");

        var log =
            ReadLog(
                BuildLog(
                    scenario.Pattern,
                    Spec(
                        ExecutionLogRecordType.SemanticInputAccepted,
                        30,
                        ("bindingId", ready.BindingId.Value)),
                    Spec(
                        ExecutionLogRecordType.SemanticInputAccepted,
                        10,
                        ("bindingId", ready.BindingId.Value)),
                    Spec(
                        ExecutionLogRecordType.SemanticInputAccepted,
                        20,
                        ("bindingId", ready.BindingId.Value))));

        var evidence =
            DesignExecutionReconciler
                .BuildObservationEvidence(
                    scenario.Profile,
                    scenario.Pattern,
                    log);

        var observed =
            Assert.Single(
                evidence,
                static item =>
                    item.EntityId ==
                    "Cell::Ready");

        Assert.Equal(
            [
                3UL,
                4UL,
                5UL,
            ],
            observed.RecordSequences);
    }

    [Fact]
    public void M27J_NameAndUnknownBindingDoNotFallbackToObservationIdentity()
    {
        var scenario =
            Scenario();

        var log =
            ReadLog(
                BuildLog(
                    scenario.Pattern,
                    Spec(
                        ExecutionLogRecordType.SemanticInputAccepted,
                        10,
                        ("bindingId", "Cell::Ready")),
                    Spec(
                        ExecutionLogRecordType.SemanticInputAccepted,
                        20,
                        ("bindingId", "Ready")),
                    Spec(
                        ExecutionLogRecordType.SemanticInputAccepted,
                        30,
                        ("bindingId", "axis-ready"))));

        var evidence =
            DesignExecutionReconciler
                .BuildObservationEvidence(
                    scenario.Profile,
                    scenario.Pattern,
                    log);

        Assert.All(
            evidence,
            static item =>
            {
                Assert.Equal(
                    DesignExecutionEvidenceAvailability.Complete,
                    item.EvidenceAvailability);
                Assert.Equal(
                    DesignExecutionObservationState.NotObservedInEvidence,
                    item.ObservationState);
                Assert.Empty(
                    item.RecordSequences);
            });
    }

    [Fact]
    public void M27J_OtherRecordTypesWithMatchingBindingAreNotObservationEvidence()
    {
        var scenario =
            Scenario();

        var ready =
            Projection(
                scenario,
                "Cell::Ready");

        var log =
            ReadLog(
                BuildLog(
                    scenario.Pattern,
                    Spec(
                        ExecutionLogRecordType.HardwareFrameAccepted,
                        10,
                        ("bindingId", ready.BindingId.Value)),
                    Spec(
                        ExecutionLogRecordType.ActionIntentProduced,
                        20,
                        ("bindingId", ready.BindingId.Value))));

        var evidence =
            DesignExecutionReconciler
                .BuildObservationEvidence(
                    scenario.Profile,
                    scenario.Pattern,
                    log);

        var readyEvidence =
            Assert.Single(
                evidence,
                static item =>
                    item.EntityId ==
                    "Cell::Ready");

        Assert.Equal(
            DesignExecutionObservationState.NotObservedInEvidence,
            readyEvidence.ObservationState);
        Assert.Empty(
            readyEvidence.RecordSequences);
    }

    [Fact]
    public void M27UV_MissingProjectionIsUnavailableNotNotObserved()
    {
        var scenario =
            Scenario();

        var augmentedEntities =
            scenario.Profile.Entities
                .Concat(
                    [
                        new CapabilityEntityProfile(
                            CapabilityEntityKind.Observation,
                            "Cell::Ghost",
                            []),
                    ])
                .ToArray();

        var augmentedProfile =
            CapabilityUsageReport.Create(
                CapabilityCatalogV1.Current,
                CapabilityInputKind.ProjectV1,
                scenario.Profile.ArtifactVersion,
                scenario.Profile.NetworkVersion,
                scenario.Profile.EquipmentDefinitionVersion,
                scenario.Profile.Capabilities,
                augmentedEntities,
                scenario.Profile.Relationships,
                scenario.Profile.Metrics);

        var log =
            ReadLog(
                BuildLog(
                    scenario.Pattern));

        var evidence =
            DesignExecutionReconciler
                .BuildObservationEvidence(
                    augmentedProfile,
                    scenario.Pattern,
                    log);

        var ghost =
            Assert.Single(
                evidence,
                static item =>
                    item.EntityId ==
                    "Cell::Ghost");

        Assert.Equal(
            DesignExecutionEvidenceAvailability.Unavailable,
            ghost.EvidenceAvailability);
        Assert.Equal(
            DesignExecutionObservationState.Undetermined,
            ghost.ObservationState);
        Assert.Empty(
            ghost.RecordSequences);
    }

    [Fact]
    public void M27J_ObservationEvidenceIsCanonicalByEntityId()
    {
        var scenario =
            Scenario();

        var log =
            ReadLog(
                BuildLog(
                    scenario.Pattern));

        var evidence =
            DesignExecutionReconciler
                .BuildObservationEvidence(
                    scenario.Profile,
                    scenario.Pattern,
                    log);

        Assert.Equal(
            [
                "Cell::Ready",
                "Cell::Started",
            ],
            evidence.Select(
                static item =>
                    item.EntityId));
    }

    [Fact]
    public void M27J_ObservationStageRejectsNonCanonicalLogEvidence()
    {
        var scenario =
            Scenario();

        var log =
            CanonicalExecutionLogPipeline.Read(
                BuildLog(
                    scenario.Pattern)[..^1]);

        Assert.Equal(
            VerificationStatus.Fail,
            log.IntegrityStatus);

        Assert.Throws<InvalidOperationException>(
            () =>
                DesignExecutionReconciler
                    .BuildObservationEvidence(
                        scenario.Profile,
                        scenario.Pattern,
                        log));
    }

    private static ScenarioData Scenario()
    {
        var source =
            new SourceText(
                "Cell.ganglion",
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
                """);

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

        return new ScenarioData(
            Assert.IsType<CapabilityUsageReport>(
                result.Report),
            pattern,
            generated.Artifact.EquipmentProjection!);
    }

    private static Ganglion.Compiler.EquipmentObservationProjection Projection(
        ScenarioData scenario,
        string observationId) =>
        Assert.Single(
            scenario.Projection.Observations,
            item =>
                item.ObservationId.Value ==
                observationId);

    private static CanonicalExecutionLogEvidence ReadLog(
        byte[] bytes)
    {
        var log =
            CanonicalExecutionLogPipeline.Read(
                bytes);

        Assert.Equal(
            VerificationStatus.Pass,
            log.IntegrityStatus);

        return log;
    }

    private static byte[] BuildLog(
        AnalysisPatternArtifact pattern,
        params LogSpec[] middle)
    {
        var specs =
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
                        pattern.TargetArtifactVersion),
                    ("networkVersion",
                        pattern.TargetNetworkVersion)),
            };

        specs.AddRange(
            middle);

        specs.Add(
            Spec(
                ExecutionLogRecordType.SessionStopped,
                40));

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

    private sealed record ScenarioData(
        CapabilityUsageReport Profile,
        AnalysisPatternArtifact Pattern,
        Ganglion.Compiler.EquipmentProjection Projection);

    private sealed record LogSpec(
        ExecutionLogRecordType RecordType,
        long? LogicalTimestamp,
        IReadOnlyList<KeyValuePair<string, string>> Attributes);
}
