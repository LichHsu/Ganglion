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

public sealed class EquipmentVerticalSliceTests
{
    [Fact]
    public void M21AK_TransferCellV2CompilesAndActivatesWithoutLowLevelTopologyAuthoring()
    {
        var artifact =
            CompileTransferCell();

        Assert.Equal(
            CanonicalArtifactSerializer.EquipmentSchemaVersion,
            artifact.SchemaVersion);
        Assert.Equal(
            GanglionCompiler.SupportedRuntimeSemanticVersion,
            artifact.RuntimeSemanticVersion);

        var definition =
            Assert.IsType<EquipmentDefinition>(
                artifact.EquipmentDefinition);

        Assert.Equal(
            "TransferCell",
            definition.Name);
        Assert.Single(
            definition.Roles);
        Assert.Single(
            definition.Observations);
        Assert.Single(
            definition.Conditions);
        Assert.Single(
            definition.Operations);

        var loaded =
            Load(
                artifact);

        Assert.NotNull(
            loaded.EquipmentProjection);
        Assert.Equal(
            artifact.EquipmentDefinitionVersion,
            loaded.EquipmentDefinitionVersion);
    }

    [Fact]
    public void M21AL_TransferCellOperationUsesExistingSafetyAllowAndDenyPaths()
    {
        var loaded =
            Load(
                CompileTransferCell());

        var allowExecutor =
            new VirtualActionExecutor(
                NcsTime.FromMilliseconds(
                    1));

        var allowed =
            CreateControl(
                loaded,
                allowExecutor);

        var allowedAdmission =
            allowed.SubmitOperation(
                new OperationId(
                    "TransferCell::Move"),
                NcsTime.Zero,
                17);

        var allowedRun =
            allowed.RunUntilQuiescent(
                SafetyContext(
                    true));

        var allowedStep =
            Assert.Single(
                allowedRun.Steps,
                step =>
                    step.RuntimeStep
                        .NewActionIntents
                        .Count != 0);

        var allowedIntent =
            Assert.Single(
                allowedStep.RuntimeStep
                    .NewActionIntents);
        var allowedSafety =
            Assert.Single(
                allowedStep.SafetyDecisions);

        Assert.True(
            allowedSafety.Allowed);
        Assert.Equal(
            allowedIntent.Id,
            allowedSafety.IntentId);
        Assert.Single(
            allowExecutor.Invocations);
        Assert.Single(
            allowedStep.ActionOutcomes);

        var denyExecutor =
            new VirtualActionExecutor(
                NcsTime.FromMilliseconds(
                    1));

        var denied =
            CreateControl(
                loaded,
                denyExecutor);

        var deniedAdmission =
            denied.SubmitOperation(
                new OperationId(
                    "TransferCell::Move"),
                NcsTime.Zero,
                17);

        var deniedRun =
            denied.RunUntilQuiescent(
                SafetyContext(
                    false));

        var deniedStep =
            Assert.Single(
                deniedRun.Steps,
                step =>
                    step.RuntimeStep
                        .NewActionIntents
                        .Count != 0);

        var deniedIntent =
            Assert.Single(
                deniedStep.RuntimeStep
                    .NewActionIntents);
        var deniedSafety =
            Assert.Single(
                deniedStep.SafetyDecisions);

        Assert.False(
            deniedSafety.Allowed);
        Assert.Empty(
            denyExecutor.Invocations);
        Assert.Empty(
            deniedStep.ActionOutcomes);

        Assert.Equal(
            allowedAdmission.InvocationId,
            deniedAdmission.InvocationId);
        Assert.Equal(
            allowedIntent.Id,
            deniedIntent.Id);
    }

    [Fact]
    public void M21AL_EquivalentAllowedRunsPreserveInvocationIntentAndSafetyIdentity()
    {
        var loaded =
            Load(
                CompileTransferCell());

        var firstExecutor =
            new VirtualActionExecutor(
                NcsTime.FromMilliseconds(
                    1));
        var secondExecutor =
            new VirtualActionExecutor(
                NcsTime.FromMilliseconds(
                    1));

        var first =
            CreateControl(
                loaded,
                firstExecutor);
        var second =
            CreateControl(
                loaded,
                secondExecutor);

        var firstAdmission =
            first.SubmitOperation(
                new OperationId(
                    "TransferCell::Move"),
                NcsTime.Zero,
                901);
        var secondAdmission =
            second.SubmitOperation(
                new OperationId(
                    "TransferCell::Move"),
                NcsTime.Zero,
                901);

        var firstRun =
            first.RunUntilQuiescent(
                SafetyContext(
                    true));
        var secondRun =
            second.RunUntilQuiescent(
                SafetyContext(
                    true));

        var firstStep =
            Assert.Single(
                firstRun.Steps,
                step =>
                    step.RuntimeStep.NewActionIntents.Count != 0);
        var secondStep =
            Assert.Single(
                secondRun.Steps,
                step =>
                    step.RuntimeStep.NewActionIntents.Count != 0);

        var firstIntent =
            Assert.Single(
                firstStep.RuntimeStep.NewActionIntents);
        var secondIntent =
            Assert.Single(
                secondStep.RuntimeStep.NewActionIntents);

        var firstSafety =
            Assert.Single(
                firstStep.SafetyDecisions);
        var secondSafety =
            Assert.Single(
                secondStep.SafetyDecisions);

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
            firstSafety.Id,
            secondSafety.Id);
        Assert.Equal(
            firstStep.ActionOutcomes,
            secondStep.ActionOutcomes);
    }

    [Fact]
    public void M21AM_GeneratedExecutionIdentitiesMapBackToOperationObservationAndCondition()
    {
        var session =
            new GanglionRuntimeSession(
                Load(
                    CompileTransferCell()));

        var projection =
            session.GetOperationProjection(
                new OperationId(
                    "TransferCell::Move"));

        var operationSubjects =
            session.FindEquipmentSubjects(
                projection.ActionSourceNeuronId);

        Assert.Contains(
            EquipmentSubjectRef.From(
                new OperationId(
                    "TransferCell::Move")),
            operationSubjects);

        var equipmentProjection =
            Load(
                    CompileTransferCell())
                .EquipmentProjection!;

        var observation =
            Assert.Single(
                equipmentProjection.Observations);

        var evidenceSubjects =
            session.FindEquipmentSubjects(
                observation.TrueSourceNeuronId);

        Assert.Contains(
            EquipmentSubjectRef.From(
                new ObservationId(
                    "TransferCell::DoorClosed")),
            evidenceSubjects);
        Assert.Contains(
            EquipmentSubjectRef.From(
                new ConditionId(
                    "TransferCell::Ready")),
            evidenceSubjects);
    }

    private static GanglionControlSession CreateControl(
        ValidatedRuntimeArtifact artifact,
        VirtualActionExecutor executor) =>
        new(
            artifact,
            new ReferenceSafetyKernel(
                new SafetyPolicy(
                    new SafetyPolicyVersion(
                        "transfer-safety-1"),
                    ["PermitMove"])),
            executor,
            new OutcomeFeedbackAdapter(
                new OutcomeFeedbackBinding(
                    new SemanticInputBindingId(
                        "transfer-outcome-feedback"))));

    private static SafetyContextSnapshot SafetyContext(
        bool permitMove) =>
        new(
            "transfer-context-1",
            NcsTime.Zero,
            NcsTime.FromMilliseconds(
                100),
            [
                new SafetyFact(
                    "PermitMove",
                    permitMove),
            ]);

    private static CompiledGanglionArtifact CompileTransferCell()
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
                                    payload "Target=Process"
                                    priority 5;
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

    private static ValidatedRuntimeArtifact Load(
        CompiledGanglionArtifact artifact) =>
        RuntimeArtifactLoader.Load(
            Encoding.UTF8.GetBytes(
                CanonicalArtifactSerializer.Serialize(
                    artifact)));
}
