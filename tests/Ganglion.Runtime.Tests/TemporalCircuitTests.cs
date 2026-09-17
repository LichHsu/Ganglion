using Ganglion.Circuits;
using Ganglion.Core;
using Ganglion.Simulation;

namespace Ganglion.Runtime.Tests;

public sealed class TemporalCircuitTests
{
    [Fact]
    public void ScenarioB_HeartbeatWatchdogFiresAtLatestHeartbeatPlusTimeout()
    {
        var heartbeat = new NeuronId("Heartbeat");
        var alarm = new NeuronId("Alarm");
        var fragment = StandardCircuits.HeartbeatWatchdog(
            heartbeat, alarm, new SynapseId("heartbeat-alarm"), NcsTime.FromMilliseconds(1000));

        var simulation = new VirtualSimulation(CreateNetwork(
            [new NeuronDefinition(heartbeat, 1m), .. fragment.Neurons],
            fragment.Synapses));

        simulation.Inject(heartbeat, 1m, NcsTime.Zero);
        simulation.Inject(heartbeat, 1m, NcsTime.FromMilliseconds(500));
        simulation.Inject(heartbeat, 1m, NcsTime.FromMilliseconds(900));

        simulation.AdvanceTo(NcsTime.FromMilliseconds(1899));
        Assert.DoesNotContain(simulation.Runtime.GeneratedSpikes, spike => spike.SourceId == alarm);

        simulation.AdvanceTo(NcsTime.FromMilliseconds(1900));

        var alarmSpike = Assert.Single(simulation.Runtime.GeneratedSpikes, spike => spike.SourceId == alarm);
        Assert.Equal(NcsTime.FromMilliseconds(1900), alarmSpike.Timestamp);
        Assert.Equal(NcsTime.FromMilliseconds(1900), simulation.CurrentTime);
        Assert.Null(simulation.Runtime.Fault);
    }

    [Fact]
    public void DebounceFiresOnlyAfterSignalHasBeenQuietForConfiguredDuration()
    {
        var signal = new NeuronId("Signal");
        var settled = new NeuronId("Settled");
        var fragment = StandardCircuits.Debounce(
            signal, settled, new SynapseId("signal-settled"), NcsTime.FromMilliseconds(50));

        var simulation = new VirtualSimulation(CreateNetwork(
            [new NeuronDefinition(signal, 1m), .. fragment.Neurons],
            fragment.Synapses));

        simulation.Inject(signal, 1m, NcsTime.Zero);
        simulation.Inject(signal, 1m, NcsTime.FromMilliseconds(20));
        simulation.Inject(signal, 1m, NcsTime.FromMilliseconds(40));

        simulation.AdvanceTo(NcsTime.FromMilliseconds(89));
        Assert.DoesNotContain(simulation.Runtime.GeneratedSpikes, spike => spike.SourceId == settled);

        simulation.AdvanceTo(NcsTime.FromMilliseconds(90));

        var settledSpike = Assert.Single(simulation.Runtime.GeneratedSpikes, spike => spike.SourceId == settled);
        Assert.Equal(NcsTime.FromMilliseconds(90), settledSpike.Timestamp);
    }

    [Fact]
    public void SetResetLatchPersistsUntilReset()
    {
        var set = new NeuronId("Set");
        var reset = new NeuronId("Reset");
        var latch = new NeuronId("Latch");
        var fragment = StandardCircuits.SetResetLatch(
            set, reset, latch, new SynapseId("set-latch"), new SynapseId("reset-latch"));

        var simulation = new VirtualSimulation(CreateNetwork(
            [
                new NeuronDefinition(set, 1m),
                new NeuronDefinition(reset, 1m),
                .. fragment.Neurons,
            ],
            fragment.Synapses));

        simulation.Inject(set, 1m, NcsTime.FromMilliseconds(10));
        simulation.Inject(reset, 1m, NcsTime.FromMilliseconds(20));

        simulation.AdvanceTo(NcsTime.FromMilliseconds(15));

        Assert.Equal(1m, simulation.Runtime.GetState(latch).Potential);
        Assert.Single(simulation.Runtime.GeneratedSpikes, spike => spike.SourceId == latch);

        simulation.AdvanceTo(NcsTime.FromMilliseconds(20));

        Assert.Equal(0m, simulation.Runtime.GetState(latch).Potential);
        Assert.Single(simulation.Runtime.GeneratedSpikes, spike => spike.SourceId == latch);
    }

    [Fact]
    public void TimedSequencePropagatesOneStepPerConfiguredDelay()
    {
        var trigger = new NeuronId("Trigger");
        var step1 = new NeuronId("Step1");
        var step2 = new NeuronId("Step2");
        var step3 = new NeuronId("Step3");

        var fragment = StandardCircuits.TimedSequence(
            trigger,
            [step1, step2, step3],
            "sequence",
            NcsTime.FromMilliseconds(10));

        var simulation = new VirtualSimulation(CreateNetwork(
            [new NeuronDefinition(trigger, 1m), .. fragment.Neurons],
            fragment.Synapses));

        simulation.Inject(trigger, 1m, NcsTime.Zero);
        simulation.RunUntilIdle();

        var sequenceSpikes = simulation.Runtime.GeneratedSpikes
            .Where(spike => spike.SourceId == step1 || spike.SourceId == step2 || spike.SourceId == step3)
            .ToArray();

        Assert.Equal(3, sequenceSpikes.Length);
        Assert.Equal((step1, NcsTime.FromMilliseconds(10)), (sequenceSpikes[0].SourceId, sequenceSpikes[0].Timestamp));
        Assert.Equal((step2, NcsTime.FromMilliseconds(20)), (sequenceSpikes[1].SourceId, sequenceSpikes[1].Timestamp));
        Assert.Equal((step3, NcsTime.FromMilliseconds(30)), (sequenceSpikes[2].SourceId, sequenceSpikes[2].Timestamp));
    }

    [Fact]
    public void VirtualTimeCanAdvanceAcrossEmptyIntervalsWithoutWallClockWaits()
    {
        var source = new NeuronId("Source");
        var simulation = new VirtualSimulation(CreateNetwork(
            [new NeuronDefinition(source, 1m)],
            []));

        simulation.AdvanceTo(NcsTime.FromMilliseconds(125));
        simulation.AdvanceBy(NcsTime.FromMilliseconds(75));

        Assert.Equal(NcsTime.FromMilliseconds(200), simulation.CurrentTime);
        Assert.Throws<ArgumentOutOfRangeException>(
            () => simulation.AdvanceTo(NcsTime.FromMilliseconds(199)));
    }

    private static NetworkDefinition CreateNetwork(
        IEnumerable<NeuronDefinition> neurons,
        IEnumerable<SynapseDefinition> synapses) =>
        new(new NetworkVersion("m2-tests"), neurons, synapses);
}
