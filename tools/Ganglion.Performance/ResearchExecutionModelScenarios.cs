using System.Diagnostics;
using Ganglion.Core;
using Ganglion.Runtime;

namespace Ganglion.Performance;

internal static class ResearchExecutionModelScenarios
{
    private const int SampleCount =
        3;

    public static IReadOnlyList<PerformanceMeasurement>
        Measure()
    {
        var measurements =
            new List<PerformanceMeasurement>();

        foreach (var uniqueCauses in
                 new[] { 1, 4, 16, 64, 256 })
        {
            measurements.Add(
                MeasureCauseNormalization(
                    batchSize: 256,
                    uniqueCauses,
                    iterations: 2_048));
        }

        measurements.Add(
            MeasureCauseStage(
                "materialize",
                static causes =>
                    causes.ToArray()));

        measurements.Add(
            MeasureCauseStage(
                "distinct",
                static causes =>
                    causes
                        .Distinct()
                        .ToArray()));

        measurements.Add(
            MeasureCauseStage(
                "order",
                static causes =>
                    causes
                        .OrderBy(
                            static sequence =>
                                sequence)
                        .ToArray()));

        measurements.Add(
            MeasureCauseStage(
                "distinct-order",
                static causes =>
                    causes
                        .Distinct()
                        .OrderBy(
                            static sequence =>
                                sequence)
                        .ToArray()));

        foreach (var uniqueCauses in
                 new[] { 64, 256 })
        {
            measurements.Add(
                MeasureCanonicalizationAlternative(
                    uniqueCauses,
                    "current-linq",
                    CurrentCanonicalize));

            measurements.Add(
                MeasureCanonicalizationAlternative(
                    uniqueCauses,
                    "array-sort-dedup",
                    ArraySortDeduplicate));

            measurements.Add(
                MeasureCanonicalizationAlternative(
                    uniqueCauses,
                    "hashset-sort",
                    HashSetSort));

            measurements.Add(
                MeasureCanonicalizationAlternative(
                    uniqueCauses,
                    "sortedset",
                    SortedSetCanonicalize));
        }

        foreach (var modelSize in
                 new[] { 64, 128, 256, 512, 1_024, 2_048, 4_096 })
        {
            var workload =
                CreateUpdateWorkload(
                    modelSize,
                    updateCount: 32_768);

            measurements.Add(
                MeasureFullCyclic(
                    workload));

            measurements.Add(
                MeasureDependencyIncremental(
                    workload));

            measurements.Add(
                MeasureGanglionIncremental(
                    workload));
        }

        var platformWorkload =
            CreateUpdateWorkload(
                modelSize: 1_024,
                updateCount: 32_768);

        measurements.Add(
            MeasurePlatformTax(
                platformWorkload,
                recordEvidence: false,
                processCauses: false,
                "scheduler"));

        measurements.Add(
            MeasurePlatformTax(
                platformWorkload,
                recordEvidence: true,
                processCauses: false,
                "scheduler-records"));

        measurements.Add(
            MeasurePlatformTax(
                platformWorkload,
                recordEvidence: true,
                processCauses: true,
                "scheduler-records-causes"));

        return measurements;
    }

    private static PerformanceMeasurement
        MeasureCauseNormalization(
            int batchSize,
            int uniqueCauses,
            int iterations)
    {
        if (uniqueCauses <= 0 ||
            uniqueCauses > batchSize)
        {
            throw new ArgumentOutOfRangeException(
                nameof(uniqueCauses));
        }

        var causes =
            new ulong[batchSize];

        for (var index = 0;
             index < causes.Length;
             index++)
        {
            causes[index] =
                checked(
                    (ulong)(
                        index %
                        uniqueCauses +
                        1));
        }

        var operations =
            checked(
                batchSize *
                iterations);

        return MeasureSynthetic(
            $"research-cause-normalization-{uniqueCauses}-of-{batchSize}",
            operations,
            () =>
            {
                long checksum = 0;

                for (var iteration = 0;
                     iteration < iterations;
                     iteration++)
                {
                    var normalized =
                        causes
                            .Distinct()
                            .OrderBy(
                                static sequence =>
                                    sequence)
                            .ToArray();

                    checksum =
                        checked(
                            checksum +
                            normalized.Length +
                            (long)normalized[0] +
                            (long)normalized[^1]);
                }

                return checksum;
            },
            new Dictionary<string, long>
            {
                ["batchSize"] =
                    batchSize,
                ["uniqueCauses"] =
                    uniqueCauses,
                ["iterations"] =
                    iterations,
                ["microbenchmark"] =
                    1,
            });
    }

    private static PerformanceMeasurement
        MeasureCauseStage(
            string stage,
            Func<ulong[], ulong[]> transform)
    {
        const int batchSize =
            256;

        const int iterations =
            2_048;

        var causes =
            new ulong[batchSize];

        for (var index = 0;
             index < causes.Length;
             index++)
        {
            causes[index] =
                checked(
                    (ulong)(
                        causes.Length -
                        index));
        }

        return MeasureSynthetic(
            $"research-cause-stage-{stage}",
            checked(
                batchSize *
                iterations),
            () =>
            {
                long checksum = 0;

                for (var iteration = 0;
                     iteration < iterations;
                     iteration++)
                {
                    var output =
                        transform(
                            causes);

                    checksum =
                        checked(
                            checksum +
                            output.Length +
                            (long)output[0] +
                            (long)output[^1]);
                }

                return checksum;
            },
            new Dictionary<string, long>
            {
                ["batchSize"] =
                    batchSize,
                ["uniqueCauses"] =
                    batchSize,
                ["iterations"] =
                    iterations,
                ["microbenchmark"] =
                    1,
            });
    }

    private static PerformanceMeasurement
        MeasureCanonicalizationAlternative(
            int uniqueCauses,
            string algorithm,
            Func<ulong[], ulong[]> canonicalize)
    {
        const int batchSize =
            256;

        const int iterations =
            2_048;

        var causes =
            new ulong[batchSize];

        for (var index = 0;
             index < causes.Length;
             index++)
        {
            causes[index] =
                checked(
                    (ulong)(
                        (index * 73) %
                        uniqueCauses +
                        1));
        }

        var verification =
            canonicalize(
                causes);

        if (verification.Length !=
            uniqueCauses)
        {
            throw new InvalidOperationException(
                $"Canonicalization algorithm '{algorithm}' expected {uniqueCauses} unique causes but produced {verification.Length}.");
        }

        for (var index = 0;
             index < verification.Length;
             index++)
        {
            if (verification[index] !=
                checked(
                    (ulong)(index + 1)))
            {
                throw new InvalidOperationException(
                    $"Canonicalization algorithm '{algorithm}' did not produce canonical ascending output.");
            }
        }

        return MeasureSynthetic(
            $"research-canonicalize-{algorithm}-{uniqueCauses}-of-{batchSize}",
            checked(
                batchSize *
                iterations),
            () =>
            {
                long checksum = 0;

                for (var iteration = 0;
                     iteration < iterations;
                     iteration++)
                {
                    var output =
                        canonicalize(
                            causes);

                    checksum =
                        checked(
                            checksum +
                            output.Length +
                            (long)output[0] +
                            (long)output[^1]);
                }

                return checksum;
            },
            new Dictionary<string, long>
            {
                ["batchSize"] =
                    batchSize,
                ["uniqueCauses"] =
                    uniqueCauses,
                ["iterations"] =
                    iterations,
                ["microbenchmark"] =
                    1,
            });
    }

    private static ulong[] CurrentCanonicalize(
        ulong[] causes) =>
        causes
            .Distinct()
            .OrderBy(
                static sequence =>
                    sequence)
            .ToArray();

    private static ulong[] ArraySortDeduplicate(
        ulong[] causes)
    {
        var scratch =
            causes.ToArray();

        Array.Sort(
            scratch);

        var uniqueCount =
            0;

        for (var index = 0;
             index < scratch.Length;
             index++)
        {
            if (index > 0 &&
                scratch[index] ==
                scratch[index - 1])
            {
                continue;
            }

            scratch[uniqueCount++] =
                scratch[index];
        }

        var output =
            new ulong[uniqueCount];

        Array.Copy(
            scratch,
            output,
            uniqueCount);

        return output;
    }

    private static ulong[] HashSetSort(
        ulong[] causes)
    {
        var unique =
            new HashSet<ulong>(
                causes);

        var output =
            unique.ToArray();

        Array.Sort(
            output);

        return output;
    }

    private static ulong[] SortedSetCanonicalize(
        ulong[] causes) =>
        new SortedSet<ulong>(
            causes)
            .ToArray();

    private static PerformanceMeasurement
        MeasureFullCyclic(
            UpdateWorkload workload)
    {
        var elapsedSamples =
            new double[SampleCount];

        var allocationSamples =
            new long[SampleCount];

        long checksum =
            0;

        for (var sample = 0;
             sample < SampleCount;
             sample++)
        {
            var state =
                new decimal[
                    workload.ModelSize];

            ForceCollection();

            var allocatedBefore =
                GC.GetAllocatedBytesForCurrentThread();

            var stopwatch =
                Stopwatch.StartNew();

            decimal semanticChecksum =
                0m;

            foreach (var update in
                     workload.Updates)
            {
                state[update.Index] =
                    checked(
                        state[update.Index] +
                        update.Delta);

                decimal total =
                    0m;

                for (var index = 0;
                     index < state.Length;
                     index++)
                {
                    total =
                        checked(
                            total +
                            state[index]);
                }

                semanticChecksum =
                    checked(
                        semanticChecksum +
                        total);
            }

            stopwatch.Stop();

            if (semanticChecksum !=
                workload.ExpectedChecksum)
            {
                throw new InvalidOperationException(
                    $"Full cyclic checksum mismatch. Expected {workload.ExpectedChecksum}, observed {semanticChecksum}.");
            }

            elapsedSamples[sample] =
                stopwatch.Elapsed.TotalMilliseconds;

            allocationSamples[sample] =
                GC.GetAllocatedBytesForCurrentThread() -
                allocatedBefore;

            checksum =
                decimal.ToInt64(
                    semanticChecksum);
        }

        return BuildMeasurement(
            $"research-execution-full-cyclic-{workload.ModelSize}",
            workload.Updates.Length,
            elapsedSamples,
            allocationSamples,
            checksum,
            new Dictionary<string, long>
            {
                ["modelSize"] =
                    workload.ModelSize,
                ["updates"] =
                    workload.Updates.Length,
                ["semanticRecomputations"] =
                    checked(
                        (long)workload.ModelSize *
                        workload.Updates.Length),
                ["expectedChecksum"] =
                    decimal.ToInt64(
                        workload.ExpectedChecksum),
                ["setupExcluded"] =
                    1,
            });
    }

    private static PerformanceMeasurement
        MeasureDependencyIncremental(
            UpdateWorkload workload)
    {
        var elapsedSamples =
            new double[SampleCount];

        var allocationSamples =
            new long[SampleCount];

        long checksum =
            0;

        for (var sample = 0;
             sample < SampleCount;
             sample++)
        {
            var state =
                new decimal[
                    workload.ModelSize];

            ForceCollection();

            var allocatedBefore =
                GC.GetAllocatedBytesForCurrentThread();

            var stopwatch =
                Stopwatch.StartNew();

            decimal total =
                0m;

            decimal semanticChecksum =
                0m;

            foreach (var update in
                     workload.Updates)
            {
                state[update.Index] =
                    checked(
                        state[update.Index] +
                        update.Delta);

                total =
                    checked(
                        total +
                        update.Delta);

                semanticChecksum =
                    checked(
                        semanticChecksum +
                        total);
            }

            stopwatch.Stop();

            if (semanticChecksum !=
                workload.ExpectedChecksum)
            {
                throw new InvalidOperationException(
                    $"Dependency-incremental checksum mismatch. Expected {workload.ExpectedChecksum}, observed {semanticChecksum}.");
            }

            elapsedSamples[sample] =
                stopwatch.Elapsed.TotalMilliseconds;

            allocationSamples[sample] =
                GC.GetAllocatedBytesForCurrentThread() -
                allocatedBefore;

            checksum =
                decimal.ToInt64(
                    semanticChecksum);
        }

        return BuildMeasurement(
            $"research-execution-dependency-incremental-{workload.ModelSize}",
            workload.Updates.Length,
            elapsedSamples,
            allocationSamples,
            checksum,
            new Dictionary<string, long>
            {
                ["modelSize"] =
                    workload.ModelSize,
                ["updates"] =
                    workload.Updates.Length,
                ["semanticRecomputations"] =
                    workload.Updates.Length,
                ["expectedChecksum"] =
                    decimal.ToInt64(
                        workload.ExpectedChecksum),
                ["setupExcluded"] =
                    1,
                ["minimalAlgorithmicBaseline"] =
                    1,
            });
    }

    private static PerformanceMeasurement
        MeasureGanglionIncremental(
            UpdateWorkload workload)
    {
        var elapsedSamples =
            new double[SampleCount];

        var allocationSamples =
            new long[SampleCount];

        ReferenceRuntime? representative =
            null;

        long checksum =
            0;

        for (var sample = 0;
             sample < SampleCount;
             sample++)
        {
            var runtime =
                CreateGanglionWorkloadRuntime(
                    workload);

            ForceCollection();

            var allocatedBefore =
                GC.GetAllocatedBytesForCurrentThread();

            var stopwatch =
                Stopwatch.StartNew();

            runtime.RunUntilIdle();

            stopwatch.Stop();

            if (runtime.Fault is not null)
            {
                throw new InvalidOperationException(
                    $"Ganglion execution comparison faulted: {runtime.Fault.FaultType}.");
            }

            if (runtime.Evaluations.Count !=
                workload.Updates.Length)
            {
                throw new InvalidOperationException(
                    $"Ganglion execution comparison expected {workload.Updates.Length} evaluations but observed {runtime.Evaluations.Count}.");
            }

            decimal semanticChecksum =
                0m;

            foreach (var evaluation in
                     runtime.Evaluations)
            {
                semanticChecksum =
                    checked(
                        semanticChecksum +
                        evaluation.PotentialAfterIntegration);
            }

            if (semanticChecksum !=
                workload.ExpectedChecksum)
            {
                throw new InvalidOperationException(
                    $"Ganglion execution comparison checksum mismatch. Expected {workload.ExpectedChecksum}, observed {semanticChecksum}.");
            }

            elapsedSamples[sample] =
                stopwatch.Elapsed.TotalMilliseconds;

            allocationSamples[sample] =
                GC.GetAllocatedBytesForCurrentThread() -
                allocatedBefore;

            checksum =
                decimal.ToInt64(
                    semanticChecksum);

            representative =
                runtime;
        }

        return BuildMeasurement(
            $"research-execution-ganglion-{workload.ModelSize}",
            workload.Updates.Length,
            elapsedSamples,
            allocationSamples,
            checksum,
            new Dictionary<string, long>
            {
                ["modelSize"] =
                    workload.ModelSize,
                ["updates"] =
                    workload.Updates.Length,
                ["semanticRecomputations"] =
                    workload.Updates.Length,
                ["expectedChecksum"] =
                    decimal.ToInt64(
                        workload.ExpectedChecksum),
                ["setupExcluded"] =
                    1,
                ["runtimeEvaluations"] =
                    representative!.Evaluations.Count,
                ["runtimeTraceRecords"] =
                    representative.Trace.Count,
                ["runtimeCausalityRecords"] =
                    representative.SpikeCausality.Count,
            });
    }

    private static ReferenceRuntime
        CreateGanglionWorkloadRuntime(
            UpdateWorkload workload)
    {
        var sink =
            new NeuronId(
                "ExecutionComparisonSink");

        var neurons =
            new List<NeuronDefinition>(
                workload.ModelSize +
                1)
            {
                new(
                    sink,
                    1_000_000_000m),
            };

        var synapses =
            new List<SynapseDefinition>(
                workload.ModelSize);

        var sources =
            new NeuronId[
                workload.ModelSize];

        for (var index = 0;
             index < workload.ModelSize;
             index++)
        {
            var source =
                new NeuronId(
                    $"ExecutionComparisonSource{index:D5}");

            sources[index] =
                source;

            neurons.Add(
                new NeuronDefinition(
                    source,
                    1m));

            synapses.Add(
                new SynapseDefinition(
                    new SynapseId(
                        $"execution-comparison-{index:D5}"),
                    source,
                    sink,
                    1m,
                    NcsTime.Zero));
        }

        var runtime =
            new ReferenceRuntime(
                new NetworkDefinition(
                    new NetworkVersion(
                        $"research-execution-{workload.ModelSize}"),
                    neurons.ToArray(),
                    synapses.ToArray()));

        for (var index = 0;
             index < workload.Updates.Length;
             index++)
        {
            var update =
                workload.Updates[index];

            runtime.InjectExternalSpike(
                sources[update.Index],
                update.Delta,
                NcsTime.FromMilliseconds(
                    index + 1));
        }

        return runtime;
    }

    private static PerformanceMeasurement
        MeasurePlatformTax(
            UpdateWorkload workload,
            bool recordEvidence,
            bool processCauses,
            string stage)
    {
        for (var warmup = 0;
             warmup < 2;
             warmup++)
        {
            var warmFixture =
                CreateSyntheticSchedulerFixture(
                    workload);

            var warmTrace =
                recordEvidence
                    ? new List<RuntimeTraceRecord>()
                    : null;

            var warmEvaluations =
                recordEvidence
                    ? new List<NeuronEvaluationRecord>()
                    : null;

            var warmContributors =
                processCauses
                    ? new SortedSet<ulong>()
                    : null;

            var warmResult =
                ExecutePlatformTax(
                    warmFixture,
                    warmTrace,
                    warmEvaluations,
                    warmContributors,
                    processCauses);

            ValidatePlatformTaxResult(
                stage,
                workload,
                warmResult);
        }

        var elapsedSamples =
            new double[SampleCount];

        var allocationSamples =
            new long[SampleCount];

        long checksum =
            0;

        PlatformTaxRunResult representative =
            default;

        for (var sample = 0;
             sample < SampleCount;
             sample++)
        {
            var fixture =
                CreateSyntheticSchedulerFixture(
                    workload);

            var trace =
                recordEvidence
                    ? new List<RuntimeTraceRecord>()
                    : null;

            var evaluations =
                recordEvidence
                    ? new List<NeuronEvaluationRecord>()
                    : null;

            var contributors =
                processCauses
                    ? new SortedSet<ulong>()
                    : null;

            ForceCollection();

            var allocatedBefore =
                GC.GetAllocatedBytesForCurrentThread();

            var stopwatch =
                Stopwatch.StartNew();

            var result =
                ExecutePlatformTax(
                    fixture,
                    trace,
                    evaluations,
                    contributors,
                    processCauses);

            stopwatch.Stop();

            ValidatePlatformTaxResult(
                stage,
                workload,
                result);

            elapsedSamples[sample] =
                stopwatch.Elapsed.TotalMilliseconds;

            allocationSamples[sample] =
                GC.GetAllocatedBytesForCurrentThread() -
                allocatedBefore;

            checksum =
                decimal.ToInt64(
                    result.SemanticChecksum);

            representative =
                result;
        }

        return BuildMeasurement(
            $"research-platform-tax-{stage}",
            workload.Updates.Length,
            elapsedSamples,
            allocationSamples,
            checksum,
            new Dictionary<string, long>
            {
                ["modelSize"] =
                    workload.ModelSize,
                ["updates"] =
                    workload.Updates.Length,
                ["recordsEnabled"] =
                    recordEvidence
                        ? 1
                        : 0,
                ["causeProcessingEnabled"] =
                    processCauses
                        ? 1
                        : 0,
                ["traceRecords"] =
                    representative.TraceCount,
                ["evaluationRecords"] =
                    representative.EvaluationCount,
                ["contributors"] =
                    representative.ContributorCount,
                ["expectedChecksum"] =
                    decimal.ToInt64(
                        workload.ExpectedChecksum),
                ["setupExcluded"] =
                    1,
                ["syntheticLowerBound"] =
                    1,
                ["warmupRuns"] =
                    2,
            });
    }

    private static PlatformTaxRunResult
        ExecutePlatformTax(
            SyntheticSchedulerFixture fixture,
            List<RuntimeTraceRecord>? trace,
            List<NeuronEvaluationRecord>? evaluations,
            SortedSet<ulong>? contributors,
            bool processCauses)
    {
        decimal total =
            0m;

        decimal semanticChecksum =
            0m;

        while (fixture.Queue.TryDequeue(
                   out var item,
                   out _))
        {
            if (item.Phase ==
                RuntimePhase.ExternalInput)
            {
                if (trace is not null)
                {
                    trace.Add(
                        new RuntimeTraceRecord(
                            checked(
                                (ulong)trace.Count +
                                1),
                            RuntimeTraceKind.ExternalInput,
                            item.Timestamp,
                            0,
                            item.Sequence,
                            item.SourceId,
                            item.SourceId,
                            item.Delta,
                            null,
                            item.Sequence,
                            null,
                            false,
                            false,
                            null));
                }

                var delivery =
                    new SyntheticQueuedEvent(
                        fixture.NextSequence++,
                        item.Timestamp,
                        1,
                        RuntimePhase.SynapticDelivery,
                        fixture.SinkId,
                        item.SourceId,
                        item.Delta,
                        item.Sequence);

                fixture.Queue.Enqueue(
                    delivery,
                    SyntheticSchedulerKey.From(
                        delivery));

                continue;
            }

            if (trace is not null)
            {
                trace.Add(
                    new RuntimeTraceRecord(
                        checked(
                            (ulong)trace.Count +
                            1),
                        RuntimeTraceKind.SynapticDelivery,
                        item.Timestamp,
                        item.Microstep,
                        item.Sequence,
                        item.SourceId,
                        item.TargetId,
                        item.Delta,
                        item.CauseSequence,
                        item.CauseSequence,
                        new SynapseId(
                            "platform-tax"),
                        false,
                        false,
                        null));
            }

            ulong primaryCause =
                item.CauseSequence;

            if (processCauses)
            {
                var batch =
                    new List<ulong>
                    {
                        item.CauseSequence,
                    };

                var batchCauses =
                    batch
                        .Distinct()
                        .OrderBy(
                            static sequence =>
                                sequence)
                        .ToArray();

                foreach (var cause in
                         batchCauses)
                {
                    contributors!.Add(
                        cause);
                }

                primaryCause =
                    batchCauses[0];
            }

            var before =
                total;

            total =
                checked(
                    total +
                    item.Delta);

            semanticChecksum =
                checked(
                    semanticChecksum +
                    total);

            if (evaluations is not null)
            {
                evaluations.Add(
                    new NeuronEvaluationRecord(
                        fixture.SinkId,
                        item.Timestamp,
                        item.Microstep,
                        before,
                        item.Delta,
                        total,
                        false,
                        false,
                        primaryCause,
                        item.CauseSequence,
                        NeuronKind.Accumulator));

                trace!.Add(
                    new RuntimeTraceRecord(
                        checked(
                            (ulong)trace.Count +
                            1),
                        RuntimeTraceKind.NeuronEvaluation,
                        item.Timestamp,
                        item.Microstep,
                        null,
                        null,
                        fixture.SinkId,
                        item.Delta,
                        primaryCause,
                        item.CauseSequence,
                        null,
                        false,
                        false,
                        null));
            }
        }

        return new PlatformTaxRunResult(
            semanticChecksum,
            trace?.Count ?? 0,
            evaluations?.Count ?? 0,
            contributors?.Count ?? 0);
    }

    private static void
        ValidatePlatformTaxResult(
            string stage,
            UpdateWorkload workload,
            PlatformTaxRunResult result)
    {
        if (result.SemanticChecksum !=
            workload.ExpectedChecksum)
        {
            throw new InvalidOperationException(
                $"Platform-tax stage '{stage}' checksum mismatch. Expected {workload.ExpectedChecksum}, observed {result.SemanticChecksum}.");
        }
    }

    private static SyntheticSchedulerFixture
        CreateSyntheticSchedulerFixture(
            UpdateWorkload workload)
    {
        var sink =
            new NeuronId(
                "PlatformTaxSink");

        var sources =
            new NeuronId[
                workload.ModelSize];

        for (var index = 0;
             index < sources.Length;
             index++)
        {
            sources[index] =
                new NeuronId(
                    $"PlatformTaxSource{index:D5}");
        }

        var queue =
            new PriorityQueue<
                SyntheticQueuedEvent,
                SyntheticSchedulerKey>();

        ulong sequence =
            1;

        for (var index = 0;
             index < workload.Updates.Length;
             index++)
        {
            var update =
                workload.Updates[index];

            var source =
                sources[update.Index];

            var item =
                new SyntheticQueuedEvent(
                    sequence++,
                    NcsTime.FromMilliseconds(
                        index + 1),
                    0,
                    RuntimePhase.ExternalInput,
                    source,
                    source,
                    update.Delta,
                    0);

            queue.Enqueue(
                item,
                SyntheticSchedulerKey.From(
                    item));
        }

        return new SyntheticSchedulerFixture(
            queue,
            sink,
            sequence);
    }

    private static UpdateWorkload
        CreateUpdateWorkload(
            int modelSize,
            int updateCount)
    {
        var updates =
            new StateUpdate[
                updateCount];

        decimal expectedChecksum =
            0m;

        decimal expectedTotal =
            0m;

        for (var index = 0;
             index < updateCount;
             index++)
        {
            var stateIndex =
                checked(
                    (index * 97) %
                    modelSize);

            var delta =
                index % 4 == 3
                    ? -1m
                    : 1m;

            updates[index] =
                new StateUpdate(
                    stateIndex,
                    delta);

            expectedTotal =
                checked(
                    expectedTotal +
                    delta);

            expectedChecksum =
                checked(
                    expectedChecksum +
                    expectedTotal);
        }

        return new UpdateWorkload(
            modelSize,
            updates,
            expectedChecksum);
    }

    private static PerformanceMeasurement
        MeasureSynthetic(
            string name,
            int operations,
            Func<long> run,
            IReadOnlyDictionary<string, long> counters)
    {
        var elapsedSamples =
            new double[
                SampleCount];

        var allocationSamples =
            new long[
                SampleCount];

        long checksum =
            0;

        _ =
            run();

        ForceCollection();

        for (var sample = 0;
             sample < SampleCount;
             sample++)
        {
            ForceCollection();

            var allocatedBefore =
                GC.GetAllocatedBytesForCurrentThread();

            var stopwatch =
                Stopwatch.StartNew();

            checksum =
                run();

            stopwatch.Stop();

            allocationSamples[sample] =
                GC.GetAllocatedBytesForCurrentThread() -
                allocatedBefore;

            elapsedSamples[sample] =
                stopwatch.Elapsed.TotalMilliseconds;
        }

        return BuildMeasurement(
            name,
            operations,
            elapsedSamples,
            allocationSamples,
            checksum,
            counters);
    }

    private static PerformanceMeasurement
        BuildMeasurement(
            string name,
            int operations,
            double[] elapsedSamples,
            long[] allocationSamples,
            long checksum,
            IReadOnlyDictionary<string, long> counters)
    {
        Array.Sort(
            elapsedSamples);

        Array.Sort(
            allocationSamples);

        var elapsedMilliseconds =
            elapsedSamples[
                elapsedSamples.Length /
                2];

        var allocatedBytes =
            allocationSamples[
                allocationSamples.Length /
                2];

        var resultCounters =
            new Dictionary<string, long>(
                counters,
                StringComparer.Ordinal)
            {
                ["sampleCount"] =
                    SampleCount,
                ["minElapsedMicroseconds"] =
                    checked(
                        (long)Math.Round(
                            elapsedSamples[0] *
                            1000d)),
                ["maxElapsedMicroseconds"] =
                    checked(
                        (long)Math.Round(
                            elapsedSamples[^1] *
                            1000d)),
            };

        var seconds =
            Math.Max(
                elapsedMilliseconds /
                1000d,
                double.Epsilon);

        return new PerformanceMeasurement(
            name,
            operations,
            elapsedMilliseconds,
            operations / seconds,
            allocatedBytes,
            (double)allocatedBytes /
                operations,
            checksum,
            resultCounters);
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

    private readonly record struct PlatformTaxRunResult(
        decimal SemanticChecksum,
        long TraceCount,
        long EvaluationCount,
        long ContributorCount);

    private readonly record struct SyntheticQueuedEvent(
        ulong Sequence,
        NcsTime Timestamp,
        uint Microstep,
        RuntimePhase Phase,
        NeuronId TargetId,
        NeuronId SourceId,
        decimal Delta,
        ulong CauseSequence);

    private readonly record struct SyntheticSchedulerKey(
        NcsTime Timestamp,
        uint Microstep,
        RuntimePhase Phase,
        NeuronId TargetId,
        NeuronId SourceId,
        ulong Sequence)
        : IComparable<SyntheticSchedulerKey>
    {
        public int CompareTo(
            SyntheticSchedulerKey other)
        {
            var result =
                Timestamp.CompareTo(
                    other.Timestamp);

            if (result != 0)
            {
                return result;
            }

            result =
                Microstep.CompareTo(
                    other.Microstep);

            if (result != 0)
            {
                return result;
            }

            result =
                Phase.CompareTo(
                    other.Phase);

            if (result != 0)
            {
                return result;
            }

            result =
                TargetId.CompareTo(
                    other.TargetId);

            if (result != 0)
            {
                return result;
            }

            result =
                SourceId.CompareTo(
                    other.SourceId);

            if (result != 0)
            {
                return result;
            }

            return
                Sequence.CompareTo(
                    other.Sequence);
        }

        public static SyntheticSchedulerKey
            From(
                SyntheticQueuedEvent item) =>
            new(
                item.Timestamp,
                item.Microstep,
                item.Phase,
                item.TargetId,
                item.SourceId,
                item.Sequence);
    }

    private sealed class SyntheticSchedulerFixture(
        PriorityQueue<
            SyntheticQueuedEvent,
            SyntheticSchedulerKey> queue,
        NeuronId sinkId,
        ulong nextSequence)
    {
        public PriorityQueue<
            SyntheticQueuedEvent,
            SyntheticSchedulerKey> Queue
        {
            get;
        } = queue;

        public NeuronId SinkId
        {
            get;
        } = sinkId;

        public ulong NextSequence
        {
            get;
            set;
        } = nextSequence;
    }

    private readonly record struct StateUpdate(
        int Index,
        decimal Delta);

    private sealed record UpdateWorkload(
        int ModelSize,
        StateUpdate[] Updates,
        decimal ExpectedChecksum);
}