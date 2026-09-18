using Ganglion.Circuits;
using Ganglion.Core;
using Ganglion.Observability;
using Ganglion.Runtime;
using Ganglion.Simulation;

namespace Ganglion.Runtime.Tests;

public sealed class StateRecoveryAndObservabilityTests
{
    [Fact]
    public void SnapshotRestorePreservesPendingPositiveDelayExecution()
    {
        var source = new NeuronId("Source");
        var target = new NeuronId("Target");
        var network = CreateNetwork(
            [new NeuronDefinition(source, 1m), new NeuronDefinition(target, 1m)],
            [new SynapseDefinition(
                new SynapseId("source-target"),
                source,
                target,
                1m,
                NcsTime.FromMilliseconds(100))]);

        var original = new VirtualSimulation(network);
        original.Inject(source, 1m, NcsTime.Zero);
        original.AdvanceTo(NcsTime.FromMilliseconds(50));

        var checkpoint = original.Snapshot();

        original.RunUntilIdle();

        var restored = VirtualSimulation.Restore(network, checkpoint);
        restored.RunUntilIdle();

        Assert.Equal(
            RuntimeSnapshotJson.Serialize(original.Snapshot()),
            RuntimeSnapshotJson.Serialize(restored.Snapshot()));
    }

    [Fact]
    public void SnapshotRestorePreservesTemporalGenerationAndStaleWakeups()
    {
        var heartbeat = new NeuronId("Heartbeat");
        var alarm = new NeuronId("Alarm");
        var fragment = StandardCircuits.HeartbeatWatchdog(
            heartbeat,
            alarm,
            new SynapseId("heartbeat-alarm"),
            NcsTime.FromMilliseconds(1000));

        var network = CreateNetwork(
            [new NeuronDefinition(heartbeat, 1m), .. fragment.Neurons],
            fragment.Synapses);

        var original = new VirtualSimulation(network);
        original.Inject(heartbeat, 1m, NcsTime.Zero);
        original.Inject(heartbeat, 1m, NcsTime.FromMilliseconds(500));
        original.AdvanceTo(NcsTime.FromMilliseconds(600));

        var checkpoint = original.Snapshot();
        original.RunUntilIdle();

        var restored = VirtualSimulation.Restore(network, checkpoint);
        restored.RunUntilIdle();

        var originalAlarm = Assert.Single(
            original.Runtime.GeneratedSpikes,
            spike => spike.SourceId == alarm);
        var restoredAlarm = Assert.Single(
            restored.Runtime.GeneratedSpikes,
            spike => spike.SourceId == alarm);

        Assert.Equal(NcsTime.FromMilliseconds(1500), originalAlarm.Timestamp);
        Assert.Equal(originalAlarm, restoredAlarm);
        Assert.Equal(
            RuntimeSnapshotJson.Serialize(original.Snapshot()),
            RuntimeSnapshotJson.Serialize(restored.Snapshot()));
    }

    [Fact]
    public void SnapshotJsonRoundTripRemainsResumable()
    {
        var source = new NeuronId("Source");
        var target = new NeuronId("Target");
        var network = CreateNetwork(
            [new NeuronDefinition(source, 1m), new NeuronDefinition(target, 1m)],
            [new SynapseDefinition(
                new SynapseId("source-target"),
                source,
                target,
                1m,
                NcsTime.FromMilliseconds(25))]);

        var simulation = new VirtualSimulation(network);
        simulation.Inject(source, 1m, NcsTime.FromMilliseconds(10));
        simulation.AdvanceTo(NcsTime.FromMilliseconds(20));

        var json = RuntimeSnapshotJson.Serialize(simulation.Snapshot());
        var roundTripped = RuntimeSnapshotJson.Deserialize(json);

        var restored = VirtualSimulation.Restore(network, roundTripped);
        restored.RunUntilIdle();

        simulation.RunUntilIdle();

        Assert.Equal(
            RuntimeSnapshotJson.Serialize(simulation.Snapshot()),
            RuntimeSnapshotJson.Serialize(restored.Snapshot()));
    }

    [Fact]
    public void RestoreRejectsDifferentNetworkVersion()
    {
        var source = new NeuronId("Source");
        var originalNetwork = CreateNetwork(
            [new NeuronDefinition(source, 1m)],
            [],
            "network-a");

        var simulation = new VirtualSimulation(originalNetwork);
        var snapshot = simulation.Snapshot();

        var differentNetwork = CreateNetwork(
            [new NeuronDefinition(source, 1m)],
            [],
            "network-b");

        var exception = Assert.Throws<InvalidOperationException>(
            () => ReferenceRuntime.Restore(differentNetwork, snapshot));

        Assert.Contains("network version", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void OperationJournalReplayPreservesInterleavedSequenceIdentities()
    {
        var inputA = new NeuronId("A");
        var inputB = new NeuronId("B");
        var target = new NeuronId("Target");
        var network = CreateNetwork(
            [
                new NeuronDefinition(inputA, 1m),
                new NeuronDefinition(inputB, 1m),
                new NeuronDefinition(target, 1m),
            ],
            [
                new SynapseDefinition(new SynapseId("a-target"), inputA, target, 0.4m, NcsTime.Zero),
                new SynapseDefinition(new SynapseId("b-target"), inputB, target, 0.7m, NcsTime.Zero),
            ]);

        var original = new VirtualSimulation(network);
        original.Inject(inputA, 1m, NcsTime.Zero);
        original.AdvanceTo(NcsTime.Zero);
        original.Inject(inputB, 1m, NcsTime.FromMilliseconds(10));
        original.RunUntilIdle();

        var replayed = DeterministicReplay.Replay(network, original.Journal);

        Assert.Equal(
            RuntimeSnapshotJson.Serialize(original.Snapshot()),
            RuntimeSnapshotJson.Serialize(replayed.Snapshot()));
        Assert.Equal(original.Journal.ToArray(), replayed.Journal.ToArray());
    }

    [Fact]
    public void AccumulatedFiringExplainsAllRetainedInputCauses()
    {
        var inputA = new NeuronId("InputA");
        var inputB = new NeuronId("InputB");
        var target = new NeuronId("Target");
        var network = CreateNetwork(
            [
                new NeuronDefinition(inputA, 1m),
                new NeuronDefinition(inputB, 1m),
                new NeuronDefinition(target, 1m),
            ],
            [
                new SynapseDefinition(new SynapseId("a-target"), inputA, target, 0.6m, NcsTime.Zero),
                new SynapseDefinition(new SynapseId("b-target"), inputB, target, 0.5m, NcsTime.Zero),
            ]);

        var simulation = new VirtualSimulation(network);
        var spikeA = simulation.Inject(inputA, 1m, NcsTime.FromMilliseconds(10));
        var spikeB = simulation.Inject(inputB, 1m, NcsTime.FromMilliseconds(15));
        simulation.RunUntilIdle();

        var targetSpike = Assert.Single(
            simulation.Runtime.GeneratedSpikes,
            spike => spike.SourceId == target);

        var before = RuntimeSnapshotJson.Serialize(simulation.Snapshot());
        var explanation = CausalExplorer.ExplainSpike(
            simulation.Runtime,
            targetSpike.Sequence);
        var after = RuntimeSnapshotJson.Serialize(simulation.Snapshot());

        Assert.Equal(before, after);
        Assert.Equal(
            [spikeA.Sequence, spikeB.Sequence],
            explanation.Ancestors.Select(static spike => spike.Sequence).ToArray());
        Assert.Contains(
            explanation.Edges,
            edge => edge.EffectSpikeSequence == targetSpike.Sequence &&
                    edge.CauseSpikeSequence == spikeA.Sequence);
        Assert.Contains(
            explanation.Edges,
            edge => edge.EffectSpikeSequence == targetSpike.Sequence &&
                    edge.CauseSpikeSequence == spikeB.Sequence);
    }

    [Fact]
    public void CapturingPassiveTraceDoesNotMutateRuntime()
    {
        var source = new NeuronId("Source");
        var target = new NeuronId("Target");
        var network = CreateNetwork(
            [new NeuronDefinition(source, 1m), new NeuronDefinition(target, 1m)],
            [new SynapseDefinition(
                new SynapseId("source-target"),
                source,
                target,
                1m,
                NcsTime.Zero)]);

        var simulation = new VirtualSimulation(network);
        simulation.Inject(source, 1m, NcsTime.Zero);
        simulation.RunUntilIdle();

        var before = RuntimeSnapshotJson.Serialize(simulation.Snapshot());
        var trace = TraceRecorder.Capture(simulation.Runtime);
        var after = RuntimeSnapshotJson.Serialize(simulation.Snapshot());

        Assert.Equal(before, after);
        Assert.NotEmpty(trace);
        Assert.Contains(trace, item => item.Kind == RuntimeTraceKind.SpikeEmission);
    }

    private static NetworkDefinition CreateNetwork(
        IEnumerable<NeuronDefinition> neurons,
        IEnumerable<SynapseDefinition> synapses,
        string version = "m3-tests") =>
        new(new NetworkVersion(version), neurons, synapses);
}
