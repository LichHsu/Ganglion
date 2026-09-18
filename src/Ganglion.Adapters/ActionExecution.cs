using Ganglion.Core;

namespace Ganglion.Adapters;

public interface IActionExecutor
{
    IReadOnlyList<ActionOutcome> Execute(ActionIntent authorizedIntent);
}
