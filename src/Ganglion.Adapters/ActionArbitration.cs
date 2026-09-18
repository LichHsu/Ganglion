using Ganglion.Core;

namespace Ganglion.Adapters;

public enum ArbitrationStatus
{
    Selected = 0,
    Rejected = 1,
}

public static class ArbitrationReasonCodes
{
    public const string Selected = "Selected";
    public const string ResourceConflict = "ResourceConflict";
}

public sealed record ArbitrationDecision(
    ActionIntent Intent,
    ArbitrationStatus Status,
    string ReasonCode);

public interface IActionArbiter
{
    IReadOnlyList<ArbitrationDecision> Arbitrate(
        IEnumerable<ActionIntent> intents);
}

public sealed class ExclusiveResourceArbiter : IActionArbiter
{
    public IReadOnlyList<ArbitrationDecision> Arbitrate(
        IEnumerable<ActionIntent> intents)
    {
        ArgumentNullException.ThrowIfNull(intents);

        var ordered = intents
            .OrderBy(static intent => intent.LogicalTimestamp)
            .ThenBy(static intent => intent.Priority)
            .ThenBy(static intent => intent.TargetResourceId.Value, StringComparer.Ordinal)
            .ThenBy(static intent => intent.Id.Value, StringComparer.Ordinal)
            .ToArray();

        var intentIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var intent in ordered)
        {
            if (!intentIds.Add(intent.Id.Value))
            {
                throw new ArgumentException(
                    $"Duplicate action intent ID '{intent.Id}'.",
                    nameof(intents));
            }
        }

        var claimed = new HashSet<(long TimestampNs, string ResourceId)>();
        var decisions = new ArbitrationDecision[ordered.Length];

        for (var index = 0; index < ordered.Length; index++)
        {
            var intent = ordered[index];
            var key = (
                intent.LogicalTimestamp.Nanoseconds,
                intent.TargetResourceId.Value);

            var selected = claimed.Add(key);

            decisions[index] = new ArbitrationDecision(
                intent,
                selected ? ArbitrationStatus.Selected : ArbitrationStatus.Rejected,
                selected
                    ? ArbitrationReasonCodes.Selected
                    : ArbitrationReasonCodes.ResourceConflict);
        }

        return decisions;
    }
}
