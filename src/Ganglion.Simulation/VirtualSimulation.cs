using Ganglion.Core;
using Ganglion.Runtime;

namespace Ganglion.Simulation;

public sealed class VirtualSimulation
{
    private readonly List<SimulationOperation> journal = [];

    public VirtualSimulation(
        NetworkDefinition network,
        RuntimeConfiguration? configuration = null)
        : this(new ReferenceRuntime(network, configuration))
    {
    }

    private VirtualSimulation(ReferenceRuntime runtime)
    {
        Runtime = runtime ?? throw new ArgumentNullException(nameof(runtime));
    }

    public ReferenceRuntime Runtime { get; }
    public NcsTime CurrentTime => Runtime.CurrentTime;
    public IReadOnlyList<SimulationOperation> Journal => journal;

    public Spike Inject(
        NeuronId sourceId,
        decimal strength,
        NcsTime timestamp,
        ulong? correlationSequence = null)
    {
        var spike = Runtime.InjectExternalSpike(
            sourceId,
            strength,
            timestamp,
            correlationSequence);

        journal.Add(SimulationOperation.Inject(
            sourceId,
            strength,
            timestamp,
            correlationSequence));

        return spike;
    }

    public void AdvanceTo(NcsTime inclusiveTime)
    {
        Runtime.RunUntil(inclusiveTime);
        journal.Add(SimulationOperation.AdvanceTo(inclusiveTime));
    }

    public void AdvanceBy(NcsTime duration)
    {
        if (duration < NcsTime.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(duration), "Virtual duration cannot be negative.");
        }

        AdvanceTo(Runtime.CurrentTime + duration);
    }

    public void RunUntilIdle()
    {
        Runtime.RunUntilIdle();
        journal.Add(SimulationOperation.RunUntilIdle());
    }

    public RuntimeSnapshot Snapshot() => Runtime.CreateSnapshot();

    public static VirtualSimulation Restore(
        NetworkDefinition network,
        RuntimeSnapshot snapshot) =>
        new(ReferenceRuntime.Restore(network, snapshot));
}
