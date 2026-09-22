using System.Text;
using System.Text.Json;
using Ganglion.Authoring;
using Ganglion.Cli;
using Ganglion.Compiler;

namespace Ganglion.Runtime.Tests;

public sealed class M22CliRoutingTests : IDisposable
{
    private readonly string root;

    public M22CliRoutingTests()
    {
        root =
            Path.Combine(
                Path.GetTempPath(),
                "ganglion-m22-cli-routing",
                Guid.NewGuid().ToString("N"));

        Directory.CreateDirectory(
            root);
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

    [Fact]
    public void M22D_CliCompileRoutesAuthoringV2ToSchema3()
    {
        WriteSource(
            "equipment.ganglion",
            EquipmentSource);

        var run =
            Run(
                "compile",
                "equipment.ganglion",
                "--output",
                "equipment.gngc",
                "--format",
                "json");

        Assert.Equal(
            0,
            run.ExitCode);

        var artifact =
            CanonicalArtifactSerializer.Deserialize(
                File.ReadAllText(
                    Path.Combine(
                        root,
                        "equipment.gngc")));

        Assert.Equal(
            CanonicalArtifactSerializer.EquipmentSchemaVersion,
            artifact.SchemaVersion);
        Assert.Equal(
            GanglionCompiler.EquipmentAuthoringLanguageVersion,
            artifact.AuthoringLanguageVersion);
        Assert.Equal(
            GanglionCompiler.EquipmentCompilerVersion,
            artifact.CompilerVersion);
        Assert.NotNull(
            artifact.EquipmentDefinition);
        Assert.NotNull(
            artifact.EquipmentProjection);

        using var report =
            JsonDocument.Parse(
                run.Stdout);

        Assert.Equal(
            GanglionCompiler.EquipmentCompilerVersion,
            report.RootElement
                .GetProperty(
                    "compilerVersion")
                .GetString());
    }

    [Fact]
    public void M22D_CliVerifyAcceptsAuthoringV2()
    {
        WriteSource(
            "equipment.ganglion",
            EquipmentSource);

        var run =
            Run(
                "verify",
                "equipment.ganglion",
                "--format",
                "json");

        Assert.Equal(
            0,
            run.ExitCode);

        using var report =
            JsonDocument.Parse(
                run.Stdout);

        Assert.True(
            report.RootElement
                .GetProperty(
                    "success")
                .GetBoolean());
        Assert.Equal(
            GanglionCompiler.EquipmentCompilerVersion,
            report.RootElement
                .GetProperty(
                    "compilerVersion")
                .GetString());
        Assert.True(
            report.RootElement
                .TryGetProperty(
                    "artifactVersion",
                    out _));
    }

    [Fact]
    public void M22E_RoutedV1PreservesLegacyArtifactBytes()
    {
        var compilation =
            new GanglionCompilation(
                [
                    new SourceText(
                        "legacy.ganglion",
                        LegacySource),
                ]);

        var legacy =
            GanglionCompiler.Compile(
                compilation);

        var routed =
            GanglionCompiler.CompileByAuthoringVersion(
                compilation);

        Assert.True(
            legacy.Success);
        Assert.True(
            routed.Success);
        Assert.Equal(
            CanonicalArtifactSerializer.Serialize(
                legacy.Artifact!),
            CanonicalArtifactSerializer.Serialize(
                routed.Artifact!));
        Assert.Equal(
            GanglionCompiler.CompilerVersion,
            routed.Artifact!.CompilerVersion);
        Assert.Equal(
            CanonicalArtifactSerializer.SchemaVersion,
            routed.Artifact.SchemaVersion);
    }

    [Fact]
    public void M22F_MixedAuthoringVersionsFailWithoutArtifactOutput()
    {
        WriteSource(
            "legacy.ganglion",
            LegacySource);
        WriteSource(
            "equipment.ganglion",
            EquipmentSource);

        var run =
            Run(
                "compile",
                "equipment.ganglion",
                "legacy.ganglion",
                "--output",
                "mixed.gngc",
                "--format",
                "json");

        Assert.Equal(
            1,
            run.ExitCode);
        Assert.False(
            File.Exists(
                Path.Combine(
                    root,
                    "mixed.gngc")));

        using var report =
            JsonDocument.Parse(
                run.Stdout);

        Assert.False(
            report.RootElement
                .GetProperty(
                    "success")
                .GetBoolean());

        Assert.Contains(
            report.RootElement
                .GetProperty(
                    "diagnostics")
                .EnumerateArray(),
            static diagnostic =>
                diagnostic
                    .GetProperty(
                        "code")
                    .GetString() ==
                    AuthoringDiagnosticCodes
                        .UnsupportedLanguageVersion &&
                diagnostic
                    .GetProperty(
                        "message")
                    .GetString()!
                    .Contains(
                        "cannot mix",
                        StringComparison.Ordinal));
    }

    [Fact]
    public void M22F_UnsupportedLanguageVersionFailsDeterministically()
    {
        WriteSource(
            "unsupported.ganglion",
            """
            ganglion 3;
            module Unsupported {
            }
            """);

        var first =
            Run(
                "verify",
                "unsupported.ganglion",
                "--format",
                "json");

        var second =
            Run(
                "verify",
                "unsupported.ganglion",
                "--format",
                "json");

        Assert.Equal(
            1,
            first.ExitCode);
        Assert.Equal(
            first.Stdout,
            second.Stdout);

        using var report =
            JsonDocument.Parse(
                first.Stdout);

        Assert.Contains(
            report.RootElement
                .GetProperty(
                    "diagnostics")
                .EnumerateArray(),
            static diagnostic =>
                diagnostic
                    .GetProperty(
                        "code")
                    .GetString() ==
                    AuthoringDiagnosticCodes
                        .UnsupportedLanguageVersion);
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
        File.WriteAllText(
            Path.Combine(
                root,
                relativePath),
            content,
            new UTF8Encoding(false));
    }

    private const string LegacySource =
        """
        ganglion 1;
        module Legacy {
            input pulse Start;
            neuron Ready accumulator threshold 1.0;
            connect start_ready:
                Start -> Ready
                weight 1.0
                delay 0ms;
        }
        """;

    private const string EquipmentSource =
        """
        ganglion 2;
        equipment TransferCell {
            role Axis;
            observation level DoorClosed on Axis;
            condition Ready from DoorClosed;
            operation Move on Axis
                intent "MoveAxis"
                resource "TransferAxis"
                payload "Target=Process"
                priority 0;
        }
        """;

    private sealed record CliRun(
        int ExitCode,
        string Stdout,
        string Stderr);
}
