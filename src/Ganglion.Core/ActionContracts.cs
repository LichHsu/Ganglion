namespace Ganglion.Core;

public sealed record ActionIntent(
    ActionIntentId Id,
    ActionBindingId BindingId,
    string IntentType,
    ResourceId TargetResourceId,
    string Payload,
    NcsTime LogicalTimestamp,
    ulong SourceSpikeSequence,
    ulong CorrelationSequence,
    NetworkVersion NetworkVersion,
    int Priority);

public enum ActionOutcomeStatus
{
    Accepted = 0,
    Started = 1,
    Completed = 2,
    Failed = 3,
    Cancelled = 4,
}

public sealed record ActionOutcome(
    ActionOutcomeId Id,
    ActionExecutionId ExecutionId,
    ActionIntentId IntentId,
    ActionOutcomeStatus Status,
    NcsTime LogicalTimestamp,
    ulong CorrelationSequence,
    string? Detail = null);
