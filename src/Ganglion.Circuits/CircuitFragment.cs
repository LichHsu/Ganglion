using System.Collections.ObjectModel;
using Ganglion.Core;

namespace Ganglion.Circuits;

public sealed class CircuitFragment
{
    public CircuitFragment(IEnumerable<NeuronDefinition> neurons, IEnumerable<SynapseDefinition> synapses)
    {
        ArgumentNullException.ThrowIfNull(neurons);
        ArgumentNullException.ThrowIfNull(synapses);

        Neurons = new ReadOnlyCollection<NeuronDefinition>(neurons.ToArray());
        Synapses = new ReadOnlyCollection<SynapseDefinition>(synapses.ToArray());
    }

    public IReadOnlyList<NeuronDefinition> Neurons { get; }
    public IReadOnlyList<SynapseDefinition> Synapses { get; }
}
