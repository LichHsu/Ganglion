using Ganglion.Core;
using Ganglion.Runtime;

namespace Ganglion.Runtime.Tests;

public sealed class ReferenceRuntimeTests
{
    [Fact]
    public void ScenarioA_AccumulatesAcrossTimeAndFiresAtThreshold()
    {
        var inputA = new NeuronId("InputA");
        var inputB = new NeuronId("InputB");
        var target = new NeuronId("C");
        var network = CreateNetwork(
            [new NeuronDefinition(inputA, 1m), new NeuronDefinition(inputB, 1m), new NeuronDefinition(target, 1m)],
            [new SynapseDefinition(new SynapseId("A-C"), inputA, target, 0.6m, NcsTime.Zero), new SynapseDefinition(new SynapseId("B-C"), inputB, target, 0.5m, NcsTime.Zero)]);

        var runtime = new ReferenceRuntime(network);
        runtime.InjectExternalSpike(inputA, 1m, NcsTime.FromMilliseconds(10));
        runtime.InjectExternalSpike(inputB, 1m, NcsTime.FromMilliseconds(15));
        runtime.RunUntilIdle();

        Assert.Null(runtime.Fault);
        var targetEvaluations = runtime.Evaluations.Where(evaluation => evaluation.NeuronId == target).ToArray();
        Assert.Equal(2, targetEvaluations.Length);
        Assert.Equal(0.6m, targetEvaluations[0].PotentialAfterIntegration);
        Assert.False(targetEvaluations[0].Fired);
        Assert.Equal(1.1m, targetEvaluations[1].PotentialAfterIntegration);
        Assert.True(targetEvaluations[1].Fired);
        var firing = Assert.Single(runtime.GeneratedSpikes.Where(spike => spike.SourceId == target));
        Assert.Equal(NcsTime.FromMilliseconds(15), firing.Timestamp);
        Assert.Equal(0m, runtime.GetState(target).Potential);
    }

    [Fact]
    public void ScenarioC_SameTimestampInhibitionIsIndependentOfInjectionOrder()
    {
        var forward = RunInhibitionScenario(false);
        var reverse = RunInhibitionScenario(true);
        var move = new NeuronId("Move");

        Assert.Null(forward.Fault);
        Assert.Null(reverse.Fault);
        Assert.DoesNotContain(forward.GeneratedSpikes, spike => spike.SourceId == move);
        Assert.DoesNotContain(reverse.GeneratedSpikes, spike => spike.SourceId == move);
        Assert.Equal(-1m, forward.GetState(move).Potential);
        Assert.Equal(forward.GetState(move), reverse.GetState(move));
        var forwardEvaluation = Assert.Single(forward.Evaluations.Where(evaluation => evaluation.NeuronId == move));
        var reverseEvaluation = Assert.Single(reverse.Evaluations.Where(evaluation => evaluation.NeuronId == move));
        Assert.Equal(-1m, forwardEvaluation.InputSum);
        Assert.Equal(-1m, reverseEvaluation.InputSum);
        Assert.False(forwardEvaluation.Fired);
        Assert.False(reverseEvaluation.Fired);
    }

    [Fact]
    public void ScenarioD_ZeroDelayFeedbackFaultsAtDeterministicMicrostepLimit()
    {
        var neuronA = new NeuronId("A");
        var neuronB = new NeuronId("B");
        var network = CreateNetwork(
            [new NeuronDefinition(neuronA, 1m), new NeuronDefinition(neuronB, 1m)],
            [new SynapseDefinition(new SynapseId("A-B"), neuronA, neuronB, 1m, NcsTime.Zero), new SynapseDefinition(new SynapseId("B-A"), neuronB, neuronA, 1m, NcsTime.Zero)]);

        var runtime = new ReferenceRuntime(network, new RuntimeConfiguration { MaxMicrostepsPerTimestamp = 4, MaxEventsPerTimestamp = 100 });
        runtime.InjectExternalSpike(neuronA, 1m, NcsTime.Zero);
        runtime.RunUntilIdle();

        var fault = Assert.IsType<PropagationCycleFault>(runtime.Fault);
        Assert.Equal(NcsTime.Zero, fault.Timestamp);
        Assert.Equal((uint)5, fault.Microstep);
        Assert.Equal("PropagationCycleFault", fault.FaultType);
    }

    [Fact]
    public void RepeatedExecutionProducesIdenticalSemanticOutput()
    {
        var first = RunAccumulationScenario();
        var second = RunAccumulationScenario();
        Assert.Equal(first.GeneratedSpikes.ToArray(), second.GeneratedSpikes.ToArray());
        Assert.Equal(first.Evaluations.ToArray(), second.Evaluations.ToArray());
        Assert.Equal(first.GetState(new NeuronId("C")), second.GetState(new NeuronId("C")));
    }

    private static ReferenceRuntime RunAccumulationScenario()
    {
        var inputA = new NeuronId("InputA");
        var inputB = new NeuronId("InputB");
        var target = new NeuronId("C");
        var runtime = new ReferenceRuntime(CreateNetwork(
            [new NeuronDefinition(inputA, 1m), new NeuronDefinition(inputB, 1m), new NeuronDefinition(target, 1m)],
            [new SynapseDefinition(new SynapseId("A-C"), inputA, target, 0.6m, NcsTime.Zero), new SynapseDefinition(new SynapseId("B-C"), inputB, target, 0.5m, NcsTime.Zero)]));
        runtime.InjectExternalSpike(inputA, 1m, NcsTime.FromMilliseconds(10));
        runtime.InjectExternalSpike(inputB, 1m, NcsTime.FromMilliseconds(15));
        runtime.RunUntilIdle();
        return runtime;
    }

    private static ReferenceRuntime RunInhibitionScenario(bool reverseInjectionOrder)
    {
        var moveRequest = new NeuronId("MoveRequest");
        var doorOpen = new NeuronId("DoorOpen");
        var move = new NeuronId("Move");
        var runtime = new ReferenceRuntime(CreateNetwork(
            [new NeuronDefinition(moveRequest, 1m), new NeuronDefinition(doorOpen, 1m), new NeuronDefinition(move, 1m)],
            [new SynapseDefinition(new SynapseId("move-request"), moveRequest, move, 1m, NcsTime.Zero), new SynapseDefinition(new SynapseId("door-open"), doorOpen, move, -2m, NcsTime.Zero)]));
        var timestamp = NcsTime.FromMilliseconds(100);
        if (reverseInjectionOrder)
        {
            runtime.InjectExternalSpike(doorOpen, 1m, timestamp);
            runtime.InjectExternalSpike(moveRequest, 1m, timestamp);
        }
        else
        {
            runtime.InjectExternalSpike(moveRequest, 1m, timestamp);
            runtime.InjectExternalSpike(doorOpen, 1m, timestamp);
        }
        runtime.RunUntilIdle();
        return runtime;
    }

    private static NetworkDefinition CreateNetwork(IEnumerable<NeuronDefinition> neurons, IEnumerable<SynapseDefinition> synapses) =>
        new(new NetworkVersion("m1-tests"), neurons, synapses);
}
