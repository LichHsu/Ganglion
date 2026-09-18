using System.Collections.ObjectModel;

namespace Ganglion.LogSchema;

public static class ExecutionLogSchema
{
    public const int Version = 1;

    public const string ZeroHash =
        "sha256:0000000000000000000000000000000000000000000000000000000000000000";
}

public enum ExecutionLogRecordType
{
    SessionStarted = 0,
    ArtifactActivated = 1,
    VendorConnected = 2,
    VendorDisconnected = 3,
    HardwareSnapshotAccepted = 4,
    HardwareFrameAccepted = 5,
    SemanticInputAccepted = 6,
    RuntimeTimestampAdvanced = 7,
    SpikeEmitted = 8,
    ActionIntentProduced = 9,
    ArbitrationDecision = 10,
    SafetyDecision = 11,
    ActionDispatched = 12,
    ActionOutcomeAccepted = 13,
    FeedbackInputAccepted = 14,
    ReconciliationCompleted = 15,
    CheckpointCommitted = 16,
    FaultRaised = 17,
    SessionStopped = 18,
}

public sealed class ExecutionLogRecord
{
    internal ExecutionLogRecord(
        int schemaVersion,
        ulong sequence,
        ExecutionLogRecordType recordType,
        long? logicalTimestampNanoseconds,
        IReadOnlyDictionary<string, string> attributes,
        string previousRecordHash,
        string recordHash)
    {
        SchemaVersion =
            schemaVersion;
        Sequence =
            sequence;
        RecordType =
            recordType;
        LogicalTimestampNanoseconds =
            logicalTimestampNanoseconds;
        var normalized =
            new SortedDictionary<string, string>(
                StringComparer.Ordinal);

        foreach (var pair in attributes)
        {
            normalized.Add(
                pair.Key,
                pair.Value);
        }

        Attributes =
            new ReadOnlyDictionary<string, string>(
                normalized);
        PreviousRecordHash =
            previousRecordHash;
        RecordHash =
            recordHash;
    }

    public int SchemaVersion { get; }

    public ulong Sequence { get; }

    public ExecutionLogRecordType RecordType { get; }

    public long? LogicalTimestampNanoseconds { get; }

    public IReadOnlyDictionary<string, string> Attributes { get; }

    public string PreviousRecordHash { get; }

    public string RecordHash { get; }
}

public sealed record ExecutionLogIntegrityResult(
    bool IsValid,
    ulong? FailedSequence = null,
    string? Reason = null);
