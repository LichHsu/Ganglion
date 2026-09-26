using Ganglion.Equipment;

namespace Ganglion.Runtime.Tests;

public sealed class M25ProcedureModelTests
{
    [Fact]
    public void M25A_CanonicalProcedureDefinitionPreservesOrderedBoundedVocabulary()
    {
        var definition =
            new ProcedureDefinition(
                new ProcedureDefinitionId(
                    "Stocker::LoadSlot"),
                [
                    new InvokeOperationStep(
                        new OperationId(
                            "Stocker::ClampClose")),
                    new AwaitConditionStep(
                        new ConditionId(
                            "Stocker::ClampClosed")),
                    new AwaitConditionWithinStep(
                        new ConditionId(
                            "Stocker::InPosition"),
                        5_000_000_000),
                    new CompleteProcedureStep(),
                ]);

        Assert.Equal(
            "Stocker::LoadSlot",
            definition.Id.Value);

        Assert.Collection(
            definition.Steps,
            step =>
                Assert.IsType<InvokeOperationStep>(
                    step),
            step =>
                Assert.IsType<AwaitConditionStep>(
                    step),
            step =>
            {
                var bounded =
                    Assert.IsType<AwaitConditionWithinStep>(
                        step);

                Assert.Equal(
                    5_000_000_000,
                    bounded.MaxLogicalNanoseconds);
            },
            step =>
                Assert.IsType<CompleteProcedureStep>(
                    step));
    }

    [Fact]
    public void M25B_ProcedureDefinitionRejectsEmptyNonTerminalAndPostTerminalShapes()
    {
        Assert.Throws<ArgumentException>(
            () =>
                new ProcedureDefinition(
                    new ProcedureDefinitionId(
                        "Stocker::Empty"),
                    []));

        Assert.Throws<ArgumentException>(
            () =>
                new ProcedureDefinition(
                    new ProcedureDefinitionId(
                        "Stocker::NoTerminal"),
                    [
                        new AwaitConditionStep(
                            new ConditionId(
                                "Stocker::Ready")),
                    ]));

        Assert.Throws<ArgumentException>(
            () =>
                new ProcedureDefinition(
                    new ProcedureDefinitionId(
                        "Stocker::PostTerminal"),
                    [
                        new CompleteProcedureStep(),
                        new FailProcedureStep(
                            "unreachable"),
                    ]));
    }

    [Fact]
    public void M25C_ProcedureDefinitionRejectsInvalidReferencesAndBounds()
    {
        Assert.Throws<ArgumentException>(
            () =>
                new ProcedureDefinition(
                    new ProcedureDefinitionId(
                        "Stocker::BadOperation"),
                    [
                        new InvokeOperationStep(
                            new OperationId(
                                "")),
                        new CompleteProcedureStep(),
                    ]));

        Assert.Throws<ArgumentException>(
            () =>
                new ProcedureDefinition(
                    new ProcedureDefinitionId(
                        "Stocker::BadCondition"),
                    [
                        new AwaitConditionStep(
                            new ConditionId(
                                " ")),
                        new CompleteProcedureStep(),
                    ]));

        Assert.Throws<ArgumentOutOfRangeException>(
            () =>
                new ProcedureDefinition(
                    new ProcedureDefinitionId(
                        "Stocker::BadBound"),
                    [
                        new AwaitConditionWithinStep(
                            new ConditionId(
                                "Stocker::Ready"),
                            -1),
                        new CompleteProcedureStep(),
                    ]));

        Assert.Throws<ArgumentException>(
            () =>
                new ProcedureDefinition(
                    new ProcedureDefinitionId(
                        "Stocker::BadFail"),
                    [
                        new FailProcedureStep(
                            ""),
                    ]));
    }

    [Fact]
    public void M25D_ProcedureInstanceIdentityIsDeterministicAndActivationScoped()
    {
        var procedure =
            new ProcedureDefinitionId(
                "Stocker::LoadSlot");

        var first =
            ProcedureInstanceId.FromActivation(
                procedure,
                1);
        var repeated =
            ProcedureInstanceId.FromActivation(
                procedure,
                1);
        var second =
            ProcedureInstanceId.FromActivation(
                procedure,
                2);

        Assert.Equal(
            first,
            repeated);
        Assert.NotEqual(
            first,
            second);
        Assert.Equal(
            "Stocker::LoadSlot@00000000000000000001",
            first.Value);
        Assert.Equal(
            "Stocker::LoadSlot@00000000000000000002",
            second.Value);
    }

    [Fact]
    public void M25E_ProcedureInstanceIdentityRejectsMissingDefinitionAndZeroSequence()
    {
        Assert.Throws<ArgumentException>(
            () =>
                ProcedureInstanceId.FromActivation(
                    new ProcedureDefinitionId(
                        ""),
                    1));

        Assert.Throws<ArgumentOutOfRangeException>(
            () =>
                ProcedureInstanceId.FromActivation(
                    new ProcedureDefinitionId(
                        "Stocker::LoadSlot"),
                    0));
    }

    [Fact]
    public void M25F_ExistingOperationInvocationIdentityRemainsIndependent()
    {
        var operation =
            new OperationId(
                "Stocker::MoveIn");

        var invocation =
            OperationInvocationId.FromRootSpike(
                operation,
                7);

        Assert.Equal(
            "Stocker::MoveIn@00000000000000000007",
            invocation.Value);

        var procedure =
            ProcedureInstanceId.FromActivation(
                new ProcedureDefinitionId(
                    "Stocker::LoadSlot"),
                7);

        Assert.NotEqual(
            procedure.Value,
            invocation.Value);
    }
}
