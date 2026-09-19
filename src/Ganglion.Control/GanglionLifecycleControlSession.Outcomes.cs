using Ganglion.Adapters;
using Ganglion.Core;
using Ganglion.Hosting;
using Ganglion.Safety;

namespace Ganglion.Control;

public sealed partial class GanglionLifecycleControlSession
{
    private ActionOutcomeIngressResult SubmitOutcomeCore(
        ActionOutcome outcome,
        bool autoCompleteReconciliation)
    {
        if (outcomesById.TryGetValue(
                outcome.Id,
                out var existing))
        {
            if (existing == outcome)
            {
                if (autoCompleteReconciliation)
                {
                    TryCompleteReconciliation();
                }

                return new ActionOutcomeIngressResult(
                    ActionOutcomeIngressStatus.DuplicateIgnored,
                    outcome.ExecutionId,
                    outcome,
                    null,
                    null);
            }

            var duplicateFault =
                SetFault(
                    LifecycleControlFaultKind.ConflictingDuplicateOutcome,
                    executionId:
                        outcome.ExecutionId);

            return FaultedIngress(
                outcome,
                duplicateFault);
        }

        if (!executions.TryGetValue(
                outcome.ExecutionId,
                out var entry))
        {
            var unknownFault =
                SetFault(
                    LifecycleControlFaultKind.UnknownExecution,
                    executionId:
                        outcome.ExecutionId);

            return FaultedIngress(
                outcome,
                unknownFault);
        }

        if (!ValidateOutcome(
                entry,
                outcome))
        {
            var invalidFault =
                SetFault(
                    LifecycleControlFaultKind.InvalidActionOutcome,
                    entry.Intent.Id,
                    entry.ExecutionId);

            return FaultedIngress(
                outcome,
                invalidFault);
        }

        outcomesById.Add(
            outcome.Id,
            outcome);
        outcomeHistory.Add(
            outcome);
        entry.Accept(outcome);

        SemanticInput? feedback = null;

        try
        {
            feedback =
                outcomeFeedbackAdapter.Encode(
                    outcome);

            if (feedback is not null)
            {
                runtimeSession.Submit(
                    feedback);

                feedbackHistory.Add(
                    feedback);
            }
        }
        catch
        {
            var feedbackFault =
                SetFault(
                    LifecycleControlFaultKind.FeedbackFailure,
                    entry.Intent.Id,
                    entry.ExecutionId);

            return new ActionOutcomeIngressResult(
                ActionOutcomeIngressStatus.Faulted,
                outcome.ExecutionId,
                outcome,
                null,
                feedbackFault);
        }

        if (autoCompleteReconciliation)
        {
            TryCompleteReconciliation();
        }

        return new ActionOutcomeIngressResult(
            ActionOutcomeIngressStatus.Accepted,
            outcome.ExecutionId,
            outcome,
            feedback,
            null);
    }
}
