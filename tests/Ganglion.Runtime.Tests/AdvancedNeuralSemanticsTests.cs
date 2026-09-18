using Ganglion.Core;
using Ganglion.Runtime;
using Ganglion.Simulation;

namespace Ganglion.Runtime.Tests;

public sealed class AdvancedNeuralSemanticsTests
{
    [Fact]
    public void M6A_RuntimeAdvancesToSemanticVersion04()
    {
        Assert.Equal("0.4", ReferenceRuntime.SemanticVersion);
        Assert.Equal("2", ReferenceRuntime.SnapshotFormatVersion);
    }

    [Fact]
    public void M6B_LeakyAccumulatorFadesEvidenceBeforeIntegration()
    {
        var source = new NeuronId("Source");
        var evidence = new NeuronId("Evidence");
        var runtime = new ReferenceRuntime(Network(
            [
                new NeuronDefinition(source, 1m),
                NeuronDefinition.LeakyAccumulator(
                    evidence,
                    1m,
                    0.2m,
                    NcsTime.FromMilliseconds(100)),
            ],
            [
                new SynapseDefinition(
                    new SynapseId("source-evidence"),
                    source,
                    evidence,
                    1m,
                    NcsTime.Zero),
            ]));

        runtime.InjectExternalSpike(source, 0.6m, NcsTime.Zero);
        runtime.RunUntilIdle();
        Assert.Equal(0.6m, runtime.GetState(evidence).Potential);

        runtime.InjectExternalSpike(
            source,
            0.5m,
            NcsTime.FromMilliseconds(250));
        runtime.RunUntilIdle();

        Assert.Equal(0.7m, runtime.GetState(evidence).Potential);
        Assert.Empty(runtime.GeneratedSpikes);

        runtime.InjectExternalSpike(
            source,
            0.4m,
            NcsTime.FromMilliseconds(260));
        runtime.RunUntilIdle();

        var spike = Assert.Single(runtime.GeneratedSpikes);
        Assert.Equal(evidence, spike.SourceId);
        Assert.Equal(NcsTime.FromMilliseconds(260), spike.Timestamp);
        Assert.Equal(0m, runtime.GetState(evidence).Potential);
    }

    [Fact]
    public void M6C_LeakAnchorPreservesSubIntervalRemainder()
    {
        var source = new NeuronId("Source");
        var evidence = new NeuronId("Evidence");
        var runtime = LeakyRuntime(source, evidence);

        runtime.InjectExternalSpike(source, 0.2m, NcsTime.Zero);
        runtime.RunUntilIdle();

        runtime.InjectExternalSpike(
            source,
            0.2m,
            NcsTime.FromMilliseconds(60));
        runtime.RunUntilIdle();

        Assert.Equal(
            NcsTime.Zero,
            runtime.GetState(evidence).LeakAnchorAt);

        runtime.InjectExternalSpike(
            source,
            0.2m,
            NcsTime.FromMilliseconds(120));
        runtime.RunUntilIdle();

        var state = runtime.GetState(evidence);
        Assert.Equal(0.4m, state.Potential);
        Assert.Equal(
            NcsTime.FromMilliseconds(100),
            state.LeakAnchorAt);
    }

    [Fact]
    public void M6D_NegativePotentialLeaksTowardZeroWithoutFiring()
    {
        var source = new NeuronId("Source");
        var evidence = new NeuronId("Evidence");
        var runtime = new ReferenceRuntime(Network(
            [
                new NeuronDefinition(source, 1m),
                NeuronDefinition.LeakyAccumulator(
                    evidence,
                    10m,
                    0.2m,
                    NcsTime.FromMilliseconds(100)),
            ],
            [
                new SynapseDefinition(
                    new SynapseId("inhibit"),
                    source,
                    evidence,
                    -1m,
                    NcsTime.Zero),
            ]));

        runtime.InjectExternalSpike(source, 1m, NcsTime.Zero);
        runtime.RunUntilIdle();
        Assert.Equal(-1m, runtime.GetState(evidence).Potential);

        runtime.InjectExternalSpike(
            source,
            0m,
            NcsTime.FromMilliseconds(600));
        runtime.RunUntilIdle();

        Assert.Equal(0m, runtime.GetState(evidence).Potential);
        Assert.Empty(runtime.GeneratedSpikes);
    }

    [Fact]
    public void M6E_SameTimeBatchAppliesLeakOnceAndIsOrderIndependent()
    {
        var a = new NeuronId("A");
        var b = new NeuronId("B");
        var seed = new NeuronId("Seed");
        var evidence = new NeuronId("Evidence");

        var network = Network(
            [
                new NeuronDefinition(a, 1m),
                new NeuronDefinition(b, 1m),
                new NeuronDefinition(seed, 1m),
                NeuronDefinition.LeakyAccumulator(
                    evidence,
                    1m,
                    0.2m,
                    NcsTime.FromMilliseconds(100)),
            ],
            [
                new SynapseDefinition(new SynapseId("a"), a, evidence, 0.7m, NcsTime.Zero),
                new SynapseDefinition(new SynapseId("b"), b, evidence, -0.2m, NcsTime.Zero),
                new SynapseDefinition(new SynapseId("seed"), seed, evidence, 1m, NcsTime.Zero),
            ]);

        var left = new ReferenceRuntime(network);
        left.InjectExternalSpike(seed, 0.6m, NcsTime.Zero);
        left.RunUntilIdle();
        left.InjectExternalSpike(a, 1m, NcsTime.FromMilliseconds(100));
        left.InjectExternalSpike(b, 1m, NcsTime.FromMilliseconds(100));
        left.RunUntilIdle();

        var right = new ReferenceRuntime(network);
        right.InjectExternalSpike(seed, 0.6m, NcsTime.Zero);
        right.RunUntilIdle();
        right.InjectExternalSpike(b, 1m, NcsTime.FromMilliseconds(100));
        right.InjectExternalSpike(a, 1m, NcsTime.FromMilliseconds(100));
        right.RunUntilIdle();

        Assert.Equal(0.9m, left.GetState(evidence).Potential);
        Assert.Equal(left.GetState(evidence), right.GetState(evidence));
        Assert.Equal(
            left.GeneratedSpikes.Select(static spike =>
                (spike.SourceId, spike.Timestamp, spike.Strength)),
            right.GeneratedSpikes.Select(static spike =>
                (spike.SourceId, spike.Timestamp, spike.Strength)));
    }

    [Fact]
    public void M6F_RefractoryInputsDoNotContributeLater()
    {
        var source = new NeuronId("Source");
        var evidence = new NeuronId("Evidence");
        var runtime = new ReferenceRuntime(Network(
            [
                new NeuronDefinition(source, 1m),
                NeuronDefinition.LeakyAccumulator(
                    evidence,
                    1m,
                    0.1m,
                    NcsTime.FromMilliseconds(100),
                    NcsTime.FromMilliseconds(200)),
            ],
            [
                new SynapseDefinition(
                    new SynapseId("source-evidence"),
                    source,
                    evidence,
                    1m,
                    NcsTime.Zero),
            ]));

        runtime.InjectExternalSpike(source, 1.2m, NcsTime.Zero);
        runtime.RunUntilIdle();
        Assert.Single(runtime.GeneratedSpikes);

        runtime.InjectExternalSpike(
            source,
            0.8m,
            NcsTime.FromMilliseconds(100));
        runtime.RunUntilIdle();

        runtime.InjectExternalSpike(
            source,
            0.3m,
            NcsTime.FromMilliseconds(250));
        runtime.RunUntilIdle();

        Assert.Equal(0.3m, runtime.GetState(evidence).Potential);
        Assert.Single(runtime.GeneratedSpikes);
    }

    [Fact]
    public void M6G_SnapshotRoundTripPreservesLeakAnchorAndContinuation()
    {
        var source = new NeuronId("Source");
        var evidence = new NeuronId("Evidence");
        var network = Network(
            [
                new NeuronDefinition(source, 1m),
                NeuronDefinition.LeakyAccumulator(
                    evidence,
                    2m,
                    0.2m,
                    NcsTime.FromMilliseconds(100)),
            ],
            [
                new SynapseDefinition(
                    new SynapseId("source-evidence"),
                    source,
                    evidence,
                    1m,
                    NcsTime.Zero),
            ]);

        var original = new ReferenceRuntime(network);
        original.InjectExternalSpike(source, 0.6m, NcsTime.Zero);
        original.RunUntilIdle();
        original.InjectExternalSpike(
            source,
            0.1m,
            NcsTime.FromMilliseconds(60));
        original.RunUntilIdle();

        var json = RuntimeSnapshotJson.Serialize(
            original.CreateSnapshot());
        var snapshot = RuntimeSnapshotJson.Deserialize(json);

        Assert.Equal("2", snapshot.FormatVersion);
        Assert.Equal(
            NcsTime.Zero,
            snapshot.NeuronStates.Single(
                item => item.NeuronId == evidence).State.LeakAnchorAt);

        var restored =
            ReferenceRuntime.Restore(network, snapshot);

        original.InjectExternalSpike(
            source,
            0.4m,
            NcsTime.FromMilliseconds(120));
        restored.InjectExternalSpike(
            source,
            0.4m,
            NcsTime.FromMilliseconds(120));

        original.RunUntilIdle();
        restored.RunUntilIdle();

        Assert.Equal(
            RuntimeSnapshotJson.Serialize(original.CreateSnapshot()),
            RuntimeSnapshotJson.Serialize(restored.CreateSnapshot()));

        var wrongFormat =
            snapshot with { FormatVersion = "999" };

        Assert.Throws<InvalidOperationException>(
            () => ReferenceRuntime.Restore(
                network,
                wrongFormat));
    }

    [Fact]
    public void M6M_ObservationDoesNotAdvanceLeakState()
    {
        var source = new NeuronId("Source");
        var evidence = new NeuronId("Evidence");
        var runtime = LeakyRuntime(source, evidence);

        runtime.InjectExternalSpike(source, 0.4m, NcsTime.Zero);
        runtime.RunUntilIdle();

        runtime.RunUntil(NcsTime.FromMilliseconds(250));

        var before = runtime.GetState(evidence);
        _ = runtime.Trace.ToArray();
        _ = runtime.SpikeCausality.ToArray();
        _ = runtime.CreateSnapshot();
        var after = runtime.GetState(evidence);

        Assert.Equal(before, after);
        Assert.Equal(0.4m, after.Potential);
        Assert.Equal(NcsTime.Zero, after.LeakAnchorAt);
    }

    [Fact]
    public void LeakToZeroClearsExpiredCausalEvidence()
    {
        var source = new NeuronId("Source");
        var evidence = new NeuronId("Evidence");
        var runtime = LeakyRuntime(source, evidence);

        var expired = runtime.InjectExternalSpike(
            source,
            0.2m,
            NcsTime.Zero);
        runtime.RunUntilIdle();

        var retained = runtime.InjectExternalSpike(
            source,
            0.1m,
            NcsTime.FromMilliseconds(200));
        runtime.RunUntilIdle();

        var firing = runtime.InjectExternalSpike(
            source,
            0.9m,
            NcsTime.FromMilliseconds(210));
        runtime.RunUntilIdle();

        var output = Assert.Single(
            runtime.GeneratedSpikes,
            spike => spike.SourceId == evidence);

        var causality = Assert.Single(
            runtime.SpikeCausality,
            item => item.SpikeSequence == output.Sequence);

        Assert.DoesNotContain(
            expired.Sequence,
            causality.CauseSequences);
        Assert.Contains(
            retained.Sequence,
            causality.CauseSequences);
        Assert.Contains(
            firing.Sequence,
            causality.CauseSequences);
    }

    [Fact]
    public void LeakyDefinitionRejectsInvalidConfiguration()
    {
        var id = new NeuronId("L");

        Assert.Throws<ArgumentOutOfRangeException>(
            () => Network(
                [NeuronDefinition.LeakyAccumulator(
                    id,
                    1m,
                    0m,
                    NcsTime.FromMilliseconds(100))],
                []));

        Assert.Throws<ArgumentOutOfRangeException>(
            () => Network(
                [NeuronDefinition.LeakyAccumulator(
                    id,
                    1m,
                    0.1m,
                    NcsTime.Zero)],
                []));
    }

    private static ReferenceRuntime LeakyRuntime(
        NeuronId source,
        NeuronId evidence) =>
        new(Network(
            [
                new NeuronDefinition(source, 1m),
                NeuronDefinition.LeakyAccumulator(
                    evidence,
                    1m,
                    0.2m,
                    NcsTime.FromMilliseconds(100)),
            ],
            [
                new SynapseDefinition(
                    new SynapseId("source-evidence"),
                    source,
                    evidence,
                    1m,
                    NcsTime.Zero),
            ]));

    private static NetworkDefinition Network(
        IEnumerable<NeuronDefinition> neurons,
        IEnumerable<SynapseDefinition> synapses) =>
        new(
            new NetworkVersion("m6-runtime"),
            neurons,
            synapses);
}
