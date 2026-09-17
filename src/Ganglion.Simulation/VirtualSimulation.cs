using Ganglion.Core;
using Ganglion.Runtime;

namespace Ganglion.Simulation;

public sealed class VirtualSimulation
{
    public VirtualSimulation(NetworkDefinition network, RuntimeConfiguration? configuration = null)
    {
        Runtime = new ReferenceRuntime(network, configuration);
    }

    public ReferenceRuntime Runtime { get; }
    public NcsTime CurrentTime => Runtime.CurrentTime;

    public Spike Inject(NeuronId sourceId, decimal strength, NcsTime timestamp, ulong? correlationSequence = null) =>
        Runtime.InjectExternalSpike(sourceId, strength, timestamp, correlationSequence);

    public void AdvanceTo(NcsTime inclusiveTime) => Runtime.RunUntil(inclusiveTime);

    public void AdvanceBy(NcsTime duration)
    {
        if (duration < NcsTime.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(duration), "Virtual duration cannot be negative.");
        }

        Runtime.RunUntil(Runtime.CurrentTime + duration);
    }

    public void RunUntilIdle() => Runtime.RunUntilIdle();
}
