using Ganglion.Core;

namespace Ganglion.Adapters;

public sealed record ActionBinding(
    ActionBindingId Id,
    NeuronId SourceNeuronId,
    string IntentType,
    ResourceId TargetResourceId,
    string Payload,
    int Priority = 0);

public sealed class ActionIntentProjector
{
    private readonly NetworkVersion networkVersion;
    private readonly Dictionary<NeuronId, ActionBinding[]> bindingsBySource;

    public ActionIntentProjector(
        NetworkVersion networkVersion,
        IEnumerable<ActionBinding> bindings)
    {
        ArgumentNullException.ThrowIfNull(bindings);

        this.networkVersion = networkVersion;

        var materialized = bindings.ToArray();
        Validate(materialized);

        bindingsBySource = materialized
            .GroupBy(static binding => binding.SourceNeuronId)
            .ToDictionary(
                static group => group.Key,
                static group => group
                    .OrderBy(static binding => binding.Id.Value, StringComparer.Ordinal)
                    .ToArray());
    }

    public IReadOnlyList<ActionIntent> Project(Spike spike)
    {
        if (!bindingsBySource.TryGetValue(spike.SourceId, out var bindings))
        {
            return [];
        }

        return bindings
            .Select(binding => new ActionIntent(
                CreateIntentId(binding.Id, spike.Sequence),
                binding.Id,
                binding.IntentType,
                binding.TargetResourceId,
                binding.Payload,
                spike.Timestamp,
                spike.Sequence,
                spike.CorrelationSequence,
                networkVersion,
                binding.Priority))
            .ToArray();
    }

    private static ActionIntentId CreateIntentId(
        ActionBindingId bindingId,
        ulong sourceSpikeSequence) =>
        new($"{bindingId.Value}@{sourceSpikeSequence:D20}");

    private static void Validate(IReadOnlyList<ActionBinding> bindings)
    {
        var ids = new HashSet<string>(StringComparer.Ordinal);

        foreach (var binding in bindings)
        {
            if (string.IsNullOrWhiteSpace(binding.Id.Value))
            {
                throw new ArgumentException("Action binding IDs must be non-empty.", nameof(bindings));
            }

            if (!ids.Add(binding.Id.Value))
            {
                throw new ArgumentException(
                    $"Duplicate action binding ID '{binding.Id}'.",
                    nameof(bindings));
            }

            if (string.IsNullOrWhiteSpace(binding.SourceNeuronId.Value))
            {
                throw new ArgumentException(
                    $"Action binding '{binding.Id}' has an empty source neuron ID.",
                    nameof(bindings));
            }

            if (string.IsNullOrWhiteSpace(binding.IntentType))
            {
                throw new ArgumentException(
                    $"Action binding '{binding.Id}' has an empty intent type.",
                    nameof(bindings));
            }

            if (string.IsNullOrWhiteSpace(binding.TargetResourceId.Value))
            {
                throw new ArgumentException(
                    $"Action binding '{binding.Id}' has an empty target resource ID.",
                    nameof(bindings));
            }
        }
    }
}
