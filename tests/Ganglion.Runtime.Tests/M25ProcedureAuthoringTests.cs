using Ganglion.Authoring;
using Ganglion.Compiler;
using Ganglion.Equipment;

namespace Ganglion.Runtime.Tests;

public sealed class M25ProcedureAuthoringTests
{
    private const string Source =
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
                payload "Close"
                priority 1;
            operation MoveIn on Axis
                intent "Move"
                resource "Axis"
                payload "In"
                priority 2;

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
    public void M25P_ParsesBoundedProcedureAuthoringV2()
    {
        var syntax =
            GanglionParser.Parse(
                new SourceText(
                    "stocker.ganglion",
                    Source));

        Assert.Empty(
            syntax.Diagnostics);

        var equipment =
            Assert.IsType<EquipmentSyntax>(
                syntax.Equipment);

        var procedure =
            Assert.Single(
                equipment.Declarations
                    .OfType<EquipmentProcedureDeclarationSyntax>());

        Assert.Equal(
            "LoadSlot",
            procedure.Name);

        Assert.Collection(
            procedure.Steps,
            step =>
                Assert.Equal(
                    "ClampClose",
                    Assert.IsType<ProcedureInvokeStepSyntax>(
                        step).OperationName),
            step =>
                Assert.Equal(
                    "ClampClosed",
                    Assert.IsType<ProcedureAwaitStepSyntax>(
                        step).ConditionName),
            step =>
                Assert.Equal(
                    "MoveIn",
                    Assert.IsType<ProcedureInvokeStepSyntax>(
                        step).OperationName),
            step =>
            {
                var bounded =
                    Assert.IsType<ProcedureAwaitWithinStepSyntax>(
                        step);

                Assert.Equal(
                    "5000000000",
                    bounded.MaxLogicalNanosecondsText);
                Assert.Equal(
                    "InPosition",
                    bounded.ConditionName);
            },
            step =>
                Assert.IsType<ProcedureCompleteStepSyntax>(
                    step));
    }

    [Fact]
    public void M25P_SemanticBindingProducesCanonicalProcedureReferences()
    {
        var result =
            GanglionCompiler.CompileEquipmentSemantics(
                new GanglionCompilation(
                    [
                        new SourceText(
                            "stocker.ganglion",
                            Source),
                    ]));

        Assert.True(
            result.Success,
            string.Join(
                Environment.NewLine,
                result.Diagnostics.Select(
                    static item =>
                        $"{item.Code}: {item.Message}")));

        var procedure =
            Assert.Single(
                result.Procedures!);

        Assert.Equal(
            new ProcedureDefinitionId(
                "Stocker::LoadSlot"),
            procedure.Id);

        Assert.Collection(
            procedure.Steps,
            step =>
                Assert.Equal(
                    new OperationId(
                        "Stocker::ClampClose"),
                    Assert.IsType<InvokeOperationStep>(
                        step).OperationId),
            step =>
                Assert.Equal(
                    new ConditionId(
                        "Stocker::ClampClosed"),
                    Assert.IsType<AwaitConditionStep>(
                        step).ConditionId),
            step =>
                Assert.Equal(
                    new OperationId(
                        "Stocker::MoveIn"),
                    Assert.IsType<InvokeOperationStep>(
                        step).OperationId),
            step =>
            {
                var bounded =
                    Assert.IsType<AwaitConditionWithinStep>(
                        step);

                Assert.Equal(
                    new ConditionId(
                        "Stocker::InPosition"),
                    bounded.ConditionId);
                Assert.Equal(
                    5_000_000_000,
                    bounded.MaxLogicalNanoseconds);
            },
            step =>
                Assert.IsType<CompleteProcedureStep>(
                    step));
    }

    [Theory]
    [InlineData(
        """
        procedure Bad {
            invoke Missing;
            complete;
        }
        """,
        CompilerDiagnosticCodes.UnknownProcedureOperation)]
    [InlineData(
        """
        procedure Bad {
            await Missing;
            complete;
        }
        """,
        CompilerDiagnosticCodes.UnknownProcedureCondition)]
    [InlineData(
        """
        procedure Bad {
            await ClampClosed;
        }
        """,
        CompilerDiagnosticCodes.InvalidProcedureDefinition)]
    public void M25P_RejectsInvalidProcedureSemantics(
        string procedureText,
        string expectedCode)
    {
        var source =
            $$"""
            ganglion 2;

            equipment Stocker {
                role Axis;
                observation level ClampClosedSignal on Axis;
                condition ClampClosed from ClampClosedSignal;
                operation ClampClose on Axis
                    intent "Clamp"
                    resource "Clamp"
                    payload "Close";
                {{procedureText}}
            }
            """;

        var result =
            GanglionCompiler.CompileEquipmentSemantics(
                new GanglionCompilation(
                    [
                        new SourceText(
                            "bad.ganglion",
                            source),
                    ]));

        Assert.False(
            result.Success);
        Assert.Contains(
            result.Diagnostics,
            item =>
                item.Code ==
                expectedCode);
    }

    [Fact]
    public void M25P_ProjectCanonicalSerializationPreservesProcedure()
    {
        var project =
            GanglionProjectParser.Parse(
                new SourceText(
                    "project.ganglion",
                    """
                    ganglion project 1;

                    equipment Stocker {
                        role Axis;
                        observation level ClampClosedSignal on Axis;
                        condition ClampClosed from ClampClosedSignal;
                        operation ClampClose on Axis
                            intent "Clamp"
                            resource "Clamp"
                            payload "Close";
                        procedure ClampSequence {
                            invoke ClampClose;
                            await ClampClosed;
                            complete;
                        }
                    }
                    """));

        Assert.Empty(
            project.Diagnostics);

        var serialized =
            GanglionProjectSerializer.Serialize(
                project);

        var reparsed =
            GanglionProjectParser.Parse(
                new SourceText(
                    "roundtrip.ganglion",
                    serialized));

        Assert.Empty(
            reparsed.Diagnostics);

        var procedure =
            Assert.Single(
                reparsed.Equipment!.Declarations
                    .OfType<EquipmentProcedureDeclarationSyntax>());

        Assert.Equal(
            "ClampSequence",
            procedure.Name);
        Assert.Equal(
            3,
            procedure.Steps.Count);
    }
}
