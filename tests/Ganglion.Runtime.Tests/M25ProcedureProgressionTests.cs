using System.Text;
using Ganglion.Authoring;
using Ganglion.Compiler;
using Ganglion.Core;
using Ganglion.Equipment;
using Ganglion.Hosting;

namespace Ganglion.Runtime.Tests;

public sealed class M25ProcedureProgressionTests
{
    private const string Source =
        """
        ganglion 2;

        equipment Cell {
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

            procedure Load {
                invoke ClampClose;
                await ClampClosed;
                invoke MoveIn;
                await within 5000000000 InPosition;
                complete;
            }

            procedure DoubleMove {
                invoke MoveIn;
                invoke MoveIn;
                complete;
            }
        }
        """;

    [Fact]
    public void M25E_ProcedureActivationIsDeterministicAndSingleActive()
    {
        var session =
            CreateSession();

        var first =
            session.StartProcedure(
                new ProcedureDefinitionId(
                    "Cell::Load"),
                1);

        Assert.Equal(
            new ProcedureInstanceId(
                "Cell::Load@00000000000000000001"),
            first.InstanceId);
        Assert.Equal(
            ProcedureInstanceState.Created,
            first.State);
        Assert.Equal(
            0,
            first.CurrentStepIndex);

        Assert.Throws<InvalidOperationException>(
            () =>
                session.StartProcedure(
                    new ProcedureDefinitionId(
                        "Cell::DoubleMove"),
                    2));
    }

    [Fact]
    public void M25J_InvokeAwaitInvokeBoundedAwaitCompleteProgressesDeterministically()
    {
        var session =
            CreateSession();

        var started =
            session.StartProcedure(
                new ProcedureDefinitionId(
                    "Cell::Load"),
                1);

        var first =
            session.AdvanceProcedure(
                started.InstanceId,
                NcsTime.Zero);

        Assert.Equal(
            ProcedureInstanceState.Waiting,
            first.Instance.State);
        Assert.Equal(
            new ConditionId(
                "Cell::ClampClosed"),
            first.Instance.WaitingConditionId);
        Assert.Null(
            first.Instance.WaitDeadlineLogicalNanoseconds);

        var clamp =
            Assert.Single(
                first.NewOperationInvocations);

        Assert.Equal(
            new OperationId(
                "Cell::ClampClose"),
            clamp.OperationId);

        var second =
            session.AdvanceProcedure(
                started.InstanceId,
                NcsTime.Zero,
                new Dictionary<
                    ConditionId,
                    ProcedureConditionState>
                {
                    [new ConditionId(
                        "Cell::ClampClosed")] =
                        ProcedureConditionState.Satisfied,
                });

        Assert.Equal(
            ProcedureInstanceState.Waiting,
            second.Instance.State);
        Assert.Equal(
            new ConditionId(
                "Cell::InPosition"),
            second.Instance.WaitingConditionId);
        Assert.Equal(
            5_000_000_000,
            second.Instance.WaitDeadlineLogicalNanoseconds);

        var move =
            Assert.Single(
                second.NewOperationInvocations);

        Assert.Equal(
            new OperationId(
                "Cell::MoveIn"),
            move.OperationId);
        Assert.NotEqual(
            clamp.InvocationId,
            move.InvocationId);

        var completed =
            session.AdvanceProcedure(
                started.InstanceId,
                new NcsTime(
                    5_000_000_000),
                new Dictionary<
                    ConditionId,
                    ProcedureConditionState>
                {
                    [new ConditionId(
                        "Cell::InPosition")] =
                        ProcedureConditionState.Satisfied,
                });

        Assert.Equal(
            ProcedureInstanceState.Completed,
            completed.Instance.State);
        Assert.Equal(
            ProcedureResultKind.Completed,
            completed.Instance.Result!.Kind);
        Assert.Equal(
            5,
            completed.Instance.CurrentStepIndex);
        Assert.Empty(
            completed.NewOperationInvocations);
    }

    [Theory]
    [InlineData(ProcedureConditionState.Unsatisfied)]
    [InlineData(ProcedureConditionState.Unknown)]
    public void M25L_BoundedAwaitFailsAtDeadlineUnlessSatisfied(
        ProcedureConditionState state)
    {
        var session =
            CreateSession();

        var started =
            session.StartProcedure(
                new ProcedureDefinitionId(
                    "Cell::Load"),
                2);

        _ =
            session.AdvanceProcedure(
                started.InstanceId,
                NcsTime.Zero);

        var waiting =
            session.AdvanceProcedure(
                started.InstanceId,
                NcsTime.Zero,
                new Dictionary<
                    ConditionId,
                    ProcedureConditionState>
                {
                    [new ConditionId(
                        "Cell::ClampClosed")] =
                        ProcedureConditionState.Satisfied,
                });

        Assert.Equal(
            5_000_000_000,
            waiting.Instance.WaitDeadlineLogicalNanoseconds);

        var failed =
            session.AdvanceProcedure(
                started.InstanceId,
                new NcsTime(
                    5_000_000_000),
                new Dictionary<
                    ConditionId,
                    ProcedureConditionState>
                {
                    [new ConditionId(
                        "Cell::InPosition")] =
                        state,
                });

        Assert.Equal(
            ProcedureInstanceState.Failed,
            failed.Instance.State);
        Assert.Equal(
            ProcedureResultKind.Failed,
            failed.Instance.Result!.Kind);
        Assert.Contains(
            "Cell::InPosition",
            failed.Instance.Result.Reason,
            StringComparison.Ordinal);
    }

    [Fact]
    public void M25K_MissingConditionEvidenceRemainsUnknownAndDoesNotAdvance()
    {
        var session =
            CreateSession();

        var started =
            session.StartProcedure(
                new ProcedureDefinitionId(
                    "Cell::Load"),
                3);

        var waiting =
            session.AdvanceProcedure(
                started.InstanceId,
                NcsTime.Zero);

        var again =
            session.AdvanceProcedure(
                started.InstanceId,
                NcsTime.Zero);

        Assert.Equal(
            ProcedureInstanceState.Waiting,
            again.Instance.State);
        Assert.Equal(
            waiting.Instance.CurrentStepIndex,
            again.Instance.CurrentStepIndex);
        Assert.Empty(
            again.NewOperationInvocations);
    }

    [Fact]
    public void M25F_RepeatedSameOperationGetsDistinctInvocationIdentity()
    {
        var session =
            CreateSession();

        var started =
            session.StartProcedure(
                new ProcedureDefinitionId(
                    "Cell::DoubleMove"),
                4);

        var advanced =
            session.AdvanceProcedure(
                started.InstanceId,
                NcsTime.Zero);

        Assert.Equal(
            ProcedureInstanceState.Completed,
            advanced.Instance.State);

        Assert.Collection(
            advanced.NewOperationInvocations,
            first =>
                Assert.Equal(
                    new OperationId(
                        "Cell::MoveIn"),
                    first.OperationId),
            second =>
                Assert.Equal(
                    new OperationId(
                        "Cell::MoveIn"),
                    second.OperationId));

        Assert.NotEqual(
            advanced.NewOperationInvocations[0]
                .InvocationId,
            advanced.NewOperationInvocations[1]
                .InvocationId);
    }

    [Fact]
    public void M25N_TerminalProcedureAdvanceIsIdempotent()
    {
        var session =
            CreateSession();

        var started =
            session.StartProcedure(
                new ProcedureDefinitionId(
                    "Cell::DoubleMove"),
                5);

        var completed =
            session.AdvanceProcedure(
                started.InstanceId,
                NcsTime.Zero);

        var repeated =
            session.AdvanceProcedure(
                started.InstanceId,
                NcsTime.Zero);

        Assert.Equal(
            completed.Instance,
            repeated.Instance);
        Assert.Empty(
            repeated.NewOperationInvocations);
    }

    [Fact]
    public void M25S_LoaderPreservesProcedureDefinitionsAndProjection()
    {
        var artifact =
            Compile();

        var loaded =
            RuntimeArtifactLoader.Load(
                Encoding.UTF8.GetBytes(
                    CanonicalArtifactSerializer.Serialize(
                        artifact)));

        Assert.Equal(
            CanonicalArtifactSerializer.ProcedureSchemaVersion,
            loaded.CompiledArtifactSchemaVersion);

        Assert.Equal(
            2,
            loaded.ProcedureDefinitions!.Count);
        Assert.Equal(
            2,
            loaded.EquipmentProjection!
                .Procedures!
                .Count);
    }


    [Fact]
    public void M25R_ProcedureSemanticChangeChangesDefinitionVersion()
    {
        var original =
            GanglionCompiler.CompileEquipmentSemantics(
                new GanglionCompilation(
                    [
                        new SourceText(
                            "original.ganglion",
                            Source),
                    ]));

        var changed =
            GanglionCompiler.CompileEquipmentSemantics(
                new GanglionCompilation(
                    [
                        new SourceText(
                            "changed.ganglion",
                            Source.Replace(
                                "await within 5000000000 InPosition;",
                                "await within 6000000000 InPosition;",
                                StringComparison.Ordinal)),
                    ]));

        Assert.True(original.Success);
        Assert.True(changed.Success);
        Assert.NotEqual(
            original.DefinitionVersion,
            changed.DefinitionVersion);
    }

    private static GanglionRuntimeSession CreateSession() =>
        new(
            RuntimeArtifactLoader.Load(
                Encoding.UTF8.GetBytes(
                    CanonicalArtifactSerializer.Serialize(
                        Compile()))));

    private static CompiledGanglionArtifact Compile()
    {
        var result =
            GanglionCompiler.CompileEquipmentArtifact(
                new GanglionCompilation(
                    [
                        new SourceText(
                            "procedure.ganglion",
                            Source),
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
