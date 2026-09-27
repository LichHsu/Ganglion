using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using Ganglion.Adapters;
using Ganglion.Analysis;
using Ganglion.Authoring;
using Ganglion.Compiler;
using Ganglion.Cli;
using Ganglion.Control;
using Ganglion.Core;
using Ganglion.Deployment;
using Ganglion.Hardware;
using Ganglion.LocalHost;
using Ganglion.LogSchema;
using Ganglion.LogVerifier;
using Ganglion.Production;
using Ganglion.Recovery;
using Ganglion.Runtime;
using Ganglion.Safety;
using Ganglion.Vendors.Abstractions;
using Ganglion.Vendors.Virtual;

namespace Ganglion.Performance;

public static class Program
{
    public static int Main(
        string[] args)
    {
        try
        {
            var options =
                PerformanceOptions.Parse(
                    args);

            WarmUp();

            var measurements =
                new[]
                {
                    MeasureRuntime(
                        options.RuntimeEvents),
                    MeasureVendorIngress(
                        options.VendorFrames),
                    MeasureLogAppend(
                        options.LogRecords),
                    MeasureCheckpointSerialization(
                        options.CheckpointIterations),
                    MeasureLogVerifier(
                        options.VerifierRecords,
                        options.VerifierIterations),
                    MeasureEvidenceReconciliation(
                        options.VerifierIterations),
                };

            var report =
                new PerformanceReport(
                    SchemaVersion: 1,
                    GeneratedAtUtc:
                        DateTimeOffset.UtcNow,
                    GitSha:
                        Environment.GetEnvironmentVariable(
                            "GITHUB_SHA"),
                    Framework:
                        RuntimeInformation.FrameworkDescription,
                    OperatingSystem:
                        RuntimeInformation.OSDescription,
                    ProcessArchitecture:
                        RuntimeInformation.ProcessArchitecture
                            .ToString(),
                    ProcessorCount:
                        Environment.ProcessorCount,
                    ServerGc:
                        System.Runtime.GCSettings.IsServerGC,
                    Measurements:
                        measurements);

            var json =
                JsonSerializer.Serialize(
                    report,
                    new JsonSerializerOptions
                    {
                        PropertyNamingPolicy =
                            JsonNamingPolicy.CamelCase,
                        WriteIndented = true,
                    });

            if (options.OutputPath is not null)
            {
                var directory =
                    Path.GetDirectoryName(
                        options.OutputPath);

                if (!string.IsNullOrEmpty(
                        directory))
                {
                    Directory.CreateDirectory(
                        directory);
                }

                File.WriteAllText(
                    options.OutputPath,
                    json + Environment.NewLine,
                    new UTF8Encoding(
                        encoderShouldEmitUTF8Identifier:
                            false));
            }

            Console.WriteLine(
                json);

            return 0;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(
                exception.Message);

            return 1;
        }
    }

    private static void WarmUp()
    {
        RunRuntime(
            256);
        RunVendorIngress(
            256);
        RunLogAppend(
            64);

        var verifier =
            CreateVerifierFixture(
                16);

        var verification =
            StaticLogVerifier.Verify(
                verifier.LogBytes,
                verifier.PatternBytes);

        if (!verification.IsValid)
        {
            throw new InvalidOperationException(
                "LogVerifier warm-up fixture did not pass.");
        }

        var evidence =
            CreateEvidenceFixture();

        var reconciliation =
            DesignExecutionReconciler.ReconcileReport(
                evidence.Profile,
                evidence.LogBytes,
                evidence.PatternBytes);

        if (!reconciliation.Success)
        {
            throw new InvalidOperationException(
                "Evidence reconciliation warm-up fixture did not pass.");
        }

        var checkpoint =
            CreateSampleCheckpoint();

        for (var index = 0;
             index < 32;
             index++)
        {
            _ =
                ActionLifecycleRecoveryCheckpointJson
                    .SerializeUtf8(
                        checkpoint);
        }
    }

    private static PerformanceMeasurement MeasureRuntime(
        int events)
    {
        ForceCollection();

        var allocatedBefore =
            GC.GetAllocatedBytesForCurrentThread();

        var stopwatch =
            Stopwatch.StartNew();

        var checksum =
            RunRuntime(
                events);

        stopwatch.Stop();

        return Measurement(
            "reference-runtime-events",
            events,
            stopwatch.Elapsed,
            GC.GetAllocatedBytesForCurrentThread() -
                allocatedBefore,
            checksum);
    }

    private static long RunRuntime(
        int events)
    {
        var input =
            new NeuronId(
                "PerfInput");

        var sink =
            new NeuronId(
                "PerfSink");

        var runtime =
            new ReferenceRuntime(
                new NetworkDefinition(
                    new NetworkVersion(
                        "performance"),
                    [
                        new NeuronDefinition(
                            input,
                            1m),
                        new NeuronDefinition(
                            sink,
                            1_000_000_000m),
                    ],
                    [
                        new SynapseDefinition(
                            new SynapseId(
                                "perf-input-sink"),
                            input,
                            sink,
                            1m,
                            NcsTime.Zero),
                    ]));

        for (var index = 0;
             index < events;
             index++)
        {
            runtime.InjectExternalSpike(
                input,
                1m,
                NcsTime.FromMilliseconds(
                    index + 1));
        }

        runtime.RunUntilIdle();

        if (runtime.Fault is not null)
        {
            throw new InvalidOperationException(
                $"ReferenceRuntime performance scenario faulted: {runtime.Fault.FaultType}.");
        }

        if (runtime.Evaluations.Count !=
            events)
        {
            throw new InvalidOperationException(
                $"ReferenceRuntime performance scenario expected {events} evaluations but observed {runtime.Evaluations.Count}.");
        }

        return checked(
            runtime.Evaluations.Count +
            runtime.GeneratedSpikes.Count);
    }

    private static PerformanceMeasurement MeasureVendorIngress(
        int frames)
    {
        ForceCollection();

        var allocatedBefore =
            GC.GetAllocatedBytesForCurrentThread();

        var stopwatch =
            Stopwatch.StartNew();

        var checksum =
            RunVendorIngress(
                frames);

        stopwatch.Stop();

        return Measurement(
            "virtual-vendor-hardware-ingress",
            frames,
            stopwatch.Elapsed,
            GC.GetAllocatedBytesForCurrentThread() -
                allocatedBefore,
            checksum);
    }

    private static long RunVendorIngress(
        int frames)
    {
        var binding =
            HardwareBinding(
                "PerfVendor");

        var vendor =
            new VirtualVendorAdapter(
                [
                    new VirtualBooleanSignalDefinition(
                        binding,
                        false,
                        ObservationQuality.Good),
                ]);

        var gateway =
            new HardwareSensoryGateway(
                vendor.HardwareBindings);

        var snapshot =
            vendor.Connect(
                new VendorConnectionRequest(
                    1,
                    NcsTime.Zero));

        gateway.BeginConnection(
            1);

        var snapshotResult =
            gateway.ApplySnapshot(
                snapshot);

        if (snapshotResult.Status !=
            HardwareIngressStatus.Accepted)
        {
            throw new InvalidOperationException(
                "Virtual Vendor performance snapshot was not accepted.");
        }

        long semanticInputCount =
            snapshotResult.SemanticInputs.Count;

        for (var index = 0;
             index < frames;
             index++)
        {
            vendor.SetBoolean(
                new HardwareSignalId(
                    "sensor"),
                index % 2 == 0,
                ObservationQuality.Good,
                NcsTime.FromMilliseconds(
                    index + 1),
                checked((ulong)(index + 1)));

            if (!vendor.TryReceiveIncremental(
                    out var frame))
            {
                throw new InvalidOperationException(
                    "Virtual Vendor performance scenario did not produce an incremental frame.");
            }

            var result =
                gateway.AcceptIncremental(
                    frame);

            if (result.Status !=
                HardwareIngressStatus.Accepted)
            {
                throw new InvalidOperationException(
                    $"Hardware gateway performance scenario returned {result.Status}.");
            }

            semanticInputCount =
                checked(
                    semanticInputCount +
                    result.SemanticInputs.Count);
        }

        return semanticInputCount;
    }


    private static PerformanceMeasurement MeasureLogAppend(
        int records)
    {
        ForceCollection();

        var allocatedBefore =
            GC.GetAllocatedBytesForCurrentThread();

        var stopwatch =
            Stopwatch.StartNew();

        var checksum =
            RunLogAppend(
                records);

        stopwatch.Stop();

        return Measurement(
            "execution-log-canonical-append",
            records,
            stopwatch.Elapsed,
            GC.GetAllocatedBytesForCurrentThread() -
                allocatedBefore,
            checksum);
    }

    private static long RunLogAppend(
        int records)
    {
        var sink =
            new CountingLogSink();

        using var writer =
            new AppendOnlyExecutionLogWriter(
                sink);

        var attributes =
            new[]
            {
                new KeyValuePair<string, string>(
                    "digest",
                    "sha256:" +
                    new string(
                        'a',
                        64)),
            };

        for (var index = 0;
             index < records;
             index++)
        {
            writer.Append(
                ExecutionLogRecordType.CheckpointCommitted,
                index,
                attributes);
        }

        if (writer.NextSequence !=
            checked((ulong)records + 1))
        {
            throw new InvalidOperationException(
                "Execution-log performance writer sequence was unexpected.");
        }

        return checked(
            sink.BytesWritten +
            (long)writer.NextSequence);
    }

    private static PerformanceMeasurement
        MeasureCheckpointSerialization(
            int iterations)
    {
        var checkpoint =
            CreateSampleCheckpoint();

        ForceCollection();

        var allocatedBefore =
            GC.GetAllocatedBytesForCurrentThread();

        var stopwatch =
            Stopwatch.StartNew();

        long totalBytes =
            0;

        for (var index = 0;
             index < iterations;
             index++)
        {
            var bytes =
                ActionLifecycleRecoveryCheckpointJson
                    .SerializeUtf8(
                        checkpoint);

            totalBytes =
                checked(
                    totalBytes +
                    bytes.Length);
        }

        stopwatch.Stop();

        return Measurement(
            "recovery-checkpoint-serialize",
            iterations,
            stopwatch.Elapsed,
            GC.GetAllocatedBytesForCurrentThread() -
                allocatedBefore,
            totalBytes);
    }

    private static ActionLifecycleRecoveryCheckpoint
        CreateSampleCheckpoint()
    {
        var module =
            "PerfCheckpoint";

        var deployment =
            CompileDeployment(
                SoakProgram(
                    module));

        var store =
            new MemoryCheckpointStore();

        var vendor =
            new VirtualVendorAdapter(
                [
                    new VirtualBooleanSignalDefinition(
                        HardwareBinding(
                            module),
                        false,
                        ObservationQuality.Good),
                ]);

        var host =
            new GanglionProductionHost(
                new ProductionHostDefinition(
                    deployment.ArtifactBytes,
                    deployment.ManifestBytes,
                    vendor.HardwareBindings,
                    FeedbackBinding(
                        module)),
                SafetyKernel(),
                vendor,
                store);

        var health =
            host.Start();

        if (health.State !=
            ProductionHostState.Ready ||
            store.Bytes is null)
        {
            throw new InvalidOperationException(
                "Could not create sample recovery checkpoint.");
        }

        return
            ActionLifecycleRecoveryCheckpointJson
                .Deserialize(
                    store.Bytes);
    }


    private static PerformanceMeasurement MeasureLogVerifier(
        int records,
        int iterations)
    {
        var fixture =
            CreateVerifierFixture(
                records);

        ForceCollection();

        var allocatedBefore =
            GC.GetAllocatedBytesForCurrentThread();

        var stopwatch =
            Stopwatch.StartNew();

        long checksum =
            0;

        for (var index = 0;
             index < iterations;
             index++)
        {
            var result =
                StaticLogVerifier.Verify(
                    fixture.LogBytes,
                    fixture.PatternBytes);

            if (!result.IsValid)
            {
                throw new InvalidOperationException(
                    "LogVerifier performance fixture did not pass.");
            }

            checksum =
                checked(
                    checksum +
                    result.Findings.Count +
                    1);
        }

        stopwatch.Stop();

        var operations =
            checked(
                records *
                iterations);

        return Measurement(
            "static-log-verifier-records",
            operations,
            stopwatch.Elapsed,
            GC.GetAllocatedBytesForCurrentThread() -
                allocatedBefore,
            checksum);
    }

    private static PerformanceMeasurement MeasureEvidenceReconciliation(
        int iterations)
    {
        var fixture =
            CreateEvidenceFixture();

        ForceCollection();

        var allocatedBefore =
            GC.GetAllocatedBytesForCurrentThread();

        var stopwatch =
            Stopwatch.StartNew();

        long checksum =
            0;

        for (var index = 0;
             index < iterations;
             index++)
        {
            var result =
                DesignExecutionReconciler.ReconcileReport(
                    fixture.Profile,
                    fixture.LogBytes,
                    fixture.PatternBytes);

            if (!result.Success ||
                result.Report is null)
            {
                throw new InvalidOperationException(
                    "M27 evidence reconciliation performance fixture did not produce a report.");
            }

            checksum =
                checked(
                    checksum +
                    result.Report.EntityEvidence.Count +
                    result.Report.OperationEvidence.Count +
                    result.Report.AnalysisRuleEvidence.Count +
                    1);
        }

        stopwatch.Stop();

        return Measurement(
            "design-execution-evidence-reconciliation",
            iterations,
            stopwatch.Elapsed,
            GC.GetAllocatedBytesForCurrentThread() -
                allocatedBefore,
            checksum);
    }

    private static EvidenceFixture CreateEvidenceFixture()
    {
        var source =
            new SourceText(
                "performance-evidence.ganglion",
                """
                ganglion project 1;

                equipment PerfEvidence {
                    role Axis;
                    observation level Ready on Axis;
                    operation Move on Axis
                        intent "Move"
                        resource "Axis"
                        payload "Target=1";
                }

                analysis 1 "PerfEvidence.acceptance" {
                    rule "no-faults" Forbid {
                        match FaultRaised {
                        }
                    }
                }
                """);

        var generated =
            GanglionProjectGenerator.Generate(
                source);

        var project =
            GanglionProjectParser.Parse(
                source);

        var patternFile =
            generated.Files.Single(
                static file =>
                    file.FileName.EndsWith(
                        ".gngp",
                        StringComparison.Ordinal));

        var pattern =
            AnalysisPatternArtifactSerializer.Deserialize(
                patternFile.Content);

        var profileResult =
            CapabilityUsageAnalyzer.AnalyzeValidatedProjectV1(
                new ValidatedProjectCapabilityInput(
                    project,
                    generated.Artifact,
                    pattern));

        if (!profileResult.Success ||
            profileResult.Report is not
                CapabilityUsageReport profile)
        {
            throw new InvalidOperationException(
                "Could not create M27 evidence performance capability profile.");
        }

        var logBytes =
            BuildEvidenceLog(
                pattern);

        var patternBytes =
            AnalysisPatternArtifactSerializer.SerializeUtf8(
                pattern);

        var validation =
            DesignExecutionReconciler.ReconcileReport(
                profile,
                logBytes,
                patternBytes);

        if (!validation.Success)
        {
            throw new InvalidOperationException(
                "Generated M27 evidence performance fixture is invalid.");
        }

        return new EvidenceFixture(
            profile,
            logBytes,
            patternBytes);
    }

    private static byte[] BuildEvidenceLog(
        AnalysisPatternArtifact pattern)
    {
        var builder =
            new StringBuilder();

        var previous =
            ExecutionLogSchema.ZeroHash;

        ulong sequence =
            1;

        void Append(
            ExecutionLogRecordType type,
            long? logicalTimestamp,
            params KeyValuePair<string, string>[] attributes)
        {
            var record =
                ExecutionLogCanonical.Create(
                    sequence,
                    type,
                    logicalTimestamp,
                    attributes,
                    previous);

            builder.Append(
                ExecutionLogCanonical.Serialize(
                    record));
            builder.Append(
                '\n');

            previous =
                record.RecordHash;

            sequence =
                checked(
                    sequence + 1);
        }

        Append(
            ExecutionLogRecordType.SessionStarted,
            null,
            new KeyValuePair<string, string>(
                "profile",
                "performance-evidence"));

        Append(
            ExecutionLogRecordType.ArtifactActivated,
            0,
            new KeyValuePair<string, string>(
                "artifactFileDigest",
                pattern.TargetArtifactFileDigest),
            new KeyValuePair<string, string>(
                "artifactVersion",
                pattern.TargetArtifactVersion),
            new KeyValuePair<string, string>(
                "networkVersion",
                pattern.TargetNetworkVersion));

        Append(
            ExecutionLogRecordType.SessionStopped,
            1);

        return Encoding.UTF8.GetBytes(
            builder.ToString());
    }

    private static VerifierFixture CreateVerifierFixture(
        int recordCount)
    {
        if (recordCount < 3)
        {
            throw new ArgumentOutOfRangeException(
                nameof(recordCount),
                "Verifier record count must be at least 3.");
        }

        var target =
            CompileVerifierTarget();

        var patternSource =
            JsonSerializer.SerializeToUtf8Bytes(
                new
                {
                    sourceVersion = 1,
                    profileId =
                        "performance",
                    rules =
                        new object[]
                        {
                            new
                            {
                                id =
                                    "no-faults",
                                kind =
                                    "Forbid",
                                match =
                                    new
                                    {
                                        recordType =
                                            ExecutionLogRecordType
                                                .FaultRaised
                                                .ToString(),
                                        attributes =
                                            new Dictionary<string, string>(
                                                StringComparer.Ordinal),
                                    },
                            },
                        },
                });

        var patternCompile =
            AnalysisPatternCompiler.Compile(
                patternSource,
                target.Bytes);

        if (!patternCompile.Success ||
            patternCompile.Artifact is not
                AnalysisPatternArtifact pattern)
        {
            throw new InvalidOperationException(
                "Could not compile performance analysis pattern.");
        }

        var patternBytes =
            AnalysisPatternArtifactSerializer
                .SerializeUtf8(
                    pattern);

        var logBytes =
            BuildVerifierLog(
                target,
                recordCount);

        var validation =
            StaticLogVerifier.Verify(
                logBytes,
                patternBytes);

        if (!validation.IsValid)
        {
            throw new InvalidOperationException(
                "Generated LogVerifier performance fixture is invalid.");
        }

        return new VerifierFixture(
            logBytes,
            patternBytes);
    }

    private static VerifierTarget CompileVerifierTarget()
    {
        var result =
            GanglionCompiler.Compile(
                new GanglionCompilation(
                    [
                        new SourceText(
                            "performance-verifier.ganglion",
                            SoakProgram(
                                "PerfVerifier")),
                    ]));

        if (!result.Success ||
            result.Artifact is not
                CompiledGanglionArtifact artifact)
        {
            throw new InvalidOperationException(
                "Could not compile LogVerifier performance target.");
        }

        var bytes =
            Encoding.UTF8.GetBytes(
                CanonicalArtifactSerializer.Serialize(
                    artifact));

        var inspection =
            DeploymentArtifactInspector.Inspect(
                bytes);

        if (!inspection.IsValid)
        {
            throw new InvalidOperationException(
                "LogVerifier performance target was invalid.");
        }

        return new VerifierTarget(
            bytes,
            artifact,
            inspection.ArtifactFileDigest.Value);
    }

    private static byte[] BuildVerifierLog(
        VerifierTarget target,
        int recordCount)
    {
        var builder =
            new StringBuilder();

        var previous =
            ExecutionLogSchema.ZeroHash;

        ulong sequence =
            1;

        void Append(
            ExecutionLogRecordType type,
            long? logicalTimestamp,
            params KeyValuePair<string, string>[] attributes)
        {
            var record =
                ExecutionLogCanonical.Create(
                    sequence,
                    type,
                    logicalTimestamp,
                    attributes,
                    previous);

            builder.Append(
                ExecutionLogCanonical.Serialize(
                    record));
            builder.Append(
                '\n');

            previous =
                record.RecordHash;

            sequence =
                checked(
                    sequence + 1);
        }

        Append(
            ExecutionLogRecordType.SessionStarted,
            null,
            new KeyValuePair<string, string>(
                "profile",
                "performance"));

        Append(
            ExecutionLogRecordType.ArtifactActivated,
            0,
            new KeyValuePair<string, string>(
                "artifactFileDigest",
                target.Digest),
            new KeyValuePair<string, string>(
                "artifactVersion",
                target.Artifact.ArtifactVersion.Value),
            new KeyValuePair<string, string>(
                "networkVersion",
                target.Artifact.Network.Version.Value));

        var checkpointCount =
            recordCount - 3;

        for (var index = 0;
             index < checkpointCount;
             index++)
        {
            Append(
                ExecutionLogRecordType.CheckpointCommitted,
                index + 1,
                new KeyValuePair<string, string>(
                    "digest",
                    "sha256:" +
                    new string(
                        'b',
                        64)));
        }

        Append(
            ExecutionLogRecordType.SessionStopped,
            checkpointCount);

        return Encoding.UTF8.GetBytes(
            builder.ToString());
    }

    private static DeploymentBytes CompileDeployment(
        string source)
    {
        var compile =
            GanglionCompiler.Compile(
                new GanglionCompilation(
                    [
                        new SourceText(
                            "performance.ganglion",
                            source),
                    ]));

        if (!compile.Success ||
            compile.Artifact is not
                CompiledGanglionArtifact artifact)
        {
            throw new InvalidOperationException(
                "Could not compile performance deployment.");
        }

        var artifactBytes =
            Encoding.UTF8.GetBytes(
                CanonicalArtifactSerializer.Serialize(
                    artifact));

        var inspection =
            DeploymentArtifactInspector.Inspect(
                artifactBytes);

        if (!inspection.IsValid)
        {
            throw new InvalidOperationException(
                "Performance deployment artifact was invalid.");
        }

        var manifestBytes =
            Encoding.UTF8.GetBytes(
                DeploymentManifestSerializer.Serialize(
                    DeploymentArtifactInspector.CreateManifest(
                        inspection)));

        return new DeploymentBytes(
            artifactBytes,
            manifestBytes);
    }

    private static HardwareBooleanChannelBinding
        HardwareBinding(
            string module) =>
        new(
            new HardwareSignalId(
                "sensor"),
            new BooleanSensoryBinding(
                new SemanticInputBindingId(
                    $"{module}::sensor"),
                SensoryBindingMode.LevelWithReconciliation,
                new NeuronId(
                    $"{module}::SensorTrue"),
                new NeuronId(
                    $"{module}::SensorFalse"),
                new NeuronId(
                    $"{module}::SensorUnknown")));

    private static OutcomeFeedbackBinding FeedbackBinding(
        string module) =>
        new(
            new SemanticInputBindingId(
                $"{module}::OutcomeFeedback"),
            AcceptedSourceNeuronId:
                new NeuronId(
                    $"{module}::Outcome"),
            StartedSourceNeuronId:
                new NeuronId(
                    $"{module}::Outcome"),
            CompletedSourceNeuronId:
                new NeuronId(
                    $"{module}::Outcome"),
            FailedSourceNeuronId:
                new NeuronId(
                    $"{module}::Outcome"),
            CancelledSourceNeuronId:
                new NeuronId(
                    $"{module}::Outcome"));

    private static ReferenceSafetyKernel SafetyKernel() =>
        new(
            new SafetyPolicy(
                new SafetyPolicyVersion(
                    "performance-policy"),
                ["Permit"]));

    private static string SoakProgram(
        string module) =>
        $$"""
        ganglion 1;
        module {{module}} {
            input bool Sensor mode level {
                true -> SensorTrue;
                false -> SensorFalse;
                unknown -> SensorUnknown;
            };
            input pulse Outcome;
            neuron Sink accumulator threshold 1000000.0;
            connect sensor_true:
                SensorTrue -> Sink
                weight 1.0
                delay 0ms;
            connect sensor_false:
                SensorFalse -> Sink
                weight -1.0
                delay 0ms;
        }
        """;

    private static PerformanceMeasurement Measurement(
        string name,
        int operations,
        TimeSpan elapsed,
        long allocatedBytes,
        long checksum)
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
            checksum);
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

    private sealed record DeploymentBytes(
        byte[] ArtifactBytes,
        byte[] ManifestBytes);

    private sealed record VerifierTarget(
        byte[] Bytes,
        CompiledGanglionArtifact Artifact,
        string Digest);

    private sealed record VerifierFixture(
        byte[] LogBytes,
        byte[] PatternBytes);

    private sealed record EvidenceFixture(
        CapabilityUsageReport Profile,
        byte[] LogBytes,
        byte[] PatternBytes);

    private sealed class CountingLogSink
        : IExecutionLogSink
    {
        public long BytesWritten
        {
            get;
            private set;
        }

        public void Append(
            ReadOnlySpan<byte> bytes)
        {
            BytesWritten =
                checked(
                    BytesWritten +
                    bytes.Length);
        }

        public void Dispose()
        {
        }
    }

    private sealed class MemoryCheckpointStore
        : IRecoveryCheckpointStore
    {
        public byte[]? Bytes
        {
            get;
            private set;
        }

        public byte[]? TryRead() =>
            Bytes?.ToArray();

        public void WriteAtomic(
            ReadOnlySpan<byte> bytes)
        {
            Bytes =
                bytes.ToArray();
        }
    }
}

public sealed record PerformanceMeasurement(
    string Name,
    int Operations,
    double ElapsedMilliseconds,
    double OperationsPerSecond,
    long AllocatedBytes,
    double AllocatedBytesPerOperation,
    long Checksum);

public sealed record PerformanceReport(
    int SchemaVersion,
    DateTimeOffset GeneratedAtUtc,
    string? GitSha,
    string Framework,
    string OperatingSystem,
    string ProcessArchitecture,
    int ProcessorCount,
    bool ServerGc,
    IReadOnlyList<PerformanceMeasurement>
        Measurements);

public sealed record PerformanceOptions(
    int RuntimeEvents,
    int VendorFrames,
    int LogRecords,
    int CheckpointIterations,
    int VerifierRecords,
    int VerifierIterations,
    string? OutputPath)
{
    public static PerformanceOptions Parse(
        string[] args)
    {
        var runtimeEvents =
            100_000;

        var vendorFrames =
            100_000;

        var logRecords =
            100_000;

        var checkpointIterations =
            10_000;

        var verifierRecords =
            2_000;

        var verifierIterations =
            50;

        string? outputPath =
            null;

        for (var index = 0;
             index < args.Length;
             index++)
        {
            var option =
                args[index];

            switch (option)
            {
                case "--runtime-events":
                    runtimeEvents =
                        PositiveInt(
                            args,
                            ref index,
                            option);
                    break;

                case "--vendor-frames":
                    vendorFrames =
                        PositiveInt(
                            args,
                            ref index,
                            option);
                    break;

                case "--log-records":
                    logRecords =
                        PositiveInt(
                            args,
                            ref index,
                            option);
                    break;

                case "--checkpoint-iterations":
                    checkpointIterations =
                        PositiveInt(
                            args,
                            ref index,
                            option);
                    break;

                case "--verifier-records":
                    verifierRecords =
                        PositiveInt(
                            args,
                            ref index,
                            option);
                    break;

                case "--verifier-iterations":
                    verifierIterations =
                        PositiveInt(
                            args,
                            ref index,
                            option);
                    break;

                case "--output":
                    outputPath =
                        RequiredValue(
                            args,
                            ref index,
                            option);
                    break;

                default:
                    throw new ArgumentException(
                        $"Unknown performance option '{option}'.");
            }
        }

        return new PerformanceOptions(
            runtimeEvents,
            vendorFrames,
            logRecords,
            checkpointIterations,
            verifierRecords,
            verifierIterations,
            outputPath);
    }

    private static int PositiveInt(
        string[] args,
        ref int index,
        string option)
    {
        var value =
            RequiredValue(
                args,
                ref index,
                option);

        if (!int.TryParse(
                value,
                out var parsed) ||
            parsed <= 0)
        {
            throw new ArgumentException(
                $"{option} must be a positive integer.");
        }

        return parsed;
    }

    private static string RequiredValue(
        string[] args,
        ref int index,
        string option)
    {
        if (index + 1 >=
            args.Length)
        {
            throw new ArgumentException(
                $"{option} requires a value.");
        }

        index++;

        var value =
            args[index];

        if (string.IsNullOrWhiteSpace(
                value))
        {
            throw new ArgumentException(
                $"{option} requires a non-empty value.");
        }

        return value;
    }
}
