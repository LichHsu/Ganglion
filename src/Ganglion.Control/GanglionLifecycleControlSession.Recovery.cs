using Ganglion.Adapters;
using Ganglion.Core;
using Ganglion.Hosting;
using Ganglion.Safety;

namespace Ganglion.Control;

public sealed partial class GanglionLifecycleControlSession
{
    private void RestoreLedger(
        ActionLifecycleRecoveryCheckpoint checkpoint,
        NetworkVersion networkVersion)
    {
        if (checkpoint.ExecutionLedger is null ||
            checkpoint.AcceptedOutcomes is null)
        {
            throw new InvalidOperationException(
                "Recovery checkpoint contains null collections.");
        }

        var snapshots =
            new Dictionary<ActionExecutionId,
                ActionExecutionEntrySnapshot>();

        foreach (var snapshot in
                 checkpoint.ExecutionLedger)
        {
            if (snapshot is null ||
                string.IsNullOrWhiteSpace(
                    snapshot.ExecutionId.Value) ||
                string.IsNullOrWhiteSpace(
                    snapshot.Intent.Id.Value) ||
                snapshot.Intent.NetworkVersion !=
                    networkVersion ||
                !snapshots.TryAdd(
                    snapshot.ExecutionId,
                    snapshot))
            {
                throw new InvalidOperationException(
                    "Recovery checkpoint contains an invalid execution ledger entry.");
            }

            executions.Add(
                snapshot.ExecutionId,
                new ExecutionEntry(
                    snapshot.ExecutionId,
                    snapshot.Intent));
        }

        foreach (var outcome in
                 checkpoint.AcceptedOutcomes)
        {
            if (outcome is null ||
                string.IsNullOrWhiteSpace(
                    outcome.Id.Value) ||
                !outcomesById.TryAdd(
                    outcome.Id,
                    outcome) ||
                !executions.TryGetValue(
                    outcome.ExecutionId,
                    out var entry) ||
                !ValidateHistoricalOutcome(
                    entry,
                    outcome))
            {
                throw new InvalidOperationException(
                    "Recovery checkpoint contains invalid accepted-outcome history.");
            }

            outcomeHistory.Add(
                outcome);
            entry.Accept(outcome);
        }

        foreach (var pair in snapshots)
        {
            var reconstructed =
                executions[pair.Key];
            var snapshot =
                pair.Value;

            if (reconstructed.LastStatus !=
                    snapshot.LastStatus ||
                reconstructed.LastOutcomeTimestamp !=
                    snapshot.LastOutcomeTimestamp ||
                reconstructed.Terminal !=
                    snapshot.Terminal)
            {
                throw new InvalidOperationException(
                    "Recovery checkpoint execution ledger does not match accepted-outcome history.");
            }
        }

        foreach (var entry in executions.Values
                     .OrderBy(
                         static item =>
                             item.ExecutionId.Value,
                         StringComparer.Ordinal))
        {
            dispatchHistory.Add(
                new ActionDispatchReceipt(
                    entry.ExecutionId,
                    entry.Intent.Id,
                    entry.Intent.CorrelationSequence));
        }
    }
}
