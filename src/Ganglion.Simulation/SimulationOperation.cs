using Ganglion.Core;

namespace Ganglion.Simulation;

public enum SimulationOperationKind
{
    Inject = 0,
    AdvanceTo = 1,
    RunUntilIdle = 2,
}

public readonly record struct SimulationOperation(
    SimulationOperationKind Kind,
    NeuronId? SourceId,
    decimal Strength,
    NcsTime Time,
    ulong? CorrelationSequence)
{
    public static SimulationOperation Inject(
        NeuronId sourceId,
        decimal strength,
        NcsTime timestamp,
        ulong? correlationSequence) =>
        new(
            SimulationOperationKind.Inject,
            sourceId,
            strength,
            timestamp,
            correlationSequence);

    public static SimulationOperation AdvanceTo(NcsTime time) =>
        new(
            SimulationOperationKind.AdvanceTo,
            null,
            0m,
            time,
            null);

    public static SimulationOperation RunUntilIdle() =>
        new(
            SimulationOperationKind.RunUntilIdle,
            null,
            0m,
            NcsTime.Zero,
            null);
}
