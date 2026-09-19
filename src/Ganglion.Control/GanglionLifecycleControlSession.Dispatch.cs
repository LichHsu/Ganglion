using Ganglion.Adapters;
using Ganglion.Core;
using Ganglion.Hosting;
using Ganglion.Safety;

namespace Ganglion.Control;

public sealed partial class GanglionLifecycleControlSession
{
    private LifecycleControlStep ProcessRuntimeStep(
        RuntimeSessionStep runtimeStep,
        SafetyContextSnapshot? safetyContext)
    {
        var arbitration =
            new List<ArbitrationDecision>();
        var safety =
            new List<SafetyDecision>();
        var receipts =
            new List<ActionDispatchReceipt>();

        var intents =
            runtimeStep.NewActionIntents;

        if (intents.Count == 0)
        {
            return CreateStep(
                runtimeStep,
                arbitration,
                safety,
                receipts);
        }

        IReadOnlyList<ArbitrationDecision>
            decisions;

        try
        {
            decisions =
                arbiter.Arbitrate(
                    intents);

            ValidateArbitration(
                intents,
                decisions);
        }
        catch
        {
            var arbitrationFault =
                SetFault(
                    LifecycleControlFaultKind.ArbitrationFailure);

            return CreateStep(
                runtimeStep,
                arbitration,
                safety,
                receipts,
                arbitrationFault);
        }

        arbitration.AddRange(decisions);
        arbitrationHistory.AddRange(
            decisions);

        var existingRecovered =
            false;

        foreach (var arbitrationDecision
                 in decisions)
        {
            if (arbitrationDecision.Status !=
                ArbitrationStatus.Selected)
            {
                continue;
            }

            var intent =
                arbitrationDecision.Intent;

            SafetyDecision safetyDecision;

            try
            {
                safetyDecision =
                    safetyKernel.Evaluate(
                        intent,
                        safetyContext);

                ValidateSafetyDecision(
                    intent,
                    safetyDecision);
            }
            catch
            {
                var safetyFault =
                    SetFault(
                        LifecycleControlFaultKind.SafetyEvaluationFailure,
                        intent.Id);

                return CreateStep(
                    runtimeStep,
                    arbitration,
                    safety,
                    receipts,
                    safetyFault);
            }

            safety.Add(
                safetyDecision);
            safetyHistory.Add(
                safetyDecision);

            if (!safetyDecision.Allowed)
            {
                continue;
            }

            ActionDispatchReceipt receipt;

            try
            {
                if (replaySafeDispatch)
                {
                    var resolution =
                        recoverableDispatcher!.DispatchOrRecover(
                            intent)
                        ?? throw new InvalidOperationException(
                            "Recoverable dispatcher returned null.");

                    if (!Enum.IsDefined(
                            typeof(ActionDispatchResolutionKind),
                            resolution.Kind) ||
                        resolution.Receipt is null)
                    {
                        throw new InvalidOperationException(
                            "Recoverable dispatcher returned an invalid resolution.");
                    }

                    receipt =
                        resolution.Receipt;

                    if (resolution.Kind ==
                        ActionDispatchResolutionKind.Existing)
                    {
                        existingRecovered = true;
                    }
                }
                else
                {
                    receipt =
                        dispatcher.Dispatch(
                            intent)
                        ?? throw new InvalidOperationException(
                            "Dispatcher returned null.");
                }
            }
            catch
            {
                var dispatchFault =
                    SetFault(
                        LifecycleControlFaultKind.DispatchFailure,
                        intent.Id);

                return CreateStep(
                    runtimeStep,
                    arbitration,
                    safety,
                    receipts,
                    dispatchFault);
            }

            if (!ValidateDispatchReceipt(
                    intent,
                    receipt))
            {
                var receiptFault =
                    SetFault(
                        LifecycleControlFaultKind.InvalidDispatchReceipt,
                        intent.Id,
                        receipt.ExecutionId);

                return CreateStep(
                    runtimeStep,
                    arbitration,
                    safety,
                    receipts,
                    receiptFault);
            }

            var entry =
                new ExecutionEntry(
                    receipt.ExecutionId,
                    intent);

            executions.Add(
                receipt.ExecutionId,
                entry);
            dispatchHistory.Add(
                receipt);
            receipts.Add(
                receipt);
        }

        if (existingRecovered &&
            state ==
            ControlSessionState.Active)
        {
            state =
                ControlSessionState.Reconciling;
        }

        return CreateStep(
            runtimeStep,
            arbitration,
            safety,
            receipts);
    }
}
