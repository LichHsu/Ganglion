using System.Text;
using Ganglion.Adapters;
using Ganglion.Authoring;
using Ganglion.Compiler;
using Ganglion.Control;
using Ganglion.Core;
using Ganglion.Equipment;
using Ganglion.Hosting;
using Ganglion.Safety;
using Ganglion.Simulation;

namespace Ganglion.Runtime.Tests;

public sealed class EquipmentRegressionGateTests
{
    [Fact]
    public void M21Z_OperationInvocationActionIntentAndExecutionIdentitiesRemainDistinct()
    {
        var loaded =
            Load(
                Compile(
                    "first/transfer-cell.ganglion",
                    TransferCellSource));

        var executor =
            new VirtualActionExecutor(
                NcsTime.FromMilliseconds(
                    1));

        var control =
            new GanglionControlSession(
                loaded,
                SafetyKernel(),
                executor,
                Feedback());

        var admission =
            control.SubmitOperation(
                new OperationId(
                    "TransferCell::Move"),
                NcsTime.Zero,
                71);

        var run =
            control.RunUntilQuiescent(
                AllowedContext());

        var step =
            Assert.Single(
                run.Steps,
                item =>
                    item.RuntimeStep.NewActionIntents.Count != 0);

        var intent =
            Assert.Single(
                step.RuntimeStep.NewActionIntents);
        var outcome =
            Assert.Single(
                step.ActionOutcomes);

        Assert.NotEqual(
            admission.InvocationId.Value,
            intent.Id.Value);
        Assert.NotEqual(
            admission.InvocationId.Value,
            outcome.ExecutionId.Value);
        Assert.NotEqual(
            intent.Id.Value,
            outcome.ExecutionId.Value);
    }

    [Fact]
    public void M21O_M21AP_PathCommentsWhitespaceOrderAndCrossRunRemainByteAndIdentityStable()
    {
        var first =
            Compile(
                "a/transfer-cell.ganglion",
                """
                ganglion 2;
                equipment TransferCell {
                    role Axis;
                    observation level DoorClosed on Axis;
                    condition Ready from DoorClosed;
                    operation Move on Axis
                        intent "MoveAxis"
                        resource "TransferAxis"
                        payload "Target=Process"
                        priority 5;
                }
                """);

        var second =
            Compile(
                "completely/different/path.ganglion",
                """
                // cosmetic comment must not enter semantic/artifact identity
                ganglion 2;

                equipment TransferCell {
                    operation Move on Axis
                        intent "MoveAxis"
                        resource "TransferAxis"
                        payload "Target=Process"
                        priority 5;

                    condition Ready from DoorClosed;
                    observation level DoorClosed on Axis;
                    role Axis;
                }
                """);

        var firstBytes =
            CanonicalArtifactSerializer.Serialize(
                first);
        var secondBytes =
            CanonicalArtifactSerializer.Serialize(
                second);

        Assert.Equal(
            first.EquipmentDefinitionVersion,
            second.EquipmentDefinitionVersion);
        Assert.Equal(
            first.Network.Version,
            second.Network.Version);
        Assert.Equal(
            first.ArtifactVersion,
            second.ArtifactVersion);
        Assert.Equal(
            firstBytes,
            secondBytes);

        var firstSession =
            new GanglionRuntimeSession(
                RuntimeArtifactLoader.Load(
                    Encoding.UTF8.GetBytes(
                        firstBytes)));
        var secondSession =
            new GanglionRuntimeSession(
                RuntimeArtifactLoader.Load(
                    Encoding.UTF8.GetBytes(
                        secondBytes)));

        var firstAdmission =
            firstSession.SubmitOperation(
                new OperationId(
                    "TransferCell::Move"),
                NcsTime.Zero,
                101);
        var secondAdmission =
            secondSession.SubmitOperation(
                new OperationId(
                    "TransferCell::Move"),
                NcsTime.Zero,
                101);

        var firstIntent =
            Assert.Single(
                firstSession.RunUntilIdle()
                    .NewActionIntents);
        var secondIntent =
            Assert.Single(
                secondSession.RunUntilIdle()
                    .NewActionIntents);

        Assert.Equal(
            firstAdmission.InvocationId,
            secondAdmission.InvocationId);
        Assert.Equal(
            firstAdmission.RootSpike.Sequence,
            secondAdmission.RootSpike.Sequence);
        Assert.Equal(
            firstIntent.Id,
            secondIntent.Id);
        Assert.Equal(
            firstIntent.SourceSpikeSequence,
            secondIntent.SourceSpikeSequence);
    }

    private static CompiledGanglionArtifact Compile(
        string path,
        string source)
    {
        var result =
            GanglionCompiler.CompileEquipmentArtifact(
                new GanglionCompilation(
                    [
                        new SourceText(
                            path,
                            source),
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

    private static ValidatedRuntimeArtifact Load(
        CompiledGanglionArtifact artifact) =>
        RuntimeArtifactLoader.Load(
            Encoding.UTF8.GetBytes(
                CanonicalArtifactSerializer.Serialize(
                    artifact)));

    private static ReferenceSafetyKernel SafetyKernel() =>
        new(
            new SafetyPolicy(
                new SafetyPolicyVersion(
                    "m21-regression-policy-1"),
                ["PermitMove"]));

    private static SafetyContextSnapshot AllowedContext() =>
        new(
            "m21-regression-context-1",
            NcsTime.Zero,
            NcsTime.FromMilliseconds(
                100),
            [
                new SafetyFact(
                    "PermitMove",
                    true),
            ]);

    private static OutcomeFeedbackAdapter Feedback() =>
        new(
            new OutcomeFeedbackBinding(
                new SemanticInputBindingId(
                    "m21-regression-feedback")));

    private const string TransferCellSource =
        """
        ganglion 2;
        equipment TransferCell {
            role Axis;
            observation level DoorClosed on Axis;
            condition Ready from DoorClosed;
            operation Move on Axis
                intent "MoveAxis"
                resource "TransferAxis"
                payload "Target=Process"
                priority 5;
        }
        """;
}
