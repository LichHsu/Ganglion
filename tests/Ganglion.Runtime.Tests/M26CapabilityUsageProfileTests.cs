using Ganglion.Analysis;
using Ganglion.Authoring;
using Ganglion.Compiler;

namespace Ganglion.Runtime.Tests;

public sealed class M26CapabilityUsageProfileTests
{
    [Fact]
    public void M26A_CatalogV1IsExplicitStableAndDeterministic()
    {
        var catalog =
            CapabilityCatalogV1.Current;

        Assert.Equal(
            1,
            CapabilityUsageVersions.CatalogVersion);
        Assert.Equal(
            CapabilityUsageVersions.CatalogVersion,
            catalog.Version);
        Assert.Equal(
            35,
            catalog.Capabilities.Count);

        var ids =
            catalog.Capabilities
                .Select(
                    static item =>
                        item.Id)
                .ToArray();

        Assert.Equal(
            ids.OrderBy(
                    static id =>
                        id,
                    StringComparer.Ordinal),
            ids);

        Assert.Equal(
            ids.Length,
            ids.Distinct(
                    StringComparer.Ordinal)
                .Count());

        Assert.Contains(
            CapabilityIds.AuthoringCircuitLatch,
            ids);
        Assert.Contains(
            CapabilityIds.EquipmentProcedure,
            ids);
        Assert.Contains(
            CapabilityIds.ProcedureAwaitWithin,
            ids);
        Assert.Contains(
            CapabilityIds.ProjectAnalysisRuleMaxOpen,
            ids);

        Assert.DoesNotContain(
            ids,
            static id =>
                id.Contains(
                    "job",
                    StringComparison.OrdinalIgnoreCase) ||
                id.Contains(
                    "alarm",
                    StringComparison.OrdinalIgnoreCase) ||
                id.Contains(
                    "parallel",
                    StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void M26A_DuplicateCatalogIdIsRejected()
    {
        var definition =
            new CapabilityDefinition(
                "test.capability",
                "Test",
                "Test capability",
                [CapabilityInputKind.AuthoringV1],
                CapabilityEvidenceDomain
                    .AuthoringDeclaration);

        Assert.Throws<InvalidOperationException>(
            () =>
                CapabilityCatalog.Create(
                    1,
                    [
                        definition,
                        definition,
                    ]));
    }

    [Fact]
    public void M26A_CatalogCanonicalizesInputKindsAndCapabilityOrder()
    {
        var catalog =
            CapabilityCatalog.Create(
                7,
                [
                    new CapabilityDefinition(
                        "zeta.feature",
                        "Test",
                        "Zeta",
                        [
                            CapabilityInputKind.ProjectV1,
                            CapabilityInputKind.EquipmentV2,
                            CapabilityInputKind.ProjectV1,
                        ],
                        CapabilityEvidenceDomain
                            .ProjectConfiguration),
                    new CapabilityDefinition(
                        "alpha.feature",
                        "Test",
                        "Alpha",
                        [
                            CapabilityInputKind.AuthoringV1,
                        ],
                        CapabilityEvidenceDomain
                            .AuthoringDeclaration),
                ]);

        Assert.Equal(
            [
                "alpha.feature",
                "zeta.feature",
            ],
            catalog.Capabilities
                .Select(
                    static item =>
                        item.Id));

        Assert.Equal(
            [
                CapabilityInputKind.EquipmentV2,
                CapabilityInputKind.ProjectV1,
            ],
            catalog.Get(
                    "zeta.feature")
                .ApplicableInputKinds);
    }

    [Fact]
    public void M26B_AssessmentKeepsApplicabilityEvidenceAndUsageSeparate()
    {
        var used =
            new CapabilityAssessment(
                CapabilityIds.EquipmentOperation,
                CapabilityApplicability.Applicable,
                CapabilityEvidenceAvailability.Complete,
                CapabilityUsageState.Used,
                2,
                [
                    "Cell::Move",
                    "Cell::Home",
                    "Cell::Move",
                ]);

        Assert.Equal(
            CapabilityUsageState.Used,
            used.Usage);
        Assert.Equal(
            2,
            used.OccurrenceCount);
        Assert.Equal(
            [
                "Cell::Home",
                "Cell::Move",
            ],
            used.EvidenceSubjects);

        var notUsed =
            new CapabilityAssessment(
                CapabilityIds.ProcedureFail,
                CapabilityApplicability.Applicable,
                CapabilityEvidenceAvailability.Complete,
                CapabilityUsageState.NotUsed,
                0);

        Assert.Equal(
            CapabilityUsageState.NotUsed,
            notUsed.Usage);

        var notApplicable =
            new CapabilityAssessment(
                CapabilityIds.ProjectDeployment,
                CapabilityApplicability.NotApplicable,
                CapabilityEvidenceAvailability.Unavailable,
                CapabilityUsageState.Undetermined,
                0);

        Assert.Equal(
            CapabilityUsageState.Undetermined,
            notApplicable.Usage);

        var unavailable =
            new CapabilityAssessment(
                CapabilityIds.EquipmentOperation,
                CapabilityApplicability.Applicable,
                CapabilityEvidenceAvailability.Unavailable,
                CapabilityUsageState.Undetermined,
                0);

        Assert.Equal(
            CapabilityEvidenceAvailability.Unavailable,
            unavailable.EvidenceAvailability);
    }

    [Theory]
    [InlineData(
        CapabilityApplicability.Applicable,
        CapabilityEvidenceAvailability.Unavailable,
        CapabilityUsageState.NotUsed,
        0)]
    [InlineData(
        CapabilityApplicability.Applicable,
        CapabilityEvidenceAvailability.Complete,
        CapabilityUsageState.Used,
        0)]
    [InlineData(
        CapabilityApplicability.NotApplicable,
        CapabilityEvidenceAvailability.Unavailable,
        CapabilityUsageState.NotUsed,
        0)]
    [InlineData(
        CapabilityApplicability.Applicable,
        CapabilityEvidenceAvailability.Complete,
        CapabilityUsageState.Undetermined,
        0)]
    public void M26B_InvalidAssessmentStateIsRejected(
        CapabilityApplicability applicability,
        CapabilityEvidenceAvailability evidenceAvailability,
        CapabilityUsageState usage,
        int occurrenceCount)
    {
        Assert.Throws<InvalidOperationException>(
            () =>
                new CapabilityAssessment(
                    CapabilityIds.EquipmentOperation,
                    applicability,
                    evidenceAvailability,
                    usage,
                    occurrenceCount));
    }

    [Fact]
    public void M26B_OnlyUsedAssessmentMayCarryEvidenceSubjects()
    {
        Assert.Throws<InvalidOperationException>(
            () =>
                new CapabilityAssessment(
                    CapabilityIds.EquipmentOperation,
                    CapabilityApplicability.Applicable,
                    CapabilityEvidenceAvailability.Complete,
                    CapabilityUsageState.NotUsed,
                    0,
                    ["Cell::Move"]));
    }

    [Fact]
    public void M26B_ReportRequiresExactlyOneAssessmentPerCatalogCapability()
    {
        var catalog =
            CapabilityCatalogV1.Current;

        var incomplete =
            AssessAll(
                    CapabilityInputKind.AuthoringV1)
                .Skip(1)
                .ToArray();

        Assert.Throws<InvalidOperationException>(
            () =>
                CapabilityUsageReport.Create(
                    catalog,
                    CapabilityInputKind.AuthoringV1,
                    "artifact-v1",
                    "network-v1",
                    equipmentDefinitionVersion: null,
                    incomplete));
    }

    [Fact]
    public void M26B_ReportNormalizesCapabilitiesEntitiesRelationshipsAndMetrics()
    {
        var report =
            CapabilityUsageReport.Create(
                CapabilityCatalogV1.Current,
                CapabilityInputKind.EquipmentV2,
                "artifact-v2",
                "network-v2",
                "equipment-v2",
                AssessAll(
                        CapabilityInputKind.EquipmentV2)
                    .Reverse(),
                entities:
                [
                    new CapabilityEntityProfile(
                        CapabilityEntityKind.Operation,
                        "Cell::Move",
                        [
                            new CapabilityMetric(
                                "operation.z",
                                2,
                                CapabilityMetricUnit.Count),
                            new CapabilityMetric(
                                "operation.a",
                                1,
                                CapabilityMetricUnit.Count),
                        ]),
                    new CapabilityEntityProfile(
                        CapabilityEntityKind.Role,
                        "Cell::Axis",
                        []),
                ],
                relationships:
                [
                    new CapabilityRelationship(
                        CapabilityRelationshipKind
                            .ProcedureInvokesOperation,
                        "Cell::Run",
                        "Cell::Move",
                        2),
                    new CapabilityRelationship(
                        CapabilityRelationshipKind
                            .OperationOnRole,
                        "Cell::Move",
                        "Cell::Axis"),
                ],
                metrics:
                [
                    new CapabilityMetric(
                        "network.synapse.count",
                        7,
                        CapabilityMetricUnit.Count),
                    new CapabilityMetric(
                        "network.neuron.count",
                        4,
                        CapabilityMetricUnit.Count),
                ]);

        Assert.Equal(
            CapabilityUsageVersions.ReportContractVersion,
            report.ReportContractVersion);
        Assert.Equal(
            CapabilityUsageVersions.CatalogVersion,
            report.CapabilityCatalogVersion);

        Assert.Equal(
            report.Capabilities
                .OrderBy(
                    static item =>
                        item.CapabilityId,
                    StringComparer.Ordinal),
            report.Capabilities);

        Assert.Equal(
            [
                CapabilityEntityKind.Role,
                CapabilityEntityKind.Operation,
            ],
            report.Entities
                .Select(
                    static item =>
                        item.Kind));

        Assert.Equal(
            [
                "operation.a",
                "operation.z",
            ],
            Assert.Single(
                    report.Entities,
                    static item =>
                        item.Kind ==
                        CapabilityEntityKind.Operation)
                .Metrics
                .Select(
                    static item =>
                        item.Id));

        Assert.Equal(
            CapabilityRelationshipKind.OperationOnRole,
            report.Relationships[0].Kind);

        Assert.Equal(
            [
                "network.neuron.count",
                "network.synapse.count",
            ],
            report.Metrics
                .Select(
                    static item =>
                        item.Id));
    }

    [Fact]
    public void M26B_ReportIdentityRulesMatchInputKind()
    {
        var authoringAssessments =
            AssessAll(
                CapabilityInputKind.AuthoringV1);

        Assert.Throws<InvalidOperationException>(
            () =>
                CapabilityUsageReport.Create(
                    CapabilityCatalogV1.Current,
                    CapabilityInputKind.AuthoringV1,
                    "artifact",
                    "network",
                    "unexpected-equipment",
                    authoringAssessments));

        var equipmentAssessments =
            AssessAll(
                CapabilityInputKind.EquipmentV2);

        Assert.Throws<InvalidOperationException>(
            () =>
                CapabilityUsageReport.Create(
                    CapabilityCatalogV1.Current,
                    CapabilityInputKind.EquipmentV2,
                    "artifact",
                    "network",
                    equipmentDefinitionVersion: null,
                    equipmentAssessments));
    }

    [Fact]
    public void M26B_DuplicateMetricIdentityIsRejectedWithinScope()
    {
        Assert.Throws<InvalidOperationException>(
            () =>
                CapabilityUsageReport.Create(
                    CapabilityCatalogV1.Current,
                    CapabilityInputKind.AuthoringV1,
                    "artifact",
                    "network",
                    equipmentDefinitionVersion: null,
                    AssessAll(
                        CapabilityInputKind.AuthoringV1),
                    metrics:
                    [
                        new CapabilityMetric(
                            "network.neuron.count",
                            1,
                            CapabilityMetricUnit.Count),
                        new CapabilityMetric(
                            "network.neuron.count",
                            2,
                            CapabilityMetricUnit.Count),
                    ]));
    }


    [Fact]
    public void M26F_AuthoringV1ExtractsEveryDirectCapabilityKind()
    {
        var result =
            CapabilityUsageAnalyzer.AnalyzeAuthoringV1(
                new GanglionCompilation(
                    [
                        new SourceText(
                            "all.ganglion",
                            """
                            ganglion 1;
                            module Cell {
                                input pulse Start;
                                input pulse Reset;

                                input bool EdgeInput mode edge {
                                    true -> EdgeTrue;
                                    false -> EdgeFalse;
                                    unknown -> EdgeUnknown;
                                };

                                input bool LevelInput mode level {
                                    true -> LevelTrue;
                                    false -> LevelFalse;
                                    unknown -> LevelUnknown;
                                };

                                neuron Evidence accumulator threshold 1.0;
                                neuron Leaky leaky threshold 1.0 leak 0.1 every 10ms;

                                connect start_evidence:
                                    Start -> Evidence
                                    weight 1.0
                                    delay 0ms;

                                timeout TimedOut from Start duration 100ms;
                                watchdog Lost from Start timeout 200ms;
                                debounce Stable from Start quiet 5ms;
                                latch HasPart set Start reset Reset;
                                sequence Transfer from Start delay 10ms steps Clamp, Move;

                                action MoveAxis
                                    from Move
                                    intent "MoveAxis"
                                    resource "Axis"
                                    payload "Target=1";
                            }
                            """),
                    ]));

        Assert.True(
            result.Success);

        var report =
            Assert.IsType<CapabilityUsageReport>(
                result.Report);

        var authoring =
            report.Capabilities
                .Where(
                    static item =>
                        item.CapabilityId.StartsWith(
                            "authoring.",
                            StringComparison.Ordinal))
                .ToArray();

        Assert.Equal(
            12,
            authoring.Length);

        Assert.All(
            authoring,
            static item =>
                Assert.Equal(
                    CapabilityUsageState.Used,
                    item.Usage));

        AssertAssessment(
            report,
            CapabilityIds.AuthoringPulseInput,
            CapabilityUsageState.Used,
            2,
            "Cell::Reset",
            "Cell::Start");

        AssertAssessment(
            report,
            CapabilityIds.AuthoringBooleanInputEdge,
            CapabilityUsageState.Used,
            1,
            "Cell::EdgeInput");

        AssertAssessment(
            report,
            CapabilityIds.AuthoringBooleanInputLevel,
            CapabilityUsageState.Used,
            1,
            "Cell::LevelInput");

        AssertAssessment(
            report,
            CapabilityIds.AuthoringNeuronAccumulator,
            CapabilityUsageState.Used,
            1,
            "Cell::Evidence");

        AssertAssessment(
            report,
            CapabilityIds.AuthoringNeuronLeakyAccumulator,
            CapabilityUsageState.Used,
            1,
            "Cell::Leaky");

        AssertAssessment(
            report,
            CapabilityIds.AuthoringConnection,
            CapabilityUsageState.Used,
            1,
            "Cell::start_evidence");

        AssertAssessment(
            report,
            CapabilityIds.AuthoringCircuitTimeout,
            CapabilityUsageState.Used,
            1,
            "Cell::TimedOut");

        AssertAssessment(
            report,
            CapabilityIds.AuthoringCircuitWatchdog,
            CapabilityUsageState.Used,
            1,
            "Cell::Lost");

        AssertAssessment(
            report,
            CapabilityIds.AuthoringCircuitDebounce,
            CapabilityUsageState.Used,
            1,
            "Cell::Stable");

        AssertAssessment(
            report,
            CapabilityIds.AuthoringCircuitLatch,
            CapabilityUsageState.Used,
            1,
            "Cell::HasPart");

        AssertAssessment(
            report,
            CapabilityIds.AuthoringCircuitSequence,
            CapabilityUsageState.Used,
            1,
            "Cell::Transfer");

        AssertAssessment(
            report,
            CapabilityIds.AuthoringAction,
            CapabilityUsageState.Used,
            1,
            "Cell::MoveAxis");
    }

    [Fact]
    public void M26F_AuthoringV1ReportsProvableAbsenceAsNotUsed()
    {
        var result =
            CapabilityUsageAnalyzer.AnalyzeAuthoringV1(
                new GanglionCompilation(
                    [
                        new SourceText(
                            "minimal.ganglion",
                            """
                            ganglion 1;
                            module Minimal {
                                input pulse Start;
                            }
                            """),
                    ]));

        Assert.True(
            result.Success);

        var report =
            Assert.IsType<CapabilityUsageReport>(
                result.Report);

        AssertAssessment(
            report,
            CapabilityIds.AuthoringPulseInput,
            CapabilityUsageState.Used,
            1,
            "Minimal::Start");

        foreach (var definition in
                 CapabilityCatalogV1.Current
                     .Capabilities)
        {
            var assessment =
                GetAssessment(
                    report,
                    definition.Id);

            if (definition.Id ==
                CapabilityIds.AuthoringPulseInput)
            {
                continue;
            }

            if (definition
                .ApplicableInputKinds
                .Contains(
                    CapabilityInputKind.AuthoringV1))
            {
                Assert.Equal(
                    CapabilityApplicability.Applicable,
                    assessment.Applicability);
                Assert.Equal(
                    CapabilityEvidenceAvailability.Complete,
                    assessment.EvidenceAvailability);
                Assert.Equal(
                    CapabilityUsageState.NotUsed,
                    assessment.Usage);
                Assert.Equal(
                    0,
                    assessment.OccurrenceCount);
            }
            else
            {
                Assert.Equal(
                    CapabilityApplicability.NotApplicable,
                    assessment.Applicability);
                Assert.Equal(
                    CapabilityUsageState.Undetermined,
                    assessment.Usage);
            }
        }
    }

    [Fact]
    public void M26F_CompilerGeneratedCircuitStructureDoesNotInflateAuthoredUsage()
    {
        var result =
            CapabilityUsageAnalyzer.AnalyzeAuthoringV1(
                new GanglionCompilation(
                    [
                        new SourceText(
                            "generated.ganglion",
                            """
                            ganglion 1;
                            module Cell {
                                input pulse Set;
                                input pulse Reset;
                                latch State set Set reset Reset;
                            }
                            """),
                    ]));

        Assert.True(
            result.Success);

        var report =
            Assert.IsType<CapabilityUsageReport>(
                result.Report);

        AssertAssessment(
            report,
            CapabilityIds.AuthoringCircuitLatch,
            CapabilityUsageState.Used,
            1,
            "Cell::State");

        AssertAssessment(
            report,
            CapabilityIds.AuthoringNeuronAccumulator,
            CapabilityUsageState.NotUsed,
            0);

        AssertAssessment(
            report,
            CapabilityIds.AuthoringConnection,
            CapabilityUsageState.NotUsed,
            0);

        AssertAssessment(
            report,
            CapabilityIds.AuthoringAction,
            CapabilityUsageState.NotUsed,
            0);
    }

    [Fact]
    public void M26F_AuthoringV1EvidenceIsPathCommentAndInputOrderIndependent()
    {
        var producer =
            new SourceText(
                "one/producer.ganglion",
                """
                // producer
                ganglion 1;
                module Producer {
                    input pulse Start;
                }
                """);

        var consumer =
            new SourceText(
                "one/consumer.ganglion",
                """
                ganglion 1;
                module Consumer {
                    neuron Gate accumulator threshold 1.0;
                    connect cross:
                        Producer::Start -> Gate
                        weight 1.0
                        delay 0ms;
                }
                """);

        var first =
            CapabilityUsageAnalyzer.AnalyzeAuthoringV1(
                new GanglionCompilation(
                    [
                        producer,
                        consumer,
                    ]));

        var second =
            CapabilityUsageAnalyzer.AnalyzeAuthoringV1(
                new GanglionCompilation(
                    [
                        new SourceText(
                            "moved/consumer.ganglion",
                            consumer.Text),
                        new SourceText(
                            "moved/producer.ganglion",
                            producer.Text.Replace(
                                "// producer",
                                "/* same semantics */",
                                StringComparison.Ordinal)),
                    ]));

        Assert.True(
            first.Success);
        Assert.True(
            second.Success);

        var left =
            Assert.IsType<CapabilityUsageReport>(
                first.Report);
        var right =
            Assert.IsType<CapabilityUsageReport>(
                second.Report);

        Assert.Equal(
            left.ArtifactVersion,
            right.ArtifactVersion);
        Assert.Equal(
            left.NetworkVersion,
            right.NetworkVersion);
        Assert.Equal(
            left.Capabilities.Select(
                static item =>
                    (
                        item.CapabilityId,
                        item.Applicability,
                        item.EvidenceAvailability,
                        item.Usage,
                        item.OccurrenceCount,
                        Evidence:
                            string.Join(
                                "|",
                                item.EvidenceSubjects))),
            right.Capabilities.Select(
                static item =>
                    (
                        item.CapabilityId,
                        item.Applicability,
                        item.EvidenceAvailability,
                        item.Usage,
                        item.OccurrenceCount,
                        Evidence:
                            string.Join(
                                "|",
                                item.EvidenceSubjects))));
    }

    [Fact]
    public void M26L_InvalidAuthoringV1ProducesNoAuthoritativeReport()
    {
        var result =
            CapabilityUsageAnalyzer.AnalyzeAuthoringV1(
                new GanglionCompilation(
                    [
                        new SourceText(
                            "invalid.ganglion",
                            """
                            ganglion 1;
                            module Broken {
                                neuron Gate accumulator threshold 0;
                            }
                            """),
                    ]));

        Assert.False(
            result.Success);
        Assert.Null(
            result.Report);
        Assert.Contains(
            result.Diagnostics,
            static diagnostic =>
                diagnostic.Code ==
                CompilerDiagnosticCodes.InvalidThreshold);
    }

    [Fact]
    public void M26L_AuthoringV1AnalyzerRejectsOtherLanguageThroughCompilerAuthority()
    {
        var result =
            CapabilityUsageAnalyzer.AnalyzeAuthoringV1(
                new GanglionCompilation(
                    [
                        new SourceText(
                            "equipment.ganglion",
                            """
                            ganglion 2;
                            equipment Cell {
                                role Axis;
                            }
                            """),
                    ]));

        Assert.False(
            result.Success);
        Assert.Null(
            result.Report);
        Assert.Contains(
            result.Diagnostics,
            static diagnostic =>
                diagnostic.Code ==
                AuthoringDiagnosticCodes.UnsupportedLanguageVersion);
    }


    private static void AssertAssessment(
        CapabilityUsageReport report,
        string capabilityId,
        CapabilityUsageState usage,
        int occurrenceCount,
        params string[] evidenceSubjects)
    {
        var assessment =
            GetAssessment(
                report,
                capabilityId);

        Assert.Equal(
            usage,
            assessment.Usage);
        Assert.Equal(
            occurrenceCount,
            assessment.OccurrenceCount);
        Assert.Equal(
            evidenceSubjects,
            assessment.EvidenceSubjects);
    }

    private static CapabilityAssessment GetAssessment(
        CapabilityUsageReport report,
        string capabilityId) =>
        Assert.Single(
            report.Capabilities,
            item =>
                string.Equals(
                    item.CapabilityId,
                    capabilityId,
                    StringComparison.Ordinal));

    private static CapabilityAssessment[] AssessAll(
        CapabilityInputKind inputKind)
    {
        return CapabilityCatalogV1.Current
            .Capabilities
            .Select(
                definition =>
                {
                    var applicable =
                        definition
                            .ApplicableInputKinds
                            .Contains(
                                inputKind);

                    return applicable
                        ? new CapabilityAssessment(
                            definition.Id,
                            CapabilityApplicability.Applicable,
                            CapabilityEvidenceAvailability.Complete,
                            CapabilityUsageState.NotUsed,
                            0)
                        : new CapabilityAssessment(
                            definition.Id,
                            CapabilityApplicability.NotApplicable,
                            CapabilityEvidenceAvailability.Unavailable,
                            CapabilityUsageState.Undetermined,
                            0);
                })
            .ToArray();
    }
}
