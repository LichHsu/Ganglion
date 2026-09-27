using Ganglion.Compiler;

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

    private static EquipmentProjection? FreezeEquipmentProjection(
        EquipmentProjection? projection)
    {
        if (projection is null)
        {
            return null;
        }

        return new EquipmentProjection(
            Array.AsReadOnly(
                projection.Roles
                    .Select(static role =>
                        new EquipmentRoleProjection(
                            role.RoleId,
                            Array.AsReadOnly(
                                role.OwnedSubjects.ToArray())))
                    .ToArray()),
            Array.AsReadOnly(
                projection.Observations.ToArray()),
            Array.AsReadOnly(
                projection.Conditions.ToArray()),
            Array.AsReadOnly(
                projection.Operations
                    .Select(static operation =>
                        new EquipmentOperationProjection(
                            operation.OperationId,
                            operation.InvocationBindingId,
                            operation.InvocationSourceNeuronId,
                            operation.ActionSourceNeuronId,
                            Array.AsReadOnly(
                                operation.ActionBindingIds.ToArray())))
                    .ToArray()),
            projection.Procedures is null
                ? null
                : Array.AsReadOnly(
                    projection.Procedures
                        .Select(static procedure =>
                            new ProcedureProjection(
                                procedure.ProcedureId,
                                Array.AsReadOnly(
                                    procedure.Steps.ToArray())))
                        .ToArray()));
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
            FreezeEquipmentProjection(
                artifact.EquipmentProjection),
            artifact.ProcedureDefinitions,
            inspection.Manifest);
    }
}
