using Ganglion.Deployment;

namespace Ganglion.Hosting;

public static class RuntimeArtifactLoader
{
    public static ValidatedRuntimeArtifact Load(
        ReadOnlySpan<byte> artifactBytes)
    {
        var inspection =
            DeploymentArtifactInspector.Inspect(
                artifactBytes);

        return FromInspection(inspection);
    }

    public static ValidatedRuntimeArtifact Load(
        ReadOnlySpan<byte> artifactBytes,
        ReadOnlySpan<byte> manifestBytes)
    {
        var inspection =
            DeploymentArtifactInspector.ValidateWithManifest(
                artifactBytes,
                manifestBytes);

        return FromInspection(inspection);
    }

    private static ValidatedRuntimeArtifact FromInspection(
        ArtifactInspectionResult inspection)
    {
        ArgumentNullException.ThrowIfNull(inspection);

        if (!inspection.IsValid ||
            inspection.Artifact is not { } artifact)
        {
            throw new RuntimeArtifactValidationException(
                inspection.Findings);
        }

        return new ValidatedRuntimeArtifact(
            inspection.ArtifactFileDigest,
            artifact.ArtifactVersion.Value,
            artifact.SchemaVersion,
            artifact.Network,
            artifact.ActionBindings,
            artifact.EquipmentDefinition,
            artifact.EquipmentDefinitionVersion,
            artifact.EquipmentProjection,
            inspection.Manifest);
    }
}
