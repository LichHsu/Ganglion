using Ganglion.Compiler;
using Ganglion.Core;

namespace Ganglion.Deployment;

public static class DeploymentValidationCodes
{
    public const string InvalidArtifact = "GNG6001";
    public const string NonCanonicalArtifact = "GNG6002";
    public const string RuntimeSemanticIncompatible = "GNG6003";
    public const string AuthoringLanguageIncompatible = "GNG6004";
    public const string StandardLibraryIncompatible = "GNG6005";
    public const string InvalidManifest = "GNG6006";
    public const string NonCanonicalManifest = "GNG6007";
    public const string ManifestMismatch = "GNG6008";
}

public readonly record struct ArtifactFileDigest(string Value)
{
    public override string ToString() => Value;
}

public sealed record DeploymentValidationFinding(
    string Code,
    string Message);

public sealed record DeploymentManifest(
    int SchemaVersion,
    ArtifactFileDigest ArtifactFileDigest,
    ArtifactVersion ArtifactVersion,
    NetworkVersion NetworkVersion,
    int CompiledArtifactSchemaVersion,
    string CompilerVersion,
    string RuntimeSemanticVersion,
    string AuthoringLanguageVersion,
    string StandardLibraryVersion);

public sealed record ArtifactInspectionResult(
    IReadOnlyList<DeploymentValidationFinding> Findings,
    CompiledGanglionArtifact? Artifact,
    ArtifactFileDigest ArtifactFileDigest,
    DeploymentManifest? Manifest = null)
{
    public bool IsValid => Findings.Count == 0;
}
