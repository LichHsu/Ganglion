using Ganglion.Core;

namespace Ganglion.Circuits;

public static class StandardCircuits
{
    public static CircuitFragment ResettableTimeout(
        NeuronId sourceId,
        NeuronId timeoutNeuronId,
        SynapseId synapseId,
        NcsTime duration)
    {
        if (duration <= NcsTime.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(duration), "Timeout duration must be positive.");
        }

        return new CircuitFragment(
            [NeuronDefinition.ResettableTimeout(timeoutNeuronId, duration)],
            [new SynapseDefinition(synapseId, sourceId, timeoutNeuronId, 1m, NcsTime.Zero)]);
    }

    public static CircuitFragment HeartbeatWatchdog(
        NeuronId heartbeatSourceId,
        NeuronId alarmNeuronId,
        SynapseId synapseId,
        NcsTime timeout) =>
        ResettableTimeout(heartbeatSourceId, alarmNeuronId, synapseId, timeout);

    public static CircuitFragment Debounce(
        NeuronId signalSourceId,
        NeuronId settledNeuronId,
        SynapseId synapseId,
        NcsTime quietPeriod) =>
        ResettableTimeout(signalSourceId, settledNeuronId, synapseId, quietPeriod);

    public static CircuitFragment SetResetLatch(
        NeuronId setSourceId,
        NeuronId resetSourceId,
        NeuronId latchNeuronId,
        SynapseId setSynapseId,
        SynapseId resetSynapseId) =>
        new(
            [NeuronDefinition.SetResetLatch(latchNeuronId)],
            [
                new SynapseDefinition(setSynapseId, setSourceId, latchNeuronId, 1m, NcsTime.Zero),
                new SynapseDefinition(resetSynapseId, resetSourceId, latchNeuronId, -1m, NcsTime.Zero),
            ]);

    public static CircuitFragment TimedSequence(
        NeuronId triggerSourceId,
        IEnumerable<NeuronId> stepNeuronIds,
        string synapseIdPrefix,
        NcsTime delayBetweenSteps)
    {
        ArgumentNullException.ThrowIfNull(stepNeuronIds);

        if (string.IsNullOrWhiteSpace(synapseIdPrefix))
        {
            throw new ArgumentException("Synapse ID prefix must be non-empty.", nameof(synapseIdPrefix));
        }

        if (delayBetweenSteps < NcsTime.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(delayBetweenSteps), "Sequence delay cannot be negative.");
        }

        var steps = stepNeuronIds.ToArray();
        if (steps.Length == 0)
        {
            throw new ArgumentException("A sequence must contain at least one step neuron.", nameof(stepNeuronIds));
        }

        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var step in steps)
        {
            if (string.IsNullOrWhiteSpace(step.Value))
            {
                throw new ArgumentException("Sequence step IDs must be non-empty.", nameof(stepNeuronIds));
            }

            if (!ids.Add(step.Value))
            {
                throw new ArgumentException($"Duplicate sequence step neuron '{step}'.", nameof(stepNeuronIds));
            }

            if (step == triggerSourceId)
            {
                throw new ArgumentException("Trigger source cannot also be a generated sequence step.", nameof(stepNeuronIds));
            }
        }

        var neurons = steps.Select(static id => new NeuronDefinition(id, 1m)).ToArray();
        var synapses = new List<SynapseDefinition>(steps.Length);
        var source = triggerSourceId;

        for (var index = 0; index < steps.Length; index++)
        {
            var target = steps[index];
            synapses.Add(new SynapseDefinition(
                new SynapseId($"{synapseIdPrefix}:{index:D4}"),
                source,
                target,
                1m,
                delayBetweenSteps));
            source = target;
        }

        return new CircuitFragment(neurons, synapses);
    }
}
