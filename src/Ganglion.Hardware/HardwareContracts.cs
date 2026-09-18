using Ganglion.Adapters;
using Ganglion.Core;

namespace Ganglion.Hardware;

public static class HardwareIntegrationContract
{
    public const string Version = "1";
}

public readonly record struct HardwareSignalId(
    string Value)
    : IComparable<HardwareSignalId>
{
    public int CompareTo(
        HardwareSignalId other) =>
        string.CompareOrdinal(
            Value,
            other.Value);

    public override string ToString() =>
        Value;
}

public sealed record HardwareBooleanChannelBinding(
    HardwareSignalId SignalId,
    BooleanSensoryBinding SemanticBinding);

public enum HardwareConnectionState
{
    Disconnected = 0,
    Synchronizing = 1,
    Ready = 2,
    Faulted = 3,
}

public enum HardwareGatewayFaultKind
{
    InvalidConnectionGeneration = 0,
    SnapshotRequired = 1,
    SnapshotGenerationMismatch = 2,
    IncompleteSnapshot = 3,
    DuplicateSnapshotSignal = 4,
    UnknownSignal = 5,
    GenerationMismatch = 6,
    ConflictingDuplicateFrame = 7,
    SequenceGap = 8,
    SequenceOverflow = 9,
}

public sealed record HardwareGatewayFault(
    HardwareGatewayFaultKind Kind,
    ulong ConnectionGeneration,
    ulong? Sequence = null,
    HardwareSignalId? SignalId = null);

public enum HardwareIngressStatus
{
    Accepted = 0,
    DuplicateIgnored = 1,
    StaleIgnored = 2,
    Faulted = 3,
}

public sealed record HardwareIngressResult(
    HardwareIngressStatus Status,
    IReadOnlyList<SemanticInput> SemanticInputs,
    HardwareGatewayFault? Fault);

public sealed record HardwareBooleanSnapshotValue(
    HardwareSignalId SignalId,
    bool Value,
    ObservationQuality Quality,
    ulong? CorrelationSequence = null);

public sealed record HardwareBooleanSnapshotFrame(
    ulong ConnectionGeneration,
    ulong Sequence,
    NcsTime LogicalTimestamp,
    IReadOnlyList<HardwareBooleanSnapshotValue> Values);

public sealed record HardwareBooleanIncrementalFrame(
    ulong ConnectionGeneration,
    ulong Sequence,
    NcsTime LogicalTimestamp,
    HardwareSignalId SignalId,
    bool Value,
    ObservationQuality Quality,
    ulong? CorrelationSequence = null);

public enum HardwareOutcomeRecordStatus
{
    Accepted = 0,
    DuplicateIgnored = 1,
}
