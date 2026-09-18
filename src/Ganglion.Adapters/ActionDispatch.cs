using Ganglion.Core;

namespace Ganglion.Adapters;

public sealed record ActionDispatchReceipt(
    ActionExecutionId ExecutionId,
    ActionIntentId IntentId,
    ulong CorrelationSequence);

public interface IActionDispatcher
{
    ActionDispatchReceipt Dispatch(
        ActionIntent authorizedIntent);
}
