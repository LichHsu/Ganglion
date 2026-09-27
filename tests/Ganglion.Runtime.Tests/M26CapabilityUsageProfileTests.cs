using Ganglion.Analysis;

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
                    report.Entities.Where(
                        static item =>
                            item.Kind ==
                            CapabilityEntityKind.Operation))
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
