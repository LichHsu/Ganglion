using Ganglion.Core;
using Ganglion.Runtime;
using Ganglion.Simulation;

namespace Ganglion.Runtime.Tests;

public sealed class DeterministicGenerativeRuntimeTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(7)]
    [InlineData(19)]
    [InlineData(42)]
    [InlineData(97)]
    [InlineData(257)]
    [InlineData(1021)]
    [InlineData(65537)]
    public void SeededValidNetworkIsRepeatableAndSnapshotRestoreEquivalent(
        int seed)
    {
        var scenario =
            GenerateScenario(
                seed);

        var first =
            ExecuteToCompletion(
                scenario);

        var second =
            ExecuteToCompletion(
                scenario);

        Assert.Equal(
            first,
            second);

        var original =
            CreateRuntimeWithInputs(
                scenario);

        original.RunUntil(
            scenario.SplitTime);

        var checkpointJson =
            RuntimeSnapshotJson.Serialize(
                original.CreateSnapshot());

        var checkpoint =
            RuntimeSnapshotJson.Deserialize(
                checkpointJson);

        Assert.NotEmpty(
            checkpoint.PendingEvents);

        var restored =
            ReferenceRuntime.Restore(
                scenario.Network,
                checkpoint);

        original.RunUntilIdle();
        restored.RunUntilIdle();

        Assert.Null(
            original.Fault);
        Assert.Null(
            restored.Fault);

        Assert.Equal(
            RuntimeSnapshotJson.Serialize(
                original.CreateSnapshot()),
            RuntimeSnapshotJson.Serialize(
                restored.CreateSnapshot()));

        Assert.Equal(
            first,
            RuntimeSnapshotJson.Serialize(
                original.CreateSnapshot()));
    }

    private static string ExecuteToCompletion(
        GeneratedScenario scenario)
    {
        var runtime =
            CreateRuntimeWithInputs(
                scenario);

        runtime.RunUntilIdle();

        Assert.Null(
            runtime.Fault);

        return RuntimeSnapshotJson.Serialize(
            runtime.CreateSnapshot());
    }

    private static ReferenceRuntime CreateRuntimeWithInputs(
        GeneratedScenario scenario)
    {
        var runtime =
            new ReferenceRuntime(
                scenario.Network);

        foreach (var input in scenario.Inputs)
        {
            runtime.InjectExternalSpike(
                input.SourceId,
                input.Strength,
                input.Timestamp,
                input.CorrelationSequence);
        }

        return runtime;
    }

    private static GeneratedScenario GenerateScenario(
        int seed)
    {
        var generator =
            new StableGenerator(
                unchecked(
                    (ulong)(uint)seed));

        var neuronCount =
            generator.NextInt(
                4,
                11);

        var neurons =
            Enumerable.Range(
                    0,
                    neuronCount)
                .Select(
                    index =>
                        new NeuronDefinition(
                            new NeuronId(
                                $"N{index:D2}"),
                            Threshold(
                                generator),
                            RefractoryDuration(
                                generator)))
                .ToArray();

        var synapses =
            new List<SynapseDefinition>();

        var synapseIndex =
            0;

        for (var sourceIndex = 0;
             sourceIndex < neuronCount - 1;
             sourceIndex++)
        {
            AddSynapse(
                synapses,
                ref synapseIndex,
                neurons[sourceIndex].Id,
                neurons[sourceIndex + 1].Id,
                generator);
        }

        for (var sourceIndex = 0;
             sourceIndex < neuronCount - 2;
             sourceIndex++)
        {
            for (var targetIndex = sourceIndex + 2;
                 targetIndex < neuronCount;
                 targetIndex++)
            {
                if (generator.NextInt(
                        0,
                        100) >= 35)
                {
                    continue;
                }

                AddSynapse(
                    synapses,
                    ref synapseIndex,
                    neurons[sourceIndex].Id,
                    neurons[targetIndex].Id,
                    generator);
            }
        }

        var network =
            new NetworkDefinition(
                new NetworkVersion(
                    $"generative-runtime-{seed}"),
                neurons,
                synapses);

        var inputCount =
            generator.NextInt(
                24,
                65);

        var inputs =
            new GeneratedInput[inputCount];

        var timestampMilliseconds =
            0L;

        for (var index = 0;
             index < inputCount;
             index++)
        {
            timestampMilliseconds +=
                generator.NextInt(
                    1,
                    4);

            inputs[index] =
                new GeneratedInput(
                    neurons[
                        generator.NextInt(
                            0,
                            neuronCount - 1)]
                        .Id,
                    Strength(
                        generator),
                    NcsTime.FromMilliseconds(
                        timestampMilliseconds),
                    checked(
                        10_000UL +
                        (ulong)index));
        }

        var splitInput =
            inputs[inputCount / 2];

        return new GeneratedScenario(
            network,
            inputs,
            splitInput.Timestamp);
    }

    private static void AddSynapse(
        ICollection<SynapseDefinition> synapses,
        ref int synapseIndex,
        NeuronId sourceId,
        NeuronId targetId,
        StableGenerator generator)
    {
        synapses.Add(
            new SynapseDefinition(
                new SynapseId(
                    $"S{synapseIndex:D3}"),
                sourceId,
                targetId,
                Weight(
                    generator),
                NcsTime.FromMilliseconds(
                    generator.NextInt(
                        0,
                        5))));

        synapseIndex++;
    }

    private static decimal Threshold(
        StableGenerator generator) =>
        generator.NextInt(
            0,
            5) switch
        {
            0 => 0.75m,
            1 => 1m,
            2 => 1.25m,
            3 => 1.5m,
            _ => 2m,
        };

    private static NcsTime RefractoryDuration(
        StableGenerator generator) =>
        generator.NextInt(
            0,
            4) switch
        {
            0 => NcsTime.Zero,
            1 => NcsTime.FromMilliseconds(
                1),
            2 => NcsTime.FromMilliseconds(
                2),
            _ => NcsTime.FromMilliseconds(
                4),
        };

    private static decimal Strength(
        StableGenerator generator) =>
        generator.NextInt(
            0,
            4) switch
        {
            0 => 0.5m,
            1 => 0.75m,
            2 => 1m,
            _ => 1.25m,
        };

    private static decimal Weight(
        StableGenerator generator) =>
        generator.NextInt(
            0,
            7) switch
        {
            0 => -1m,
            1 => -0.5m,
            2 => 0.25m,
            3 => 0.5m,
            4 => 0.75m,
            5 => 1m,
            _ => 1.25m,
        };

    private sealed record GeneratedScenario(
        NetworkDefinition Network,
        GeneratedInput[] Inputs,
        NcsTime SplitTime);

    private sealed record GeneratedInput(
        NeuronId SourceId,
        decimal Strength,
        NcsTime Timestamp,
        ulong CorrelationSequence);

    private sealed class StableGenerator
    {
        private ulong state;

        public StableGenerator(
            ulong seed)
        {
            state =
                seed +
                0x9E3779B97F4A7C15UL;
        }

        public int NextInt(
            int inclusiveMinimum,
            int exclusiveMaximum)
        {
            if (exclusiveMaximum <=
                inclusiveMinimum)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(exclusiveMaximum));
            }

            var range =
                checked(
                    (uint)(exclusiveMaximum -
                           inclusiveMinimum));

            return checked(
                inclusiveMinimum +
                (int)(NextUInt64() %
                      range));
        }

        private ulong NextUInt64()
        {
            state +=
                0x9E3779B97F4A7C15UL;

            var value =
                state;

            value =
                (value ^
                 (value >> 30)) *
                0xBF58476D1CE4E5B9UL;

            value =
                (value ^
                 (value >> 27)) *
                0x94D049BB133111EBUL;

            return value ^
                   (value >> 31);
        }
    }
}
