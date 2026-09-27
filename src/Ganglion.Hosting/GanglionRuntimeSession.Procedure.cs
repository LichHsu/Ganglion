using Ganglion.Compiler;
using Ganglion.Core;
using Ganglion.Equipment;

namespace Ganglion.Hosting;

public sealed partial class GanglionRuntimeSession
{
    private readonly HashSet<ProcedureInstanceId>
        procedureInstanceIds = [];

    private ActiveProcedureInstance?
        activeProcedure;

    public ProcedureInstanceSnapshot StartProcedure(
        ProcedureDefinitionId procedureId,
        ulong activationSequence)
    {
        EnsureActive();

        if (string.IsNullOrWhiteSpace(
                procedureId.Value))
        {
            throw new ArgumentException(
                "Procedure definition ID must be non-empty.",
                nameof(procedureId));
        }

        if (activeProcedure is
            {
                State:
                    not (ProcedureInstanceState.Completed or
                         ProcedureInstanceState.Failed),
            })
        {
            throw new InvalidOperationException(
                $"Procedure instance '{activeProcedure.InstanceId.Value}' is still active.");
        }

        var definitions =
            artifact.ProcedureDefinitions
            ?? throw new InvalidOperationException(
                "The active artifact does not contain Procedure definitions.");

        var definitionMatches =
            definitions
                .Where(item =>
                    item.Id == procedureId)
                .Take(2)
                .ToArray();

        if (definitionMatches.Length != 1)
        {
            throw new InvalidOperationException(
                definitionMatches.Length == 0
                    ? $"Procedure '{procedureId.Value}' is not declared by the active artifact."
                    : $"Procedure '{procedureId.Value}' is ambiguous in the active artifact.");
        }

        var projections =
            artifact.EquipmentProjection?
                .Procedures
            ?? throw new InvalidOperationException(
                "The active artifact does not contain Procedure projection metadata.");

        var projectionMatches =
            projections
                .Where(item =>
                    item.ProcedureId == procedureId)
                .Take(2)
                .ToArray();

        if (projectionMatches.Length != 1)
        {
            throw new InvalidOperationException(
                projectionMatches.Length == 0
                    ? $"Procedure '{procedureId.Value}' has no executable projection."
                    : $"Procedure '{procedureId.Value}' has ambiguous executable projection metadata.");
        }

        var instanceId =
            ProcedureInstanceId.FromActivation(
                procedureId,
                activationSequence);

        if (!procedureInstanceIds.Add(
                instanceId))
        {
            throw new InvalidOperationException(
                $"Procedure instance '{instanceId.Value}' has already been activated in this session.");
        }

        activeProcedure =
            new ActiveProcedureInstance(
                definitionMatches[0],
                projectionMatches[0],
                instanceId);

        return Snapshot(
            activeProcedure);
    }

    public ProcedureInstanceSnapshot DescribeProcedure(
        ProcedureInstanceId instanceId)
    {
        var instance =
            RequireProcedure(
                instanceId);

        return Snapshot(
            instance);
    }

    public ProcedureAdvanceResult AdvanceProcedure(
        ProcedureInstanceId instanceId,
        NcsTime logicalTimestamp,
        IReadOnlyDictionary<
            ConditionId,
            ProcedureConditionState>? conditionStates = null,
        ulong? correlationSequence = null)
    {
        EnsureActive();

        var instance =
            RequireProcedure(
                instanceId);

        if (logicalTimestamp <
            CurrentTime)
        {
            throw new ArgumentOutOfRangeException(
                nameof(logicalTimestamp),
                "Procedure logical timestamp cannot be earlier than Runtime current time.");
        }

        if (instance.State is
            ProcedureInstanceState.Completed or
            ProcedureInstanceState.Failed)
        {
            return new ProcedureAdvanceResult(
                Snapshot(
                    instance),
                []);
        }

        if (instance.State ==
            ProcedureInstanceState.Created)
        {
            instance.State =
                ProcedureInstanceState.Running;
        }

        var invocations =
            new List<OperationInvocationAdmission>();

        while (instance.State is
               ProcedureInstanceState.Running or
               ProcedureInstanceState.Waiting)
        {
            if (instance.CurrentStepIndex < 0 ||
                instance.CurrentStepIndex >=
                instance.Definition.Steps.Count)
            {
                Fail(
                    instance,
                    "Procedure progression reached an invalid step index.");
                break;
            }

            var step =
                instance.Definition.Steps[
                    instance.CurrentStepIndex];

            switch (step)
            {
                case InvokeOperationStep invoke:
                {
                    instance.State =
                        ProcedureInstanceState.Running;
                    instance.WaitDeadlineLogicalNanoseconds =
                        null;

                    var admission =
                        SubmitOperation(
                            invoke.OperationId,
                            logicalTimestamp,
                            correlationSequence);

                    instance.LastOperationInvocationId =
                        admission.InvocationId;

                    invocations.Add(
                        admission);

                    instance.CurrentStepIndex++;
                    continue;
                }

                case AwaitConditionStep awaitCondition:
                {
                    instance.WaitDeadlineLogicalNanoseconds =
                        null;

                    if (ConditionState(
                            conditionStates,
                            awaitCondition.ConditionId) ==
                        ProcedureConditionState.Satisfied)
                    {
                        instance.State =
                            ProcedureInstanceState.Running;
                        instance.CurrentStepIndex++;
                        continue;
                    }

                    instance.State =
                        ProcedureInstanceState.Waiting;
                    break;
                }

                case AwaitConditionWithinStep bounded:
                {
                    instance.WaitDeadlineLogicalNanoseconds ??=
                        checked(
                            logicalTimestamp.Nanoseconds +
                            bounded.MaxLogicalNanoseconds);

                    var state =
                        ConditionState(
                            conditionStates,
                            bounded.ConditionId);

                    if (state ==
                        ProcedureConditionState.Satisfied)
                    {
                        instance.State =
                            ProcedureInstanceState.Running;
                        instance.WaitDeadlineLogicalNanoseconds =
                            null;
                        instance.CurrentStepIndex++;
                        continue;
                    }

                    if (logicalTimestamp.Nanoseconds >=
                        instance.WaitDeadlineLogicalNanoseconds.Value)
                    {
                        Fail(
                            instance,
                            $"Condition '{bounded.ConditionId.Value}' was not satisfied within {bounded.MaxLogicalNanoseconds} logical nanoseconds.");
                        break;
                    }

                    instance.State =
                        ProcedureInstanceState.Waiting;
                    break;
                }

                case CompleteProcedureStep:
                    instance.State =
                        ProcedureInstanceState.Completed;
                    instance.Result =
                        new ProcedureResult(
                            ProcedureResultKind.Completed,
                            null);
                    instance.WaitDeadlineLogicalNanoseconds =
                        null;
                    instance.CurrentStepIndex =
                        instance.Definition.Steps.Count;
                    break;

                case FailProcedureStep fail:
                    Fail(
                        instance,
                        fail.Reason);
                    break;

                default:
                    Fail(
                        instance,
                        "Procedure progression encountered an unsupported step.");
                    break;
            }

            break;
        }

        return new ProcedureAdvanceResult(
            Snapshot(
                instance),
            invocations.ToArray());
    }

    private ProcedureRuntimeCheckpoint? CreateProcedureCheckpoint()
    {
        if (procedureInstanceIds.Count == 0 &&
            activeProcedure is null)
        {
            return null;
        }

        return new ProcedureRuntimeCheckpoint(
            procedureInstanceIds
                .OrderBy(
                    static id =>
                        id.Value,
                    StringComparer.Ordinal)
                .ToArray(),
            activeProcedure is null
                ? null
                : Snapshot(
                    activeProcedure));
    }

    private void RestoreProcedureCheckpoint(
        ProcedureRuntimeCheckpoint? checkpoint)
    {
        if (checkpoint is null)
        {
            return;
        }

        if (checkpoint.ActivatedInstanceIds is null)
        {
            throw new InvalidOperationException(
                "Procedure runtime checkpoint contains a null activated-instance collection.");
        }

        var previous =
            default(string);

        foreach (var instanceId in
                 checkpoint.ActivatedInstanceIds)
        {
            if (string.IsNullOrWhiteSpace(
                    instanceId.Value) ||
                (previous is not null &&
                 string.CompareOrdinal(
                     previous,
                     instanceId.Value) >= 0) ||
                !procedureInstanceIds.Add(
                    instanceId))
            {
                throw new InvalidOperationException(
                    "Procedure runtime checkpoint contains invalid activated-instance identity state.");
            }

            previous =
                instanceId.Value;
        }

        if (checkpoint.ActiveInstance is null)
        {
            return;
        }

        var snapshot =
            checkpoint.ActiveInstance;

        if (!procedureInstanceIds.Contains(
                snapshot.InstanceId) ||
            !Enum.IsDefined(
                typeof(ProcedureInstanceState),
                snapshot.State))
        {
            throw new InvalidOperationException(
                "Procedure runtime checkpoint contains an invalid active Procedure instance.");
        }

        var definition =
            ResolveProcedureDefinition(
                snapshot.ProcedureId);

        var projection =
            ResolveProcedureProjection(
                snapshot.ProcedureId);

        ValidateProcedureSnapshot(
            definition,
            snapshot);

        activeProcedure =
            new ActiveProcedureInstance(
                definition,
                projection,
                snapshot.InstanceId)
            {
                State =
                    snapshot.State,
                CurrentStepIndex =
                    snapshot.CurrentStepIndex,
                WaitDeadlineLogicalNanoseconds =
                    snapshot.WaitDeadlineLogicalNanoseconds,
                LastOperationInvocationId =
                    snapshot.LastOperationInvocationId,
                Result =
                    snapshot.Result,
            };
    }

    private ProcedureDefinition ResolveProcedureDefinition(
        ProcedureDefinitionId procedureId)
    {
        var matches =
            (artifact.ProcedureDefinitions ??
             throw new InvalidOperationException(
                 "The active artifact does not contain Procedure definitions."))
            .Where(item =>
                item.Id == procedureId)
            .Take(2)
            .ToArray();

        if (matches.Length != 1)
        {
            throw new InvalidOperationException(
                $"Procedure runtime checkpoint references unknown or ambiguous Procedure '{procedureId.Value}'.");
        }

        return matches[0];
    }

    private ProcedureProjection ResolveProcedureProjection(
        ProcedureDefinitionId procedureId)
    {
        var matches =
            (artifact.EquipmentProjection?.Procedures ??
             throw new InvalidOperationException(
                 "The active artifact does not contain Procedure projection metadata."))
            .Where(item =>
                item.ProcedureId == procedureId)
            .Take(2)
            .ToArray();

        if (matches.Length != 1)
        {
            throw new InvalidOperationException(
                $"Procedure runtime checkpoint references missing or ambiguous projection '{procedureId.Value}'.");
        }

        return matches[0];
    }

    private static void ValidateProcedureSnapshot(
        ProcedureDefinition definition,
        ProcedureInstanceSnapshot snapshot)
    {
        if (snapshot.CurrentStepIndex < 0 ||
            snapshot.CurrentStepIndex >
                definition.Steps.Count)
        {
            throw new InvalidOperationException(
                "Procedure runtime checkpoint contains an invalid step index.");
        }

        if (snapshot.LastOperationInvocationId is
                OperationInvocationId invocationId &&
            string.IsNullOrWhiteSpace(
                invocationId.Value))
        {
            throw new InvalidOperationException(
                "Procedure runtime checkpoint contains an invalid OperationInvocation identity.");
        }

        if (snapshot.State is
            ProcedureInstanceState.Completed or
            ProcedureInstanceState.Failed)
        {
            var expectedKind =
                snapshot.State ==
                    ProcedureInstanceState.Completed
                    ? ProcedureResultKind.Completed
                    : ProcedureResultKind.Failed;

            if (snapshot.CurrentStepIndex !=
                    definition.Steps.Count ||
                snapshot.Result is null ||
                snapshot.Result.Kind !=
                    expectedKind ||
                snapshot.WaitingConditionId is not null ||
                snapshot.WaitDeadlineLogicalNanoseconds is not null)
            {
                throw new InvalidOperationException(
                    "Procedure runtime checkpoint contains inconsistent terminal state.");
            }

            return;
        }

        if (snapshot.Result is not null ||
            snapshot.CurrentStepIndex >=
                definition.Steps.Count)
        {
            throw new InvalidOperationException(
                "Procedure runtime checkpoint contains inconsistent non-terminal state.");
        }

        var step =
            definition.Steps[
                snapshot.CurrentStepIndex];

        if (snapshot.State ==
            ProcedureInstanceState.Waiting)
        {
            var expectedCondition =
                step switch
                {
                    AwaitConditionStep item =>
                        item.ConditionId,
                    AwaitConditionWithinStep item =>
                        item.ConditionId,
                    _ =>
                        (ConditionId?)null,
                };

            if (expectedCondition is null ||
                snapshot.WaitingConditionId !=
                    expectedCondition ||
                (step is AwaitConditionStep &&
                 snapshot.WaitDeadlineLogicalNanoseconds is not null) ||
                (step is AwaitConditionWithinStep &&
                 snapshot.WaitDeadlineLogicalNanoseconds is null))
            {
                throw new InvalidOperationException(
                    "Procedure runtime checkpoint contains inconsistent wait state.");
            }

            return;
        }

        if (snapshot.WaitingConditionId is not null ||
            snapshot.WaitDeadlineLogicalNanoseconds is not null)
        {
            throw new InvalidOperationException(
                "Procedure runtime checkpoint contains wait state for a non-waiting Procedure.");
        }
    }

    private ActiveProcedureInstance RequireProcedure(
        ProcedureInstanceId instanceId)
    {
        if (string.IsNullOrWhiteSpace(
                instanceId.Value))
        {
            throw new ArgumentException(
                "Procedure instance ID must be non-empty.",
                nameof(instanceId));
        }

        if (activeProcedure is null ||
            activeProcedure.InstanceId !=
            instanceId)
        {
            throw new InvalidOperationException(
                $"Procedure instance '{instanceId.Value}' is not active in this Runtime session.");
        }

        return activeProcedure;
    }

    private static ProcedureConditionState ConditionState(
        IReadOnlyDictionary<
            ConditionId,
            ProcedureConditionState>? states,
        ConditionId conditionId)
    {
        if (states is null ||
            !states.TryGetValue(
                conditionId,
                out var state))
        {
            return ProcedureConditionState.Unknown;
        }

        if (!Enum.IsDefined(
                typeof(ProcedureConditionState),
                state))
        {
            throw new ArgumentOutOfRangeException(
                nameof(states),
                "Procedure condition state is invalid.");
        }

        return state;
    }

    private static ProcedureInstanceSnapshot Snapshot(
        ActiveProcedureInstance instance)
    {
        ConditionId? waitingCondition =
            null;

        if (instance.State ==
                ProcedureInstanceState.Waiting &&
            instance.CurrentStepIndex >= 0 &&
            instance.CurrentStepIndex <
                instance.Definition.Steps.Count)
        {
            waitingCondition =
                instance.Definition.Steps[
                    instance.CurrentStepIndex]
                switch
                {
                    AwaitConditionStep step =>
                        step.ConditionId,
                    AwaitConditionWithinStep step =>
                        step.ConditionId,
                    _ =>
                        null,
                };
        }

        return new ProcedureInstanceSnapshot(
            instance.InstanceId,
            instance.Definition.Id,
            instance.State,
            instance.CurrentStepIndex,
            waitingCondition,
            instance.WaitDeadlineLogicalNanoseconds,
            instance.LastOperationInvocationId,
            instance.Result);
    }

    private static void Fail(
        ActiveProcedureInstance instance,
        string reason)
    {
        instance.State =
            ProcedureInstanceState.Failed;
        instance.Result =
            new ProcedureResult(
                ProcedureResultKind.Failed,
                reason);
        instance.WaitDeadlineLogicalNanoseconds =
            null;
        instance.CurrentStepIndex =
            instance.Definition.Steps.Count;
    }

    private sealed class ActiveProcedureInstance
    {
        public ActiveProcedureInstance(
            ProcedureDefinition definition,
            ProcedureProjection projection,
            ProcedureInstanceId instanceId)
        {
            Definition = definition;
            Projection = projection;
            InstanceId = instanceId;
        }

        public ProcedureDefinition Definition { get; }
        public ProcedureProjection Projection { get; }
        public ProcedureInstanceId InstanceId { get; }
        public ProcedureInstanceState State { get; set; } =
            ProcedureInstanceState.Created;
        public int CurrentStepIndex { get; set; }
        public long? WaitDeadlineLogicalNanoseconds { get; set; }
        public OperationInvocationId? LastOperationInvocationId { get; set; }
        public ProcedureResult? Result { get; set; }
    }
}
