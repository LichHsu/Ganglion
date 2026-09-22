using System.Text;
using Ganglion.Adapters;
using Ganglion.Authoring;
using Ganglion.Compiler;
using Ganglion.Core;
using Ganglion.Equipment;
using Ganglion.Hosting;

namespace Ganglion.Runtime.Tests;

public sealed class EquipmentOperationAdmissionTests
{
    [Fact]
    public void M21S_LeafOperationAdmissionUsesSemanticInputAndRuntimeRootSpike()
    {
        var loaded =
            LoadEquipmentArtifact();

        var session =
            new GanglionRuntimeSession(
                loaded);

        var admission =
            session.SubmitOperation(
                new OperationId(
                    "TransferCell::Move"),
                NcsTime.FromMilliseconds(
                    10),
                777);

        Assert.Equal(
            SemanticInputKind.OperationInvocation,
            admission.Input.Kind);
        Assert.Equal(
            new SemanticInputBindingId(
                "TransferCell::Move::$operation:invoke"),
            admission.Input.BindingId);
        Assert.Equal(
            new NeuronId(
                "TransferCell::Move::$operation:invoke"),
            admission.Input.SourceNeuronId);
        Assert.Equal(
            777UL,
            admission.Input.CorrelationSequence);
        Assert.Equal(
            admission.Input.SourceNeuronId,
            admission.RootSpike.SourceId);
        Assert.Equal(
            admission.Input.LogicalTimestamp,
            admission.RootSpike.Timestamp);

        var step =
            session.RunUntilIdle();

        var intent =
            Assert.Single(
                step.NewActionIntents);

        Assert.Equal(
            "MoveAxis",
            intent.IntentType);
        Assert.Equal(
            new ResourceId(
                "TransferAxis"),
            intent.TargetResourceId);
    }

    [Fact]
    public void M21T_InvocationIdentityUsesOperationIdAndAdmittedRootSequence()
    {
        var session =
            new GanglionRuntimeSession(
                LoadEquipmentArtifact());

        var admission =
            session.SubmitOperation(
                new OperationId(
                    "TransferCell::Move"),
                NcsTime.Zero);

        Assert.Equal(
            OperationInvocationId.FromRootSpike(
                admission.OperationId,
                admission.RootSpike.Sequence),
            admission.InvocationId);
        Assert.Equal(
            "TransferCell::Move@00000000000000000001",
            admission.InvocationId.Value);
    }

    [Fact]
    public void M21U_CallerCorrelationDoesNotDefineInvocationIdentity()
    {
        var loaded =
            LoadEquipmentArtifact();

        var left =
            new GanglionRuntimeSession(
                loaded);
        var right =
            new GanglionRuntimeSession(
                loaded);

        var leftAdmission =
            left.SubmitOperation(
                new OperationId(
                    "TransferCell::Move"),
                NcsTime.Zero,
                1001);

        var rightAdmission =
            right.SubmitOperation(
                new OperationId(
                    "TransferCell::Move"),
                NcsTime.Zero,
                9009);

        Assert.NotEqual(
            leftAdmission.Input.CorrelationSequence,
            rightAdmission.Input.CorrelationSequence);
        Assert.Equal(
            leftAdmission.RootSpike.Sequence,
            rightAdmission.RootSpike.Sequence);
        Assert.Equal(
            leftAdmission.InvocationId,
            rightAdmission.InvocationId);
    }

    [Fact]
    public void M21V_RepeatedOperationInvocationsReceiveDistinctIdentities()
    {
        var session =
            new GanglionRuntimeSession(
                LoadEquipmentArtifact());

        var first =
            session.SubmitOperation(
                new OperationId(
                    "TransferCell::Move"),
                NcsTime.Zero);

        var second =
            session.SubmitOperation(
                new OperationId(
                    "TransferCell::Move"),
                NcsTime.Zero);

        Assert.NotEqual(
            first.RootSpike.Sequence,
            second.RootSpike.Sequence);
        Assert.NotEqual(
            first.InvocationId,
            second.InvocationId);
    }

    [Fact]
    public void M21W_DeterministicReplayReproducesInvocationIdentities()
    {
        var loaded =
            LoadEquipmentArtifact();

        var original =
            new GanglionRuntimeSession(
                loaded);

        var first =
            original.SubmitOperation(
                new OperationId(
                    "TransferCell::Move"),
                NcsTime.Zero,
                12);

        original.RunUntilIdle();

        var checkpoint =
            original.CreateCheckpoint();

        var restored =
            GanglionRuntimeSession.Restore(
                loaded,
                checkpoint);

        var originalNext =
            original.SubmitOperation(
                new OperationId(
                    "TransferCell::Move"),
                NcsTime.FromMilliseconds(
                    20),
                34);

        var restoredNext =
            restored.SubmitOperation(
                new OperationId(
                    "TransferCell::Move"),
                NcsTime.FromMilliseconds(
                    20),
                34);

        Assert.Equal(
            first.InvocationId,
            OperationInvocationId.FromRootSpike(
                first.OperationId,
                first.RootSpike.Sequence));
        Assert.Equal(
            originalNext.RootSpike.Sequence,
            restoredNext.RootSpike.Sequence);
        Assert.Equal(
            originalNext.InvocationId,
            restoredNext.InvocationId);
    }

    [Fact]
    public void UnknownOperationFailsBeforeRuntimeMutation()
    {
        var session =
            new GanglionRuntimeSession(
                LoadEquipmentArtifact());

        var beforeTime =
            session.CurrentTime;
        var beforeTrace =
            session.Trace.Count;
        var beforeGenerated =
            session.GeneratedSpikes.Count;

        Assert.Throws<InvalidOperationException>(
            () =>
                session.SubmitOperation(
                    new OperationId(
                        "TransferCell::Missing"),
                    NcsTime.FromMilliseconds(
                        50)));

        Assert.Equal(
            beforeTime,
            session.CurrentTime);
        Assert.Equal(
            beforeTrace,
            session.Trace.Count);
        Assert.Equal(
            beforeGenerated,
            session.GeneratedSpikes.Count);
    }

    [Fact]
    public void LegacyArtifactRejectsOperationAdmissionBeforeRuntimeMutation()
    {
        var compiled =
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
                compiled.Artifact);

        var loaded =
            RuntimeArtifactLoader.Load(
                Encoding.UTF8.GetBytes(
                    CanonicalArtifactSerializer.Serialize(
                        artifact)));

        var session =
            new GanglionRuntimeSession(
                loaded);

        Assert.Throws<InvalidOperationException>(
            () =>
                session.SubmitOperation(
                    new OperationId(
                        "Legacy::Move"),
                    NcsTime.Zero));

        Assert.Empty(
            session.Trace);
        Assert.Empty(
            session.GeneratedSpikes);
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
