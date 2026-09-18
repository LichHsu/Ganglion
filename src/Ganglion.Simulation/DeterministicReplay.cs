using Ganglion.Core;
using Ganglion.Runtime;

namespace Ganglion.Simulation;

public static class DeterministicReplay
{
    public static VirtualSimulation Replay(
        NetworkDefinition network,
        IEnumerable<SimulationOperation> journal,
        RuntimeConfiguration? configuration = null)
    {
        ArgumentNullException.ThrowIfNull(network);
        ArgumentNullException.ThrowIfNull(journal);

        var simulation = new VirtualSimulation(network, configuration);

        foreach (var operation in journal)
        {
            switch (operation.Kind)
            {
                case SimulationOperationKind.Inject:
                    if (operation.SourceId is not { } sourceId)
                    {
                        throw new InvalidOperationException("Inject replay operation is missing its source neuron.");
                    }

                    simulation.Inject(
                        sourceId,
                        operation.Strength,
                        operation.Time,
                        operation.CorrelationSequence);
                    break;

                case SimulationOperationKind.AdvanceTo:
                    simulation.AdvanceTo(operation.Time);
                    break;

                case SimulationOperationKind.RunUntilIdle:
                    simulation.RunUntilIdle();
                    break;

                default:
                    throw new InvalidOperationException(
                        $"Unknown simulation operation '{operation.Kind}'.");
            }
        }

        return simulation;
    }
}
