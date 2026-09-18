using System.Collections.ObjectModel;
using Ganglion.Core;

namespace Ganglion.Safety;

public readonly record struct SafetyPolicyVersion(string Value)
    : IComparable<SafetyPolicyVersion>
{
    public int CompareTo(SafetyPolicyVersion other) =>
        string.CompareOrdinal(Value, other.Value);

    public override string ToString() => Value;
}

public readonly record struct SafetyDecisionId(string Value)
    : IComparable<SafetyDecisionId>
{
    public int CompareTo(SafetyDecisionId other) =>
        string.CompareOrdinal(Value, other.Value);

    public override string ToString() => Value;
}

public sealed record SafetyFact(
    string Name,
    bool Value);

public sealed class SafetyContextSnapshot
{
    private readonly IReadOnlyDictionary<string, bool> facts;

    public SafetyContextSnapshot(
        string contextVersion,
        NcsTime observedAt,
        NcsTime validUntil,
        IEnumerable<SafetyFact> facts,
        string operatingMode = "")
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(contextVersion);
        ArgumentNullException.ThrowIfNull(facts);

        if (validUntil < observedAt)
        {
            throw new ArgumentOutOfRangeException(
                nameof(validUntil),
                "Safety context validity cannot end before it was observed.");
        }

        var materialized = facts
            .OrderBy(static fact => fact.Name, StringComparer.Ordinal)
            .ToArray();

        var dictionary = new Dictionary<string, bool>(StringComparer.Ordinal);
        foreach (var fact in materialized)
        {
            if (string.IsNullOrWhiteSpace(fact.Name))
            {
                throw new ArgumentException(
                    "Safety fact names must be non-empty.",
                    nameof(facts));
            }

            if (!dictionary.TryAdd(fact.Name, fact.Value))
            {
                throw new ArgumentException(
                    $"Duplicate safety fact '{fact.Name}'.",
                    nameof(facts));
            }
        }

        ContextVersion = contextVersion;
        ObservedAt = observedAt;
        ValidUntil = validUntil;
        OperatingMode = operatingMode ?? string.Empty;
        Facts = new ReadOnlyCollection<SafetyFact>(materialized);
        this.facts = new ReadOnlyDictionary<string, bool>(dictionary);
    }

    public string ContextVersion { get; }
    public NcsTime ObservedAt { get; }
    public NcsTime ValidUntil { get; }
    public string OperatingMode { get; }
    public IReadOnlyList<SafetyFact> Facts { get; }

    public bool TryGetFact(string name, out bool value) =>
        facts.TryGetValue(name, out value);
}

public sealed class SafetyPolicy
{
    public SafetyPolicy(
        SafetyPolicyVersion version,
        IEnumerable<string> requiredTrueFacts)
    {
        ArgumentNullException.ThrowIfNull(requiredTrueFacts);

        if (string.IsNullOrWhiteSpace(version.Value))
        {
            throw new ArgumentException(
                "Safety policy version must be non-empty.",
                nameof(version));
        }

        RequiredTrueFacts = requiredTrueFacts
            .Select(static fact =>
                string.IsNullOrWhiteSpace(fact)
                    ? throw new ArgumentException(
                        "Required safety fact names must be non-empty.",
                        nameof(requiredTrueFacts))
                    : fact)
            .Distinct(StringComparer.Ordinal)
            .OrderBy(static fact => fact, StringComparer.Ordinal)
            .ToArray();

        Version = version;
    }

    public SafetyPolicyVersion Version { get; }
    public IReadOnlyList<string> RequiredTrueFacts { get; }
}

public static class SafetyReasonCodes
{
    public const string MissingContext = "MissingContext";
    public const string ContextFromFuture = "ContextFromFuture";
    public const string StaleContext = "StaleContext";
    public const string RequiredFactMissing = "RequiredFactMissing";
    public const string RequiredFactFalse = "RequiredFactFalse";
}

public sealed record SafetyReason(
    string Code,
    string? FactName = null);

public sealed record SafetyDecision(
    SafetyDecisionId Id,
    bool Allowed,
    ActionIntentId IntentId,
    SafetyPolicyVersion PolicyVersion,
    string? ContextVersion,
    IReadOnlyList<SafetyReason> Reasons);

public interface ISafetyKernel
{
    SafetyDecision Evaluate(
        ActionIntent intent,
        SafetyContextSnapshot? context);
}
