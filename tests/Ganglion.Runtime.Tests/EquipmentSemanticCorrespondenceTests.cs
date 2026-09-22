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
    public void M21Y_SharedCorrelationDoesNotCreateAmbiguousOperationAttribution()
    {
        var session =
            new GanglionRuntimeSession(
                LoadEquipmentArtifact());

        var move =
            session.SubmitOperation(
                new OperationId(
                    "TransferCell::Move"),
                NcsTime.Zero,
                44);

        var stop =
            session.SubmitOperation(
                new OperationId(
                    "TransferCell::Stop"),
                NcsTime.Zero,
                44);

        var intents =
            session.RunUntilIdle()
                .NewActionIntents;

        Assert.Equal(
            2,
            intents.Count);
        Assert.Equal(
            move.Input.CorrelationSequence,
            stop.Input.CorrelationSequence);

        var correspondences =
            intents
                .Select(
                    session.ExplainActionIntent)
                .OrderBy(static item =>
                    item.OperationId.Value,
                    StringComparer.Ordinal)
                .ToArray();

        Assert.Equal(
            [
                new OperationId(
                    "TransferCell::Move"),
                new OperationId(
                    "TransferCell::Stop"),
            ],
            correspondences
                .Select(static item =>
                    item.OperationId)
                .ToArray());

        Assert.Contains(
            correspondences,
            item =>
                item.InvocationId ==
                move.InvocationId);
        Assert.Contains(
            correspondences,
            item =>
                item.InvocationId ==
                stop.InvocationId);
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
                                operation Stop on Axis
                                    intent "StopAxis"
                                    resource "TransferAxis"
                                    payload "Stop";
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
