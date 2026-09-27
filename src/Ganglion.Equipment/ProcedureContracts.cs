namespace Ganglion.Equipment;

public enum ProcedureStepKind
{
    InvokeOperation = 0,
    AwaitCondition = 1,
    AwaitConditionWithin = 2,
    Complete = 3,
    Fail = 4,
}

public abstract record ProcedureStep(
    ProcedureStepKind Kind);

public sealed record InvokeOperationStep(
    OperationId OperationId)
    : ProcedureStep(
        ProcedureStepKind.InvokeOperation);

public sealed record AwaitConditionStep(
    ConditionId ConditionId)
    : ProcedureStep(
        ProcedureStepKind.AwaitCondition);

public sealed record AwaitConditionWithinStep(
    ConditionId ConditionId,
    long MaxLogicalNanoseconds)
    : ProcedureStep(
        ProcedureStepKind.AwaitConditionWithin);

public sealed record CompleteProcedureStep()
    : ProcedureStep(
        ProcedureStepKind.Complete);

public sealed record FailProcedureStep(
    string Reason)
    : ProcedureStep(
        ProcedureStepKind.Fail);

public enum ProcedureConditionState
{
    Unsatisfied = 0,
    Satisfied = 1,
    Unknown = 2,
}

public enum ProcedureInstanceState
{
    Created = 0,
    Running = 1,
    Waiting = 2,
    Completed = 3,
    Failed = 4,
}

public enum ProcedureResultKind
{
    Completed = 0,
    Failed = 1,
}

public sealed record ProcedureResult(
    ProcedureResultKind Kind,
    string? Reason);

public sealed class ProcedureDefinition
{
    public ProcedureDefinition(
        ProcedureDefinitionId id,
        IEnumerable<ProcedureStep> steps)
    {
        if (string.IsNullOrWhiteSpace(id.Value))
        {
            throw new ArgumentException(
                "Procedure definition ID must be non-empty.",
                nameof(id));
        }

        ArgumentNullException.ThrowIfNull(steps);

        var materialized =
            steps.ToArray();

        if (materialized.Length == 0)
        {
            throw new ArgumentException(
                "Procedure definition must contain at least one step.",
                nameof(steps));
        }

        for (var index = 0; index < materialized.Length; index++)
        {
            var step =
                materialized[index]
                ?? throw new ArgumentException(
                    "Procedure steps must not contain null.",
                    nameof(steps));

            ValidateStep(
                step);

            var terminal =
                step.Kind is
                    ProcedureStepKind.Complete or
                    ProcedureStepKind.Fail;

            if (terminal &&
                index != materialized.Length - 1)
            {
                throw new ArgumentException(
                    "Procedure terminal step must be the final step.",
                    nameof(steps));
            }
        }

        if (materialized[^1].Kind is not
            (ProcedureStepKind.Complete or
             ProcedureStepKind.Fail))
        {
            throw new ArgumentException(
                "Procedure definition must end in Complete or Fail.",
                nameof(steps));
        }

        Id = id;
        Steps =
            Array.AsReadOnly(
                materialized);
    }

    public ProcedureDefinitionId Id { get; }

    public IReadOnlyList<ProcedureStep> Steps { get; }

    private static void ValidateStep(
        ProcedureStep step)
    {
        switch (step)
        {
            case InvokeOperationStep invoke:
                RequireId(
                    invoke.OperationId.Value,
                    "Operation ID");
                break;

            case AwaitConditionStep awaitCondition:
                RequireId(
                    awaitCondition.ConditionId.Value,
                    "Condition ID");
                break;

            case AwaitConditionWithinStep bounded:
                RequireId(
                    bounded.ConditionId.Value,
                    "Condition ID");

                if (bounded.MaxLogicalNanoseconds < 0)
                {
                    throw new ArgumentOutOfRangeException(
                        nameof(bounded.MaxLogicalNanoseconds),
                        "Bounded await duration must be non-negative.");
                }
                break;

            case CompleteProcedureStep:
                break;

            case FailProcedureStep fail:
                if (string.IsNullOrWhiteSpace(fail.Reason))
                {
                    throw new ArgumentException(
                        "Procedure failure reason must be non-empty.",
                        nameof(fail));
                }
                break;

            default:
                throw new ArgumentException(
                    "Unknown Procedure step type.",
                    nameof(step));
        }
    }

    private static void RequireId(
        string value,
        string label)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException(
                $"{label} must be non-empty.");
        }
    }
}
