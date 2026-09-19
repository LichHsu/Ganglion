using Ganglion.Adapters;
using Ganglion.Core;
using Ganglion.Hosting;
using Ganglion.Safety;

namespace Ganglion.Control;

public sealed partial class GanglionLifecycleControlSession
{
    private bool ValidateDispatchReceipt(
        ActionIntent intent,
        ActionDispatchReceipt receipt) =>
        !string.IsNullOrWhiteSpace(
            receipt.ExecutionId.Value) &&
        receipt.IntentId ==
            intent.Id &&
        receipt.CorrelationSequence ==
            intent.CorrelationSequence &&
        !executions.ContainsKey(
            receipt.ExecutionId);

    private bool ValidateOutcome(
        ExecutionEntry entry,
        ActionOutcome outcome)
    {
        if (!ValidateOutcomeIdentity(
                entry,
                outcome) ||
            outcome.LogicalTimestamp <=
                runtimeSession.CurrentTime)
        {
            return false;
        }

        if (entry.LastOutcomeTimestamp is { } previous &&
            outcome.LogicalTimestamp < previous)
        {
            return false;
        }

        return IsLegalTransition(
            entry.LastStatus,
            outcome.Status);
    }

    private static bool ValidateHistoricalOutcome(
        ExecutionEntry entry,
        ActionOutcome outcome)
    {
        if (!ValidateOutcomeIdentity(
                entry,
                outcome))
        {
            return false;
        }

        if (entry.LastOutcomeTimestamp is { } previous &&
            outcome.LogicalTimestamp < previous)
        {
            return false;
        }

        return IsLegalTransition(
            entry.LastStatus,
            outcome.Status);
    }

    private static bool ValidateOutcomeIdentity(
        ExecutionEntry entry,
        ActionOutcome outcome) =>
        !string.IsNullOrWhiteSpace(
            outcome.Id.Value) &&
        Enum.IsDefined(
            typeof(ActionOutcomeStatus),
            outcome.Status) &&
        outcome.IntentId ==
            entry.Intent.Id &&
        outcome.CorrelationSequence ==
            entry.Intent.CorrelationSequence;

    private static bool IsLegalTransition(
        ActionOutcomeStatus? previous,
        ActionOutcomeStatus next)
    {
        if (previous is null)
        {
            return true;
        }

        return previous.Value switch
        {
            ActionOutcomeStatus.Accepted =>
                next is
                    ActionOutcomeStatus.Started or
                    ActionOutcomeStatus.Completed or
                    ActionOutcomeStatus.Failed or
                    ActionOutcomeStatus.Cancelled,

            ActionOutcomeStatus.Started =>
                next is
                    ActionOutcomeStatus.Completed or
                    ActionOutcomeStatus.Failed or
                    ActionOutcomeStatus.Cancelled,

            ActionOutcomeStatus.Completed or
            ActionOutcomeStatus.Failed or
            ActionOutcomeStatus.Cancelled =>
                false,

            _ => false,
        };
    }

    private static bool ValidateReconciliationResult(
        ExecutionEntry entry,
        ActionExecutionReconciliationResult result)
    {
        if (result.ExecutionId !=
                entry.ExecutionId ||
            !Enum.IsDefined(
                typeof(ActionExecutionReconciliationDisposition),
                result.Disposition) ||
            result.Outcomes is null)
        {
            return false;
        }

        if (result.Disposition !=
                ActionExecutionReconciliationDisposition.Confirmed &&
            result.Outcomes.Count != 0)
        {
            return false;
        }

        return result.Outcomes.All(
            outcome =>
                outcome is not null &&
                outcome.ExecutionId ==
                    entry.ExecutionId);
    }

    private static void ValidateArbitration(
        IReadOnlyList<ActionIntent> intents,
        IReadOnlyList<ArbitrationDecision>? decisions)
    {
        if (decisions is null ||
            decisions.Count != intents.Count)
        {
            throw new InvalidOperationException(
                "Arbiter did not return exactly one decision per intent.");
        }

        var expected =
            intents.ToDictionary(
                static intent =>
                    intent.Id);

        var seen =
            new HashSet<ActionIntentId>();

        foreach (var decision in decisions)
        {
            if (decision is null ||
                !Enum.IsDefined(
                    typeof(ArbitrationStatus),
                    decision.Status) ||
                !expected.TryGetValue(
                    decision.Intent.Id,
                    out var original) ||
                decision.Intent != original ||
                !seen.Add(
                    decision.Intent.Id))
            {
                throw new InvalidOperationException(
                    "Arbiter returned an invalid decision set.");
            }
        }
    }

    private static void ValidateSafetyDecision(
        ActionIntent intent,
        SafetyDecision? decision)
    {
        if (decision is null ||
            decision.IntentId != intent.Id ||
            string.IsNullOrWhiteSpace(
                decision.Id.Value) ||
            string.IsNullOrWhiteSpace(
                decision.PolicyVersion.Value) ||
            decision.Reasons is null)
        {
            throw new InvalidOperationException(
                "Safety Kernel returned an invalid decision.");
        }
    }

    private LifecycleControlStep CreateStep(
        RuntimeSessionStep runtimeStep,
        IReadOnlyList<ArbitrationDecision> arbitration,
        IReadOnlyList<SafetyDecision> safety,
        IReadOnlyList<ActionDispatchReceipt> receipts,
        LifecycleControlFault? stepFault = null) =>
        new(
            state,
            CurrentTime,
            runtimeStep,
            arbitration.ToArray(),
            safety.ToArray(),
            receipts.ToArray(),
            stepFault ?? fault);

    private ActionOutcomeIngressResult FaultedIngress(
        ActionOutcome outcome,
        LifecycleControlFault ingressFault) =>
        new(
            ActionOutcomeIngressStatus.Faulted,
            outcome.ExecutionId,
            outcome,
            null,
            ingressFault);

    private ActionLifecycleReconciliationResult
        ReconciliationFaulted(
            IReadOnlyList<ActionExecutionId> queried,
            IReadOnlyList<ActionOutcome> accepted,
            IReadOnlyList<SemanticInput> feedback,
            LifecycleControlFault reconcileFault) =>
        new(
            ActionLifecycleReconciliationStatus.Faulted,
            queried.ToArray(),
            accepted.ToArray(),
            feedback.ToArray(),
            reconcileFault);

    private void TryCompleteReconciliation()
    {
        if (state !=
            ControlSessionState.Reconciling)
        {
            return;
        }

        if (executions.Values.All(
                static item =>
                    item.Terminal))
        {
            state =
                ControlSessionState.Active;
        }
    }

    private LifecycleControlFault SetFault(
        LifecycleControlFaultKind kind,
        ActionIntentId? intentId = null,
        ActionExecutionId? executionId = null,
        SemanticFault? runtimeFault = null)
    {
        if (fault is not null)
        {
            return fault;
        }

        fault =
            new LifecycleControlFault(
                kind,
                CurrentTime,
                intentId,
                executionId,
                runtimeFault);

        state =
            ControlSessionState.Faulted;

        return fault;
    }

    private void EnsureActive()
    {
        if (state !=
            ControlSessionState.Active)
        {
            throw new InvalidOperationException(
                $"Lifecycle control session is '{state}' and cannot execute this operation.");
        }
    }

    private void EnsureCheckpointable()
    {
        if (state is not
            (ControlSessionState.Active or
             ControlSessionState.Reconciling))
        {
            throw new InvalidOperationException(
                $"Lifecycle control session is '{state}' and cannot create a recovery checkpoint.");
        }
    }

    private void EnsureReconciling()
    {
        if (state !=
                ControlSessionState.Reconciling ||
            recoverableDispatcher is null)
        {
            throw new InvalidOperationException(
                $"Lifecycle control session is '{state}' and cannot reconcile.");
        }
    }

    private void EnsureOutcomeIngressAllowed()
    {
        if (state is not
            (ControlSessionState.Active or
             ControlSessionState.Reconciling))
        {
            throw new InvalidOperationException(
                $"Lifecycle control session is '{state}' and cannot accept outcome evidence.");
        }
    }

    private sealed class ExecutionEntry(
        ActionExecutionId executionId,
        ActionIntent intent)
    {
        public ActionExecutionId ExecutionId { get; } =
            executionId;

        public ActionIntent Intent { get; } =
            intent;

        public ActionOutcomeStatus? LastStatus
        {
            get;
            private set;
        }

        public NcsTime? LastOutcomeTimestamp
        {
            get;
            private set;
        }

        public bool Terminal =>
            LastStatus is
                ActionOutcomeStatus.Completed or
                ActionOutcomeStatus.Failed or
                ActionOutcomeStatus.Cancelled;

        public void Accept(
            ActionOutcome outcome)
        {
            LastStatus =
                outcome.Status;
            LastOutcomeTimestamp =
                outcome.LogicalTimestamp;
        }

        public ActionExecutionEntrySnapshot Snapshot() =>
            new(
                ExecutionId,
                Intent,
                LastStatus,
                LastOutcomeTimestamp,
                Terminal);
    }
}
