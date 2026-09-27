using System.Text;
using Ganglion.Authoring;
using Ganglion.Compiler;
using Ganglion.Deployment;
using Ganglion.Equipment;

namespace Ganglion.Runtime.Tests;

public sealed class M25ProcedureProjectionTests
{
    private const string ProcedureSource =
        """
        ganglion 2;

        equipment Stocker {
            role Axis;
            observation level ClampClosedSignal on Axis;
            observation level InPositionSignal on Axis;
            condition ClampClosed from ClampClosedSignal;
            condition InPosition from InPositionSignal;

            operation ClampClose on Axis
                intent "Clamp"
                resource "Clamp"
                payload "Close";

            operation MoveIn on Axis
                intent "Move"
                resource "Axis"
                payload "In";

            procedure LoadSlot {
                invoke ClampClose;
                await ClampClosed;
                invoke MoveIn;
                await within 5000000000 InPosition;
                complete;
            }
        }
        """;

    [Fact]
    public void M25S_ProcedureArtifactUsesSchema4AndPreservesRuntimeVersion()
    {
        var artifact =
            Compile(
                ProcedureSource);

        Assert.Equal(
            CanonicalArtifactSerializer.ProcedureSchemaVersion,
            artifact.SchemaVersion);
        Assert.Equal(
            "0.4",
            artifact.RuntimeSemanticVersion);
        Assert.Single(
            artifact.ProcedureDefinitions!);
        Assert.Single(
            artifact.EquipmentProjection!.Procedures!);
    }

    [Fact]
    public void M25S_ProcedureProjectionReusesExistingOperationAndConditionProjection()
    {
        var artifact =
            Compile(
                ProcedureSource);

        var projection =
            Assert.Single(
                artifact.EquipmentProjection!.Procedures!);

        Assert.Equal(
            new ProcedureDefinitionId(
                "Stocker::LoadSlot"),
            projection.ProcedureId);

        var operations =
            artifact.EquipmentProjection.Operations
                .ToDictionary(
                    static item => item.OperationId);

        var conditions =
            artifact.EquipmentProjection.Conditions
                .ToDictionary(
                    static item => item.ConditionId);

        Assert.Collection(
            projection.Steps,
            step =>
            {
                Assert.Equal(
                    ProcedureStepKind.InvokeOperation,
                    step.Kind);
                Assert.Equal(
                    operations[
                        new OperationId(
                            "Stocker::ClampClose")]
                        .InvocationBindingId,
                    step.OperationInvocationBindingId);
            },
            step =>
            {
                Assert.Equal(
                    ProcedureStepKind.AwaitCondition,
                    step.Kind);

                var condition =
                    conditions[
                        new ConditionId(
                            "Stocker::ClampClosed")];

                Assert.Equal(
                    condition.PositiveEvidenceNeuronId,
                    step.PositiveEvidenceNeuronId);
                Assert.Equal(
                    condition.NegativeEvidenceNeuronId,
                    step.NegativeEvidenceNeuronId);
                Assert.Equal(
                    condition.UnknownEvidenceNeuronId,
                    step.UnknownEvidenceNeuronId);
            },
            step =>
            {
                Assert.Equal(
                    ProcedureStepKind.InvokeOperation,
                    step.Kind);
                Assert.Equal(
                    operations[
                        new OperationId(
                            "Stocker::MoveIn")]
                        .InvocationBindingId,
                    step.OperationInvocationBindingId);
            },
            step =>
            {
                Assert.Equal(
                    ProcedureStepKind.AwaitConditionWithin,
                    step.Kind);
                Assert.Equal(
                    5_000_000_000,
                    step.MaxLogicalNanoseconds);
            },
            step =>
                Assert.Equal(
                    ProcedureStepKind.Complete,
                    step.Kind));
    }

    [Fact]
    public void M25R_ProcedureArtifactCanonicalSerializationRoundTripsByteIdentically()
    {
        var artifact =
            Compile(
                ProcedureSource);

        var json =
            CanonicalArtifactSerializer.Serialize(
                artifact);

        var restored =
            CanonicalArtifactSerializer.Deserialize(
                json);

        var jsonAgain =
            CanonicalArtifactSerializer.Serialize(
                restored);

        Assert.Equal(
            json,
            jsonAgain);
        Assert.Equal(
            artifact.ArtifactVersion,
            restored.ArtifactVersion);
        Assert.Equal(
            artifact.Network.Version,
            restored.Network.Version);

        var restoredProcedure =
            Assert.Single(
                restored.ProcedureDefinitions!);

        Assert.Equal(
            "Stocker::LoadSlot",
            restoredProcedure.Id.Value);
        Assert.Equal(
            5,
            restoredProcedure.Steps.Count);
    }

    [Fact]
    public void M25R_ProcedureArtifactPassesDeploymentInspection()
    {
        var artifact =
            Compile(
                ProcedureSource);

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
                inspection.Findings.Select(
                    static item =>
                        $"{item.Code}: {item.Message}")));
    }

    [Fact]
    public void M25R_EquipmentWithoutProcedureRemainsSchema3()
    {
        var artifact =
            Compile(
                """
                ganglion 2;

                equipment Cell {
                    role Axis;
                    observation level ReadySignal on Axis;
                    condition Ready from ReadySignal;
                    operation Move on Axis
                        intent "Move"
                        resource "Axis"
                        payload "Target";
                }
                """);

        Assert.Equal(
            CanonicalArtifactSerializer.EquipmentSchemaVersion,
            artifact.SchemaVersion);
        Assert.Null(
            artifact.ProcedureDefinitions);
        Assert.Null(
            artifact.EquipmentProjection!.Procedures);

        var serialized =
            CanonicalArtifactSerializer.Serialize(
                artifact);

        Assert.DoesNotContain(
            "procedureDefinitions",
            serialized,
            StringComparison.Ordinal);
        Assert.DoesNotContain(
            "\"procedures\"",
            serialized,
            StringComparison.Ordinal);
    }

    private static CompiledGanglionArtifact Compile(
        string source)
    {
        var result =
            GanglionCompiler.CompileEquipmentArtifact(
                new GanglionCompilation(
                    [
                        new SourceText(
                            "procedure.ganglion",
                            source),
                    ]));

        Assert.True(
            result.Success,
            string.Join(
                Environment.NewLine,
                result.Diagnostics.Select(
                    static item =>
                        $"{item.Code}: {item.Message}")));

        return Assert.IsType<CompiledGanglionArtifact>(
            result.Artifact);
    }
}
