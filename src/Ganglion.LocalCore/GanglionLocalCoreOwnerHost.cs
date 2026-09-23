using System.Text.Json;
using System.Text.Json.Serialization;
using Ganglion.Adapters;
using Ganglion.Core;
using Ganglion.Hardware;
using Ganglion.LocalControl;
using Ganglion.LocalHost;
using Ganglion.Production;
using Ganglion.Safety;
using Ganglion.Vendors.Virtual;

namespace Ganglion.LocalCore;

/// <summary>
/// Bounded Owner carrier used by application hosts such as Ganglion.Operator.
/// It consumes the same generated local-host.json contract as Ganglion.LocalHost,
/// but exposes only Ganglion.LocalCore to the application layer.
/// </summary>
public sealed class GanglionLocalCoreOwnerHost
    : IDisposable
{
    private readonly GanglionLocalSession session;
    private readonly GanglionLocalCore core;
    private bool disposed;

    private GanglionLocalCoreOwnerHost(
        GanglionLocalSession session,
        GanglionLocalCore core,
        string pipeName)
    {
        this.session = session;
        this.core = core;
        PipeName = pipeName;
    }

    public GanglionLocalCore Core =>
        core;

    public string PipeName
    {
        get;
    }

    public ProductionHostHealth Health =>
        session.Health;

    public bool IsStopped =>
        session.IsStopped;

    public static GanglionLocalCoreOwnerHost Open(
        string configurationPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(
            configurationPath);

        var configuration =
            OwnerFileConfiguration.Load(
                configurationPath);

        var vendor =
            configuration.CreateVirtualVendor();

        var log =
            new AppendOnlyExecutionLogWriter(
                new FileExecutionLogSink(
                    configuration.ExecutionLogPath));

        var session =
            new GanglionLocalSession(
                new LocalSessionDefinition(
                    File.ReadAllBytes(
                        configuration.ArtifactPath),
                    File.ReadAllBytes(
                        configuration.ManifestPath),
                    configuration.CreateOutcomeFeedback(),
                    configuration.CreateSafetyContext(),
                    configuration.MaxTimestampStepsPerRun),
                configuration.CreateSafetyKernel(),
                vendor,
                new FileRecoveryCheckpointStore(
                    configuration.CheckpointPath),
                log);

        try
        {
            var health =
                session.Start();

            if (health.State ==
                ProductionHostState.Ready)
            {
                session.ConnectVendor(
                    configuration.ConnectionGeneration,
                    new NcsTime(
                        configuration
                            .InitialLogicalTimeNanoseconds));
            }

            var core =
                GanglionLocalCore.OpenOwner(
                    session,
                    vendor,
                    configuration.ControlPipeName);

            return new GanglionLocalCoreOwnerHost(
                session,
                core,
                configuration.ControlPipeName);
        }
        catch
        {
            session.Dispose();
            throw;
        }
    }

    public void ServeOnce(
        CancellationToken cancellationToken =
            default)
    {
        EnsureOpen();

        core.ServeOnce(
            cancellationToken);
    }

    public void Stop()
    {
        EnsureOpen();

        if (!session.IsStopped)
        {
            session.Stop();
        }
    }

    public void Dispose()
    {
        if (disposed)
        {
            return;
        }

        disposed = true;

        try
        {
            if (!session.IsStopped)
            {
                session.Stop();
            }
        }
        finally
        {
            core.Dispose();
            session.Dispose();
        }
    }

    private void EnsureOpen()
    {
        if (disposed)
        {
            throw new ObjectDisposedException(
                nameof(GanglionLocalCoreOwnerHost));
        }
    }

    private sealed class OwnerFileConfiguration
    {
        public int SchemaVersion { get; set; } =
            1;

        public string ArtifactPath { get; set; } =
            string.Empty;

        public string ManifestPath { get; set; } =
            string.Empty;

        public string CheckpointPath { get; set; } =
            string.Empty;

        public string ExecutionLogPath { get; set; } =
            string.Empty;

        public ulong ConnectionGeneration { get; set; } =
            1;

        public long InitialLogicalTimeNanoseconds
        {
            get;
            set;
        }

        public int MaxTimestampStepsPerRun { get; set; } =
            4096;

        public string ControlPipeName { get; set; } =
            LocalControlContract.DefaultPipeName;

        public List<OwnerVirtualSignalConfiguration>
            Signals
        {
            get;
            set;
        } = [];

        public OwnerOutcomeFeedbackConfiguration
            OutcomeFeedback
        {
            get;
            set;
        } = new();

        public OwnerSafetyConfiguration Safety
        {
            get;
            set;
        } = new();

        public static OwnerFileConfiguration Load(
            string path)
        {
            var options =
                new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive =
                        true,
                };

            options.Converters.Add(
                new JsonStringEnumConverter());

            var result =
                JsonSerializer.Deserialize<OwnerFileConfiguration>(
                    File.ReadAllText(
                        path),
                    options)
                ?? throw new InvalidOperationException(
                    "Local host configuration deserialized to null.");

            if (result.SchemaVersion != 1)
            {
                throw new InvalidOperationException(
                    $"Unsupported local host configuration schema '{result.SchemaVersion}'.");
            }

            if (string.IsNullOrWhiteSpace(
                    result.ArtifactPath) ||
                string.IsNullOrWhiteSpace(
                    result.ManifestPath) ||
                string.IsNullOrWhiteSpace(
                    result.CheckpointPath) ||
                string.IsNullOrWhiteSpace(
                    result.ExecutionLogPath) ||
                string.IsNullOrWhiteSpace(
                    result.ControlPipeName))
            {
                throw new InvalidOperationException(
                    "Local host paths and controlPipeName must be non-empty.");
            }

            var directory =
                Path.GetDirectoryName(
                    Path.GetFullPath(
                        path))
                ?? Directory.GetCurrentDirectory();

            result.ArtifactPath =
                ResolvePath(
                    directory,
                    result.ArtifactPath);
            result.ManifestPath =
                ResolvePath(
                    directory,
                    result.ManifestPath);
            result.CheckpointPath =
                ResolvePath(
                    directory,
                    result.CheckpointPath);
            result.ExecutionLogPath =
                ResolvePath(
                    directory,
                    result.ExecutionLogPath);

            return result;
        }

        public VirtualVendorAdapter
            CreateVirtualVendor() =>
            new(
                Signals.Select(
                    signal =>
                        new VirtualBooleanSignalDefinition(
                            new HardwareBooleanChannelBinding(
                                new HardwareSignalId(
                                    signal.SignalId),
                                new BooleanSensoryBinding(
                                    new SemanticInputBindingId(
                                        signal.BindingId),
                                    signal.Mode,
                                    new NeuronId(
                                        signal.TrueNeuronId),
                                    new NeuronId(
                                        signal.FalseNeuronId),
                                    new NeuronId(
                                        signal.UnknownNeuronId))),
                            signal.InitialValue,
                            signal.InitialQuality,
                            signal.InitialCorrelationSequence)));

        public OutcomeFeedbackBinding
            CreateOutcomeFeedback() =>
            new(
                new SemanticInputBindingId(
                    OutcomeFeedback.BindingId),
                AcceptedSourceNeuronId:
                    Neuron(
                        OutcomeFeedback
                            .AcceptedSourceNeuronId),
                StartedSourceNeuronId:
                    Neuron(
                        OutcomeFeedback
                            .StartedSourceNeuronId),
                CompletedSourceNeuronId:
                    Neuron(
                        OutcomeFeedback
                            .CompletedSourceNeuronId),
                FailedSourceNeuronId:
                    Neuron(
                        OutcomeFeedback
                            .FailedSourceNeuronId),
                CancelledSourceNeuronId:
                    Neuron(
                        OutcomeFeedback
                            .CancelledSourceNeuronId));

        public ReferenceSafetyKernel
            CreateSafetyKernel() =>
            new(
                new SafetyPolicy(
                    new SafetyPolicyVersion(
                        Safety.PolicyVersion),
                    Safety.RequiredTrueFacts));

        public SafetyContextSnapshot
            CreateSafetyContext() =>
            new(
                Safety.ContextVersion,
                new NcsTime(
                    Safety.ObservedAtNanoseconds),
                new NcsTime(
                    Safety.ValidUntilNanoseconds),
                Safety.Facts
                    .OrderBy(
                        static pair =>
                            pair.Key,
                        StringComparer.Ordinal)
                    .Select(
                        static pair =>
                            new SafetyFact(
                                pair.Key,
                                pair.Value)),
                Safety.OperatingMode);

        private static string ResolvePath(
            string directory,
            string value) =>
            Path.IsPathRooted(
                value)
                ? value
                : Path.GetFullPath(
                    Path.Combine(
                        directory,
                        value));

        private static NeuronId? Neuron(
            string? value) =>
            string.IsNullOrWhiteSpace(
                value)
                ? null
                : new NeuronId(
                    value);
    }

    private sealed class OwnerVirtualSignalConfiguration
    {
        public string SignalId { get; set; } =
            string.Empty;

        public string BindingId { get; set; } =
            string.Empty;

        public SensoryBindingMode Mode { get; set; } =
            SensoryBindingMode.LevelWithReconciliation;

        public string TrueNeuronId { get; set; } =
            string.Empty;

        public string FalseNeuronId { get; set; } =
            string.Empty;

        public string UnknownNeuronId { get; set; } =
            string.Empty;

        public bool InitialValue { get; set; }

        public ObservationQuality InitialQuality
        {
            get;
            set;
        } = ObservationQuality.Good;

        public ulong? InitialCorrelationSequence
        {
            get;
            set;
        }
    }

    private sealed class OwnerOutcomeFeedbackConfiguration
    {
        public string BindingId { get; set; } =
            string.Empty;

        public string? AcceptedSourceNeuronId
        {
            get;
            set;
        }

        public string? StartedSourceNeuronId
        {
            get;
            set;
        }

        public string? CompletedSourceNeuronId
        {
            get;
            set;
        }

        public string? FailedSourceNeuronId
        {
            get;
            set;
        }

        public string? CancelledSourceNeuronId
        {
            get;
            set;
        }
    }

    private sealed class OwnerSafetyConfiguration
    {
        public string PolicyVersion { get; set; } =
            "local";

        public List<string> RequiredTrueFacts
        {
            get;
            set;
        } = [];

        public string ContextVersion { get; set; } =
            "local";

        public long ObservedAtNanoseconds
        {
            get;
            set;
        }

        public long ValidUntilNanoseconds
        {
            get;
            set;
        } = long.MaxValue;

        public string OperatingMode { get; set; } =
            string.Empty;

        public Dictionary<string, bool> Facts
        {
            get;
            set;
        } =
            new(
                StringComparer.Ordinal);
    }
}
