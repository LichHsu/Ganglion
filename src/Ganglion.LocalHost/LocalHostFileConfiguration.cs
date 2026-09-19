using System.Text.Json;
using System.Text.Json.Serialization;
using Ganglion.Adapters;
using Ganglion.Core;
using Ganglion.Hardware;
using Ganglion.LocalControl;
using Ganglion.Safety;
using Ganglion.Vendors.Virtual;

namespace Ganglion.LocalHost;

internal sealed class LocalHostFileConfiguration
{
    public int SchemaVersion { get; set; } = 1;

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

    public long InitialLogicalTimeNanoseconds { get; set; }

    public int MaxTimestampStepsPerRun { get; set; } =
        4096;

    public string ControlPipeName { get; set; } =
        LocalControlContract.DefaultPipeName;

    public List<VirtualSignalConfiguration> Signals { get; set; } =
        [];

    public OutcomeFeedbackConfiguration OutcomeFeedback { get; set; } =
        new();

    public SafetyConfiguration Safety { get; set; } =
        new();

    public static LocalHostFileConfiguration Load(
        string path)
    {
        var json =
            File.ReadAllText(
                path);

        var options =
            new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
            };

        options.Converters.Add(
            new JsonStringEnumConverter());

        var result =
            JsonSerializer.Deserialize<LocalHostFileConfiguration>(
                json,
                options)
            ?? throw new InvalidOperationException(
                "Local host configuration deserialized to null.");

        if (result.SchemaVersion != 1)
        {
            throw new InvalidOperationException(
                $"Unsupported local host configuration schema '{result.SchemaVersion}'.");
        }

        if (string.IsNullOrWhiteSpace(
                result.ControlPipeName))
        {
            throw new InvalidOperationException(
                "Local host controlPipeName must be non-empty.");
        }

        return result;
    }

    public VirtualVendorAdapter CreateVirtualVendor() =>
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

    public OutcomeFeedbackBinding CreateOutcomeFeedback() =>
        new(
            new SemanticInputBindingId(
                OutcomeFeedback.BindingId),
            AcceptedSourceNeuronId:
                Neuron(
                    OutcomeFeedback.AcceptedSourceNeuronId),
            StartedSourceNeuronId:
                Neuron(
                    OutcomeFeedback.StartedSourceNeuronId),
            CompletedSourceNeuronId:
                Neuron(
                    OutcomeFeedback.CompletedSourceNeuronId),
            FailedSourceNeuronId:
                Neuron(
                    OutcomeFeedback.FailedSourceNeuronId),
            CancelledSourceNeuronId:
                Neuron(
                    OutcomeFeedback.CancelledSourceNeuronId));

    public ReferenceSafetyKernel CreateSafetyKernel() =>
        new(
            new SafetyPolicy(
                new SafetyPolicyVersion(
                    Safety.PolicyVersion),
                Safety.RequiredTrueFacts));

    public SafetyContextSnapshot CreateSafetyContext() =>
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

    private static NeuronId? Neuron(
        string? value) =>
        string.IsNullOrWhiteSpace(
            value)
            ? null
            : new NeuronId(value);
}

internal sealed class VirtualSignalConfiguration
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

    public ObservationQuality InitialQuality { get; set; } =
        ObservationQuality.Good;

    public ulong? InitialCorrelationSequence { get; set; }
}

internal sealed class OutcomeFeedbackConfiguration
{
    public string BindingId { get; set; } =
        string.Empty;

    public string? AcceptedSourceNeuronId { get; set; }

    public string? StartedSourceNeuronId { get; set; }

    public string? CompletedSourceNeuronId { get; set; }

    public string? FailedSourceNeuronId { get; set; }

    public string? CancelledSourceNeuronId { get; set; }
}

internal sealed class SafetyConfiguration
{
    public string PolicyVersion { get; set; } =
        "local";

    public List<string> RequiredTrueFacts { get; set; } =
        [];

    public string ContextVersion { get; set; } =
        "local";

    public long ObservedAtNanoseconds { get; set; }

    public long ValidUntilNanoseconds { get; set; } =
        long.MaxValue;

    public string OperatingMode { get; set; } =
        string.Empty;

    public Dictionary<string, bool> Facts { get; set; } =
        new(
            StringComparer.Ordinal);
}
