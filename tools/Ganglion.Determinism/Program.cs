using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Ganglion.Adapters;
using Ganglion.Authoring;
using Ganglion.Compiler;
using Ganglion.Control;
using Ganglion.Core;
using Ganglion.Deployment;
using Ganglion.Hardware;
using Ganglion.LocalHost;
using Ganglion.LogSchema;
using Ganglion.Production;
using Ganglion.Safety;
using Ganglion.Vendors.Abstractions;
using Ganglion.Vendors.Virtual;

namespace Ganglion.Determinism;

public static class Program
{
    public static int Main(
        string[] args)
    {
        try
        {
            var options =
                DeterminismOptions.Parse(
                    args);

            var deployment =
                CompileDeployment();

            var left =
                ExecuteScenario(
                    deployment,
                    options.Frames,
                    options.FramesPerGeneration);

            var right =
                ExecuteScenario(
                    deployment,
                    options.Frames,
                    options.FramesPerGeneration);

            AssertEquivalent(
                left,
                right);

            var report =
                new DeterminismReport(
                    SchemaVersion: 1,
                    GeneratedAtUtc:
                        DateTimeOffset.UtcNow,
                    GitSha:
                        Environment.GetEnvironmentVariable(
                            "GITHUB_SHA"),
                    Frames:
                        options.Frames,
                    FramesPerGeneration:
                        options.FramesPerGeneration,
                    VerifiedRuns: 2,
                    Equivalent: true,
                    Evidence: left);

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

    private static DeterminismEvidence ExecuteScenario(
        DeploymentBytes deployment,
        int frames,
        int framesPerGeneration)
    {
        var vendor =
            Vendor();

        var store =
            new MemoryCheckpointStore();

        var sink =
            new MemoryLogSink();

        using var writer =
            new AppendOnlyExecutionLogWriter(
                sink);

        using var session =
            new GanglionLocalSession(
                new LocalSessionDefinition(
                    deployment.ArtifactBytes,
                    deployment.ManifestBytes,
                    FeedbackBinding(),
                    AllowedContext()),
                SafetyKernel(),
                vendor,
                store,
                writer);

        var start =
            session.Start();

        Require(
            start.State ==
                ProductionHostState.Ready,
            "LocalHost determinism scenario did not start Ready.");

        var generation =
            1UL;

        var logicalMilliseconds =
            0;

        var value =
            false;

        Connect(
            session,
            generation,
            logicalMilliseconds);

        RequireActive(
            session.RunUntilQuiescent());

        for (var index = 0;
             index < frames;
             index++)
        {
            if (index > 0 &&
                index % framesPerGeneration == 0)
            {
                session.DisconnectVendor();

                logicalMilliseconds++;
                value =
                    !value;

                vendor.SetBoolean(
                    new HardwareSignalId(
                        "sensor"),
                    value,
                    ObservationQuality.Good,
                    NcsTime.FromMilliseconds(
                        logicalMilliseconds),
                    checked((ulong)(10_000 + index)));

                Require(
                    !vendor.TryReceiveIncremental(
                        out _),
                    "Disconnected Virtual Vendor unexpectedly emitted a frame.");

                generation++;

                Connect(
                    session,
                    generation,
                    logicalMilliseconds);

                RequireActive(
                    session.RunUntilQuiescent());
            }

            logicalMilliseconds++;
            value =
                !value;

            vendor.SetBoolean(
                new HardwareSignalId(
                    "sensor"),
                value,
                ObservationQuality.Good,
                NcsTime.FromMilliseconds(
                    logicalMilliseconds),
                checked((ulong)(20_000 + index)));

            var drained =
                session.DrainVendorFrames();

            Require(
                drained.Count == 1 &&
                drained[0].Status ==
                    HardwareIngressStatus.Accepted,
                "Virtual Vendor frame was not accepted exactly once.");

            RequireActive(
                session.RunUntilQuiescent());
        }

        session.Stop();

        Require(
            session.Health.State ==
                ProductionHostState.Stopped,
            "LocalHost determinism scenario did not stop cleanly.");

        var checkpointBytes =
            store.Bytes ??
            throw new InvalidOperationException(
                "Determinism scenario produced no checkpoint.");

        var logBytes =
            sink.Bytes;

        var records =
            ParseAndValidateLog(
                logBytes);

        return new DeterminismEvidence(
            GenerationCount:
                checked((int)generation),
            FinalLogicalNanoseconds:
                session.Health.CurrentLogicalTime?
                    .Nanoseconds,
            CheckpointBytes:
                checkpointBytes.Length,
            CheckpointDigest:
                Sha256(
                    checkpointBytes),
            LogBytes:
                logBytes.Length,
            LogDigest:
                Sha256(
                    logBytes),
            LogRootHash:
                session.LogRootHash,
            LogRecords:
                records.Length,
            HealthSignature:
                HealthSignature(
                    session.Health),
            ExternalCreateCount:
                vendor.ExternalCreateCount);
    }

    private static void Connect(
        GanglionLocalSession session,
        ulong generation,
        int logicalMilliseconds)
    {
        var result =
            session.ConnectVendor(
                generation,
                NcsTime.FromMilliseconds(
                    logicalMilliseconds));

        Require(
            result.Status ==
                HardwareIngressStatus.Accepted,
            "Authoritative Virtual Vendor snapshot was not accepted.");
    }

    private static void RequireActive(
        LifecycleControlRunResult result)
    {
        Require(
            result.State ==
                ControlSessionState.Active,
            "Control session did not remain Active during determinism scenario.");
    }

    private static ExecutionLogRecord[] ParseAndValidateLog(
        byte[] bytes)
    {
        var text =
            Encoding.UTF8.GetString(
                bytes);

        Require(
            text.EndsWith(
                '\n'),
            "Immutable log does not end with a canonical newline.");

        var records =
            text.Split(
                    '\n',
                    StringSplitOptions.RemoveEmptyEntries)
                .Select(
                    ExecutionLogCanonical.Deserialize)
                .ToArray();

        var integrity =
            ExecutionLogCanonical.ValidateChain(
                records);

        Require(
            integrity.IsValid,
            $"Immutable log hash chain failed at sequence {integrity.FailedSequence}: {integrity.Reason}");

        return records;
    }

    private static void AssertEquivalent(
        DeterminismEvidence left,
        DeterminismEvidence right)
    {
        if (left != right)
        {
            throw new InvalidOperationException(
                "Cross-run determinism evidence differs between identical runs." +
                Environment.NewLine +
                $"left={JsonSerializer.Serialize(left)}" +
                Environment.NewLine +
                $"right={JsonSerializer.Serialize(right)}");
        }
    }

    private static DeploymentBytes CompileDeployment()
    {
        const string module =
            "Determinism";

        var compile =
            GanglionCompiler.Compile(
                new GanglionCompilation(
                    [
                        new SourceText(
                            "determinism.ganglion",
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
                            """),
                    ]));

        if (!compile.Success ||
            compile.Artifact is not
                CompiledGanglionArtifact artifact)
        {
            throw new InvalidOperationException(
                "Could not compile cross-run determinism deployment.");
        }

        var artifactBytes =
            Encoding.UTF8.GetBytes(
                CanonicalArtifactSerializer.Serialize(
                    artifact));

        var inspection =
            DeploymentArtifactInspector.Inspect(
                artifactBytes);

        Require(
            inspection.IsValid,
            "Cross-run determinism deployment artifact was invalid.");

        var manifestBytes =
            Encoding.UTF8.GetBytes(
                DeploymentManifestSerializer.Serialize(
                    DeploymentArtifactInspector.CreateManifest(
                        inspection)));

        return new DeploymentBytes(
            artifactBytes,
            manifestBytes);
    }

    private static VirtualVendorAdapter Vendor() =>
        new(
            [
                new VirtualBooleanSignalDefinition(
                    new HardwareBooleanChannelBinding(
                        new HardwareSignalId(
                            "sensor"),
                        new BooleanSensoryBinding(
                            new SemanticInputBindingId(
                                "Determinism::sensor"),
                            SensoryBindingMode.LevelWithReconciliation,
                            new NeuronId(
                                "Determinism::SensorTrue"),
                            new NeuronId(
                                "Determinism::SensorFalse"),
                            new NeuronId(
                                "Determinism::SensorUnknown"))),
                    false,
                    ObservationQuality.Good,
                    99),
            ]);

    private static OutcomeFeedbackBinding FeedbackBinding() =>
        new(
            new SemanticInputBindingId(
                "Determinism::OutcomeFeedback"),
            AcceptedSourceNeuronId:
                new NeuronId(
                    "Determinism::Outcome"),
            StartedSourceNeuronId:
                new NeuronId(
                    "Determinism::Outcome"),
            CompletedSourceNeuronId:
                new NeuronId(
                    "Determinism::Outcome"),
            FailedSourceNeuronId:
                new NeuronId(
                    "Determinism::Outcome"),
            CancelledSourceNeuronId:
                new NeuronId(
                    "Determinism::Outcome"));

    private static ReferenceSafetyKernel SafetyKernel() =>
        new(
            new SafetyPolicy(
                new SafetyPolicyVersion(
                    "determinism-policy"),
                ["Permit"]));

    private static SafetyContextSnapshot AllowedContext() =>
        new(
            "determinism-context",
            NcsTime.Zero,
            NcsTime.FromMilliseconds(
                1_000_000_000),
            [
                new SafetyFact(
                    "Permit",
                    true),
            ]);

    private static string HealthSignature(
        ProductionHostHealth health) =>
        string.Join(
            "|",
            health.ContractVersion,
            health.State,
            health.ArtifactFileDigest,
            health.ArtifactVersion,
            health.NetworkVersion?.Value,
            health.ControlState,
            health.HardwareState,
            health.CurrentLogicalTime?.Nanoseconds,
            health.PendingExecutionCount,
            health.Fault?.Kind);

    private static string Sha256(
        byte[] bytes) =>
        "sha256:" +
        Convert.ToHexString(
                SHA256.HashData(
                    bytes))
            .ToLowerInvariant();

    private static void Require(
        bool condition,
        string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(
                message);
        }
    }

    private sealed record DeploymentBytes(
        byte[] ArtifactBytes,
        byte[] ManifestBytes);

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

    private sealed class MemoryLogSink
        : IExecutionLogSink
    {
        private readonly MemoryStream stream =
            new();

        public byte[] Bytes =>
            stream.ToArray();

        public void Append(
            ReadOnlySpan<byte> bytes)
        {
            stream.Write(
                bytes);
        }

        public void Dispose()
        {
        }
    }
}

public sealed record DeterminismEvidence(
    int GenerationCount,
    long? FinalLogicalNanoseconds,
    int CheckpointBytes,
    string CheckpointDigest,
    int LogBytes,
    string LogDigest,
    string LogRootHash,
    int LogRecords,
    string HealthSignature,
    int ExternalCreateCount);

public sealed record DeterminismReport(
    int SchemaVersion,
    DateTimeOffset GeneratedAtUtc,
    string? GitSha,
    int Frames,
    int FramesPerGeneration,
    int VerifiedRuns,
    bool Equivalent,
    DeterminismEvidence Evidence);

public sealed record DeterminismOptions(
    int Frames,
    int FramesPerGeneration,
    string? OutputPath)
{
    public static DeterminismOptions Parse(
        string[] args)
    {
        var frames =
            10_000;

        var framesPerGeneration =
            1_000;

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
                case "--frames":
                    frames =
                        PositiveInt(
                            args,
                            ref index,
                            option);
                    break;

                case "--frames-per-generation":
                    framesPerGeneration =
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
                        $"Unknown determinism option '{option}'.");
            }
        }

        return new DeterminismOptions(
            frames,
            framesPerGeneration,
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
