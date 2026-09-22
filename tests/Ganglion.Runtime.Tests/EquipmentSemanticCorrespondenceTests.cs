using System.Text;
using Ganglion.Adapters;
using Ganglion.Authoring;
using Ganglion.Compiler;
using Ganglion.Core;
using Ganglion.Equipment;
using Ganglion.Hosting;

namespace Ganglion.Runtime.Tests;

public sealed class EquipmentSemanticCorrespondenceTests
{
    [Fact]
    public void M21X_OperationInvocationMapsToGeneratedSpikeAndActionIntent()
    {
        var session =
            new GanglionRuntimeSession(
                LoadEquipmentArtifact());

        var admission =
            session.SubmitOperation(
                new OperationId(
                    "TransferCell::Move"),
                NcsTime.Zero,
                55);

        var beforeRun =
            session.ExplainOperationInvocation(
                admission);

        Assert.Empty(
            beforeRun.GeneratedActionSpikes);
        Assert.Empty(
            beforeRun.ActionIntents);

        var step =
            session.RunUntilIdle();

        var correspondence =
            session.ExplainOperationInvocation(
                admission);

        var generated =
            Assert.Single(
                correspondence.GeneratedActionSpikes);
        var intent =
            Assert.Single(
                correspondence.ActionIntents);

        Assert.Equal(
            admission.InvocationId,
            correspondence.InvocationId);
        Assert.Equal(
            admission.RootSpike,
            correspondence.RootSpike);
        Assert.Equal(
            generated.Sequence,
            intent.SourceSpikeSequence);
        Assert.Equal(
            Assert.Single(
                step.NewActionIntents),
            intent);
        Assert.Contains(
            admission.RootSpike.Sequence,
            session.SpikeCausality
                .Single(record =>
                    record.SpikeSequence ==
                    generated.Sequence)
                .CauseSequences);
    }

    [Fact]
    public void M21X_ActionIntentMapsBackToOwningOperationInvocation()
    {
        var session =
            new GanglionRuntimeSession(
                LoadEquipmentArtifact());

        var admission =
            session.SubmitOperation(
                new OperationId(
                    "TransferCell::Move"),
                NcsTime.Zero,
                999);

        var intent =
            Assert.Single(
                session.RunUntilIdle()
                    .NewActionIntents);

        var correspondence =
            session.ExplainActionIntent(
                intent);

        Assert.Equal(
            new OperationId(
                "TransferCell::Move"),
            correspondence.OperationId);
        Assert.Equal(
            admission.InvocationId,
            correspondence.InvocationId);
        Assert.Equal(
            admission.RootSpike.Sequence,
            correspondence.RootSpike.Sequence);
        Assert.Equal(
            "TransferCell::Move::$operation:invoke",
            correspondence.OperationProjection
                .InvocationBindingId
                .Value);
        Assert.Equal(
            "TransferCell::Move::$operation:action",
            Assert.Single(
                    correspondence.OperationProjection
                        .ActionBindingIds)
                .Value);
    }

    [Fact]
    public void M21Y_ActionIntentWithoutOperationRootIsNotAttributed()
    {
        var session =
            new GanglionRuntimeSession(
                LoadEquipmentArtifact());

        var projection =
            session.GetOperationProjection(
                new OperationId(
                    "TransferCell::Move"));

        session.Submit(
            new SemanticInput(
                new SemanticInputBindingId(
                    "test-direct-action"),
                projection.ActionSourceNeuronId,
                NcsTime.Zero,
                1m,
                SemanticInputKind.Observation,
                ObservationQuality.Good,
                1,
                44));

        var intent =
            Assert.Single(
                session.RunUntilIdle()
                    .NewActionIntents);

        var exception =
            Assert.Throws<InvalidOperationException>(
                () =>
                    session.ExplainActionIntent(
                        intent));

        Assert.Contains(
            "no retained Operation invocation root",
            exception.Message,
            StringComparison.Ordinal);
    }

    [Fact]
    public void CorrespondenceIsReconstructedAfterCheckpointRestore()
    {
        var loaded =
            LoadEquipmentArtifact();

        var original =
            new GanglionRuntimeSession(
                loaded);

        var admission =
            original.SubmitOperation(
                new OperationId(
                    "TransferCell::Move"),
                NcsTime.Zero,
                77);

        var intent =
            Assert.Single(
                original.RunUntilIdle()
                    .NewActionIntents);

        var restored =
            GanglionRuntimeSession.Restore(
                loaded,
                original.CreateCheckpoint());

        var fromAdmission =
            restored.ExplainOperationInvocation(
                admission);

        var fromIntent =
            restored.ExplainActionIntent(
                intent);

        Assert.Equal(
            admission.InvocationId,
            fromAdmission.InvocationId);
        Assert.Equal(
            admission.InvocationId,
            fromIntent.InvocationId);
        Assert.Equal(
            fromAdmission.GeneratedActionSpikes,
            fromIntent.GeneratedActionSpikes);
        Assert.Equal(
            fromAdmission.ActionIntents,
            fromIntent.ActionIntents);
    }

    private static ValidatedRuntimeArtifact LoadEquipmentArtifact()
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

        var artifact =
            Assert.IsType<CompiledGanglionArtifact>(
                result.Artifact);

        return RuntimeArtifactLoader.Load(
            Encoding.UTF8.GetBytes(
                CanonicalArtifactSerializer.Serialize(
                    artifact)));
    }
}
