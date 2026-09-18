using Ganglion.Core;

namespace Ganglion.Adapters;

public enum ActionDispatchResolutionKind
{
    Created = 0,
    Existing = 1,
}

public sealed record ActionDispatchResolution(
    ActionDispatchResolutionKind Kind,
    ActionDispatchReceipt Receipt);

public sealed record ActionExecutionReconciliationRequest(
    ActionExecutionId ExecutionId,
    ActionIntent Intent,
    ActionOutcomeStatus? LastStatus,
    NcsTime? LastOutcomeTimestamp);

public enum ActionExecutionReconciliationDisposition
{
    Confirmed = 0,
    Missing = 1,
    Ambiguous = 2,
}

public sealed record ActionExecutionReconciliationResult(
    ActionExecutionId ExecutionId,
    ActionExecutionReconciliationDisposition Disposition,
    IReadOnlyList<ActionOutcome> Outcomes);

public interface IRecoverableActionDispatcher
    : IActionDispatcher
{
    ActionDispatchResolution DispatchOrRecover(
        ActionIntent authorizedIntent);

    ActionExecutionReconciliationResult Reconcile(
        ActionExecutionReconciliationRequest request);
}
