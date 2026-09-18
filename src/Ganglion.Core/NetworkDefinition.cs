using System.Collections.ObjectModel;

namespace Ganglion.Core;

public sealed class NetworkDefinition
{
    public NetworkVersion Version { get; }
    public IReadOnlyList<NeuronDefinition> Neurons { get; }
    public IReadOnlyList<SynapseDefinition> Synapses { get; }

    public NetworkDefinition(NetworkVersion version, IEnumerable<NeuronDefinition> neurons, IEnumerable<SynapseDefinition> synapses)
    {
        ArgumentNullException.ThrowIfNull(neurons);
        ArgumentNullException.ThrowIfNull(synapses);

        if (string.IsNullOrWhiteSpace(version.Value))
        {
            throw new ArgumentException("Network version must be non-empty.", nameof(version));
        }

        var neuronArray = neurons.OrderBy(static neuron => neuron.Id.Value, StringComparer.Ordinal).ToArray();
        var synapseArray = synapses.OrderBy(static synapse => synapse.Id.Value, StringComparer.Ordinal).ToArray();

        ValidateNeurons(neuronArray);
        ValidateSynapses(neuronArray, synapseArray);

        Version = version;
        Neurons = new ReadOnlyCollection<NeuronDefinition>(neuronArray);
        Synapses = new ReadOnlyCollection<SynapseDefinition>(synapseArray);
    }

    private static void ValidateNeurons(IReadOnlyList<NeuronDefinition> neurons)
    {
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var neuron in neurons)
        {
            if (string.IsNullOrWhiteSpace(neuron.Id.Value))
            {
                throw new ArgumentException("Neuron IDs must be non-empty.", nameof(neurons));
            }

            if (!ids.Add(neuron.Id.Value))
            {
                throw new ArgumentException($"Duplicate neuron ID '{neuron.Id.Value}'.", nameof(neurons));
            }

            if (neuron.Threshold <= 0m)
            {
                throw new ArgumentOutOfRangeException(nameof(neurons), $"Neuron '{neuron.Id}' must have a positive threshold.");
            }

            if (neuron.RefractoryDuration < NcsTime.Zero)
            {
                throw new ArgumentOutOfRangeException(nameof(neurons), $"Neuron '{neuron.Id}' cannot have a negative refractory duration.");
            }

            switch (neuron.Kind)
            {
                case NeuronKind.Accumulator:
                    if (neuron.TemporalDuration != NcsTime.Zero)
                    {
                        throw new ArgumentException($"Accumulator neuron '{neuron.Id}' cannot define a temporal duration.", nameof(neurons));
                    }
                    EnsureNoLeakConfiguration(neuron, neurons);
                    break;

                case NeuronKind.ResettableTimeout:
                    if (neuron.TemporalDuration <= NcsTime.Zero)
                    {
                        throw new ArgumentOutOfRangeException(nameof(neurons), $"Resettable-timeout neuron '{neuron.Id}' must have a positive temporal duration.");
                    }
                    if (neuron.RefractoryDuration != NcsTime.Zero)
                    {
                        throw new ArgumentException($"Resettable-timeout neuron '{neuron.Id}' does not support refractory duration.", nameof(neurons));
                    }
                    EnsureNoLeakConfiguration(neuron, neurons);
                    break;

                case NeuronKind.SetResetLatch:
                    if (neuron.TemporalDuration != NcsTime.Zero)
                    {
                        throw new ArgumentException($"Set/reset latch neuron '{neuron.Id}' cannot define a temporal duration.", nameof(neurons));
                    }
                    if (neuron.RefractoryDuration != NcsTime.Zero)
                    {
                        throw new ArgumentException($"Set/reset latch neuron '{neuron.Id}' does not support refractory duration.", nameof(neurons));
                    }
                    EnsureNoLeakConfiguration(neuron, neurons);
                    break;

                case NeuronKind.LeakyAccumulator:
                    if (neuron.TemporalDuration != NcsTime.Zero)
                    {
                        throw new ArgumentException($"Leaky accumulator neuron '{neuron.Id}' cannot define a temporal duration.", nameof(neurons));
                    }
                    if (neuron.LeakAmount <= 0m)
                    {
                        throw new ArgumentOutOfRangeException(nameof(neurons), $"Leaky accumulator neuron '{neuron.Id}' must have a positive leak amount.");
                    }
                    if (neuron.LeakInterval <= NcsTime.Zero)
                    {
                        throw new ArgumentOutOfRangeException(nameof(neurons), $"Leaky accumulator neuron '{neuron.Id}' must have a positive leak interval.");
                    }
                    break;

                default:
                    throw new ArgumentOutOfRangeException(nameof(neurons), $"Neuron '{neuron.Id}' uses unknown kind '{neuron.Kind}'.");
            }
        }
    }

    private static void EnsureNoLeakConfiguration(
        NeuronDefinition neuron,
        IReadOnlyList<NeuronDefinition> neurons)
    {
        if (neuron.LeakAmount != 0m || neuron.LeakInterval != NcsTime.Zero)
        {
            throw new ArgumentException(
                $"Neuron '{neuron.Id}' of kind '{neuron.Kind}' cannot define leak parameters.",
                nameof(neurons));
        }
    }

    private static void ValidateSynapses(IReadOnlyList<NeuronDefinition> neurons, IReadOnlyList<SynapseDefinition> synapses)
    {
        var neuronIds = new HashSet<string>(neurons.Select(static neuron => neuron.Id.Value), StringComparer.Ordinal);
        var synapseIds = new HashSet<string>(StringComparer.Ordinal);

        foreach (var synapse in synapses)
        {
            if (string.IsNullOrWhiteSpace(synapse.Id.Value))
            {
                throw new ArgumentException("Synapse IDs must be non-empty.", nameof(synapses));
            }

            if (!synapseIds.Add(synapse.Id.Value))
            {
                throw new ArgumentException($"Duplicate synapse ID '{synapse.Id.Value}'.", nameof(synapses));
            }

            if (!neuronIds.Contains(synapse.SourceNeuronId.Value))
            {
                throw new ArgumentException($"Synapse '{synapse.Id}' references missing source neuron '{synapse.SourceNeuronId}'.", nameof(synapses));
            }

            if (!neuronIds.Contains(synapse.TargetNeuronId.Value))
            {
                throw new ArgumentException($"Synapse '{synapse.Id}' references missing target neuron '{synapse.TargetNeuronId}'.", nameof(synapses));
            }

            if (synapse.Delay < NcsTime.Zero)
            {
                throw new ArgumentOutOfRangeException(nameof(synapses), $"Synapse '{synapse.Id}' cannot have a negative delay.");
            }
        }
    }
}
