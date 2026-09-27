using System.Security.Cryptography;
using System.Text;
using Ganglion.Compiler;

namespace Ganglion.Deployment;

public static class DeploymentArtifactInspector
{
    private static readonly UTF8Encoding StrictUtf8 =
        new(
            encoderShouldEmitUTF8Identifier: false,
            throwOnInvalidBytes: true);

    public static ArtifactInspectionResult Inspect(
        ReadOnlySpan<byte> artifactBytes)
    {
        var bytes = artifactBytes.ToArray();
        var digest = ComputeDigest(bytes);
        var findings =
            new List<DeploymentValidationFinding>();

        string json;

        try
        {
            json = StrictUtf8.GetString(bytes);
            if (json.Length > 0 &&
                json[0] == '﻿')
            {
                json = json[1..];
            }
        }
        catch (DecoderFallbackException)
        {
            findings.Add(Finding(
                DeploymentValidationCodes.InvalidArtifact,
                "Artifact is not valid UTF-8."));

            return Result(
                findings,
                null,
                digest);
        }

        CompiledGanglionArtifact artifact;

        try
        {
            artifact =
                CanonicalArtifactSerializer.Deserialize(
                    json);
        }
        catch (Exception exception)
            when (exception is
                InvalidOperationException or
                ArgumentException or
                FormatException or
                OverflowException or
                KeyNotFoundException or
                System.Text.Json.JsonException)
        {
            findings.Add(Finding(
                DeploymentValidationCodes.InvalidArtifact,
                "Artifact schema, structure, or embedded content hashes are invalid."));

            return Result(
                findings,
                null,
                digest);
        }

        var canonicalBytes =
            StrictUtf8.GetBytes(
                CanonicalArtifactSerializer.Serialize(
                    artifact));

        if (!bytes.AsSpan().SequenceEqual(
                canonicalBytes))
        {
            findings.Add(Finding(
                DeploymentValidationCodes.NonCanonicalArtifact,
                "Artifact bytes are not the canonical compiled-artifact serialization."));
        }

        ValidateCompatibility(
            artifact,
            findings);

        return Result(
            findings,
            artifact,
            digest);
    }

    public static DeploymentManifest CreateManifest(
        ArtifactInspectionResult inspection)
    {
        ArgumentNullException.ThrowIfNull(inspection);

        if (!inspection.IsValid ||
            inspection.Artifact is not { } artifact)
        {
            throw new InvalidOperationException(
                "A deployment manifest can only be created from a valid compatible canonical artifact.");
        }

        return new DeploymentManifest(
            DeploymentManifestSerializer.SchemaVersion,
            inspection.ArtifactFileDigest,
            artifact.ArtifactVersion,
            artifact.Network.Version,
            artifact.SchemaVersion,
            artifact.CompilerVersion,
            artifact.RuntimeSemanticVersion,
            artifact.AuthoringLanguageVersion,
            artifact.StandardLibraryVersion);
    }

    public static ArtifactInspectionResult ValidateWithManifest(
        ReadOnlySpan<byte> artifactBytes,
        ReadOnlySpan<byte> manifestBytes)
    {
        var artifactResult =
            Inspect(artifactBytes);

        var findings =
            artifactResult.Findings.ToList();

        DeploymentManifest? manifest = null;
        string manifestJson;

        try
        {
            manifestJson =
                StrictUtf8.GetString(
                    manifestBytes);
            if (manifestJson.Length > 0 &&
                manifestJson[0] == '﻿')
            {
                manifestJson = manifestJson[1..];
            }
        }
        catch (DecoderFallbackException)
        {
            findings.Add(Finding(
                DeploymentValidationCodes.InvalidManifest,
                "Deployment manifest is not valid UTF-8."));

            return Result(
                findings,
                artifactResult.Artifact,
                artifactResult.ArtifactFileDigest,
                null);
        }

        try
        {
            manifest =
                DeploymentManifestSerializer.Deserialize(
                    manifestJson);
        }
        catch (Exception exception)
            when (exception is
                InvalidOperationException or
                ArgumentException or
                FormatException or
                OverflowException or
                KeyNotFoundException or
                System.Text.Json.JsonException)
        {
            findings.Add(Finding(
                DeploymentValidationCodes.InvalidManifest,
                "Deployment manifest schema or structure is invalid."));

            return Result(
                findings,
                artifactResult.Artifact,
                artifactResult.ArtifactFileDigest,
                null);
        }

        var canonicalManifestBytes =
            StrictUtf8.GetBytes(
                DeploymentManifestSerializer.Serialize(
                    manifest));

        if (!manifestBytes.SequenceEqual(
                canonicalManifestBytes))
        {
            findings.Add(Finding(
                DeploymentValidationCodes.NonCanonicalManifest,
                "Deployment manifest bytes are not canonical."));
        }

        if (artifactResult.Artifact is { } artifact)
        {
            CompareManifest(
                artifactResult.ArtifactFileDigest,
                artifact,
                manifest,
                findings);
        }

        return Result(
            findings,
            artifactResult.Artifact,
            artifactResult.ArtifactFileDigest,
            manifest);
    }

    public static ArtifactFileDigest ComputeDigest(
        ReadOnlySpan<byte> bytes)
    {
        var hash =
            SHA256.HashData(bytes);

        return new ArtifactFileDigest(
            $"sha256:{Convert.ToHexString(hash).ToLowerInvariant()}");
    }

    private static void ValidateCompatibility(
        CompiledGanglionArtifact artifact,
        ICollection<DeploymentValidationFinding> findings)
    {
        if (!string.Equals(
                artifact.RuntimeSemanticVersion,
                GanglionCompiler.SupportedRuntimeSemanticVersion,
                StringComparison.Ordinal))
        {
            findings.Add(Finding(
                DeploymentValidationCodes.RuntimeSemanticIncompatible,
                $"Runtime semantic version '{artifact.RuntimeSemanticVersion}' is not supported; expected '{GanglionCompiler.SupportedRuntimeSemanticVersion}'."));
        }

        var expectedAuthoringLanguageVersion =
            artifact.SchemaVersion is
                (CanonicalArtifactSerializer.EquipmentSchemaVersion or
                 CanonicalArtifactSerializer.ProcedureSchemaVersion)
                ? GanglionCompiler.EquipmentAuthoringLanguageVersion
                : GanglionCompiler.AuthoringLanguageVersion;

        if (!string.Equals(
                artifact.AuthoringLanguageVersion,
                expectedAuthoringLanguageVersion,
                StringComparison.Ordinal))
        {
            findings.Add(Finding(
                DeploymentValidationCodes.AuthoringLanguageIncompatible,
                $"Authoring language version '{artifact.AuthoringLanguageVersion}' is not supported for compiled artifact schema '{artifact.SchemaVersion}'; expected '{expectedAuthoringLanguageVersion}'."));
        }

        if (!string.Equals(
                artifact.StandardLibraryVersion,
                GanglionCompiler.StandardLibraryVersion,
                StringComparison.Ordinal))
        {
            findings.Add(Finding(
                DeploymentValidationCodes.StandardLibraryIncompatible,
                $"Standard-library version '{artifact.StandardLibraryVersion}' is not supported; expected '{GanglionCompiler.StandardLibraryVersion}'."));
        }
    }

    private static void CompareManifest(
        ArtifactFileDigest fileDigest,
        CompiledGanglionArtifact artifact,
        DeploymentManifest manifest,
        ICollection<DeploymentValidationFinding> findings)
    {
        Compare(
            "artifactFileDigest",
            manifest.ArtifactFileDigest.Value,
            fileDigest.Value,
            findings);

        Compare(
            "artifactVersion",
            manifest.ArtifactVersion.Value,
            artifact.ArtifactVersion.Value,
            findings);

        Compare(
            "networkVersion",
            manifest.NetworkVersion.Value,
            artifact.Network.Version.Value,
            findings);

        Compare(
            "compiledArtifactSchemaVersion",
            manifest.CompiledArtifactSchemaVersion.ToString(
                System.Globalization.CultureInfo.InvariantCulture),
            artifact.SchemaVersion.ToString(
                System.Globalization.CultureInfo.InvariantCulture),
            findings);

        Compare(
            "compilerVersion",
            manifest.CompilerVersion,
            artifact.CompilerVersion,
            findings);

        Compare(
            "runtimeSemanticVersion",
            manifest.RuntimeSemanticVersion,
            artifact.RuntimeSemanticVersion,
            findings);

        Compare(
            "authoringLanguageVersion",
            manifest.AuthoringLanguageVersion,
            artifact.AuthoringLanguageVersion,
            findings);

        Compare(
            "standardLibraryVersion",
            manifest.StandardLibraryVersion,
            artifact.StandardLibraryVersion,
            findings);
    }

    private static void Compare(
        string field,
        string actual,
        string expected,
        ICollection<DeploymentValidationFinding> findings)
    {
        if (string.Equals(
                actual,
                expected,
                StringComparison.Ordinal))
        {
            return;
        }

        findings.Add(Finding(
            DeploymentValidationCodes.ManifestMismatch,
            $"Manifest field '{field}' does not match the artifact."));
    }

    private static DeploymentValidationFinding Finding(
        string code,
        string message) =>
        new(code, message);

    private static ArtifactInspectionResult Result(
        IEnumerable<DeploymentValidationFinding> findings,
        CompiledGanglionArtifact? artifact,
        ArtifactFileDigest digest,
        DeploymentManifest? manifest = null) =>
        new(
            findings
                .OrderBy(
                    static finding => finding.Code,
                    StringComparer.Ordinal)
                .ThenBy(
                    static finding => finding.Message,
                    StringComparer.Ordinal)
                .ToArray(),
            artifact,
            digest,
            manifest);
}
