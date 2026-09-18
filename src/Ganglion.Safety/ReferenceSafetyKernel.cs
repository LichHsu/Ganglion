using Ganglion.Core;

namespace Ganglion.Safety;

public sealed class ReferenceSafetyKernel : ISafetyKernel
{
    private readonly SafetyPolicy policy;

    public ReferenceSafetyKernel(SafetyPolicy policy)
    {
        this.policy = policy ?? throw new ArgumentNullException(nameof(policy));
    }

    public SafetyDecision Evaluate(
        ActionIntent intent,
        SafetyContextSnapshot? context)
    {
        ArgumentNullException.ThrowIfNull(intent);

        var reasons = new List<SafetyReason>();

        if (context is null)
        {
            reasons.Add(new SafetyReason(SafetyReasonCodes.MissingContext));
        }
        else
        {
            if (intent.LogicalTimestamp < context.ObservedAt)
            {
                reasons.Add(new SafetyReason(
                    SafetyReasonCodes.ContextFromFuture));
            }

            if (intent.LogicalTimestamp > context.ValidUntil)
            {
                reasons.Add(new SafetyReason(
                    SafetyReasonCodes.StaleContext));
            }

            foreach (var factName in policy.RequiredTrueFacts)
            {
                if (!context.TryGetFact(factName, out var value))
                {
                    reasons.Add(new SafetyReason(
                        SafetyReasonCodes.RequiredFactMissing,
                        factName));
                    continue;
                }

                if (!value)
                {
                    reasons.Add(new SafetyReason(
                        SafetyReasonCodes.RequiredFactFalse,
                        factName));
                }
            }
        }

        return new SafetyDecision(
            CreateDecisionId(intent, context),
            reasons.Count == 0,
            intent.Id,
            policy.Version,
            context?.ContextVersion,
            reasons.ToArray());
    }

    private SafetyDecisionId CreateDecisionId(
        ActionIntent intent,
        SafetyContextSnapshot? context) =>
        new(
            $"{intent.Id.Value}|{policy.Version.Value}|{context?.ContextVersion ?? "missing"}");
}
