using System.Reflection;
using System.Text;
using System.Text.Json;
using Ganglion.Cli;
using Ganglion.Compiler;
using Ganglion.Core;
using Ganglion.Deployment;
using Ganglion.Authoring;

namespace Ganglion.Runtime.Tests;

public sealed class DeploymentIntegrityTests : IDisposable
{
    private readonly string root;

    public DeploymentIntegrityTests()
    {
        root = Path.Combine(
            Path.GetTempPath(),
            "ganglion-m9-tests",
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
    public void M9A_CanonicalArtifactValidatesWithIdentityMetadata()
    {
        var bytes = CompileArtifactBytes(
            CleanProgram("Valid"));

        var result =
            DeploymentArtifactInspector.Inspect(
                bytes);

        Assert.True(result.IsValid);
        Assert.Empty(result.Findings);
        Assert.NotNull(result.Artifact);

        Assert.StartsWith(
            "sha256:",
            result.ArtifactFileDigest.Value,
            StringComparison.Ordinal);

        Assert.Equal(
            result.Artifact!.ArtifactVersion,
            CanonicalArtifactSerializer.Deserialize(
                Encoding.UTF8.GetString(bytes))
                .ArtifactVersion);

        Assert.Equal(
            GanglionCompiler.SupportedRuntimeSemanticVersion,
            result.Artifact.RuntimeSemanticVersion);
    }

    [Fact]
    public void M9B_EmbeddedHashCorruptionIsRejected()
    {
        var text = Encoding.UTF8.GetString(
            CompileArtifactBytes(
                CleanProgram("Corrupt")));

        var corrupted = text.Replace(
            "\"threshold\":\"1\"",
            "\"threshold\":\"2\"",
            StringComparison.Ordinal);

        Assert.NotEqual(text, corrupted);

        var result =
            DeploymentArtifactInspector.Inspect(
                Encoding.UTF8.GetBytes(
                    corrupted));

        Assert.False(result.IsValid);
        Assert.Null(result.Artifact);
        Assert.Contains(
            result.Findings,
            static finding =>
                finding.Code ==
                DeploymentValidationCodes.InvalidArtifact);
    }

    [Fact]
    public void M9C_NonCanonicalArtifactJsonIsRejectedSeparately()
    {
        var bytes =
            CompileArtifactBytes(
                CleanProgram("Canonical"));

        var nonCanonical =
            bytes.Concat(
                Encoding.UTF8.GetBytes(" \n"))
                .ToArray();

        var result =
            DeploymentArtifactInspector.Inspect(
                nonCanonical);

        Assert.False(result.IsValid);
        Assert.NotNull(result.Artifact);
        Assert.Contains(
            result.Findings,
            static finding =>
                finding.Code ==
                DeploymentValidationCodes.NonCanonicalArtifact);
        Assert.DoesNotContain(
            result.Findings,
            static finding =>
                finding.Code ==
                DeploymentValidationCodes.InvalidArtifact);
    }

    [Fact]
    public void M9D_ContentValidUnsupportedRuntimeIsInspectableButIncompatible()
    {
        var current =
            CompileArtifact(
                CleanProgram("Compatibility"));

        var unsupported =
            RehashForRuntime(
                current,
                "9.9");

        var bytes = Encoding.UTF8.GetBytes(
            CanonicalArtifactSerializer.Serialize(
                unsupported));

        var result =
            DeploymentArtifactInspector.Inspect(
                bytes);

        Assert.False(result.IsValid);
        Assert.NotNull(result.Artifact);
        Assert.Equal(
            "9.9",
            result.Artifact!.RuntimeSemanticVersion);
        Assert.Contains(
            result.Findings,
            static finding =>
                finding.Code ==
                DeploymentValidationCodes.RuntimeSemanticIncompatible);
        Assert.DoesNotContain(
            result.Findings,
            static finding =>
                finding.Code ==
                DeploymentValidationCodes.InvalidArtifact);
    }

    [Fact]
    public void M9E_ExactByteDigestIsDeterministicAndByteSensitive()
    {
        var bytes =
            CompileArtifactBytes(
                CleanProgram("Digest"));

        var first =
            DeploymentArtifactInspector.ComputeDigest(
                bytes);
        var second =
            DeploymentArtifactInspector.ComputeDigest(
                bytes);

        Assert.Equal(first, second);
        Assert.Matches(
            "^sha256:[0-9a-f]{64}$",
            first.Value);

        var changed =
            bytes.ToArray();
        changed[^1] ^= 0x01;

        Assert.NotEqual(
            first,
            DeploymentArtifactInspector.ComputeDigest(
                changed));
    }

    [Fact]
    public void M9F_ManifestGenerationIsDeterministic()
    {
        var bytes =
            CompileArtifactBytes(
                CleanProgram("Manifest"));

        var inspection =
            DeploymentArtifactInspector.Inspect(
                bytes);

        var left =
            DeploymentManifestSerializer.Serialize(
                DeploymentArtifactInspector.CreateManifest(
                    inspection));
        var right =
            DeploymentManifestSerializer.Serialize(
                DeploymentArtifactInspector.CreateManifest(
                    inspection));

        Assert.Equal(left, right);

        var manifest =
            DeploymentManifestSerializer.Deserialize(
                left);

        Assert.Equal(
            inspection.ArtifactFileDigest,
            manifest.ArtifactFileDigest);
        Assert.Equal(
            inspection.Artifact!.ArtifactVersion,
            manifest.ArtifactVersion);
        Assert.Equal(
            inspection.Artifact.Network.Version,
            manifest.NetworkVersion);
    }

    [Fact]
    public void M9G_ManifestRoundTripIsByteIdentical()
    {
        var inspection =
            DeploymentArtifactInspector.Inspect(
                CompileArtifactBytes(
                    CleanProgram("RoundTrip")));

        var json =
            DeploymentManifestSerializer.Serialize(
                DeploymentArtifactInspector.CreateManifest(
                    inspection));

        var restored =
            DeploymentManifestSerializer.Deserialize(
                json);

        Assert.Equal(
            json,
            DeploymentManifestSerializer.Serialize(
                restored));
    }

    [Fact]
    public void M9H_ManifestFromDifferentArtifactIsRejected()
    {
        var firstBytes =
            CompileArtifactBytes(
                CleanProgram("First"));
        var secondBytes =
            CompileArtifactBytes(
                CleanProgram("Second"));

        var secondManifest =
            DeploymentManifestSerializer.Serialize(
                DeploymentArtifactInspector.CreateManifest(
                    DeploymentArtifactInspector.Inspect(
                        secondBytes)));

        var result =
            DeploymentArtifactInspector.ValidateWithManifest(
                firstBytes,
                Encoding.UTF8.GetBytes(
                    secondManifest));

        Assert.False(result.IsValid);
        Assert.Contains(
            result.Findings,
            static finding =>
                finding.Code ==
                DeploymentValidationCodes.ManifestMismatch);
    }

    [Fact]
    public void M9I_NonCanonicalManifestIsRejected()
    {
        var bytes =
            CompileArtifactBytes(
                CleanProgram("ManifestCanonical"));

        var manifest =
            DeploymentManifestSerializer.Serialize(
                DeploymentArtifactInspector.CreateManifest(
                    DeploymentArtifactInspector.Inspect(
                        bytes)));

        var result =
            DeploymentArtifactInspector.ValidateWithManifest(
                bytes,
                Encoding.UTF8.GetBytes(
                    manifest + "\n"));

        Assert.False(result.IsValid);
        Assert.Contains(
            result.Findings,
            static finding =>
                finding.Code ==
                DeploymentValidationCodes.NonCanonicalManifest);
    }

    [Fact]
    public void M9J_FailedManifestCommandDoesNotOverwriteExistingFile()
    {
        var artifactPath =
            Path.Combine(
                root,
                "invalid.gngc");

        File.WriteAllText(
            artifactPath,
            "{\"invalid\":true}",
            new UTF8Encoding(false));

        var manifestPath =
            Path.Combine(
                root,
                "existing.gngm");

        var sentinel =
            Encoding.UTF8.GetBytes(
                "sentinel-manifest");

        File.WriteAllBytes(
            manifestPath,
            sentinel);

        var run = RunCli(
            "manifest",
            "invalid.gngc",
            "--output",
            "existing.gngm");

        Assert.Equal(1, run.ExitCode);
        Assert.Equal(
            sentinel,
            File.ReadAllBytes(
                manifestPath));
    }

    [Fact]
    public void M9K_CliInspectAndValidateJsonAreDeterministicAndPathFree()
    {
        var artifactBytes =
            CompileArtifactBytes(
                CleanProgram("CliStable"));

        File.WriteAllBytes(
            Path.Combine(
                root,
                "stable.gngc"),
            artifactBytes);

        var manifest = RunCli(
            "manifest",
            "stable.gngc",
            "--output",
            "stable.gngm",
            "--format",
            "json");

        Assert.Equal(
            0,
            manifest.ExitCode);

        var inspect1 = RunCli(
            "inspect",
            "stable.gngc",
            "--format",
            "json");
        var inspect2 = RunCli(
            "inspect",
            "stable.gngc",
            "--format",
            "json");

        Assert.Equal(0, inspect1.ExitCode);
        Assert.Equal(
            inspect1.Stdout,
            inspect2.Stdout);

        var validate1 = RunCli(
            "validate",
            "stable.gngc",
            "--manifest",
            "stable.gngm",
            "--format",
            "json");
        var validate2 = RunCli(
            "validate",
            "stable.gngc",
            "--manifest",
            "stable.gngm",
            "--format",
            "json");

        Assert.Equal(0, validate1.ExitCode);
        Assert.Equal(
            validate1.Stdout,
            validate2.Stdout);

        foreach (var output in new[]
                 {
                     inspect1.Stdout,
                     validate1.Stdout,
                 })
        {
            Assert.DoesNotContain(
                root.Replace('\\', '/'),
                output,
                StringComparison.Ordinal);
            Assert.DoesNotContain(
                "timestamp",
                output,
                StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(
                "machine",
                output,
                StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(
                "process",
                output,
                StringComparison.OrdinalIgnoreCase);
        }

        using var json =
            JsonDocument.Parse(
                validate1.Stdout);

        Assert.True(
            json.RootElement
                .GetProperty("success")
                .GetBoolean());
    }

    [Fact]
    public void M9L_VersionReportsCli11WithoutChangingCompatibilityBaseline()
    {
        var run =
            RunCli("version");

        Assert.Equal(0, run.ExitCode);
        Assert.Contains(
            "Ganglion CLI 1.1.0",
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
        Assert.Contains(
            "DeploymentManifestSchema 1",
            run.Stdout,
            StringComparison.Ordinal);
    }

    [Fact]
    public void BomArtifactAndManifestAreClassifiedAsNonCanonical()
    {
        var artifactBytes =
            CompileArtifactBytes(
                CleanProgram("Bom"));

        var artifactWithBom =
            new byte[] { 0xef, 0xbb, 0xbf }
                .Concat(artifactBytes)
                .ToArray();

        var artifactResult =
            DeploymentArtifactInspector.Inspect(
                artifactWithBom);

        Assert.NotNull(
            artifactResult.Artifact);
        Assert.Contains(
            artifactResult.Findings,
            static finding =>
                finding.Code ==
                DeploymentValidationCodes.NonCanonicalArtifact);

        var manifest =
            DeploymentManifestSerializer.Serialize(
                DeploymentArtifactInspector.CreateManifest(
                    DeploymentArtifactInspector.Inspect(
                        artifactBytes)));

        var manifestWithBom =
            new byte[] { 0xef, 0xbb, 0xbf }
                .Concat(
                    Encoding.UTF8.GetBytes(
                        manifest))
                .ToArray();

        var manifestResult =
            DeploymentArtifactInspector.ValidateWithManifest(
                artifactBytes,
                manifestWithBom);

        Assert.Contains(
            manifestResult.Findings,
            static finding =>
                finding.Code ==
                DeploymentValidationCodes.NonCanonicalManifest);
    }

    private static byte[] CompileArtifactBytes(
        string source) =>
        Encoding.UTF8.GetBytes(
            CanonicalArtifactSerializer.Serialize(
                CompileArtifact(source)));

    private static CompiledGanglionArtifact CompileArtifact(
        string source)
    {
        var result =
            GanglionCompiler.Compile(
                new GanglionCompilation(
                    [
                        new SourceText(
                            "m9.ganglion",
                            source),
                    ]));

        Assert.True(
            result.Success,
            string.Join(
                Environment.NewLine,
                result.Diagnostics.Select(
                    static diagnostic =>
                        $"{diagnostic.Code}: {diagnostic.Message}")));

        return Assert.IsType<CompiledGanglionArtifact>(
            result.Artifact);
    }

    private static CompiledGanglionArtifact RehashForRuntime(
        CompiledGanglionArtifact artifact,
        string runtimeSemanticVersion)
    {
        var hashingType =
            typeof(GanglionCompiler)
                .Assembly
                .GetType(
                    "Ganglion.Compiler.CanonicalHashing",
                    throwOnError: true)!;

        var computeNetwork =
            hashingType.GetMethod(
                "ComputeNetworkVersion",
                BindingFlags.Public |
                BindingFlags.NonPublic |
                BindingFlags.Static)!;

        var networkVersion =
            (NetworkVersion)computeNetwork.Invoke(
                null,
                [
                    artifact.Network.Neurons,
                    artifact.Network.Synapses,
                    runtimeSemanticVersion,
                ])!;

        var network =
            new NetworkDefinition(
                networkVersion,
                artifact.Network.Neurons,
                artifact.Network.Synapses);

        var computeArtifact =
            hashingType.GetMethod(
                "ComputeArtifactVersion",
                BindingFlags.Public |
                BindingFlags.NonPublic |
                BindingFlags.Static)!;

        var artifactVersion =
            (ArtifactVersion)computeArtifact.Invoke(
                null,
                [
                    artifact.AuthoringLanguageVersion,
                    artifact.CompilerVersion,
                    artifact.StandardLibraryVersion,
                    runtimeSemanticVersion,
                    network,
                    artifact.SensoryBindings,
                    artifact.ActionBindings,
                ])!;

        return artifact with
        {
            RuntimeSemanticVersion =
                runtimeSemanticVersion,
            Network = network,
            ArtifactVersion =
                artifactVersion,
        };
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

    private CliRun RunCli(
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

    private sealed record CliRun(
        int ExitCode,
        string Stdout,
        string Stderr);
}
