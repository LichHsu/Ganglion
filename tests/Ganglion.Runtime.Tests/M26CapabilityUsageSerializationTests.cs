using System.Globalization;
using System.Text.Json;
using Ganglion.Analysis;
using Ganglion.Authoring;
using Ganglion.Cli;
using Ganglion.Compiler;

namespace Ganglion.Runtime.Tests;

public sealed class M26CapabilityUsageSerializationTests
{
    [Fact]
    public void M26W_CanonicalJsonUsesFixedContractOrderAndUtf8WithoutBom()
    {
        var report =
            AnalyzeAuthoring(
                """
                ganglion 1;
                module Cell {
                    input pulse Start;
                    neuron Gate accumulator threshold 1.0;
                    connect start_gate:
                        Start -> Gate
                        weight 1.0
                        delay 0ms;
                }
                """);

        var json =
            CapabilityUsageReportSerializer.Serialize(
                report);

        var bytes =
            CapabilityUsageReportSerializer.SerializeUtf8(
                report);

        Assert.Equal(
            json,
            System.Text.Encoding.UTF8.GetString(
                bytes));

        Assert.False(
            bytes.Length >= 3 &&
            bytes[0] == 0xEF &&
            bytes[1] == 0xBB &&
            bytes[2] == 0xBF);

        Assert.DoesNotContain(
            "\r",
            json,
            StringComparison.Ordinal);
        Assert.DoesNotContain(
            "\n",
            json,
            StringComparison.Ordinal);
        Assert.DoesNotContain(
            "sourcePath",
            json,
            StringComparison.Ordinal);
        Assert.DoesNotContain(
            "sourceStart",
            json,
            StringComparison.Ordinal);
        Assert.DoesNotContain(
            "sourceLength",
            json,
            StringComparison.Ordinal);

        using var document =
            JsonDocument.Parse(
                bytes);

        Assert.Equal(
            [
                "reportContractVersion",
                "capabilityCatalogVersion",
                "inputKind",
                "artifactVersion",
                "networkVersion",
                "equipmentDefinitionVersion",
                "capabilities",
                "entities",
                "relationships",
                "metrics",
            ],
            document.RootElement
                .EnumerateObject()
                .Select(
                    static property =>
                        property.Name)
                .ToArray());

        var firstCapability =
            document.RootElement
                .GetProperty(
                    "capabilities")[0];

        Assert.Equal(
            [
                "capabilityId",
                "applicability",
                "evidenceAvailability",
                "usage",
                "occurrenceCount",
                "evidenceSubjects",
            ],
            firstCapability
                .EnumerateObject()
                .Select(
                    static property =>
                        property.Name)
                .ToArray());

        var firstMetric =
            document.RootElement
                .GetProperty(
                    "metrics")[0];

        Assert.Equal(
            [
                "id",
                "value",
                "unit",
            ],
            firstMetric
                .EnumerateObject()
                .Select(
                    static property =>
                        property.Name)
                .ToArray());
    }

    [Fact]
    public void M26X_AuthoringEquivalentInputsProduceByteIdenticalCanonicalJson()
    {
        var producer =
            new SourceText(
                "one/producer.ganglion",
                """
                // original path and comment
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

        var left =
            AnalyzeAuthoring(
                [
                    producer,
                    consumer,
                ]);

        var right =
            AnalyzeAuthoring(
                [
                    new SourceText(
                        "moved/consumer.ganglion",
                        consumer.Text),
                    new SourceText(
                        "moved/producer.ganglion",
                        producer.Text.Replace(
                            "// original path and comment",
                            "/* same semantic design */",
                            StringComparison.Ordinal)),
                ]);

        Assert.Equal(
            CapabilityUsageReportSerializer.SerializeUtf8(
                left),
            CapabilityUsageReportSerializer.SerializeUtf8(
                right));
    }

    [Fact]
    public void M26X_EquipmentEquivalentDeclarationOrderProducesByteIdenticalCanonicalJson()
    {
        const string first =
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
                procedure Run {
                    invoke Move;
                    await CanMove;
                    complete;
                }
            }
            """;

        const string second =
            """
            // same Equipment, different declaration order
            ganglion 2;
            equipment Cell {
                procedure Run {
                    invoke Move;
                    await CanMove;
                    complete;
                }

                operation Move on Axis
                    intent "Move"
                    resource "Axis"
                    payload "Target=1";

                condition CanMove from Ready;
                observation level Ready on Axis;
                role Axis;
            }
            """;

        var left =
            AnalyzeEquipment(
                first,
                "one/Cell.ganglion");

        var right =
            AnalyzeEquipment(
                second,
                "moved/Cell.ganglion");

        Assert.Equal(
            CapabilityUsageReportSerializer.SerializeUtf8(
                left),
            CapabilityUsageReportSerializer.SerializeUtf8(
                right));
    }

    [Fact]
    public void M26X_ProjectPathAndCommentsProduceByteIdenticalCanonicalJson()
    {
        var firstSource =
            ProjectSource();

        var secondSource =
            firstSource.Replace(
                "ganglion project 1;",
                "// same Project moved elsewhere\nganglion project 1;",
                StringComparison.Ordinal);

        var left =
            AnalyzeProject(
                firstSource,
                "one/Cell.ganglion");

        var right =
            AnalyzeProject(
                secondSource,
                "moved/Cell.ganglion");

        Assert.Equal(
            CapabilityUsageReportSerializer.SerializeUtf8(
                left),
            CapabilityUsageReportSerializer.SerializeUtf8(
                right));
    }

    [Fact]
    public void M26Y_TextSerializationIsDeterministicCultureInvariantAndStateExplicit()
    {
        var report =
            AnalyzeAuthoring(
                """
                ganglion 1;
                module Minimal {
                    input pulse Start;
                }
                """);

        var originalCulture =
            CultureInfo.CurrentCulture;
        var originalUiCulture =
            CultureInfo.CurrentUICulture;

        string french;
        string arabic;

        try
        {
            CultureInfo.CurrentCulture =
                CultureInfo.GetCultureInfo(
                    "fr-FR");
            CultureInfo.CurrentUICulture =
                CultureInfo.GetCultureInfo(
                    "fr-FR");

            french =
                CapabilityUsageReportSerializer
                    .SerializeText(
                        report);

            CultureInfo.CurrentCulture =
                CultureInfo.GetCultureInfo(
                    "ar-EG");
            CultureInfo.CurrentUICulture =
                CultureInfo.GetCultureInfo(
                    "ar-EG");

            arabic =
                CapabilityUsageReportSerializer
                    .SerializeText(
                        report);
        }
        finally
        {
            CultureInfo.CurrentCulture =
                originalCulture;
            CultureInfo.CurrentUICulture =
                originalUiCulture;
        }

        Assert.Equal(
            french,
            arabic);
        Assert.DoesNotContain(
            "\r",
            french,
            StringComparison.Ordinal);

        Assert.Contains(
            "Used | authoring.pulse-input",
            french,
            StringComparison.Ordinal);
        Assert.Contains(
            "NotUsed | authoring.action",
            french,
            StringComparison.Ordinal);
        Assert.Contains(
            "NotApplicable/Undetermined | equipment.role",
            french,
            StringComparison.Ordinal);
        Assert.Contains(
            "applicability=Applicable | evidence=Complete | usage=Used",
            french,
            StringComparison.Ordinal);
        Assert.Contains(
            "applicability=NotApplicable | evidence=Unavailable | usage=Undetermined",
            french,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "warning",
            french,
            StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(
            "error",
            french,
            StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(
            "score",
            french,
            StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(
            "percent",
            french,
            StringComparison.OrdinalIgnoreCase);
    }

    private static CapabilityUsageReport AnalyzeAuthoring(
        string source) =>
        AnalyzeAuthoring(
            [
                new SourceText(
                    "input.ganglion",
                    source),
            ]);

    private static CapabilityUsageReport AnalyzeAuthoring(
        IReadOnlyList<SourceText> sources)
    {
        var result =
            CapabilityUsageAnalyzer
                .AnalyzeAuthoringV1(
                    new GanglionCompilation(
                        sources));

        Assert.True(
            result.Success);

        return Assert.IsType<CapabilityUsageReport>(
            result.Report);
    }

    private static CapabilityUsageReport AnalyzeEquipment(
        string source,
        string path)
    {
        var result =
            CapabilityUsageAnalyzer
                .AnalyzeEquipmentV2(
                    new GanglionCompilation(
                        [
                            new SourceText(
                                path,
                                source),
                        ]));

        Assert.True(
            result.Success);

        return Assert.IsType<CapabilityUsageReport>(
            result.Report);
    }

    private static CapabilityUsageReport AnalyzeProject(
        string sourceText,
        string path)
    {
        var source =
            new SourceText(
                path,
                sourceText);

        var generated =
            GanglionProjectGenerator.Generate(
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

        return Assert.IsType<CapabilityUsageReport>(
            result.Report);
    }

    private static string ProjectSource() =>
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
        }
        """;
}
