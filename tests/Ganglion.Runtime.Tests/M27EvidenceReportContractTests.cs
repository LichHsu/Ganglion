using Ganglion.LogVerifier;

namespace Ganglion.Runtime.Tests;

public sealed class M27EvidenceReportContractTests
{
    [Fact]
    public void M27H_ReportContractVersionAndCanonicalOrderingAreExplicit()
    {
        var report =
            DesignExecutionEvidenceReport.Create(
                Hash('a'),
                "artifact-v",
                "network-v",
                Hash('b'),
                new DesignExecutionVerificationSummary(
                    VerificationStatus.Pass,
                    VerificationStatus.Pass,
                    VerificationStatus.Fail),
                entityEvidence:
                [
                    new DesignExecutionEntityEvidence(
                        DesignExecutionEntityKind.Observation,
                        "Cell::Z",
                        DesignExecutionEvidenceAvailability.Complete,
                        DesignExecutionObservationState.Observed,
                        [9, 3, 9]),
                    new DesignExecutionEntityEvidence(
                        DesignExecutionEntityKind.Observation,
                        "Cell::A",
                        DesignExecutionEvidenceAvailability.Complete,
                        DesignExecutionObservationState.NotObservedInEvidence),
                ],
                operationEvidence:
                [
                    new DesignExecutionOperationEvidence(
                        "Cell::MoveZ",
                        DesignExecutionEvidenceAvailability.Complete,
                        DesignExecutionObservationState.Observed,
                        [
                            new DesignExecutionIntentEvidence(
                                "intent-z",
                                8,
                                arbitrationRecordSequences:
                                    [10, 9, 10],
                                safetyRecordSequences:
                                    [11],
                                dispatchRecordSequences:
                                    [12],
                                outcomeRecordSequences:
                                    [13]),
                            new DesignExecutionIntentEvidence(
                                "intent-a",
                                6),
                        ]),
                    new DesignExecutionOperationEvidence(
                        "Cell::MoveA",
                        DesignExecutionEvidenceAvailability.Complete,
                        DesignExecutionObservationState.NotObservedInEvidence),
                ],
                analysisRuleEvidence:
                [
                    new DesignExecutionAnalysisRuleEvidence(
                        "rule-z",
                        AnalysisRuleVerificationState.Fail,
                        [
                            new DesignExecutionRuleFindingEvidence(
                                "GNG8203",
                                20,
                                10,
                                "MissingPriorPrerequisite"),
                            new DesignExecutionRuleFindingEvidence(
                                "GNG8201",
                                18,
                                null,
                                "ForbiddenRecordObserved"),
                        ]),
                    new DesignExecutionAnalysisRuleEvidence(
                        "rule-a",
                        AnalysisRuleVerificationState.Pass),
                ]);

        Assert.Equal(
            1,
            DesignExecutionEvidenceVersions
                .ReportContractVersion);
        Assert.Equal(
            DesignExecutionEvidenceVersions
                .ReportContractVersion,
            report.ReportContractVersion);

        Assert.Equal(
            [
                "Cell::A",
                "Cell::Z",
            ],
            report.EntityEvidence
                .Select(
                    static item =>
                        item.EntityId));

        Assert.Equal(
            [
                3UL,
                9UL,
            ],
            report.EntityEvidence[1]
                .RecordSequences);

        Assert.Equal(
            [
                "Cell::MoveA",
                "Cell::MoveZ",
            ],
            report.OperationEvidence
                .Select(
                    static item =>
                        item.OperationId));

        var moveZ =
            report.OperationEvidence[1];

        Assert.Equal(
            [
                "intent-a",
                "intent-z",
            ],
            moveZ.IntentEvidence
                .Select(
                    static item =>
                        item.IntentId));

        Assert.Equal(
            [
                9UL,
                10UL,
            ],
            moveZ.IntentEvidence[1]
                .ArbitrationRecordSequences);

        Assert.Equal(
            [
                "rule-a",
                "rule-z",
            ],
            report.AnalysisRuleEvidence
                .Select(
                    static item =>
                        item.RuleId));

        Assert.Equal(
            [
                "GNG8201",
                "GNG8203",
            ],
            report.AnalysisRuleEvidence[1]
                .Findings
                .Select(
                    static item =>
                        item.Code));
    }

    [Fact]
    public void M27U_ObservationEvidenceStateInvariantsAreEnforced()
    {
        var observed =
            new DesignExecutionEntityEvidence(
                DesignExecutionEntityKind.Observation,
                "Cell::Ready",
                DesignExecutionEvidenceAvailability.Complete,
                DesignExecutionObservationState.Observed,
                [5]);

        Assert.Equal(
            [5UL],
            observed.RecordSequences);

        var absent =
            new DesignExecutionEntityEvidence(
                DesignExecutionEntityKind.Observation,
                "Cell::Stopped",
                DesignExecutionEvidenceAvailability.Complete,
                DesignExecutionObservationState.NotObservedInEvidence);

        Assert.Empty(
            absent.RecordSequences);

        var unavailable =
            new DesignExecutionEntityEvidence(
                DesignExecutionEntityKind.Observation,
                "Cell::Unknown",
                DesignExecutionEvidenceAvailability.Unavailable,
                DesignExecutionObservationState.Undetermined);

        Assert.Empty(
            unavailable.RecordSequences);

        Assert.Throws<InvalidOperationException>(
            () =>
                new DesignExecutionEntityEvidence(
                    DesignExecutionEntityKind.Observation,
                    "Cell::Invalid",
                    DesignExecutionEvidenceAvailability.Complete,
                    DesignExecutionObservationState.Observed));

        Assert.Throws<InvalidOperationException>(
            () =>
                new DesignExecutionEntityEvidence(
                    DesignExecutionEntityKind.Observation,
                    "Cell::Invalid",
                    DesignExecutionEvidenceAvailability.Complete,
                    DesignExecutionObservationState.NotObservedInEvidence,
                    [7]));

        Assert.Throws<InvalidOperationException>(
            () =>
                new DesignExecutionEntityEvidence(
                    DesignExecutionEntityKind.Observation,
                    "Cell::Invalid",
                    DesignExecutionEvidenceAvailability.Unavailable,
                    DesignExecutionObservationState.NotObservedInEvidence));

        Assert.Throws<InvalidOperationException>(
            () =>
                new DesignExecutionEntityEvidence(
                    DesignExecutionEntityKind.Observation,
                    "Cell::Invalid",
                    DesignExecutionEvidenceAvailability.Complete,
                    DesignExecutionObservationState.Undetermined));
    }

    [Fact]
    public void M27UV_OperationEvidenceUsesSameAvailabilitySemantics()
    {
        var intent =
            new DesignExecutionIntentEvidence(
                "intent-1",
                10,
                arbitrationRecordSequences:
                    [12],
                safetyRecordSequences:
                    [13],
                dispatchRecordSequences:
                    [14],
                outcomeRecordSequences:
                    [15]);

        var observed =
            new DesignExecutionOperationEvidence(
                "Cell::Move",
                DesignExecutionEvidenceAvailability.Complete,
                DesignExecutionObservationState.Observed,
                [intent]);

        Assert.Single(
            observed.IntentEvidence);

        Assert.Throws<InvalidOperationException>(
            () =>
                new DesignExecutionOperationEvidence(
                    "Cell::Move",
                    DesignExecutionEvidenceAvailability.Complete,
                    DesignExecutionObservationState.NotObservedInEvidence,
                    [intent]));

        Assert.Throws<InvalidOperationException>(
            () =>
                new DesignExecutionOperationEvidence(
                    "Cell::Move",
                    DesignExecutionEvidenceAvailability.Unavailable,
                    DesignExecutionObservationState.Undetermined,
                    [intent]));

        Assert.Throws<InvalidOperationException>(
            () =>
                new DesignExecutionIntentEvidence(
                    "intent-1",
                    0));
    }

    [Fact]
    public void M27N_GenericFailureDoesNotEraseImmutableIntentFacts()
    {
        var report =
            DesignExecutionEvidenceReport.Create(
                Hash('c'),
                "artifact-v",
                "network-v",
                Hash('d'),
                new DesignExecutionVerificationSummary(
                    VerificationStatus.Pass,
                    VerificationStatus.Fail,
                    VerificationStatus.NotEvaluated),
                operationEvidence:
                [
                    new DesignExecutionOperationEvidence(
                        "Cell::Move",
                        DesignExecutionEvidenceAvailability.Complete,
                        DesignExecutionObservationState.Observed,
                        [
                            new DesignExecutionIntentEvidence(
                                "duplicate-intent",
                                9),
                            new DesignExecutionIntentEvidence(
                                "duplicate-intent",
                                11),
                        ]),
                ],
                analysisRuleEvidence:
                [
                    new DesignExecutionAnalysisRuleEvidence(
                        "rule-a",
                        AnalysisRuleVerificationState.NotEvaluated),
                ]);

        var intents =
            Assert.Single(
                    report.OperationEvidence)
                .IntentEvidence;

        Assert.Equal(
            2,
            intents.Count);
        Assert.All(
            report.AnalysisRuleEvidence,
            static rule =>
                Assert.Equal(
                    AnalysisRuleVerificationState.NotEvaluated,
                    rule.VerificationState));
    }

    [Fact]
    public void M27RS_AnalysisRuleStatesFollowExistingPatternStatus()
    {
        var pass =
            DesignExecutionEvidenceReport.Create(
                Hash('e'),
                "artifact-v",
                "network-v",
                Hash('f'),
                new DesignExecutionVerificationSummary(
                    VerificationStatus.Pass,
                    VerificationStatus.Pass,
                    VerificationStatus.Pass),
                analysisRuleEvidence:
                [
                    new DesignExecutionAnalysisRuleEvidence(
                        "rule-a",
                        AnalysisRuleVerificationState.Pass),
                ]);

        Assert.Equal(
            AnalysisRuleVerificationState.Pass,
            Assert.Single(
                    pass.AnalysisRuleEvidence)
                .VerificationState);

        var fail =
            DesignExecutionEvidenceReport.Create(
                Hash('e'),
                "artifact-v",
                "network-v",
                Hash('f'),
                new DesignExecutionVerificationSummary(
                    VerificationStatus.Pass,
                    VerificationStatus.Pass,
                    VerificationStatus.Fail),
                analysisRuleEvidence:
                [
                    new DesignExecutionAnalysisRuleEvidence(
                        "rule-a",
                        AnalysisRuleVerificationState.Fail,
                        [
                            new DesignExecutionRuleFindingEvidence(
                                "GNG8202",
                                null,
                                null,
                                "CountOutsideRange"),
                        ]),
                ]);

        Assert.Equal(
            AnalysisRuleVerificationState.Fail,
            Assert.Single(
                    fail.AnalysisRuleEvidence)
                .VerificationState);

        Assert.Throws<InvalidOperationException>(
            () =>
                DesignExecutionEvidenceReport.Create(
                    Hash('e'),
                    "artifact-v",
                    "network-v",
                    Hash('f'),
                    new DesignExecutionVerificationSummary(
                        VerificationStatus.Pass,
                        VerificationStatus.Pass,
                        VerificationStatus.Pass),
                    analysisRuleEvidence:
                    [
                        new DesignExecutionAnalysisRuleEvidence(
                            "rule-a",
                            AnalysisRuleVerificationState.Fail,
                            [
                                new DesignExecutionRuleFindingEvidence(
                                    "GNG8201",
                                    8,
                                    null,
                                    "ForbiddenRecordObserved"),
                            ]),
                    ]));

        Assert.Throws<InvalidOperationException>(
            () =>
                new DesignExecutionAnalysisRuleEvidence(
                    "rule-a",
                    AnalysisRuleVerificationState.Fail));

        Assert.Throws<InvalidOperationException>(
            () =>
                new DesignExecutionAnalysisRuleEvidence(
                    "rule-a",
                    AnalysisRuleVerificationState.Pass,
                    [
                        new DesignExecutionRuleFindingEvidence(
                            "GNG8201",
                            8,
                            null,
                            "ForbiddenRecordObserved"),
                    ]));
    }

    [Fact]
    public void M27F_AuthoritativeReportRequiresIntegrityPassAndValidM19PhaseCombination()
    {
        Assert.Throws<InvalidOperationException>(
            () =>
                new DesignExecutionVerificationSummary(
                    VerificationStatus.Fail,
                    VerificationStatus.NotEvaluated,
                    VerificationStatus.NotEvaluated));

        Assert.Throws<InvalidOperationException>(
            () =>
                new DesignExecutionVerificationSummary(
                    VerificationStatus.Pass,
                    VerificationStatus.NotEvaluated,
                    VerificationStatus.NotEvaluated));

        Assert.Throws<InvalidOperationException>(
            () =>
                new DesignExecutionVerificationSummary(
                    VerificationStatus.Pass,
                    VerificationStatus.Pass,
                    VerificationStatus.NotEvaluated));

        Assert.Throws<InvalidOperationException>(
            () =>
                new DesignExecutionVerificationSummary(
                    VerificationStatus.Pass,
                    VerificationStatus.Fail,
                    VerificationStatus.Fail));

        var genericFail =
            new DesignExecutionVerificationSummary(
                VerificationStatus.Pass,
                VerificationStatus.Fail,
                VerificationStatus.NotEvaluated);

        Assert.Equal(
            VerificationStatus.NotEvaluated,
            genericFail.PatternStatus);
    }

    [Fact]
    public void M27Contract_DuplicateIdentitiesAndInvalidSequencesAreRejected()
    {
        var verification =
            new DesignExecutionVerificationSummary(
                VerificationStatus.Pass,
                VerificationStatus.Pass,
                VerificationStatus.Pass);

        var observation =
            new DesignExecutionEntityEvidence(
                DesignExecutionEntityKind.Observation,
                "Cell::Ready",
                DesignExecutionEvidenceAvailability.Complete,
                DesignExecutionObservationState.NotObservedInEvidence);

        Assert.Throws<InvalidOperationException>(
            () =>
                DesignExecutionEvidenceReport.Create(
                    Hash('1'),
                    "artifact-v",
                    "network-v",
                    Hash('2'),
                    verification,
                    entityEvidence:
                    [
                        observation,
                        observation,
                    ]));

        var operation =
            new DesignExecutionOperationEvidence(
                "Cell::Move",
                DesignExecutionEvidenceAvailability.Complete,
                DesignExecutionObservationState.NotObservedInEvidence);

        Assert.Throws<InvalidOperationException>(
            () =>
                DesignExecutionEvidenceReport.Create(
                    Hash('1'),
                    "artifact-v",
                    "network-v",
                    Hash('2'),
                    verification,
                    operationEvidence:
                    [
                        operation,
                        operation,
                    ]));

        Assert.Throws<InvalidOperationException>(
            () =>
                new DesignExecutionEntityEvidence(
                    DesignExecutionEntityKind.Observation,
                    "Cell::Ready",
                    DesignExecutionEvidenceAvailability.Complete,
                    DesignExecutionObservationState.Observed,
                    [0]));

        Assert.Throws<InvalidOperationException>(
            () =>
                new DesignExecutionRuleFindingEvidence(
                    "GNG8201",
                    0,
                    null,
                    "ForbiddenRecordObserved"));
    }

    [Fact]
    public void M27I_NewReportContractDoesNotChangeExistingVersionDomains()
    {
        Assert.Equal(
            1,
            DesignExecutionEvidenceVersions
                .ReportContractVersion);
        Assert.Equal(
            "1",
            LogVerifierContract.Version);
        Assert.Equal(
            1,
            Ganglion.LogSchema.ExecutionLogSchema.Version);
        Assert.Equal(
            1,
            Ganglion.Analysis.CapabilityUsageVersions
                .CatalogVersion);
        Assert.Equal(
            1,
            Ganglion.Analysis.CapabilityUsageVersions
                .ReportContractVersion);
        Assert.Equal(
            1,
            Ganglion.Analysis.AnalysisPatternVersions
                .SourceVersion);
        Assert.Equal(
            1,
            Ganglion.Analysis.AnalysisPatternVersions
                .ArtifactSchemaVersion);
    }

    private static string Hash(
        char value) =>
        "sha256:" +
        new string(
            value,
            64);
}
