using System.Diagnostics;
using Ganglion.Core;
using Ganglion.Runtime;

namespace Ganglion.Performance;

internal static class ResearchPerformanceScenarios
{
    public static IReadOnlyList<PerformanceMeasurement>
        Measure()
    {
        var measurements =
            new List<PerformanceMeasurement>();

        foreach (var modelSize in
                 new[] { 100, 1_000, 10_000, 100_000 })
        {
            measurements.Add(
                MeasureModelSizeIndependence(
                    modelSize,
                    eventCount: 8_192));
        }

        foreach (var activeCount in
                 new[] { 1, 16, 128, 512, 1_024 })
        {
            measurements.Add(
                MeasureActivityDensity(
                    pairCount: 1_024,
                    activeCount,
                    targetOperations: 4_096));
        }

        foreach (var fanIn in
                 new[] { 1, 8, 64, 256 })
        {
            measurements.Add(
                MeasureSameTargetFanIn(
                    fanIn,
                    sameTimestamp: true,
                    targetDeliveries: 4_096));

            measurements.Add(
                MeasureSameTargetFanIn(
                    fanIn,
                    sameTimestamp: false,
                    targetDeliveries: 4_096));
        }

        measurements.Add(
            MeasureRetentionProxy(
                eventCount: 8_192,
                sinkThreshold: 1_000_000_000m,
                "research-retention-nonfiring"));

        measurements.Add(
            MeasureRetentionProxy(
                eventCount: 4_096,
                sinkThreshold: 1m,
                "research-retention-firing"));

        return measurements;
    }

    private static PerformanceMeasurement
        MeasureModelSizeIndependence(
            int modelSize,
            int eventCount)
    {
        if (modelSize < 2)
        {
            throw new ArgumentOutOfRangeException(
                nameof(modelSize));
        }

        var input =
            new NeuronId(
                "ResearchInput");

        var sink =
            new NeuronId(
                "ResearchSink");

        var neurons =
            new List<NeuronDefinition>(modelSize)
            {
                new(
                    input,
                    1m),
                new(
                    sink,
                    1_000_000_000m),
            };

        for (var index = 2;
             index < modelSize;
             index++)
        {
            neurons.Add(
                new NeuronDefinition(
                    new NeuronId(
                        $"ResearchDisconnected{index:D6}"),
                    1_000_000_000m));
        }

        var runtime =
            new ReferenceRuntime(
                new NetworkDefinition(
                    new NetworkVersion(
                        $"research-model-size-{modelSize}"),
                    neurons.ToArray(),
                    [
                        new SynapseDefinition(
                            new SynapseId(
                                "research-input-sink"),
                            input,
                            sink,
                            1m,
                            NcsTime.Zero),
                    ]));

        for (var index = 0;
             index < eventCount;
             index++)
        {
            runtime.InjectExternalSpike(
                input,
                1m,
                NcsTime.FromMilliseconds(
                    index + 1));
        }

        return MeasureRuntime(
            $"research-model-size-{modelSize}",
            eventCount,
            runtime,
            expectedEvaluations:
                eventCount,
            counters:
                new Dictionary<string, long>
                {
                    ["modelSize"] =
                        modelSize,
                    ["activeSources"] =
                        1,
                    ["inputEvents"] =
                        eventCount,
                });
    }

    private static PerformanceMeasurement
        MeasureActivityDensity(
            int pairCount,
            int activeCount,
            int targetOperations)
    {
        if (activeCount <= 0 ||
            activeCount > pairCount)
        {
            throw new ArgumentOutOfRangeException(
                nameof(activeCount));
        }

        var neurons =
            new List<NeuronDefinition>(
                pairCount * 2);

        var synapses =
            new List<SynapseDefinition>(
                pairCount);

        var sources =
            new NeuronId[pairCount];

        for (var index = 0;
             index < pairCount;
             index++)
        {
            var source =
                new NeuronId(
                    $"DensitySource{index:D4}");

            var sink =
                new NeuronId(
                    $"DensitySink{index:D4}");

            sources[index] =
                source;

            neurons.Add(
                new NeuronDefinition(
                    source,
                    1m));

            neurons.Add(
                new NeuronDefinition(
                    sink,
                    1_000_000_000m));

            synapses.Add(
                new SynapseDefinition(
                    new SynapseId(
                        $"density-{index:D4}"),
                    source,
                    sink,
                    1m,
                    NcsTime.Zero));
        }

        var runtime =
            new ReferenceRuntime(
                new NetworkDefinition(
                    new NetworkVersion(
                        $"research-density-{pairCount}"),
                    neurons.ToArray(),
                    synapses.ToArray()));

        var rounds =
            Math.Max(
                1,
                checked(
                    (targetOperations +
                     activeCount -
                     1) /
                    activeCount));

        var operations =
            checked(
                rounds *
                activeCount);

        for (var round = 0;
             round < rounds;
             round++)
        {
            var timestamp =
                NcsTime.FromMilliseconds(
                    round + 1);

            for (var index = 0;
                 index < activeCount;
                 index++)
            {
                runtime.InjectExternalSpike(
                    sources[index],
                    1m,
                    timestamp);
            }
        }

        return MeasureRuntime(
            $"research-density-{activeCount}-of-{pairCount}",
            operations,
            runtime,
            expectedEvaluations:
                operations,
            counters:
                new Dictionary<string, long>
                {
                    ["pairCount"] =
                        pairCount,
                    ["activeSourcesPerTimestamp"] =
                        activeCount,
                    ["rounds"] =
                        rounds,
                    ["activityPermille"] =
                        checked(
                            (long)activeCount *
                            1000 /
                            pairCount),
                });
    }

    private static PerformanceMeasurement
        MeasureSameTargetFanIn(
            int fanIn,
            bool sameTimestamp,
            int targetDeliveries)
    {
        var sink =
            new NeuronId(
                "FanInSink");

        var neurons =
            new List<NeuronDefinition>(
                fanIn + 1)
            {
                new(
                    sink,
                    1_000_000_000m),
            };

        var synapses =
            new List<SynapseDefinition>(
                fanIn);

        var sources =
            new NeuronId[fanIn];

        for (var index = 0;
             index < fanIn;
             index++)
        {
            var source =
                new NeuronId(
                    $"FanInSource{index:D4}");

            sources[index] =
                source;

            neurons.Add(
                new NeuronDefinition(
                    source,
                    1m));

            synapses.Add(
                new SynapseDefinition(
                    new SynapseId(
                        $"fanin-{index:D4}"),
                    source,
                    sink,
                    1m,
                    NcsTime.Zero));
        }

        var runtime =
            new ReferenceRuntime(
                new NetworkDefinition(
                    new NetworkVersion(
                        $"research-fanin-{fanIn}-{sameTimestamp}"),
                    neurons.ToArray(),
                    synapses.ToArray()));

        var rounds =
            Math.Max(
                1,
                checked(
                    (targetDeliveries +
                     fanIn -
                     1) /
                    fanIn));

        var deliveries =
            checked(
                rounds *
                fanIn);

        for (var round = 0;
             round < rounds;
             round++)
        {
            for (var index = 0;
                 index < fanIn;
                 index++)
            {
                var timestamp =
                    sameTimestamp
                        ? round + 1
                        : checked(
                            round * fanIn +
                            index +
                            1);

                runtime.InjectExternalSpike(
                    sources[index],
                    1m,
                    NcsTime.FromMilliseconds(
                        timestamp));
            }
        }

        var expectedEvaluations =
            sameTimestamp
                ? rounds
                : deliveries;

        return MeasureRuntime(
            sameTimestamp
                ? $"research-fanin-same-{fanIn}"
                : $"research-fanin-distinct-{fanIn}",
            deliveries,
            runtime,
            expectedEvaluations,
            new Dictionary<string, long>
            {
                ["fanIn"] =
                    fanIn,
                ["rounds"] =
                    rounds,
                ["sameTimestamp"] =
                    sameTimestamp
                        ? 1
                        : 0,
                ["expectedEvaluations"] =
                    expectedEvaluations,
            });
    }

    private static PerformanceMeasurement
        MeasureRetentionProxy(
            int eventCount,
            decimal sinkThreshold,
            string name)
    {
        var input =
            new NeuronId(
                "RetentionInput");

        var sink =
            new NeuronId(
                "RetentionSink");

        var runtime =
            new ReferenceRuntime(
                new NetworkDefinition(
                    new NetworkVersion(
                        name),
                    [
                        new NeuronDefinition(
                            input,
                            1m),
                        new NeuronDefinition(
                            sink,
                            sinkThreshold),
                    ],
                    [
                        new SynapseDefinition(
                            new SynapseId(
                                "retention-input-sink"),
                            input,
                            sink,
                            1m,
                            NcsTime.Zero),
                    ]));

        for (var index = 0;
             index < eventCount;
             index++)
        {
            runtime.InjectExternalSpike(
                input,
                1m,
                NcsTime.FromMilliseconds(
                    index + 1));
        }

        return MeasureRuntime(
            name,
            eventCount,
            runtime,
            expectedEvaluations:
                eventCount,
            counters:
                new Dictionary<string, long>
                {
                    ["inputEvents"] =
                        eventCount,
                    ["sinkFiresExpected"] =
                        sinkThreshold <= 1m
                            ? eventCount
                            : 0,
                });
    }

    private static PerformanceMeasurement
        MeasureRuntime(
            string name,
            int operations,
            ReferenceRuntime runtime,
            int expectedEvaluations,
            IReadOnlyDictionary<string, long> counters)
    {
        ForceCollection();

        var allocatedBefore =
            GC.GetAllocatedBytesForCurrentThread();

        var stopwatch =
            Stopwatch.StartNew();

        runtime.RunUntilIdle();

        stopwatch.Stop();

        var allocatedBytes =
            GC.GetAllocatedBytesForCurrentThread() -
            allocatedBefore;

        if (runtime.Fault is not null)
        {
            throw new InvalidOperationException(
                $"{name} faulted: {runtime.Fault.FaultType}.");
        }

        if (runtime.Evaluations.Count !=
            expectedEvaluations)
        {
            throw new InvalidOperationException(
                $"{name} expected {expectedEvaluations} evaluations but observed {runtime.Evaluations.Count}.");
        }

        var resultCounters =
            new Dictionary<string, long>(
                counters,
                StringComparer.Ordinal)
            {
                ["evaluations"] =
                    runtime.Evaluations.Count,
                ["generatedSpikes"] =
                    runtime.GeneratedSpikes.Count,
                ["spikeCausality"] =
                    runtime.SpikeCausality.Count,
                ["traceRecords"] =
                    runtime.Trace.Count,
            };

        var checksum =
            checked(
                (long)runtime.Evaluations.Count +
                runtime.GeneratedSpikes.Count +
                runtime.SpikeCausality.Count +
                runtime.Trace.Count);

        return Measurement(
            name,
            operations,
            stopwatch.Elapsed,
            allocatedBytes,
            checksum,
            resultCounters);
    }

    private static PerformanceMeasurement
        Measurement(
            string name,
            int operations,
            TimeSpan elapsed,
            long allocatedBytes,
            long checksum,
            IReadOnlyDictionary<string, long> counters)
    {
        var seconds =
            Math.Max(
                elapsed.TotalSeconds,
                double.Epsilon);

        return new PerformanceMeasurement(
            name,
            operations,
            elapsed.TotalMilliseconds,
            operations / seconds,
            allocatedBytes,
            (double)allocatedBytes /
                operations,
            checksum,
            counters);
    }

    private static void ForceCollection()
    {
        GC.Collect(
            GC.MaxGeneration,
            GCCollectionMode.Forced,
            blocking: true,
            compacting: true);

        GC.WaitForPendingFinalizers();

        GC.Collect(
            GC.MaxGeneration,
            GCCollectionMode.Forced,
            blocking: true,
            compacting: true);
    }
}