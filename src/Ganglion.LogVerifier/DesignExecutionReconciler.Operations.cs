using Ganglion.Analysis;
using Ganglion.LogSchema;

namespace Ganglion.LogVerifier;

public sealed record DesignExecutionOperationReconciliationResult
{
    private DesignExecutionOperationReconciliationResult(
        DesignExecutionIdentityReconciliationResult identity,
        IReadOnlyList<DesignExecutionOperationEvidence> operationEvidence)
    {
        Identity = identity;
        OperationEvidence = operationEvidence;
    }

    public bool Success =>
        Identity.Success;

    public DesignExecutionIdentityReconciliationResult Identity { get; }

    public IReadOnlyList<DesignExecutionOperationEvidence> OperationEvidence { get; }

    internal static DesignExecutionOperationReconciliationResult Succeeded(
        DesignExecutionIdentityReconciliationResult identity,
        IEnumerable<DesignExecutionOperationEvidence> operationEvidence)
    {
        ArgumentNullException.ThrowIfNull(
            identity);
        ArgumentNullException.ThrowIfNull(
            operationEvidence);

        if (!identity.Success)
        {
            throw new InvalidOperationException(
                "Successful Operation reconciliation requires successful identity reconciliation.");
        }

        var normalized =
            operationEvidence
                .Select(
                    item =>
                        item ??
                        throw new InvalidOperationException(
                            "Operation evidence must be non-null."))
                .OrderBy(
                    static item =>
                        item.OperationId,
                    StringComparer.Ordinal)
                .ToArray();

        if (normalized
                .Select(
                    static item =>
                        item.OperationId)
                .Distinct(
                    StringComparer.Ordinal)
                .Count() !=
            normalized.Length)
        {
            throw new InvalidOperationException(
                "Operation evidence IDs must be unique.");
        }

        return new DesignExecutionOperationReconciliationResult(
            identity,
            normalized);
    }

    internal static DesignExecutionOperationReconciliationResult Failed(
        DesignExecutionIdentityReconciliationResult identity)
    {
        ArgumentNullException.ThrowIfNull(
            identity);

        if (identity.Success)
        {
            throw new InvalidOperationException(
                "Failed Operation reconciliation requires failed identity reconciliation.");
        }

        return new DesignExecutionOperationReconciliationResult(
            identity,
            []);
    }
}

public static partial class DesignExecutionReconciler
{
    public static DesignExecutionOperationReconciliationResult
        ReconcileOperations(
            CapabilityUsageReport capabilityReport,
            ReadOnlySpan<byte> logBytes,
            ReadOnlySpan<byte> patternBytes)
    {
        var preparation =
            Prepare(
                capabilityReport,
                logBytes,
                patternBytes);

        if (!preparation.Identity.Success)
        {
            return DesignExecutionOperationReconciliationResult.Failed(
                preparation.Identity);
        }

        var context =
            preparation.Context ??
            throw new InvalidOperationException(
                "Successful reconciliation preparation requires context.");

        return ReconcileOperations(
            preparation.Identity,
            context);
    }

    private static DesignExecutionOperationReconciliationResult
        ReconcileOperations(
            DesignExecutionIdentityReconciliationResult identity,
            DesignExecutionReconciliationContext context)
    {

        var projection =
            RequireEquipmentProjection(
                context.Pattern);

        var operationByActionBinding =
            new Dictionary<string, string>(
                StringComparer.Ordinal);

        foreach (var operation in projection.Operations)
        {
            foreach (var bindingId in operation.ActionBindingIds)
            {
                if (!operationByActionBinding.TryAdd(
                        bindingId.Value,
                        operation.OperationId.Value))
                {
                    throw new InvalidOperationException(
                        "Canonical Equipment projection contains duplicate Operation ActionBinding identity.");
                }
            }
        }

        var producedByOperation =
            projection.Operations
                .ToDictionary(
                    static operation =>
                        operation.OperationId.Value,
                    static _ =>
                        new List<ProducedIntentEvidence>(),
                    StringComparer.Ordinal);

        foreach (var record in context.Log.Records)
        {
            if (record.RecordType !=
                ExecutionLogRecordType.ActionIntentProduced)
            {
                continue;
            }

            if (!TryRequiredAttribute(
                    record,
                    "intentId",
                    out var intentId) ||
                !TryRequiredAttribute(
                    record,
                    "bindingId",
                    out var bindingId) ||
                !operationByActionBinding.TryGetValue(
                    bindingId,
                    out var operationId))
            {
                continue;
            }

            producedByOperation[operationId]
                .Add(
                    new ProducedIntentEvidence(
                        intentId,
                        record.Sequence));
        }

        var arbitrationByIntent =
            RecordSequencesByIntent(
                context.Log.Records,
                ExecutionLogRecordType.ArbitrationDecision);

        var safetyByIntent =
            RecordSequencesByIntent(
                context.Log.Records,
                ExecutionLogRecordType.SafetyDecision);

        var dispatchesByIntent =
            DispatchEvidenceByIntent(
                context.Log.Records);

        var outcomesByIntentAndExecution =
            OutcomeEvidenceByIntentAndExecution(
                context.Log.Records);

        var evidence =
            projection.Operations
                .Select(
                    operation =>
                    {
                        var produced =
                            producedByOperation[
                                operation.OperationId.Value];

                        var intents =
                            produced
                                .Select(
                                    item =>
                                    {
                                        arbitrationByIntent.TryGetValue(
                                            item.IntentId,
                                            out var arbitration);

                                        safetyByIntent.TryGetValue(
                                            item.IntentId,
                                            out var safety);

                                        dispatchesByIntent.TryGetValue(
                                            item.IntentId,
                                            out var dispatches);

                                        arbitration ??=
                                            [];
                                        safety ??=
                                            [];
                                        dispatches ??=
                                            [];

                                        var outcomes =
                                            dispatches
                                                .SelectMany(
                                                    dispatch =>
                                                        outcomesByIntentAndExecution
                                                            .TryGetValue(
                                                                (
                                                                    item.IntentId,
                                                                    dispatch.ExecutionId),
                                                                out var sequences)
                                                            ? sequences
                                                            : [])
                                                .Distinct()
                                                .OrderBy(
                                                    static sequence =>
                                                        sequence)
                                                .ToArray();

                                        return new DesignExecutionIntentEvidence(
                                            item.IntentId,
                                            item.ProducedRecordSequence,
                                            arbitration,
                                            safety,
                                            dispatches
                                                .Select(
                                                    static dispatch =>
                                                        dispatch.RecordSequence)
                                                .ToArray(),
                                            outcomes);
                                    })
                                .ToArray();

                        return new DesignExecutionOperationEvidence(
                            operation.OperationId.Value,
                            DesignExecutionEvidenceAvailability.Complete,
                            intents.Length == 0
                                ? DesignExecutionObservationState
                                    .NotObservedInEvidence
                                : DesignExecutionObservationState
                                    .Observed,
                            intents);
                    })
                .ToArray();

        return DesignExecutionOperationReconciliationResult.Succeeded(
            identity,
            evidence);
    }

    private static Dictionary<string, IReadOnlyList<ulong>>
        RecordSequencesByIntent(
            IReadOnlyList<ExecutionLogRecord> records,
            ExecutionLogRecordType recordType)
    {
        return records
            .Where(
                record =>
                    record.RecordType ==
                    recordType)
            .Select(
                record =>
                    TryRequiredAttribute(
                        record,
                        "intentId",
                        out var intentId)
                        ? new IntentRecordEvidence(
                            intentId,
                            record.Sequence)
                        : null)
            .Where(
                static item =>
                    item is not null)
            .Cast<IntentRecordEvidence>()
            .GroupBy(
                static item =>
                    item.IntentId,
                StringComparer.Ordinal)
            .ToDictionary(
                static group =>
                    group.Key,
                static group =>
                    (IReadOnlyList<ulong>)group
                        .Select(
                            static item =>
                                item.RecordSequence)
                        .Distinct()
                        .OrderBy(
                            static sequence =>
                                sequence)
                        .ToArray(),
                StringComparer.Ordinal);
    }

    private static Dictionary<string, IReadOnlyList<DispatchRecordEvidence>>
        DispatchEvidenceByIntent(
            IReadOnlyList<ExecutionLogRecord> records)
    {
        return records
            .Where(
                static record =>
                    record.RecordType ==
                    ExecutionLogRecordType.ActionDispatched)
            .Select(
                record =>
                {
                    if (!TryRequiredAttribute(
                            record,
                            "intentId",
                            out var intentId) ||
                        !TryRequiredAttribute(
                            record,
                            "executionId",
                            out var executionId))
                    {
                        return null;
                    }

                    return new DispatchRecordEvidence(
                        intentId,
                        executionId,
                        record.Sequence);
                })
            .Where(
                static item =>
                    item is not null)
            .Cast<DispatchRecordEvidence>()
            .GroupBy(
                static item =>
                    item.IntentId,
                StringComparer.Ordinal)
            .ToDictionary(
                static group =>
                    group.Key,
                static group =>
                    (IReadOnlyList<DispatchRecordEvidence>)group
                        .OrderBy(
                            static item =>
                                item.RecordSequence)
                        .ToArray(),
                StringComparer.Ordinal);
    }

    private static Dictionary<(string IntentId, string ExecutionId),
        IReadOnlyList<ulong>>
        OutcomeEvidenceByIntentAndExecution(
            IReadOnlyList<ExecutionLogRecord> records)
    {
        return records
            .Where(
                static record =>
                    record.RecordType ==
                    ExecutionLogRecordType.ActionOutcomeAccepted)
            .Select(
                record =>
                {
                    if (!TryRequiredAttribute(
                            record,
                            "intentId",
                            out var intentId) ||
                        !TryRequiredAttribute(
                            record,
                            "executionId",
                            out var executionId))
                    {
                        return null;
                    }

                    return new OutcomeRecordEvidence(
                        intentId,
                        executionId,
                        record.Sequence);
                })
            .Where(
                static item =>
                    item is not null)
            .Cast<OutcomeRecordEvidence>()
            .GroupBy(
                static item =>
                    (
                        item.IntentId,
                        item.ExecutionId))
            .ToDictionary(
                static group =>
                    group.Key,
                static group =>
                    (IReadOnlyList<ulong>)group
                        .Select(
                            static item =>
                                item.RecordSequence)
                        .Distinct()
                        .OrderBy(
                            static sequence =>
                                sequence)
                        .ToArray());
    }

    private static bool TryRequiredAttribute(
        ExecutionLogRecord record,
        string name,
        out string value)
    {
        if (record.Attributes.TryGetValue(
                name,
                out var candidate) &&
            !string.IsNullOrEmpty(
                candidate))
        {
            value = candidate;
            return true;
        }

        value = string.Empty;
        return false;
    }

    private sealed record ProducedIntentEvidence(
        string IntentId,
        ulong ProducedRecordSequence);

    private sealed record IntentRecordEvidence(
        string IntentId,
        ulong RecordSequence);

    private sealed record DispatchRecordEvidence(
        string IntentId,
        string ExecutionId,
        ulong RecordSequence);

    private sealed record OutcomeRecordEvidence(
        string IntentId,
        string ExecutionId,
        ulong RecordSequence);
}
