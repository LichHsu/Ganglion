using System.Text;
using System.Text.Json;
using Ganglion.Cli;
using Ganglion.Compiler;

namespace Ganglion.Runtime.Tests;

public sealed class CliAcceptanceTests : IDisposable
{
    private readonly string root;

    public CliAcceptanceTests()
    {
        root = Path.Combine(
            Path.GetTempPath(),
            "ganglion-cli-tests",
            Guid.NewGuid().ToString("N"));

        Directory.CreateDirectory(root);
    }

    public void Dispose()
    {
        if (Directory.Exists(root))
        {
            Directory.Delete(
                root,
                recursive: true);
        }
    }

    [Fact]
    public void M8A_CompileOneFileProducesReadableArtifact()
    {
        WriteSource(
            "main.ganglion",
            CleanProgram("One"));

        var output = Path.Combine(
            root,
            "one.gngc");

        var run = Run(
            "compile",
            "main.ganglion",
            "--output",
            "one.gngc");

        Assert.Equal(0, run.ExitCode);
        Assert.True(File.Exists(output));

        var artifact =
            CanonicalArtifactSerializer.Deserialize(
                File.ReadAllText(output));

        Assert.Equal(
            GanglionCompiler.CompilerVersion,
            artifact.CompilerVersion);
        Assert.Equal(
            GanglionCompiler.SupportedRuntimeSemanticVersion,
            artifact.RuntimeSemanticVersion);
    }

    [Fact]
    public void M8B_SourceInputOrderAndDirectoryDiscoveryAreDeterministic()
    {
        Directory.CreateDirectory(
            Path.Combine(root, "src"));

        WriteSource(
            "src/producer.ganglion",
            """
            ganglion 1;
            module Producer {
                input pulse Source;
            }
            """);

        WriteSource(
            "src/consumer.ganglion",
            """
            ganglion 1;
            module Consumer {
                neuron Target accumulator threshold 1.0;
                connect cross:
                    Producer::Source -> Target
                    weight 1.0
                    delay 0ms;
            }
            """);

        var first = Run(
            "compile",
            "src/consumer.ganglion",
            "src/producer.ganglion",
            "--output",
            "first.gngc");

        var second = Run(
            "compile",
            "src/producer.ganglion",
            "src/consumer.ganglion",
            "--output",
            "second.gngc");

        var directory = Run(
            "compile",
            "src",
            "--output",
            "directory.gngc");

        Assert.Equal(0, first.ExitCode);
        Assert.Equal(0, second.ExitCode);
        Assert.Equal(0, directory.ExitCode);

        var firstBytes =
            File.ReadAllBytes(
                Path.Combine(root, "first.gngc"));

        Assert.Equal(
            firstBytes,
            File.ReadAllBytes(
                Path.Combine(root, "second.gngc")));

        Assert.Equal(
            firstBytes,
            File.ReadAllBytes(
                Path.Combine(root, "directory.gngc")));
    }

    [Fact]
    public void M8C_StrictVerificationBlocksArtifactButWritesReport()
    {
        WriteSource(
            "strict.ganglion",
            """
            ganglion 1;
            module Strict {
                input pulse Input;
                neuron Hidden accumulator threshold 1.0;
            }
            """);

        var run = Run(
            "compile",
            "strict.ganglion",
            "--strict",
            "--output",
            "blocked.gngc",
            "--report",
            "strict-report.json",
            "--format",
            "json");

        Assert.Equal(1, run.ExitCode);
        Assert.False(
            File.Exists(
                Path.Combine(
                    root,
                    "blocked.gngc")));

        using var report =
            JsonDocument.Parse(
                File.ReadAllText(
                    Path.Combine(
                        root,
                        "strict-report.json")));

        Assert.False(
            report.RootElement
                .GetProperty("success")
                .GetBoolean());

        Assert.Contains(
            report.RootElement
                .GetProperty("diagnostics")
                .EnumerateArray(),
            static diagnostic =>
                diagnostic.GetProperty("code")
                    .GetString() ==
                    CompilerDiagnosticCodes.UnreachableNeuron &&
                diagnostic.GetProperty("severity")
                    .GetString() == "Error");
    }

    [Fact]
    public void M8D_AdvisoryVerificationReturnsZeroWithWarning()
    {
        WriteSource(
            "advisory.ganglion",
            """
            ganglion 1;
            module Advisory {
                input pulse Input;
                neuron Hidden accumulator threshold 1.0;
            }
            """);

        var run = Run(
            "verify",
            "advisory.ganglion",
            "--format",
            "json");

        Assert.Equal(0, run.ExitCode);

        using var report =
            JsonDocument.Parse(
                run.Stdout);

        Assert.True(
            report.RootElement
                .GetProperty("success")
                .GetBoolean());

        Assert.Contains(
            report.RootElement
                .GetProperty("diagnostics")
                .EnumerateArray(),
            static diagnostic =>
                diagnostic.GetProperty("code")
                    .GetString() ==
                    CompilerDiagnosticCodes.UnreachableNeuron &&
                diagnostic.GetProperty("severity")
                    .GetString() == "Warning");
    }

    [Fact]
    public void M8E_FailedCompileDoesNotOverwriteExistingArtifact()
    {
        WriteSource(
            "invalid.ganglion",
            """
            ganglion 1;
            module Invalid {
                input pulse ;
            }
            """);

        var output = Path.Combine(
            root,
            "existing.gngc");

        var sentinel =
            Encoding.UTF8.GetBytes(
                "sentinel-artifact");

        File.WriteAllBytes(
            output,
            sentinel);

        var run = Run(
            "compile",
            "invalid.ganglion",
            "--output",
            "existing.gngc");

        Assert.Equal(1, run.ExitCode);
        Assert.Equal(
            sentinel,
            File.ReadAllBytes(output));
    }

    [Fact]
    public void M8F_RepeatedCompileProducesByteIdenticalArtifacts()
    {
        WriteSource(
            "repeat.ganglion",
            CleanProgram("Repeat"));

        Assert.Equal(
            0,
            Run(
                "compile",
                "repeat.ganglion",
                "--output",
                "a.gngc").ExitCode);

        Assert.Equal(
            0,
            Run(
                "compile",
                "repeat.ganglion",
                "--output",
                "b.gngc").ExitCode);

        Assert.Equal(
            File.ReadAllBytes(
                Path.Combine(root, "a.gngc")),
            File.ReadAllBytes(
                Path.Combine(root, "b.gngc")));
    }

    [Fact]
    public void M8G_JsonVerificationOutputIsStable()
    {
        WriteSource(
            "stable.ganglion",
            CleanProgram("Stable"));

        var first = Run(
            "verify",
            "stable.ganglion",
            "--format",
            "json");

        var second = Run(
            "verify",
            "stable.ganglion",
            "--format",
            "json");

        Assert.Equal(0, first.ExitCode);
        Assert.Equal(first.Stdout, second.Stdout);

        using var report =
            JsonDocument.Parse(
                first.Stdout);

        Assert.Equal(
            1,
            report.RootElement
                .GetProperty("schemaVersion")
                .GetInt32());
    }

    [Fact]
    public void M8H_InvalidUtf8ReturnsIoFailure()
    {
        File.WriteAllBytes(
            Path.Combine(
                root,
                "bad.ganglion"),
            [0xff, 0xfe, 0xff]);

        var run = Run(
            "compile",
            "bad.ganglion",
            "--output",
            "bad.gngc");

        Assert.Equal(3, run.ExitCode);
        Assert.False(
            File.Exists(
                Path.Combine(
                    root,
                    "bad.gngc")));
    }

    [Fact]
    public void M8I_UsageAndInputFailuresHaveStableExitCodes()
    {
        Assert.Equal(
            2,
            Run("unknown").ExitCode);

        WriteSource(
            "valid.ganglion",
            CleanProgram("Valid"));

        Assert.Equal(
            2,
            Run(
                "compile",
                "valid.ganglion").ExitCode);

        Directory.CreateDirectory(
            Path.Combine(root, "empty"));

        Assert.Equal(
            2,
            Run(
                "verify",
                "empty").ExitCode);

        Assert.Equal(
            3,
            Run(
                "verify",
                "missing.ganglion").ExitCode);

        Assert.Equal(
            3,
            Run(
                "compile",
                "valid.ganglion",
                "--output",
                "missing/out.gngc").ExitCode);
    }

    [Fact]
    public void M8J_VersionReportsCompatibilityMatrix()
    {
        var run = Run("version");

        Assert.Equal(0, run.ExitCode);
        Assert.Contains(
            $"Ganglion CLI {GanglionCli.ToolVersion}",
            run.Stdout,
            StringComparison.Ordinal);
        Assert.Contains(
            "Compiler 1.2.0",
            run.Stdout,
            StringComparison.Ordinal);
        Assert.Contains(
            "RuntimeSemantic 0.4",
            run.Stdout,
            StringComparison.Ordinal);
        Assert.Contains(
            "ArtifactSchema 2",
            run.Stdout,
            StringComparison.Ordinal);
        Assert.Contains(
            "AuthoringLanguage 1",
            run.Stdout,
            StringComparison.Ordinal);
        Assert.Contains(
            "StandardLibrary 1",
            run.Stdout,
            StringComparison.Ordinal);
    }

    [Fact]
    public void M8K_ConsoleFormatDoesNotAffectArtifact()
    {
        WriteSource(
            "format.ganglion",
            CleanProgram("Format"));

        Assert.Equal(
            0,
            Run(
                "compile",
                "format.ganglion",
                "--output",
                "text.gngc",
                "--format",
                "text").ExitCode);

        Assert.Equal(
            0,
            Run(
                "compile",
                "format.ganglion",
                "--output",
                "json.gngc",
                "--format",
                "json").ExitCode);

        Assert.Equal(
            File.ReadAllBytes(
                Path.Combine(
                    root,
                    "text.gngc")),
            File.ReadAllBytes(
                Path.Combine(
                    root,
                    "json.gngc")));
    }

    private CliRun Run(
        params string[] args)
    {
        using var stdout =
            new StringWriter();
        using var stderr =
            new StringWriter();

        var exitCode = GanglionCli.Run(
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
        var path = Path.Combine(
            root,
            relativePath);

        var parent =
            Path.GetDirectoryName(path);

        if (!string.IsNullOrEmpty(parent))
        {
            Directory.CreateDirectory(parent);
        }

        File.WriteAllText(
            path,
            content,
            new UTF8Encoding(false));
    }

    private static string CleanProgram(
        string moduleName) =>
        $$"""
        ganglion 1;
        module {{moduleName}} {
            input pulse Input;
            neuron Output accumulator threshold 1.0;
            connect input_output:
                Input -> Output
                weight 1.0
                delay 0ms;
        }
        """;

    private sealed record CliRun(
        int ExitCode,
        string Stdout,
        string Stderr);
}
