using Ganglion.Authoring;

namespace Ganglion.Runtime.Tests;

public sealed class M23ProjectDocumentTests
{
    [Fact]
    public void M23A_MinimalProjectDocumentParsesEquipmentV2()
    {
        var source =
            new SourceText(
                "stocker.dev.ganglion",
                """
                ganglion project 1;

                equipment Stocker {
                    role XAxis;
                    observation level XAxisReady on XAxis;
                    condition XAxisReadyCondition from XAxisReady;
                    operation MoveX on XAxis
                        intent "MoveAxis"
                        resource "XAxis"
                        payload "PilotMove"
                        priority 0;
                }
                """);

        var project =
            GanglionProjectParser.Parse(
                source);

        Assert.Empty(
            project.Diagnostics);
        Assert.Equal(
            1,
            project.ProjectFormatVersion);
        Assert.NotNull(
            project.Equipment);
        Assert.Equal(
            "Stocker",
            project.Equipment!.Name);
        Assert.Null(
            project.Deployment);
        Assert.Null(
            project.Analysis);

        var standalone =
            GanglionParser.Parse(
                new SourceText(
                    "Stocker.ganglion",
                    project.EquipmentAuthoringSource));

        Assert.Empty(
            standalone.Diagnostics);
        Assert.Equal(
            "Stocker",
            standalone.Equipment!.Name);
    }

    [Fact]
    public void M23DeploymentAndAnalysisSectionsParse()
    {
        var project =
            GanglionProjectParser.Parse(
                new SourceText(
                    "stocker.test.ganglion",
                    """
                    ganglion project 1;

                    equipment Stocker {
                        role XAxis;
                        observation level XAxisReady on XAxis;
                        condition XAxisReadyCondition from XAxisReady;
                        operation MoveX on XAxis
                            intent "MoveAxis"
                            resource "XAxis"
                            payload "PilotMove"
                            priority 0;
                    }

                    deployment {
                        vendor "virtual";

                        observation XAxisReady -> "x-axis-ready" {
                            initial true;
                            quality Good;
                        }

                        safety "stocker-safety-1" {
                            require "EmergencyStopHealthy";
                            require "PermitMotion";

                            context "stocker-context-1" {
                                observed_at 0;
                                valid_until 9223372036854775807;
                                mode "Simulation";
                                fact "EmergencyStopHealthy" true;
                                fact "PermitMotion" true;
                            }
                        }

                        local {
                            connection_generation 1;
                            initial_logical_time 0;
                            max_steps 4096;
                            pipe "ganglion-stocker";
                        }
                    }

                    analysis 1 "Stocker.acceptance" {
                        rule "no-faults" Forbid {
                            match FaultRaised {
                            }
                        }

                        rule "one-dispatch" RequireCount {
                            match ActionDispatched {
                            }
                            minimum 1;
                            maximum_count 1;
                        }
                    }
                    """));

        Assert.Empty(
            project.Diagnostics);

        var deployment =
            Assert.IsType<ProjectDeploymentSyntax>(
                project.Deployment);

        Assert.Equal(
            "virtual",
            deployment.VendorAdapterId);

        var binding =
            Assert.Single(
                deployment.Observations);

        Assert.Equal(
            "XAxisReady",
            binding.ObservationName);
        Assert.Equal(
            "x-axis-ready",
            binding.SignalId);
        Assert.True(
            binding.InitialValue);
        Assert.Equal(
            "Good",
            binding.InitialQuality);

        Assert.Equal(
            "stocker-safety-1",
            deployment.Safety!.PolicyVersion);
        Assert.Equal(
            2,
            deployment.Safety.RequiredTrueFacts.Count);
        Assert.Equal(
            "ganglion-stocker",
            deployment.Local!.ControlPipeName);

        var analysis =
            Assert.IsType<ProjectAnalysisSyntax>(
                project.Analysis);

        Assert.Equal(
            1,
            analysis.SourceVersion);
        Assert.Equal(
            "Stocker.acceptance",
            analysis.ProfileId);
        Assert.Equal(
            2,
            analysis.Rules.Count);
        Assert.Equal(
            "Forbid",
            analysis.Rules[0].Kind);
        Assert.Equal(
            "RequireCount",
            analysis.Rules[1].Kind);
    }

    [Fact]
    public void M23InvalidTopLevelSectionFailsDeterministically()
    {
        const string text =
            """
            ganglion project 1;
            equipment Stocker {
                role XAxis;
            }
            presentation {
            }
            """;

        var first =
            GanglionProjectParser.Parse(
                new SourceText(
                    "Stocker.ganglion",
                    text));

        var second =
            GanglionProjectParser.Parse(
                new SourceText(
                    "Stocker.ganglion",
                    text));

        Assert.NotEmpty(
            first.Diagnostics);
        Assert.Equal(
            first.Diagnostics,
            second.Diagnostics);
        Assert.Contains(
            first.Diagnostics,
            static diagnostic =>
                diagnostic.Code ==
                AuthoringDiagnosticCodes
                    .ProjectSyntaxError);
    }

    [Fact]
    public void M23LegacyAuthoringV2RemainsStandalone()
    {
        var syntax =
            GanglionParser.Parse(
                new SourceText(
                    "Stocker.ganglion",
                    """
                    ganglion 2;
                    equipment Stocker {
                        role XAxis;
                    }
                    """));

        Assert.Empty(
            syntax.Diagnostics);
        Assert.Equal(
            2,
            syntax.LanguageVersion);
        Assert.NotNull(
            syntax.Equipment);
    }

    [Fact]
    public void M23ProjectBuildProducesExistingArtifactSet()
    {
        var generated =
            Ganglion.Cli.GanglionProjectGenerator.Generate(
                new SourceText(
                    "stocker.dev.ganglion",
                    """
                    ganglion project 1;

                    equipment Stocker {
                        role XAxis;
                        observation level XAxisReady on XAxis;
                        condition XAxisReadyCondition from XAxisReady;
                        operation MoveX on XAxis
                            intent "MoveAxis"
                            resource "XAxis"
                            payload "PilotMove"
                            priority 0;
                    }

                    deployment {
                        vendor "virtual";

                        observation XAxisReady -> "x-axis-ready" {
                            initial true;
                            quality Good;
                        }

                        safety "stocker-safety-1" {
                            require "PermitMotion";

                            context "stocker-context-1" {
                                observed_at 0;
                                valid_until 9223372036854775807;
                                mode "Simulation";
                                fact "PermitMotion" true;
                            }
                        }

                        local {
                            connection_generation 1;
                            initial_logical_time 0;
                            max_steps 4096;
                            pipe "ganglion-stocker";
                        }
                    }

                    analysis 1 "Stocker.acceptance" {
                        rule "no-faults" Forbid {
                            match FaultRaised {
                            }
                        }
                    }
                    """));

        Assert.Equal(
            "Stocker",
            generated.EquipmentName);

        var byName =
            generated.Files.ToDictionary(
                static file => file.FileName,
                StringComparer.Ordinal);

        Assert.Equal(
            6,
            byName.Count);
        Assert.Contains(
            "Stocker.gngc",
            byName.Keys);
        Assert.Contains(
            "Stocker.gngm",
            byName.Keys);
        Assert.Contains(
            "local-host.json",
            byName.Keys);
        Assert.Contains(
            "Stocker.gnga",
            byName.Keys);
        Assert.Contains(
            "Stocker.gngp",
            byName.Keys);
        Assert.Contains(
            "operator-ui.json",
            byName.Keys);

        var inspection =
            Ganglion.Deployment
                .DeploymentArtifactInspector
                .Inspect(
                    System.Text.Encoding.UTF8.GetBytes(
                        byName["Stocker.gngc"].Content));

        Assert.True(
            inspection.IsValid);

        var pattern =
            Ganglion.Analysis
                .AnalysisPatternArtifactSerializer
                .Load(
                    System.Text.Encoding.UTF8.GetBytes(
                        byName["Stocker.gngp"].Content));

        Assert.Equal(
            "Stocker.acceptance",
            pattern.ProfileId);

        using var localHost =
            System.Text.Json.JsonDocument.Parse(
                byName["local-host.json"].Content);

        Assert.Equal(
            "ganglion-stocker",
            localHost.RootElement
                .GetProperty("controlPipeName")
                .GetString());

        Assert.Equal(
            "x-axis-ready",
            localHost.RootElement
                .GetProperty("signals")[0]
                .GetProperty("signalId")
                .GetString());
    }

    [Fact]
    public void M23ProjectBuildIsByteDeterministic()
    {
        var source =
            new SourceText(
                "stocker.test.ganglion",
                """
                ganglion project 1;
                equipment Stocker {
                    role XAxis;
                    observation level XAxisReady on XAxis;
                }
                deployment {
                    vendor "virtual";
                    observation XAxisReady -> "x-axis-ready" {
                        initial false;
                        quality Unknown;
                    }
                    safety "safety-1" {
                        context "context-1" {
                            observed_at 0;
                            valid_until 10;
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

        var first =
            Ganglion.Cli.GanglionProjectGenerator.Generate(
                source);

        var second =
            Ganglion.Cli.GanglionProjectGenerator.Generate(
                source);

        Assert.Equal(
            first.Files.Select(static file => file.FileName),
            second.Files.Select(static file => file.FileName));

        Assert.Equal(
            first.Files.Select(static file => file.Content),
            second.Files.Select(static file => file.Content));
    }

    [Fact]
    public void M23StockerProjectBuildsWithoutSeedAuthority()
    {
        var path =
            Path.Combine(
                AppContext.BaseDirectory,
                "Fixtures",
                "M23",
                "Stocker.dev.ganglion");

        var text =
            File.ReadAllText(path);

        var parsed =
            GanglionProjectParser.Parse(
                new SourceText(
                    "Stocker.dev.ganglion",
                    text));

        Assert.Empty(parsed.Diagnostics);
        Assert.Equal("Stocker", parsed.Equipment!.Name);
        Assert.Equal(102, parsed.Equipment.Declarations
            .OfType<EquipmentRoleDeclarationSyntax>()
            .Count());
        Assert.Equal(3, parsed.Equipment.Declarations
            .OfType<EquipmentObservationDeclarationSyntax>()
            .Count());
        Assert.Equal(3, parsed.Equipment.Declarations
            .OfType<EquipmentConditionDeclarationSyntax>()
            .Count());
        Assert.Equal(3, parsed.Equipment.Declarations
            .OfType<EquipmentOperationDeclarationSyntax>()
            .Count());

        var generated =
            Ganglion.Cli.GanglionProjectGenerator.Generate(
                new SourceText(
                    "Stocker.dev.ganglion",
                    text));

        Assert.Equal(
            6,
            generated.Files.Count);
        Assert.Equal(
            "Stocker",
            generated.EquipmentName);
    }

    [Fact]
    public void M23DeploymentRejectsUnsupportedVendor()
    {
        var source =
            new SourceText(
                "Stocker.prod.ganglion",
                """
                ganglion project 1;
                equipment Stocker {
                    role XAxis;
                }
                deployment {
                    vendor "vendor-a";
                    safety "safety-1" {
                        context "context-1" {
                            observed_at 0;
                            valid_until 1;
                            mode "Production";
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
                    Ganglion.Cli
                        .GanglionProjectGenerator
                        .Generate(source));

        Assert.Contains(
            "Unsupported M23 vendor adapter",
            exception.Message,
            StringComparison.Ordinal);
    }

    [Fact]
    public void M23DeploymentRequiresEveryEquipmentObservationBinding()
    {
        var source =
            new SourceText(
                "Stocker.test.ganglion",
                """
                ganglion project 1;
                equipment Stocker {
                    role XAxis;
                    observation level XAxisReady on XAxis;
                }
                deployment {
                    vendor "virtual";
                    safety "safety-1" {
                        context "context-1" {
                            observed_at 0;
                            valid_until 1;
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
                    Ganglion.Cli
                        .GanglionProjectGenerator
                        .Generate(source));

        Assert.Contains(
            "missing Observation bindings",
            exception.Message,
            StringComparison.Ordinal);
    }

    [Fact]
    public void M23DeploymentRejectsInvalidSafetyValidityInterval()
    {
        var source =
            new SourceText(
                "Stocker.test.ganglion",
                """
                ganglion project 1;
                equipment Stocker {
                    role XAxis;
                }
                deployment {
                    vendor "virtual";
                    safety "safety-1" {
                        context "context-1" {
                            observed_at 2;
                            valid_until 1;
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
                    Ganglion.Cli
                        .GanglionProjectGenerator
                        .Generate(source));

        Assert.Contains(
            "valid_until",
            exception.Message,
            StringComparison.Ordinal);
    }
}
