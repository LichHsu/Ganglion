using Ganglion.Adapters;
using Ganglion.Core;

namespace Ganglion.Hardware;

public sealed class ReferenceRecoverableHardwareDispatcher
    : IRecoverableActionDispatcher
{
    private readonly Dictionary<ActionIntentId,
        ActionDispatchReceipt> byIntent = [];

    private readonly Dictionary<ActionExecutionId,
        ActionDispatchReceipt> byExecution = [];

    private readonly Dictionary<ActionExecutionId,
        List<ActionOutcome>> outcomes = [];

    private readonly Dictionary<ActionOutcomeId,
        ActionOutcome> outcomesById = [];

    public int ExternalCreateCount
    {
        get;
        private set;
    }

    public IReadOnlyList<ActionDispatchReceipt>
        Executions =>
        byExecution.Values
            .OrderBy(
                static receipt =>
                    receipt.ExecutionId.Value,
                StringComparer.Ordinal)
            .ToArray();

    public ActionDispatchReceipt Dispatch(
        ActionIntent authorizedIntent)
    {
        ArgumentNullException.ThrowIfNull(
            authorizedIntent);

        if (byIntent.ContainsKey(
                authorizedIntent.Id))
        {
            throw new InvalidOperationException(
                $"Action intent '{authorizedIntent.Id.Value}' already has an external execution.");
        }

        return Create(
            authorizedIntent);
    }

    public ActionDispatchResolution DispatchOrRecover(
        ActionIntent authorizedIntent)
    {
        ArgumentNullException.ThrowIfNull(
            authorizedIntent);

        if (byIntent.TryGetValue(
                authorizedIntent.Id,
                out var existing))
        {
            return new ActionDispatchResolution(
                ActionDispatchResolutionKind.Existing,
                existing);
        }

        return new ActionDispatchResolution(
            ActionDispatchResolutionKind.Created,
            Create(
                authorizedIntent));
    }

    public ActionExecutionReconciliationResult Reconcile(
        ActionExecutionReconciliationRequest request)
    {
        ArgumentNullException.ThrowIfNull(
            request);

        if (!byExecution.TryGetValue(
                request.ExecutionId,
                out var receipt) ||
            receipt.IntentId !=
                request.Intent.Id ||
            receipt.CorrelationSequence !=
                request.Intent.CorrelationSequence)
        {
            return new ActionExecutionReconciliationResult(
                request.ExecutionId,
                ActionExecutionReconciliationDisposition.Missing,
                []);
        }

        var evidence =
            outcomes.TryGetValue(
                request.ExecutionId,
                out var stored)
                ? stored
                    .OrderBy(
                        static outcome =>
                            outcome.LogicalTimestamp)
                    .ThenBy(
                        static outcome =>
                            outcome.Id.Value,
                        StringComparer.Ordinal)
                    .ToArray()
                : [];

        return new ActionExecutionReconciliationResult(
            request.ExecutionId,
            ActionExecutionReconciliationDisposition.Confirmed,
            evidence);
    }

    public HardwareOutcomeRecordStatus RecordOutcome(
        ActionOutcome outcome)
    {
        ArgumentNullException.ThrowIfNull(
            outcome);

        if (outcomesById.TryGetValue(
                outcome.Id,
                out var existing))
        {
            if (existing == outcome)
            {
                return HardwareOutcomeRecordStatus.DuplicateIgnored;
            }

            throw new InvalidOperationException(
                $"Action outcome ID '{outcome.Id.Value}' conflicts with existing evidence.");
        }

        if (!byExecution.TryGetValue(
                outcome.ExecutionId,
                out var receipt))
        {
            throw new InvalidOperationException(
                $"Unknown hardware execution '{outcome.ExecutionId.Value}'.");
        }

        if (string.IsNullOrWhiteSpace(
                outcome.Id.Value) ||
            !Enum.IsDefined(
                typeof(ActionOutcomeStatus),
                outcome.Status) ||
            outcome.IntentId !=
                receipt.IntentId ||
            outcome.CorrelationSequence !=
                receipt.CorrelationSequence)
        {
            throw new InvalidOperationException(
                "Action outcome does not match the hardware execution identity.");
        }

        outcomesById.Add(
            outcome.Id,
            outcome);

        if (!outcomes.TryGetValue(
                outcome.ExecutionId,
                out var executionOutcomes))
        {
            executionOutcomes = [];
            outcomes.Add(
                outcome.ExecutionId,
                executionOutcomes);
        }

        executionOutcomes.Add(
            outcome);

        return HardwareOutcomeRecordStatus.Accepted;
    }

    private ActionDispatchReceipt Create(
        ActionIntent intent)
    {
        var receipt =
            new ActionDispatchReceipt(
                new ActionExecutionId(
                    $"hardware:{intent.Id.Value}"),
                intent.Id,
                intent.CorrelationSequence);

        if (byExecution.ContainsKey(
                receipt.ExecutionId))
        {
            throw new InvalidOperationException(
                "Deterministic hardware execution ID collision.");
        }

        byIntent.Add(
            intent.Id,
            receipt);
        byExecution.Add(
            receipt.ExecutionId,
            receipt);
        ExternalCreateCount++;

        return receipt;
    }
}
