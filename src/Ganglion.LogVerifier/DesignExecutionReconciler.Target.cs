using Ganglion.Analysis;
using Ganglion.Compiler;
using Ganglion.Deployment;

namespace Ganglion.LogVerifier;

public static partial class DesignExecutionReconciler
{
    private static EquipmentProjection RequireEquipmentProjection(
        AnalysisPatternArtifact pattern)
    {
        ArgumentNullException.ThrowIfNull(
            pattern);

        var embeddedBytes =
            AnalysisPatternArtifactSerializer
                .DecodeEmbeddedArtifact(
                    pattern);

        var inspection =
            DeploymentArtifactInspector.Inspect(
                embeddedBytes);

        if (!inspection.IsValid ||
            inspection.Artifact?.EquipmentProjection is not
                { } projection)
        {
            throw new InvalidOperationException(
                "M27 Project target must contain a valid canonical Equipment projection.");
        }

        return projection;
    }
}
