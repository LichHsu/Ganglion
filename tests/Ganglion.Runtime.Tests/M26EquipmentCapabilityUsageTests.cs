using Ganglion.Analysis;
using Ganglion.Authoring;
using Ganglion.Compiler;

namespace Ganglion.Runtime.Tests;

public sealed class M26EquipmentCapabilityUsageTests
{
    [Fact]
    public void M26GH_EquipmentAndProcedureCapabilitiesUseDirectSyntax()
    {
        var result =
            Analyze(
                """
                ganglion 2;
                equipment Cell {
                    role Axis;
                    role Clamp;

                    observation level Ready on Axis;
                    observation edge Started on Axis;

                    condition CanMove from Ready;
                    condition HasStarted from Started;

                    operation Move on Axis
                        intent "Move"
                        resource "Axis"
                        payload "Target=1";

                    operation Grip on Clamp
                        intent "Grip"
                        resource "Clamp"
                        payload "Close";

                    procedure Load {
                        invoke Move;
                        await CanMove;
                        await within 50 CanMove;
                        invoke Move;
                        complete;
                    }

                    procedure Recover {
                        invoke Grip;
                        fail "blocked";
                    }
                }
                """);

        Assert.True(
            result.Success);

        var report =
            Assert.IsType<CapabilityUsageReport>(
                result.Report);

        AssertAssessment(
            report,
            CapabilityIds.EquipmentRole,
            CapabilityUsageState.Used,
            2,
            "Cell::Axis",
            "Cell::Clamp");

        AssertAssessment(
            report,
            CapabilityIds.EquipmentObservationEdge,
            CapabilityUsageState.Used,
            1,
            "Cell::Started");

        AssertAssessment(
            report,
            CapabilityIds.EquipmentObservationLevel,
            CapabilityUsageState.Used,
            1,
            "Cell::Ready");

        AssertAssessment(
            report,
            CapabilityIds.EquipmentCondition,
            CapabilityUsageState.Used,
            2,
            "Cell::CanMove",
            "Cell::HasStarted");

        AssertAssessment(
            report,
            CapabilityIds.EquipmentOperation,
            CapabilityUsageState.Used,
            2,
            "Cell::Grip",
            "Cell::Move");

        AssertAssessment(
            report,
            CapabilityIds.EquipmentProcedure,
            CapabilityUsageState.Used,
            2,
            "Cell::Load",
            "Cell::Recover");

        AssertAssessment(
            report,
            CapabilityIds.ProcedureInvoke,
            CapabilityUsageState.Used,
            3,
            "Cell::Load#step:0000",
            "Cell::Load#step:0003",
            "Cell::Recover#step:0000");

        AssertAssessment(
            report,
            CapabilityIds.ProcedureAwait,
            CapabilityUsageState.Used,
            1,
            "Cell::Load#step:0001");

        AssertAssessment(
            report,
            CapabilityIds.ProcedureAwaitWithin,
            CapabilityUsageState.Used,
            1,
            "Cell::Load#step:0002");

        AssertAssessment(
            report,
            CapabilityIds.ProcedureComplete,
            CapabilityUsageState.Used,
            1,
            "Cell::Load#step:0004");

        AssertAssessment(
            report,
            CapabilityIds.ProcedureFail,
            CapabilityUsageState.Used,
            1,
            "Cell::Recover#step:0001");

        Assert.All(
            report.Capabilities.Where(
                static item =>
                    item.CapabilityId.StartsWith(
                        "authoring.",
                        StringComparison.Ordinal)),
            static item =>
            {
                Assert.Equal(
                    CapabilityApplicability.NotApplicable,
                    item.Applicability);
                Assert.Equal(
                    CapabilityUsageState.Undetermined,
                    item.Usage);
            });
    }

    [Fact]
    public void M26NOQR_EquipmentEntitiesRelationshipsAndReferenceCountsAreStructuralFacts()
    {
        var report =
            Assert.IsType<CapabilityUsageReport>(
                Analyze(
                    """
                    ganglion 2;
                    equipment Cell {
                        role Axis;
                        role Clamp;
                        observation level Ready on Axis;
                        observation edge Started on Axis;
                        condition CanMove from Ready;
                        condition HasStarted from Started;
                        operation Move on Axis intent "Move" resource "Axis" payload "Target=1";
                        operation Grip on Clamp intent "Grip" resource "Clamp" payload "Close";

                        procedure Load {
                            invoke Move;
                            await CanMove;
                            await within 50 CanMove;
                            invoke Move;
                            complete;
                        }

                        procedure Recover {
                            invoke Grip;
                            fail "blocked";
                        }
                    }
                    """)
                .Report);

        Assert.Equal(
            [
                CapabilityEntityKind.Equipment,
                CapabilityEntityKind.Role,
                CapabilityEntityKind.Role,
                CapabilityEntityKind.Observation,
                CapabilityEntityKind.Observation,
                CapabilityEntityKind.Condition,
                CapabilityEntityKind.Condition,
                CapabilityEntityKind.Operation,
                CapabilityEntityKind.Operation,
                CapabilityEntityKind.Procedure,
                CapabilityEntityKind.Procedure,
                CapabilityEntityKind.Network,
            ],
            report.Entities.Select(
                static item =>
                    item.Kind));

        AssertMetric(
            GetEntity(
                report,
                CapabilityEntityKind.Role,
                "Cell::Axis"),
            "role.observation.count",
            2);
        AssertMetric(
            GetEntity(
                report,
                CapabilityEntityKind.Role,
                "Cell::Axis"),
            "role.operation.count",
            1);
        AssertMetric(
            GetEntity(
                report,
                CapabilityEntityKind.Role,
                "Cell::Clamp"),
            "role.observation.count",
            0);
        AssertMetric(
            GetEntity(
                report,
                CapabilityEntityKind.Role,
                "Cell::Clamp"),
            "role.operation.count",
            1);

        AssertMetric(
            GetEntity(
                report,
                CapabilityEntityKind.Operation,
                "Cell::Move"),
            "operation.procedure-reference.count",
            2);
        AssertMetric(
            GetEntity(
                report,
                CapabilityEntityKind.Operation,
                "Cell::Grip"),
            "operation.procedure-reference.count",
            1);

        AssertMetric(
            GetEntity(
                report,
                CapabilityEntityKind.Condition,
                "Cell::CanMove"),
            "condition.procedure-reference.count",
            2);
        AssertMetric(
            GetEntity(
                report,
                CapabilityEntityKind.Condition,
                "Cell::HasStarted"),
            "condition.procedure-reference.count",
            0);

        Assert.Contains(
            report.Relationships,
            static item =>
                item.Kind ==
                    CapabilityRelationshipKind.ObservationOnRole &&
                item.SourceId == "Cell::Ready" &&
                item.TargetId == "Cell::Axis");

        Assert.Contains(
            report.Relationships,
            static item =>
                item.Kind ==
                    CapabilityRelationshipKind.ConditionFromObservation &&
                item.SourceId == "Cell::CanMove" &&
                item.TargetId == "Cell::Ready");

        Assert.Contains(
            report.Relationships,
            static item =>
                item.Kind ==
                    CapabilityRelationshipKind.OperationOnRole &&
                item.SourceId == "Cell::Move" &&
                item.TargetId == "Cell::Axis");

        Assert.Contains(
            report.Relationships,
            static item =>
                item.Kind ==
                    CapabilityRelationshipKind.ProcedureInvokesOperation &&
                item.SourceId == "Cell::Load" &&
                item.TargetId == "Cell::Move" &&
                item.Position == 0);

        Assert.Contains(
            report.Relationships,
            static item =>
                item.Kind ==
                    CapabilityRelationshipKind.ProcedureInvokesOperation &&
                item.SourceId == "Cell::Load" &&
                item.TargetId == "Cell::Move" &&
                item.Position == 3);

        Assert.Contains(
            report.Relationships,
            static item =>
                item.Kind ==
                    CapabilityRelationshipKind.ProcedureAwaitsCondition &&
                item.SourceId == "Cell::Load" &&
                item.TargetId == "Cell::CanMove" &&
                item.Position == 1);

        Assert.Contains(
            report.Relationships,
            static item =>
                item.Kind ==
                    CapabilityRelationshipKind.ProcedureAwaitsCondition &&
                item.SourceId == "Cell::Load" &&
                item.TargetId == "Cell::CanMove" &&
                item.Position == 2);
    }

    [Fact]
    public void M26R_ProcedureDepthMetricsAreDeterministicAndDescriptive()
    {
        var report =
            Assert.IsType<CapabilityUsageReport>(
                Analyze(
                    """
                    ganglion 2;
                    equipment Cell {
                        role Axis;
                        role Clamp;
                        observation level Ready on Axis;
                        condition CanMove from Ready;
                        operation Move on Axis intent "Move" resource "Axis" payload "Target=1";
                        operation Grip on Clamp intent "Grip" resource "Clamp" payload "Close";

                        procedure Load {
                            invoke Move;
                            await CanMove;
                            await within 50 CanMove;
                            invoke Move;
                            complete;
                        }

                        procedure Recover {
                            invoke Grip;
                            fail "blocked";
                        }
                    }
                    """)
                .Report);

        AssertMetric(
            report,
            "equipment.role.count",
            2);
        AssertMetric(
            report,
            "equipment.observation.count",
            1);
        AssertMetric(
            report,
            "equipment.condition.count",
            1);
        AssertMetric(
            report,
            "equipment.operation.count",
            2);
        AssertMetric(
            report,
            "equipment.procedure.count",
            2);
        AssertMetric(
            report,
            "procedure.step.count",
            7);
        AssertMetric(
            report,
            "procedure.step.max",
            5);
        AssertMetric(
            report,
            "procedure.invoke.count",
            3);
        AssertMetric(
            report,
            "procedure.await.count",
            1);
        AssertMetric(
            report,
            "procedure.await-within.count",
            1);
        AssertMetric(
            report,
            "procedure.complete.count",
            1);
        AssertMetric(
            report,
            "procedure.fail.count",
            1);
        AssertMetric(
            report,
            "procedure.referenced-operation.distinct-count",
            2);
        AssertMetric(
            report,
            "procedure.referenced-condition.distinct-count",
            1);
        AssertMetric(
            report,
            "procedure.await-within.max-logical-nanoseconds",
            50,
            CapabilityMetricUnit.LogicalNanoseconds);

        var load =
            GetEntity(
                report,
                CapabilityEntityKind.Procedure,
                "Cell::Load");

        AssertMetric(
            load,
            "procedure.step.count",
            5);
        AssertMetric(
            load,
            "procedure.invoke.count",
            2);
        AssertMetric(
            load,
            "procedure.await.count",
            1);
        AssertMetric(
            load,
            "procedure.await-within.count",
            1);
        AssertMetric(
            load,
            "procedure.complete.count",
            1);
        AssertMetric(
            load,
            "procedure.fail.count",
            0);
        AssertMetric(
            load,
            "procedure.referenced-operation.distinct-count",
            1);
        AssertMetric(
            load,
            "procedure.referenced-condition.distinct-count",
            1);
        AssertMetric(
            load,
            "procedure.await-within.max-logical-nanoseconds",
            50,
            CapabilityMetricUnit.LogicalNanoseconds);
    }

    [Fact]
    public void M26Q_ZeroProcedureReferenceDoesNotMakeOperationOrConditionUnused()
    {
        var result =
            Analyze(
                """
                ganglion 2;
                equipment Cell {
                    role Axis;
                    observation level Ready on Axis;
                    condition CanMove from Ready;
                    operation Move on Axis
                        intent "Move"
                        resource "Axis"
                        payload "Target=1";
                }
                """);

        Assert.True(
            result.Success);

        var report =
            Assert.IsType<CapabilityUsageReport>(
                result.Report);

        AssertAssessment(
            report,
            CapabilityIds.EquipmentCondition,
            CapabilityUsageState.Used,
            1,
            "Cell::CanMove");
        AssertAssessment(
            report,
            CapabilityIds.EquipmentOperation,
            CapabilityUsageState.Used,
            1,
            "Cell::Move");
        AssertAssessment(
            report,
            CapabilityIds.EquipmentProcedure,
            CapabilityUsageState.NotUsed,
            0);
        AssertAssessment(
            report,
            CapabilityIds.ProcedureInvoke,
            CapabilityUsageState.NotUsed,
            0);
        AssertAssessment(
            report,
            CapabilityIds.ProcedureAwait,
            CapabilityUsageState.NotUsed,
            0);

        AssertMetric(
            GetEntity(
                report,
                CapabilityEntityKind.Operation,
                "Cell::Move"),
            "operation.procedure-reference.count",
            0);
        AssertMetric(
            GetEntity(
                report,
                CapabilityEntityKind.Condition,
                "Cell::CanMove"),
            "condition.procedure-reference.count",
            0);
    }

    [Fact]
    public void M26JK_EquipmentLoweringDoesNotMarkAuthoringV1CapabilitiesUsed()
    {
        var report =
            Assert.IsType<CapabilityUsageReport>(
                Analyze(
                    """
                    ganglion 2;
                    equipment Cell {
                        role Axis;
                        observation level Ready on Axis;
                        condition CanMove from Ready;
                        operation Move on Axis intent "Move" resource "Axis" payload "Target=1";
                        procedure Run {
                            invoke Move;
                            await CanMove;
                            complete;
                        }
                    }
                    """)
                .Report);

        Assert.All(
            report.Capabilities.Where(
                static item =>
                    item.CapabilityId.StartsWith(
                        "authoring.",
                        StringComparison.Ordinal)),
            static item =>
            {
                Assert.Equal(
                    CapabilityApplicability.NotApplicable,
                    item.Applicability);
                Assert.Equal(
                    CapabilityEvidenceAvailability.Unavailable,
                    item.EvidenceAvailability);
                Assert.Equal(
                    CapabilityUsageState.Undetermined,
                    item.Usage);
                Assert.Equal(
                    0,
                    item.OccurrenceCount);
            });
    }

    [Fact]
    public void M26L_InvalidProcedureReferenceProducesNoAuthoritativeReport()
    {
        var result =
            Analyze(
                """
                ganglion 2;
                equipment Cell {
                    role Axis;
                    procedure Broken {
                        invoke Missing;
                        complete;
                    }
                }
                """);

        Assert.False(
            result.Success);
        Assert.Null(
            result.Report);
        Assert.Contains(
            result.Diagnostics,
            static diagnostic =>
                diagnostic.Code ==
                CompilerDiagnosticCodes.UnknownProcedureOperation);
    }

    [Fact]
    public void M26X_EquipmentProfileIgnoresPathCommentsAndDeclarationOrder()
    {
        const string firstSource =
            """
            ganglion 2;
            equipment Cell {
                role Axis;
                observation level Ready on Axis;
                condition CanMove from Ready;
                operation Move on Axis intent "Move" resource "Axis" payload "Target=1";
                procedure Run {
                    invoke Move;
                    await CanMove;
                    complete;
                }
            }
            """;

        const string secondSource =
            """
            // same semantic model
            ganglion 2;

            equipment Cell {
                operation Move on Axis
                    intent "Move"
                    resource "Axis"
                    payload "Target=1";

                condition CanMove from Ready;

                procedure Run {
                    invoke Move;
                    await CanMove;
                    complete;
                }

                observation level Ready on Axis;
                role Axis;
            }
            """;

        var first =
            Analyze(
                firstSource,
                "one/equipment.ganglion");
        var second =
            Analyze(
                secondSource,
                "moved/equipment.ganglion");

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
            left.EquipmentDefinitionVersion,
            right.EquipmentDefinitionVersion);

        Assert.Equal(
            AssessmentSignature(
                left),
            AssessmentSignature(
                right));
        Assert.Equal(
            EntitySignature(
                left),
            EntitySignature(
                right));
        Assert.Equal(
            RelationshipSignature(
                left),
            RelationshipSignature(
                right));
        Assert.Equal(
            MetricSignature(
                left.Metrics),
            MetricSignature(
                right.Metrics));
    }

    private static CapabilityUsageAnalysisResult Analyze(
        string source,
        string path = "equipment.ganglion") =>
        CapabilityUsageAnalyzer.AnalyzeEquipmentV2(
            new GanglionCompilation(
                [
                    new SourceText(
                        path,
                        source),
                ]));

    private static void AssertAssessment(
        CapabilityUsageReport report,
        string capabilityId,
        CapabilityUsageState usage,
        int occurrenceCount,
        params string[] evidenceSubjects)
    {
        var assessment =
            Assert.Single(
                report.Capabilities,
                item =>
                    string.Equals(
                        item.CapabilityId,
                        capabilityId,
                        StringComparison.Ordinal));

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

    private static CapabilityEntityProfile GetEntity(
        CapabilityUsageReport report,
        CapabilityEntityKind kind,
        string id) =>
        Assert.Single(
            report.Entities,
            item =>
                item.Kind == kind &&
                string.Equals(
                    item.Id,
                    id,
                    StringComparison.Ordinal));

    private static void AssertMetric(
        CapabilityUsageReport report,
        string id,
        long value,
        CapabilityMetricUnit unit = CapabilityMetricUnit.Count) =>
        AssertMetric(
            new CapabilityEntityProfile(
                CapabilityEntityKind.Network,
                "global",
                report.Metrics),
            id,
            value,
            unit);

    private static void AssertMetric(
        CapabilityEntityProfile entity,
        string id,
        long value,
        CapabilityMetricUnit unit = CapabilityMetricUnit.Count)
    {
        var metric =
            Assert.Single(
                entity.Metrics,
                item =>
                    string.Equals(
                        item.Id,
                        id,
                        StringComparison.Ordinal));

        Assert.Equal(
            value,
            metric.Value);
        Assert.Equal(
            unit,
            metric.Unit);
    }

    private static string[] AssessmentSignature(
        CapabilityUsageReport report) =>
        report.Capabilities
            .Select(
                static item =>
                    string.Join(
                        ":",
                        item.CapabilityId,
                        item.Applicability,
                        item.EvidenceAvailability,
                        item.Usage,
                        item.OccurrenceCount,
                        string.Join(
                            ",",
                            item.EvidenceSubjects)))
            .ToArray();

    private static string[] EntitySignature(
        CapabilityUsageReport report) =>
        report.Entities
            .Select(
                static item =>
                    $"{item.Kind}:{item.Id}:{string.Join(",", MetricSignature(item.Metrics))}")
            .ToArray();

    private static string[] RelationshipSignature(
        CapabilityUsageReport report) =>
        report.Relationships
            .Select(
                static item =>
                    $"{item.Kind}:{item.SourceId}:{item.TargetId}:{item.Position}")
            .ToArray();

    private static string[] MetricSignature(
        IReadOnlyList<CapabilityMetric> metrics) =>
        metrics
            .Select(
                static item =>
                    $"{item.Id}:{item.Value}:{item.Unit}")
            .ToArray();
}
