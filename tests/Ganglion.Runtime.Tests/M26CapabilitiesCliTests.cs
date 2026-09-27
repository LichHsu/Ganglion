using System.Text;
using System.Text.Json;
using Ganglion.Cli;

namespace Ganglion.Runtime.Tests;

public sealed class M26CapabilitiesCliTests : IDisposable
{
    private readonly string root;

    public M26CapabilitiesCliTests()
    {
        root =
            Path.Combine(
                Path.GetTempPath(),
                "ganglion-m26-capabilities-cli",
                Guid.NewGuid().ToString("N"));

        Directory.CreateDirectory(
            root);
    }

    [Fact]
    public void M26Z_CapabilitiesAuthoringV1JsonUsesCanonicalReport()
    {
        WriteSource(
            "main.ganglion",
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

        var run =
            Run(
                "capabilities",
                "main.ganglion",
                "--format",
                "json");

        Assert.Equal(
            0,
            run.ExitCode);
        Assert.Empty(
            run.Stderr);

        using var document =
            JsonDocument.Parse(
                run.Stdout);

        Assert.Equal(
            "AuthoringV1",
            document.RootElement
                .GetProperty(
                    "inputKind")
                .GetString());
        Assert.Equal(
            1,
            document.RootElement
                .GetProperty(
                    "reportContractVersion")
                .GetInt32());
        Assert.Equal(
            1,
            document.RootElement
                .GetProperty(
                    "capabilityCatalogVersion")
                .GetInt32());

        Assert.Contains(
            document.RootElement
                .GetProperty(
                    "capabilities")
                .EnumerateArray(),
            static item =>
                item.GetProperty(
                        "capabilityId")
                    .GetString() ==
                    "authoring.pulse-input" &&
                item.GetProperty(
                        "usage")
                    .GetString() ==
                    "Used");
    }

    [Fact]
    public void M26Z_CapabilitiesEquipmentV2SupportsTextPresentation()
    {
        WriteSource(
            "equipment.ganglion",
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

        var run =
            Run(
                "capabilities",
                "equipment.ganglion");

        Assert.Equal(
            0,
            run.ExitCode);
        Assert.Empty(
            run.Stderr);
        Assert.Contains(
            "Input: EquipmentV2",
            run.Stdout,
            StringComparison.Ordinal);
        Assert.Contains(
            "Used | equipment.role",
            run.Stdout,
            StringComparison.Ordinal);
        Assert.Contains(
            "NotApplicable/Undetermined | authoring.pulse-input",
            run.Stdout,
            StringComparison.Ordinal);
    }

    [Fact]
    public void M26Z_ProjectCapabilitiesUseM23AndM19ValidationWithoutWritingGeneratedFiles()
    {
        WriteSource(
            "project.ganglion",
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
            """);

        var before =
            Directory.EnumerateFiles(
                    root,
                    "*",
                    SearchOption.AllDirectories)
                .Select(
                    Relative)
                .OrderBy(
                    static path =>
                        path,
                    StringComparer.Ordinal)
                .ToArray();

        var run =
            Run(
                "capabilities",
                "project.ganglion",
                "--format",
                "json");

        var after =
            Directory.EnumerateFiles(
                    root,
                    "*",
                    SearchOption.AllDirectories)
                .Select(
                    Relative)
                .OrderBy(
                    static path =>
                        path,
                    StringComparer.Ordinal)
                .ToArray();

        Assert.Equal(
            0,
            run.ExitCode);
        Assert.Empty(
            run.Stderr);
        Assert.Equal(
            before,
            after);

        using var document =
            JsonDocument.Parse(
                run.Stdout);

        Assert.Equal(
            "ProjectV1",
            document.RootElement
                .GetProperty(
                    "inputKind")
                .GetString());

        Assert.Contains(
            document.RootElement
                .GetProperty(
                    "capabilities")
                .EnumerateArray(),
            static item =>
                item.GetProperty(
                        "capabilityId")
                    .GetString() ==
                    "project.analysis.rule.forbid" &&
                item.GetProperty(
                        "usage")
                    .GetString() ==
                    "Used");

        Assert.False(
            File.Exists(
                Path.Combine(
                    root,
                    "Cell.gngc")));
        Assert.False(
            File.Exists(
                Path.Combine(
                    root,
                    "Cell.gngp")));
        Assert.False(
            File.Exists(
                Path.Combine(
                    root,
                    "local-host.json")));
    }

    [Fact]
    public void M26AA_ProjectCannotBeMixedWithStandaloneInput()
    {
        WriteSource(
            "project.ganglion",
            """
            ganglion project 1;
            equipment Cell {
                role Axis;
            }
            """);

        WriteSource(
            "standalone.ganglion",
            """
            ganglion 1;
            module Other {
                input pulse Start;
            }
            """);

        var run =
            Run(
                "capabilities",
                "standalone.ganglion",
                "project.ganglion",
                "--format",
                "json");

        Assert.Equal(
            2,
            run.ExitCode);
        Assert.Empty(
            run.Stdout);
        Assert.Contains(
            "cannot be mixed",
            run.Stderr,
            StringComparison.Ordinal);
    }

    [Fact]
    public void M26L_InvalidStandaloneReturnsExistingDiagnosticsAndNoCapabilityReport()
    {
        WriteSource(
            "invalid.ganglion",
            """
            ganglion 1;
            module Broken {
                neuron Gate accumulator threshold 0;
            }
            """);

        var run =
            Run(
                "capabilities",
                "invalid.ganglion",
                "--format",
                "json");

        Assert.Equal(
            1,
            run.ExitCode);
        Assert.Empty(
            run.Stderr);

        using var document =
            JsonDocument.Parse(
                run.Stdout);

        Assert.False(
            document.RootElement
                .GetProperty(
                    "success")
                .GetBoolean());

        Assert.Contains(
            document.RootElement
                .GetProperty(
                    "diagnostics")
                .EnumerateArray(),
            static diagnostic =>
                diagnostic.GetProperty(
                        "code")
                    .GetString() ==
                    "GNG3001");

        Assert.False(
            document.RootElement
                .TryGetProperty(
                    "reportContractVersion",
                    out _));
        Assert.False(
            document.RootElement
                .TryGetProperty(
                    "capabilities",
                    out _));
    }

    [Fact]
    public void M26L_InvalidProjectReturnsM23ValidationFailureAndNoReport()
    {
        WriteSource(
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
                    pipe "ganglion-cell";
                }
            }
            """);

        var run =
            Run(
                "capabilities",
                "invalid-project.ganglion",
                "--format",
                "json");

        Assert.Equal(
            1,
            run.ExitCode);
        Assert.Empty(
            run.Stdout);
        Assert.Contains(
            "missing Observation bindings",
            run.Stderr,
            StringComparison.Ordinal);
    }

    [Fact]
    public void M26Z_DirectoryDiscoveryAndInputOrderProduceIdenticalJson()
    {
        Directory.CreateDirectory(
            Path.Combine(
                root,
                "src"));

        WriteSource(
            "src/producer.ganglion",
            """
            ganglion 1;
            module Producer {
                input pulse Start;
            }
            """);

        WriteSource(
            "src/consumer.ganglion",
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
            Run(
                "capabilities",
                "src/consumer.ganglion",
                "src/producer.ganglion",
                "--format",
                "json");

        var second =
            Run(
                "capabilities",
                "src/producer.ganglion",
                "src/consumer.ganglion",
                "--format",
                "json");

        var directory =
            Run(
                "capabilities",
                "src",
                "--format",
                "json");

        Assert.Equal(
            0,
            first.ExitCode);
        Assert.Equal(
            0,
            second.ExitCode);
        Assert.Equal(
            0,
            directory.ExitCode);
        Assert.Equal(
            first.Stdout,
            second.Stdout);
        Assert.Equal(
            first.Stdout,
            directory.Stdout);
    }

    [Fact]
    public void M26Z_CapabilitiesRejectsOutputAndReportOptions()
    {
        WriteSource(
            "main.ganglion",
            """
            ganglion 1;
            module Cell {
                input pulse Start;
            }
            """);

        var output =
            Run(
                "capabilities",
                "main.ganglion",
                "--output",
                "profile.json");

        var report =
            Run(
                "capabilities",
                "main.ganglion",
                "--report",
                "profile.json");

        Assert.Equal(
            2,
            output.ExitCode);
        Assert.Equal(
            2,
            report.ExitCode);
        Assert.False(
            File.Exists(
                Path.Combine(
                    root,
                    "profile.json")));
    }

    public void Dispose()
    {
        if (Directory.Exists(
                root))
        {
            Directory.Delete(
                root,
                recursive: true);
        }
    }

    private CliRun Run(
        params string[] args)
    {
        using var stdout =
            new StringWriter();
        using var stderr =
            new StringWriter();

        var exitCode =
            GanglionCli.Run(
                args,
                stdout,
                stderr,
                root);

        return new CliRun(
            exitCode,
            stdout.ToString(),
            stderr.ToString());
    }

    private void WriteSource(
        string relativePath,
        string content)
    {
        var path =
            Path.Combine(
                root,
                relativePath);

        var parent =
            Path.GetDirectoryName(
                path);

        if (!string.IsNullOrEmpty(
                parent))
        {
            Directory.CreateDirectory(
                parent);
        }

        File.WriteAllText(
            path,
            content,
            new UTF8Encoding(
                encoderShouldEmitUTF8Identifier:
                    false));
    }

    private string Relative(
        string path) =>
        Path.GetRelativePath(
                root,
                path)
            .Replace(
                '\\',
                '/');

    private sealed record CliRun(
        int ExitCode,
        string Stdout,
        string Stderr);
}
