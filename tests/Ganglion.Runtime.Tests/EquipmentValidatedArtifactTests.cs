using System.Text;
using Ganglion.Authoring;
using Ganglion.Compiler;
using Ganglion.Deployment;
using Ganglion.Equipment;
using Ganglion.Hosting;

namespace Ganglion.Runtime.Tests;

public sealed class EquipmentValidatedArtifactTests
{
    [Fact]
    public void M21P_Schema3ArtifactPassesDeploymentIntegrityAndManifestValidation()
    {
        var artifact =
            CompileEquipment();

        var bytes =
            Encoding.UTF8.GetBytes(
                CanonicalArtifactSerializer.Serialize(
                    artifact));

        var inspection =
            DeploymentArtifactInspector.Inspect(
                bytes);

        Assert.True(
            inspection.IsValid,
            string.Join(
                Environment.NewLine,
                inspection.Findings.Select(static finding =>
                    $"{finding.Code}: {finding.Message}")));

        Assert.Equal(
            CanonicalArtifactSerializer.EquipmentSchemaVersion,
            inspection.Artifact!.SchemaVersion);

        var manifest =
            DeploymentArtifactInspector.CreateManifest(
                inspection);

        Assert.Equal(
            CanonicalArtifactSerializer.EquipmentSchemaVersion,
            manifest.CompiledArtifactSchemaVersion);
        Assert.Equal(
            GanglionCompiler.EquipmentAuthoringLanguageVersion,
            manifest.AuthoringLanguageVersion);

        var manifestBytes =
            Encoding.UTF8.GetBytes(
                DeploymentManifestSerializer.Serialize(
                    manifest));

        var validated =
            DeploymentArtifactInspector.ValidateWithManifest(
                bytes,
                manifestBytes);

        Assert.True(
            validated.IsValid,
            string.Join(
                Environment.NewLine,
                validated.Findings.Select(static finding =>
                    $"{finding.Code}: {finding.Message}")));
    }

    [Fact]
    public void M21M_ValidatedRuntimeArtifactExposesReadOnlyEquipmentMetadata()
    {
        var artifact =
            CompileEquipment();

        var bytes =
            Encoding.UTF8.GetBytes(
                CanonicalArtifactSerializer.Serialize(
                    artifact));

        var loaded =
            RuntimeArtifactLoader.Load(
                bytes);

        Assert.Equal(
            CanonicalArtifactSerializer.EquipmentSchemaVersion,
            loaded.CompiledArtifactSchemaVersion);
        Assert.Equal(
            artifact.EquipmentDefinitionVersion,
            loaded.EquipmentDefinitionVersion);

        var definition =
            Assert.IsType<EquipmentDefinition>(
                loaded.EquipmentDefinition);

        Assert.Equal(
            "TransferCell",
            definition.Name);

        var projection =
            Assert.IsType<EquipmentProjection>(
                loaded.EquipmentProjection);

        var operation =
            Assert.Single(
                projection.Operations);

        Assert.Equal(
            new OperationId(
                "TransferCell::Move"),
            operation.OperationId);
        Assert.Equal(
            "TransferCell::Move::$operation:invoke",
            operation.InvocationBindingId.Value);

        var operations =
            Assert.IsAssignableFrom<IList<EquipmentOperationProjection>>(
                projection.Operations);

        Assert.True(
            operations.IsReadOnly);

        var session =
            new GanglionRuntimeSession(
                loaded);

        Assert.Equal(
            RuntimeSessionState.Active,
            session.State);
        Assert.Equal(
            artifact.Network.Version,
            loaded.NetworkVersion);
    }

    [Fact]
    public void M21Q_LegacyValidatedArtifactExposesNoEquipmentMetadata()
    {
        var result =
            GanglionCompiler.Compile(
                new GanglionCompilation(
                    [
                        new SourceText(
                            "legacy.ganglion",
                            """
                            ganglion 1;
                            module Legacy {
                                input pulse Start;
                            }
                            """),
                    ]));

        var artifact =
            Assert.IsType<CompiledGanglionArtifact>(
                result.Artifact);

        var loaded =
            RuntimeArtifactLoader.Load(
                Encoding.UTF8.GetBytes(
                    CanonicalArtifactSerializer.Serialize(
                        artifact)));

        Assert.Equal(
            CanonicalArtifactSerializer.SchemaVersion,
            loaded.CompiledArtifactSchemaVersion);
        Assert.Null(
            loaded.EquipmentDefinition);
        Assert.Null(
            loaded.EquipmentDefinitionVersion);
        Assert.Null(
            loaded.EquipmentProjection);
    }

    [Fact]
    public void RuntimeAssemblyStillDoesNotReferenceEquipment()
    {
        var references =
            typeof(ReferenceRuntime)
                .Assembly
                .GetReferencedAssemblies()
                .Select(static reference =>
                    reference.Name)
                .ToArray();

        Assert.DoesNotContain(
            "Ganglion.Equipment",
            references);
    }

    private static CompiledGanglionArtifact CompileEquipment()
    {
        var result =
            GanglionCompiler.CompileEquipmentArtifact(
                new GanglionCompilation(
                    [
                        new SourceText(
                            "transfer-cell.ganglion",
                            """
                            ganglion 2;
                            equipment TransferCell {
                                role Axis;
                                observation level DoorClosed on Axis;
                                condition Ready from DoorClosed;
                                operation Move on Axis
                                    intent "MoveAxis"
                                    resource "TransferAxis"
                                    payload "Target=Process";
                            }
                            """),
                    ]));

        Assert.True(
            result.Success,
            string.Join(
                Environment.NewLine,
                result.Diagnostics.Select(static diagnostic =>
                    $"{diagnostic.Code}: {diagnostic.Message}")));

        return Assert.IsType<CompiledGanglionArtifact>(
            result.Artifact);
    }
}
