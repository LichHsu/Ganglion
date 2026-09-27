using Ganglion.Analysis;
using Ganglion.Authoring;
using Ganglion.Cli;
using Ganglion.Compiler;

namespace Ganglion.Runtime.Tests;

public sealed class M26FinalAcceptanceTests
{
    [Fact]
    public void M26AJ_InitialCatalogHasUsedEvidenceAndNotUsedEvidencePerGroup()
    {
        var usedReports =
            new[]
            {
                AnalyzeAuthoring(
                    FullAuthoring()),
                AnalyzeEquipment(
                    FullEquipment()),
                AnalyzeProject(
                    FullProject()),
            };

        var usedIds =
            usedReports
                .SelectMany(
                    static report =>
                        report.Capabilities)
                .Where(
                    static item =>
                        item.Usage ==
                        CapabilityUsageState.Used)
                .Select(
                    static item =>
                        item.CapabilityId)
                .ToHashSet(
                    StringComparer.Ordinal);

        var catalogIds =
            CapabilityCatalogV1.Current
                .Capabilities
                .Select(
                    static item =>
                        item.Id)
                .ToHashSet(
                    StringComparer.Ordinal);

        Assert.Equal(
            35,
            catalogIds.Count);
        Assert.True(
            catalogIds.SetEquals(
                usedIds),
            "Every Capability Catalog v1 entry must be exercised as Used by the closure fixtures.");

        var notUsedReports =
            new[]
            {
                AnalyzeAuthoring(
                    """
                    ganglion 1;
                    module Minimal {
                        input pulse Start;
                    }
                    """),
                AnalyzeEquipment(
                    """
                    ganglion 2;
                    equipment Minimal {
                        role Axis;
                    }
                    """),
                AnalyzeProject(
                    """
                    ganglion project 1;
                    equipment Minimal {
                        role Axis;
                    }
                    """),
            };

        foreach (var group in
                 CapabilityCatalogV1.Current
                     .Capabilities
                     .Select(
                         static item =>
                             item.Group)
                     .Distinct(
                         StringComparer.Ordinal))
        {
            var groupIds =
                CapabilityCatalogV1.Current
                    .Capabilities
                    .Where(
                        item =>
                            string.Equals(
                                item.Group,
                                group,
                                StringComparison.Ordinal))
                    .Select(
                        static item =>
                            item.Id)
                    .ToHashSet(
                        StringComparer.Ordinal);

            Assert.Contains(
                notUsedReports
                    .SelectMany(
                        static report =>
                            report.Capabilities),
                item =>
                    groupIds.Contains(
                        item.CapabilityId) &&
                    item.Applicability ==
                        CapabilityApplicability.Applicable &&
                    item.EvidenceAvailability ==
                        CapabilityEvidenceAvailability.Complete &&
                    item.Usage ==
                        CapabilityUsageState.NotUsed &&
                    item.OccurrenceCount == 0);
        }
    }

    [Fact]
    public void M26O_AllInitialRelationshipKindsHaveStructuralEvidence()
    {
        var relationships =
            AnalyzeAuthoring(
                    RelationshipAuthoring())
                .Relationships
                .Concat(
                    AnalyzeEquipment(
                            FullEquipment())
                        .Relationships)
                .Concat(
                    AnalyzeProject(
                            FullProject())
                        .Relationships)
                .Select(
                    static item =>
                        item.Kind)
                .ToHashSet();

        Assert.Equal(
            Enum.GetValues<
                CapabilityRelationshipKind>()
                .OrderBy(
                    static item =>
                        item),
            relationships
                .OrderBy(
                    static item =>
                        item));
    }

    [Fact]
    public void M26AGAH_AnalysisDependencyAndVersionBoundariesRemainExplicit()
    {
        var references =
            typeof(CapabilityUsageAnalyzer)
                .Assembly
                .GetReferencedAssemblies()
                .Select(
                    static item =>
                        item.Name ??
                        string.Empty)
                .ToHashSet(
                    StringComparer.Ordinal);

        foreach (var forbidden in
                 new[]
                 {
                     "Ganglion.Runtime",
                     "Ganglion.Hosting",
                     "Ganglion.Control",
                     "Ganglion.Safety",
                     "Ganglion.Hardware",
                     "Ganglion.Production",
                     "Ganglion.LocalCore",
                 })
        {
            Assert.DoesNotContain(
                forbidden,
                references);
        }

        Assert.Equal(
            1,
            CapabilityUsageVersions
                .CatalogVersion);
        Assert.Equal(
            1,
            CapabilityUsageVersions
                .ReportContractVersion);
        Assert.Equal(
            "0.4",
            GanglionCompiler
                .SupportedRuntimeSemanticVersion);
        Assert.Equal(
            2,
            CanonicalArtifactSerializer
                .SchemaVersion);
        Assert.Equal(
            3,
            CanonicalArtifactSerializer
                .EquipmentSchemaVersion);
        Assert.Equal(
            4,
            CanonicalArtifactSerializer
                .ProcedureSchemaVersion);
    }

    private static CapabilityUsageReport AnalyzeAuthoring(
        string text)
    {
        var result =
            CapabilityUsageAnalyzer
                .AnalyzeAuthoringV1(
                    new GanglionCompilation(
                        SplitAuthoringSources(
                            text)));

        Assert.True(
            result.Success);

        return Assert.IsType<
            CapabilityUsageReport>(
            result.Report);
    }

    private static CapabilityUsageReport AnalyzeEquipment(
        string text)
    {
        var result =
            CapabilityUsageAnalyzer
                .AnalyzeEquipmentV2(
                    new GanglionCompilation(
                        [
                            new SourceText(
                                "equipment.ganglion",
                                text),
                        ]));

        Assert.True(
            result.Success);

        return Assert.IsType<
            CapabilityUsageReport>(
            result.Report);
    }

    private static CapabilityUsageReport AnalyzeProject(
        string text)
    {
        var source =
            new SourceText(
                "project.ganglion",
                text);

        var generated =
            GanglionProjectGenerator
                .Generate(
                    source);

        var project =
            GanglionProjectParser.Parse(
                source);

        AnalysisPatternArtifact? pattern =
            null;

        if (project.Analysis is not null)
        {
            var patternFile =
                Assert.Single(
                    generated.Files,
                    static file =>
                        file.FileName.EndsWith(
                            ".gngp",
                            StringComparison.Ordinal));

            pattern =
                AnalysisPatternArtifactSerializer
                    .Deserialize(
                        patternFile.Content);
        }

        var result =
            CapabilityUsageAnalyzer
                .AnalyzeValidatedProjectV1(
                    new ValidatedProjectCapabilityInput(
                        project,
                        generated.Artifact,
                        pattern));

        Assert.True(
            result.Success);

        return Assert.IsType<
            CapabilityUsageReport>(
            result.Report);
    }

    private static IReadOnlyList<SourceText>
        SplitAuthoringSources(
            string text)
    {
        if (!text.Contains(
                "// --- second source ---",
                StringComparison.Ordinal))
        {
            return
            [
                new SourceText(
                    "authoring.ganglion",
                    text),
            ];
        }

        var parts =
            text.Split(
                "// --- second source ---",
                StringSplitOptions.None);

        return
        [
            new SourceText(
                "producer.ganglion",
                parts[0]),
            new SourceText(
                "consumer.ganglion",
                parts[1]),
        ];
    }

    private static string FullAuthoring() =>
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
        """;

    private static string RelationshipAuthoring() =>
        """
        ganglion 1;
        module Producer {
            input pulse Start;
        }
        // --- second source ---
        ganglion 1;
        module Consumer {
            neuron Gate accumulator threshold 1.0;
            connect cross:
                Producer::Start -> Gate
                weight 1.0
                delay 0ms;
        }
        """;

    private static string FullEquipment() =>
        """
        ganglion 2;
        equipment Cell {
            role Axis;
            role Clamp;

            observation level Ready on Axis;
            observation edge Started on Axis;

            condition CanMove from Ready;

            operation Move on Axis
                intent "Move"
                resource "Axis"
                payload "Target=1";

            operation Grip on Clamp
                intent "Grip"
                resource "Clamp"
                payload "Close";

            procedure Run {
                invoke Move;
                await CanMove;
                await within 50 CanMove;
                complete;
            }

            procedure Recover {
                invoke Grip;
                fail "blocked";
            }
        }
        """;

    private static string FullProject() =>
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

        deployment {
            vendor "virtual";

            observation Ready -> "axis-ready" {
                initial true;
                quality Good;
            }

            safety "safety-1" {
                require "PermitMotion";

                context "context-1" {
                    observed_at 0;
                    valid_until 1000;
                    mode "Simulation";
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

            rule "before" Before {
                prerequisite VendorConnected {
                }
                target HardwareSnapshotAccepted {
                }
            }

            rule "eventually" EventuallyAfter {
                trigger HardwareFrameAccepted {
                }
                target SemanticInputAccepted {
                }
                max_logical_nanoseconds 100;
            }

            rule "max-open" MaxOpen {
                begin VendorConnected {
                }
                end VendorDisconnected {
                }
                maximum_open 1;
            }
        }
        """;
}
