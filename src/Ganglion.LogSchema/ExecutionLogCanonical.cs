using System.Collections.ObjectModel;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Ganglion.LogSchema;

public static class ExecutionLogCanonical
{
    public static ExecutionLogRecord Create(
        ulong sequence,
        ExecutionLogRecordType recordType,
        long? logicalTimestampNanoseconds,
        IEnumerable<KeyValuePair<string, string>>? attributes,
        string previousRecordHash)
    {
        if (sequence == 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(sequence));
        }

        if (!Enum.IsDefined(
                typeof(ExecutionLogRecordType),
                recordType))
        {
            throw new ArgumentOutOfRangeException(
                nameof(recordType));
        }

        ValidateHashText(
            previousRecordHash,
            nameof(previousRecordHash));

        var normalized =
            NormalizeAttributes(
                attributes);

        var provisional =
            new ExecutionLogRecord(
                ExecutionLogSchema.Version,
                sequence,
                recordType,
                logicalTimestampNanoseconds,
                normalized,
                previousRecordHash,
                string.Empty);

        var hash =
            ComputeHash(
                provisional);

        return new ExecutionLogRecord(
            provisional.SchemaVersion,
            provisional.Sequence,
            provisional.RecordType,
            provisional.LogicalTimestampNanoseconds,
            provisional.Attributes,
            provisional.PreviousRecordHash,
            hash);
    }

    public static string Serialize(
        ExecutionLogRecord record)
    {
        ArgumentNullException.ThrowIfNull(
            record);

        ValidateRecordShape(
            record);

        using var stream =
            new MemoryStream();

        using (var writer =
               new Utf8JsonWriter(
                   stream,
                   new JsonWriterOptions
                   {
                       Indented = false,
                       SkipValidation = false,
                   }))
        {
            WriteRecord(
                writer,
                record,
                includeRecordHash: true);
        }

        return Encoding.UTF8.GetString(
            stream.ToArray());
    }

    public static byte[] SerializeUtf8(
        ExecutionLogRecord record) =>
        Encoding.UTF8.GetBytes(
            Serialize(record));

    public static ExecutionLogRecord Deserialize(
        string json)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(
            json);

        using var document =
            JsonDocument.Parse(json);

        var root =
            document.RootElement;

        if (root.ValueKind !=
            JsonValueKind.Object)
        {
            throw new InvalidOperationException(
                "Execution log record must be a JSON object.");
        }

        var schemaVersion =
            root.GetProperty(
                "schemaVersion")
            .GetInt32();

        var sequence =
            root.GetProperty(
                "sequence")
            .GetUInt64();

        var recordTypeText =
            root.GetProperty(
                "recordType")
            .GetString()
            ?? throw new InvalidOperationException(
                "Execution log record type is missing.");

        if (!Enum.TryParse<ExecutionLogRecordType>(
                recordTypeText,
                ignoreCase: false,
                out var recordType) ||
            !Enum.IsDefined(
                typeof(ExecutionLogRecordType),
                recordType))
        {
            throw new InvalidOperationException(
                $"Unknown execution log record type '{recordTypeText}'.");
        }

        var logicalElement =
            root.GetProperty(
                "logicalTimestampNanoseconds");

        long? logicalTimestamp =
            logicalElement.ValueKind ==
                JsonValueKind.Null
                ? null
                : logicalElement.GetInt64();

        var attributesElement =
            root.GetProperty(
                "attributes");

        var attributes =
            new SortedDictionary<string, string>(
                StringComparer.Ordinal);

        foreach (var property in
                 attributesElement.EnumerateObject())
        {
            var value =
                property.Value.GetString()
                ?? throw new InvalidOperationException(
                    $"Execution log attribute '{property.Name}' must be a string.");

            if (!attributes.TryAdd(
                    property.Name,
                    value))
            {
                throw new InvalidOperationException(
                    $"Duplicate execution log attribute '{property.Name}'.");
            }
        }

        var previousHash =
            root.GetProperty(
                "previousRecordHash")
            .GetString()
            ?? throw new InvalidOperationException(
                "Execution log previous hash is missing.");

        var recordHash =
            root.GetProperty(
                "recordHash")
            .GetString()
            ?? throw new InvalidOperationException(
                "Execution log hash is missing.");

        var record =
            new ExecutionLogRecord(
                schemaVersion,
                sequence,
                recordType,
                logicalTimestamp,
                attributes,
                previousHash,
                recordHash);

        ValidateRecordShape(
            record);

        return record;
    }

    public static string ComputeHash(
        ExecutionLogRecord record)
    {
        ArgumentNullException.ThrowIfNull(
            record);

        using var stream =
            new MemoryStream();

        using (var writer =
               new Utf8JsonWriter(
                   stream,
                   new JsonWriterOptions
                   {
                       Indented = false,
                       SkipValidation = false,
                   }))
        {
            WriteRecord(
                writer,
                record,
                includeRecordHash: false);
        }

        var digest =
            SHA256.HashData(
                stream.ToArray());

        return "sha256:" +
            Convert.ToHexString(
                digest)
            .ToLowerInvariant();
    }

    public static bool HasValidHash(
        ExecutionLogRecord record) =>
        string.Equals(
            ComputeHash(record),
            record.RecordHash,
            StringComparison.Ordinal);

    public static ExecutionLogIntegrityResult ValidateChain(
        IEnumerable<ExecutionLogRecord> records)
    {
        ArgumentNullException.ThrowIfNull(
            records);

        var expectedSequence =
            1UL;
        var expectedPrevious =
            ExecutionLogSchema.ZeroHash;

        foreach (var record in records)
        {
            if (record.Sequence !=
                expectedSequence)
            {
                return new ExecutionLogIntegrityResult(
                    false,
                    record.Sequence,
                    $"Expected sequence {expectedSequence.ToString(CultureInfo.InvariantCulture)}.");
            }

            if (!string.Equals(
                    record.PreviousRecordHash,
                    expectedPrevious,
                    StringComparison.Ordinal))
            {
                return new ExecutionLogIntegrityResult(
                    false,
                    record.Sequence,
                    "Previous hash does not match the prior record.");
            }

            if (!HasValidHash(
                    record))
            {
                return new ExecutionLogIntegrityResult(
                    false,
                    record.Sequence,
                    "Record hash does not match canonical record content.");
            }

            expectedPrevious =
                record.RecordHash;

            expectedSequence =
                checked(
                    expectedSequence + 1);
        }

        return new ExecutionLogIntegrityResult(
            true);
    }

    private static IReadOnlyDictionary<string, string>
        NormalizeAttributes(
            IEnumerable<KeyValuePair<string, string>>?
                attributes)
    {
        var normalized =
            new SortedDictionary<string, string>(
                StringComparer.Ordinal);

        if (attributes is null)
        {
            return new ReadOnlyDictionary<string, string>(
                normalized);
        }

        foreach (var pair in attributes)
        {
            if (string.IsNullOrWhiteSpace(
                    pair.Key))
            {
                throw new ArgumentException(
                    "Execution log attribute names must be non-empty.",
                    nameof(attributes));
            }

            if (pair.Value is null)
            {
                throw new ArgumentException(
                    $"Execution log attribute '{pair.Key}' has a null value.",
                    nameof(attributes));
            }

            if (!normalized.TryAdd(
                    pair.Key,
                    pair.Value))
            {
                throw new ArgumentException(
                    $"Duplicate execution log attribute '{pair.Key}'.",
                    nameof(attributes));
            }
        }

        return new ReadOnlyDictionary<string, string>(
            normalized);
    }

    private static void WriteRecord(
        Utf8JsonWriter writer,
        ExecutionLogRecord record,
        bool includeRecordHash)
    {
        writer.WriteStartObject();

        writer.WriteNumber(
            "schemaVersion",
            record.SchemaVersion);

        writer.WriteNumber(
            "sequence",
            record.Sequence);

        writer.WriteString(
            "recordType",
            record.RecordType.ToString());

        writer.WritePropertyName(
            "logicalTimestampNanoseconds");

        if (record.LogicalTimestampNanoseconds
            is { } logicalTimestamp)
        {
            writer.WriteNumberValue(
                logicalTimestamp);
        }
        else
        {
            writer.WriteNullValue();
        }

        writer.WritePropertyName(
            "attributes");
        writer.WriteStartObject();

        foreach (var pair in
                 record.Attributes
                     .OrderBy(
                         static pair =>
                             pair.Key,
                         StringComparer.Ordinal))
        {
            writer.WriteString(
                pair.Key,
                pair.Value);
        }

        writer.WriteEndObject();

        writer.WriteString(
            "previousRecordHash",
            record.PreviousRecordHash);

        if (includeRecordHash)
        {
            writer.WriteString(
                "recordHash",
                record.RecordHash);
        }

        writer.WriteEndObject();
        writer.Flush();
    }

    private static void ValidateRecordShape(
        ExecutionLogRecord record)
    {
        if (record.SchemaVersion !=
            ExecutionLogSchema.Version)
        {
            throw new InvalidOperationException(
                $"Unsupported execution log schema version '{record.SchemaVersion}'.");
        }

        if (record.Sequence == 0)
        {
            throw new InvalidOperationException(
                "Execution log sequence must be non-zero.");
        }

        if (!Enum.IsDefined(
                typeof(ExecutionLogRecordType),
                record.RecordType))
        {
            throw new InvalidOperationException(
                "Execution log record type is invalid.");
        }

        ValidateHashText(
            record.PreviousRecordHash,
            nameof(record.PreviousRecordHash));

        ValidateHashText(
            record.RecordHash,
            nameof(record.RecordHash));

        foreach (var pair in record.Attributes)
        {
            if (string.IsNullOrWhiteSpace(
                    pair.Key) ||
                pair.Value is null)
            {
                throw new InvalidOperationException(
                    "Execution log attributes must use non-empty names and non-null string values.");
            }
        }
    }

    private static void ValidateHashText(
        string value,
        string parameterName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(
            value,
            parameterName);

        if (!value.StartsWith(
                "sha256:",
                StringComparison.Ordinal) ||
            value.Length !=
                "sha256:".Length + 64 ||
            value[
                "sha256:".Length..]
            .Any(
                static character =>
                    !char.IsAsciiHexDigit(
                        character) ||
                    char.IsUpper(
                        character)))
        {
            throw new ArgumentException(
                "Execution log hash must be lowercase sha256:<64 hex>.",
                parameterName);
        }
    }
}
