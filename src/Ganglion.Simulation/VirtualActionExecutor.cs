using Ganglion.Adapters;
using Ganglion.Core;

namespace Ganglion.Simulation;

public sealed class VirtualActionExecutor : IActionExecutor
{
    private readonly HashSet<string> failingIntentTypes;
    private readonly List<ActionIntent> invocations = [];

    public VirtualActionExecutor(
        NcsTime completionDelay,
        IEnumerable<string>? failingIntentTypes = null)
    {
        if (completionDelay <= NcsTime.Zero)
        {
            throw new ArgumentOutOfRangeException(
                nameof(completionDelay),
                "Virtual execution completion delay must be positive.");
        }

        CompletionDelay = completionDelay;
        this.failingIntentTypes = new HashSet<string>(
            failingIntentTypes ?? [],
            StringComparer.Ordinal);
    }

    public NcsTime CompletionDelay { get; }
    public IReadOnlyList<ActionIntent> Invocations => invocations;

    public IReadOnlyList<ActionOutcome> Execute(ActionIntent authorizedIntent)
    {
        ArgumentNullException.ThrowIfNull(authorizedIntent);

        invocations.Add(authorizedIntent);

        var executionId = new ActionExecutionId(
            $"{authorizedIntent.Id.Value}/execution");
        var failed = failingIntentTypes.Contains(authorizedIntent.IntentType);
        var status = failed
            ? ActionOutcomeStatus.Failed
            : ActionOutcomeStatus.Completed;

        var outcome = new ActionOutcome(
            new ActionOutcomeId(
                $"{executionId.Value}/{status.ToString().ToLowerInvariant()}"),
            executionId,
            authorizedIntent.Id,
            status,
            authorizedIntent.LogicalTimestamp + CompletionDelay,
            authorizedIntent.CorrelationSequence,
            failed ? "VirtualFailure" : null);

        return [outcome];
    }
}
