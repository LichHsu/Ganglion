using Ganglion.Adapters;
using Ganglion.Core;
using Ganglion.Hosting;
using Ganglion.Safety;

namespace Ganglion.Control;

public enum ControlSessionState
{
    Active = 0,
    Faulted = 1,
    Stopped = 2,
    Reconciling = 3,
}

public enum ControlFaultKind
{
    RuntimeFault = 0,
    ArbitrationFailure = 1,
    SafetyEvaluationFailure = 2,
    ExecutorFailure = 3,
    InvalidExecutorOutcome = 4,
    FeedbackFailure = 5,
    ControlCycleLimitExceeded = 6,
}

public sealed record ControlFault(
    ControlFaultKind Kind,
    NcsTime AtLogicalTime,
    ActionIntentId? IntentId = null,
    SemanticFault? RuntimeFault = null);

public sealed record ControlStep(
    ControlSessionState State,
    NcsTime CurrentTime,
    RuntimeSessionStep RuntimeStep,
    IReadOnlyList<ArbitrationDecision> ArbitrationDecisions,
    IReadOnlyList<SafetyDecision> SafetyDecisions,
    IReadOnlyList<ActionOutcome> ActionOutcomes,
    IReadOnlyList<SemanticInput> FeedbackInputs,
    ControlFault? Fault);

public sealed record ControlRunResult(
    ControlSessionState State,
    NcsTime CurrentTime,
    IReadOnlyList<ControlStep> Steps,
    ControlFault? Fault);
