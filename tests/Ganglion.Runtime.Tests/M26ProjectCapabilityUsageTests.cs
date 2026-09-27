using Ganglion.Analysis;
using Ganglion.Authoring;
using Ganglion.Cli;

namespace Ganglion.Runtime.Tests;

public sealed class M26ProjectCapabilityUsageTests
{
    [Fact]
    public void M26I_ProjectV1ExtractsDeploymentAndAllAnalysisRuleCapabilities()
    {
        var report =
            AnalyzeValidated(
                FullProject());

        AssertAssessment(
            report,
            CapabilityIds.ProjectDeployment,
            CapabilityUsageState.Used,
            1,
            "deployment");

        AssertAssessment(
            report,
            CapabilityIds.ProjectDeploymentVirtualVendor,
            CapabilityUsageState.Used,
            1,
            "deployment::vendor::virtual");

        AssertAssessment(
            report,
            CapabilityIds.ProjectDeploymentObservationBinding,
            CapabilityUsageState.Used,
            2,
            "deployment::observation::Cell::Ready",
            "deployment::observation::Cell::Started");

        AssertAssessment(
            report,
            CapabilityIds.ProjectDeploymentSafetyPolicy,
            CapabilityUsageState.Used,
            1,
            "deployment::safety");

        AssertAssessment(
            report,
            CapabilityIds.ProjectDeploymentSafetyContext,
            CapabilityUsageState.Used,
            1,
            "deployment::safety::context");

        AssertAssessment(
            report,
            CapabilityIds.ProjectDeploymentLocalHost,
            CapabilityUsageState.Used,
            1,
            "deployment::local");

        AssertAssessment(
            report,
            CapabilityIds.ProjectAnalysis,
            CapabilityUsageState.Used,
            1,
            "analysis::Cell.acceptance");

        AssertAssessment(
            report,
            CapabilityIds.ProjectAnalysisRuleForbid,
            CapabilityUsageState.Used,
            1,
            "analysis::Cell.acceptance::rule::no-faults");

        AssertAssessment(
            report,
            CapabilityIds.ProjectAnalysisRuleRequireCount,
            CapabilityUsageState.Used,
            1,
            "analysis::Cell.acceptance::rule::dispatch-count");

        AssertAssessment(
            report,
            CapabilityIds.ProjectAnalysisRuleBefore,
            CapabilityUsageState.Used,
            1,
            "analysis::Cell.acceptance::rule::connect-before-snapshot");

        AssertAssessment(
            report,
            CapabilityIds.ProjectAnalysisRuleEventuallyAfter,
            CapabilityUsageState.Used,
            1,
            "analysis::Cell.acceptance::rule::frame-eventually-input");

        AssertAssessment(
            report,
            CapabilityIds.ProjectAnalysisRuleMaxOpen,
            CapabilityUsageState.Used,
            1,
            "analysis::Cell.acceptance::rule::single-connection");

        AssertAssessment(
            report,
            CapabilityIds.EquipmentRole,
            CapabilityUsageState.Used,
            1,
            "Cell::Axis");

        AssertAssessment(
            report,
            CapabilityIds.EquipmentProcedure,
            CapabilityUsageState.Used,
            1,
            "Cell::Run");

        AssertAssessment(
            report,
            CapabilityIds.ProcedureInvoke,
            CapabilityUsageState.Used,
            1,
            "Cell::Run#step:0000");

        Assert.All(
            report.Capabilities.Where(
                static item =>
                    item.CapabilityId.StartsWith(
                        "authoring.",
                        StringComparison.Ordinal)),
            static item =>
                Assert.Equal(
                    CapabilityUsageState.Undetermined,
                    item.Usage));
    }

    [Fact]
    public void M26OS_ProjectRelationshipsReuseCanonicalEquipmentAndM19RecordTypes()
    {
        var report =
            AnalyzeValidated(
                FullProject());

        Assert.Contains(
            report.Relationships,
            static item =>
                item.Kind ==
                    CapabilityRelationshipKind.DeploymentBindsObservation &&
                item.SourceId ==
                    "deployment::observation::Cell::Ready" &&
                item.TargetId ==
                    "Cell::Ready");

        Assert.Contains(
            report.Relationships,
            static item =>
                item.Kind ==
                    CapabilityRelationshipKind.AnalysisRuleMatchesRecordType &&
                item.SourceId ==
                    "analysis::Cell.acceptance::rule::no-faults" &&
                item.TargetId ==
                    "FaultRaised");

        Assert.Contains(
            report.Relationships,
            static item =>
                item.Kind ==
                    CapabilityRelationshipKind.AnalysisRuleMatchesRecordType &&
                item.SourceId ==
                    "analysis::Cell.acceptance::rule::connect-before-snapshot" &&
                item.TargetId ==
                    "VendorConnected");

        Assert.Contains(
            report.Relationships,
            static item =>
                item.Kind ==
                    CapabilityRelationshipKind.AnalysisRuleMatchesRecordType &&
                item.SourceId ==
                    "analysis::Cell.acceptance::rule::connect-before-snapshot" &&
                item.TargetId ==
                    "HardwareSnapshotAccepted");

        Assert.Equal(
            2,
            report.Entities.Count(
                static item =>
                    item.Kind ==
                    CapabilityEntityKind.DeploymentObservationBinding));

        Assert.Equal(
            5,
            report.Entities.Count(
                static item =>
                    item.Kind ==
                    CapabilityEntityKind.AnalysisRule));
    }

    [Fact]
    public void M26S_ProjectMetricsDescribeConfigurationWithoutScoring()
    {
        var report =
            AnalyzeValidated(
                FullProject());

        AssertMetric(
            report,
            "project.deployment.observation-binding.count",
            2);
        AssertMetric(
            report,
            "project.deployment.safety-required-fact.count",
            2);
        AssertMetric(
            report,
            "project.analysis.rule.count",
            5);
        AssertMetric(
            report,
            "project.analysis.rule.forbid.count",
            1);
        AssertMetric(
            report,
            "project.analysis.rule.require-count.count",
            1);
        AssertMetric(
            report,
            "project.analysis.rule.before.count",
            1);
        AssertMetric(
            report,
            "project.analysis.rule.eventually-after.count",
            1);
        AssertMetric(
            report,
            "project.analysis.rule.max-open.count",
            1);

        AssertMetric(
            report,
            "equipment.role.count",
            1);
        AssertMetric(
            report,
            "equipment.observation.count",
            2);
        AssertMetric(
            report,
            "equipment.procedure.count",
            1);
    }

    [Fact]
    public void M26I_OptionalProjectSectionsAreProvablyNotUsedWhenAbsent()
    {
        var report =
            AnalyzeValidated(
                """
                ganglion project 1;

                equipment Cell {
                    role Axis;
                    operation Move on Axis
                        intent "Move"
                        resource "Axis"
                        payload "Target=1";
                }
                """);

        foreach (var id in new[]
                 {
                     CapabilityIds.ProjectDeployment,
                     CapabilityIds.ProjectDeploymentVirtualVendor,
                     CapabilityIds.ProjectDeploymentObservationBinding,
                     CapabilityIds.ProjectDeploymentSafetyPolicy,
                     CapabilityIds.ProjectDeploymentSafetyContext,
                     CapabilityIds.ProjectDeploymentLocalHost,
                     CapabilityIds.ProjectAnalysis,
                     CapabilityIds.ProjectAnalysisRuleForbid,
                     CapabilityIds.ProjectAnalysisRuleRequireCount,
                     CapabilityIds.ProjectAnalysisRuleBefore,
                     CapabilityIds.ProjectAnalysisRuleEventuallyAfter,
                     CapabilityIds.ProjectAnalysisRuleMaxOpen,
                 })
        {
            var assessment =
                GetAssessment(
                    report,
                    id);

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

        AssertAssessment(
            report,
            CapabilityIds.EquipmentOperation,
            CapabilityUsageState.Used,
            1,
            "Cell::Move");
    }

    [Fact]
    public void M26L_ProjectCrossSectionValidationRemainsOwnedByExistingGenerator()
    {
        var source =
            new SourceText(
                "invalid-project.ganglion",
                """
                ganglion project 1;

                equipment Cell {
                    role Axis;
                    observation level Ready on Axis;
                }

                deployment {
                    vendor "virtual";
                    safety "safety-1" {
                        context "context-1" {
                            observed_at 0;
                            valid_until 100;
                            mode "Simulation";
                        }
                    }
                    local {
                        connection_generation 1;
                        initial_logical_time 0;
                        max_steps 4096;
                        pipe "ganglion-local";
                    }
                }
                """);

        var exception =
            Assert.Throws<InvalidDataException>(
                () =>
                    GanglionProjectGenerator.Generate(
                        source));

        Assert.Contains(
            "missing Observation bindings",
            exception.Message,
            StringComparison.Ordinal);
    }

    [Fact]
    public void M26L_ProjectAnalysisValidationRemainsOwnedByM19Compiler()
    {
        var source =
            new SourceText(
                "invalid-analysis.ganglion",
                """
                ganglion project 1;

                equipment Cell {
                    role Axis;
                }

                analysis 1 "Cell.bad" {
                    rule "bad-before" Before {
                        target SessionStopped {
                        }
                    }
                }
                """);

        var exception =
            Assert.Throws<InvalidDataException>(
                () =>
                    GanglionProjectGenerator.Generate(
                        source));

        Assert.Contains(
            "Project Analysis compilation failed",
            exception.Message,
            StringComparison.Ordinal);
    }

    [Fact]
    public void M26X_ProjectProfileIsPathCommentAndSectionOrderStableWhereSemanticsAllow()
    {
        var first =
            AnalyzeValidated(
                FullProject(),
                "one/Cell.ganglion");

        var second =
            AnalyzeValidated(
                FullProject()
                    .Replace(
                        "ganglion project 1;",
                        "// moved file\nganglion project 1;",
                        StringComparison.Ordinal),
                "moved/Cell.ganglion");

        Assert.Equal(
            first.ArtifactVersion,
            second.ArtifactVersion);
        Assert.Equal(
            first.NetworkVersion,
            second.NetworkVersion);
        Assert.Equal(
            first.EquipmentDefinitionVersion,
            second.EquipmentDefinitionVersion);

        Assert.Equal(
            AssessmentSignature(
                first),
            AssessmentSignature(
                second));
        Assert.Equal(
            EntitySignature(
                first),
            EntitySignature(
                second));
        Assert.Equal(
            RelationshipSignature(
                first),
            RelationshipSignature(
                second));
        Assert.Equal(
            MetricSignature(
                first),
            MetricSignature(
                second));
    }

    [Fact]
    public void M26ProjectAnalyzerRejectsMismatchedAnalysisPattern()
    {
        var source =
            new SourceText(
                "Cell.ganglion",
                FullProject());

        var generated =
            GanglionProjectGenerator.Generate(
                source);

        var project =
            GanglionProjectParser.Parse(
                source);

        var pattern =
            LoadPattern(
                generated);

        var mismatched =
            pattern with
            {
                ProfileId = "different",
            };

        Assert.Throws<InvalidOperationException>(
            () =>
                CapabilityUsageAnalyzer
                    .AnalyzeValidatedProjectV1(
                        new ValidatedProjectCapabilityInput(
                            project,
                            generated.Artifact,
                            mismatched)));
    }

    private static CapabilityUsageReport AnalyzeValidated(
        string text,
        string path = "Cell.ganglion")
    {
        var source =
            new SourceText(
                path,
                text);

        var generated =
            GanglionProjectGenerator.Generate(
                source);

        var project =
            GanglionProjectParser.Parse(
                source);

        var pattern =
            project.Analysis is null
                ? null
                : LoadPattern(
                    generated);

        var result =
            CapabilityUsageAnalyzer
                .AnalyzeValidatedProjectV1(
                    new ValidatedProjectCapabilityInput(
                        project,
                        generated.Artifact,
                        pattern));

        Assert.True(
            result.Success);

        return Assert.IsType<CapabilityUsageReport>(
            result.Report);
    }

    private static AnalysisPatternArtifact LoadPattern(
        GeneratedEquipmentProject generated)
    {
        var file =
            Assert.Single(
                generated.Files,
                static item =>
                    item.FileName.EndsWith(
                        ".gngp",
                        StringComparison.Ordinal));

        return AnalysisPatternArtifactSerializer.Deserialize(
            file.Content);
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

    private static void AssertMetric(
        CapabilityUsageReport report,
        string id,
        long value)
    {
        var metric =
            Assert.Single(
                report.Metrics,
                item =>
                    string.Equals(
                        item.Id,
                        id,
                        StringComparison.Ordinal));

        Assert.Equal(
            value,
            metric.Value);
        Assert.Equal(
            CapabilityMetricUnit.Count,
            metric.Unit);
    }

    private static string[] AssessmentSignature(
        CapabilityUsageReport report) =>
        report.Capabilities
            .Select(
                static item =>
                    $"{item.CapabilityId}:{item.Applicability}:{item.EvidenceAvailability}:{item.Usage}:{item.OccurrenceCount}:{string.Join(",", item.EvidenceSubjects)}")
            .ToArray();

    private static string[] EntitySignature(
        CapabilityUsageReport report) =>
        report.Entities
            .Select(
                static item =>
                    $"{item.Kind}:{item.Id}:{string.Join(",", item.Metrics.Select(static metric => $"{metric.Id}:{metric.Value}:{metric.Unit}"))}")
            .ToArray();

    private static string[] RelationshipSignature(
        CapabilityUsageReport report) =>
        report.Relationships
            .Select(
                static item =>
                    $"{item.Kind}:{item.SourceId}:{item.TargetId}:{item.Position}")
            .ToArray();

    private static string[] MetricSignature(
        CapabilityUsageReport report) =>
        report.Metrics
            .Select(
                static item =>
                    $"{item.Id}:{item.Value}:{item.Unit}")
            .ToArray();

    private static string FullProject() =>
        """
        ganglion project 1;

        equipment Cell {
            role Axis;
            observation level Ready on Axis;
            observation edge Started on Axis;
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

        deployment {
            vendor "virtual";

            observation Ready -> "axis-ready" {
                initial true;
                quality Good;
            }

            observation Started -> "axis-started" {
                initial false;
                quality Good;
            }

            safety "safety-1" {
                require "EmergencyStopHealthy";
                require "PermitMotion";

                context "context-1" {
                    observed_at 0;
                    valid_until 1000;
                    mode "Simulation";
                    fact "EmergencyStopHealthy" true;
                    fact "PermitMotion" true;
                }
            }

            local {
                connection_generation 1;
                initial_logical_time 0;
                max_steps 4096;
                pipe "ganglion-cell";
            }
        }

        analysis 1 "Cell.acceptance" {
            rule "no-faults" Forbid {
                match FaultRaised {
                }
            }

            rule "dispatch-count" RequireCount {
                match ActionDispatched {
                }
                minimum 1;
                maximum_count 2;
            }

            rule "connect-before-snapshot" Before {
                prerequisite VendorConnected {
                }
                target HardwareSnapshotAccepted {
                }
            }

            rule "frame-eventually-input" EventuallyAfter {
                trigger HardwareFrameAccepted {
                }
                target SemanticInputAccepted {
                }
                max_logical_nanoseconds 100;
            }

            rule "single-connection" MaxOpen {
                begin VendorConnected {
                }
                end VendorDisconnected {
                }
                maximum_open 1;
            }
        }
        """;
}
