using Ganglion.Adapters;
using Ganglion.Core;
using Ganglion.Hosting;
using Ganglion.Safety;

namespace Ganglion.Control;

public enum LifecycleControlFaultKind
{
    RuntimeFault = 0,
    ArbitrationFailure = 1,
    SafetyEvaluationFailure = 2,
    DispatchFailure = 3,
    InvalidDispatchReceipt = 4,
    UnknownExecution = 5,
    InvalidActionOutcome = 6,
    ConflictingDuplicateOutcome = 7,
    FeedbackFailure = 8,
    ControlCycleLimitExceeded = 9,
}

public enum ActionOutcomeIngressStatus
{
    Accepted = 0,
    DuplicateIgnored = 1,
    Faulted = 2,
}

public sealed record LifecycleControlFault(
    LifecycleControlFaultKind Kind,
    NcsTime AtLogicalTime,
    ActionIntentId? IntentId = null,
    ActionExecutionId? ExecutionId = null,
    SemanticFault? RuntimeFault = null);

public sealed record ActionExecutionEntrySnapshot(
    ActionExecutionId ExecutionId,
    ActionIntent Intent,
    ActionOutcomeStatus? LastStatus,
    NcsTime? LastOutcomeTimestamp,
    bool Terminal);

public sealed record LifecycleControlStep(
    ControlSessionState State,
    NcsTime CurrentTime,
    RuntimeSessionStep RuntimeStep,
    IReadOnlyList<ArbitrationDecision> ArbitrationDecisions,
    IReadOnlyList<SafetyDecision> SafetyDecisions,
    IReadOnlyList<ActionDispatchReceipt> DispatchReceipts,
    LifecycleControlFault? Fault);

public sealed record LifecycleControlRunResult(
    ControlSessionState State,
    NcsTime CurrentTime,
    IReadOnlyList<LifecycleControlStep> Steps,
    LifecycleControlFault? Fault);

public sealed record ActionOutcomeIngressResult(
    ActionOutcomeIngressStatus Status,
    ActionExecutionId ExecutionId,
    ActionOutcome? Outcome,
    SemanticInput? FeedbackInput,
    LifecycleControlFault? Fault);
