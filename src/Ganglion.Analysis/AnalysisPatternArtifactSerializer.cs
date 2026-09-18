using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Ganglion.Deployment;
using Ganglion.LogSchema;

namespace Ganglion.Analysis;

public static class AnalysisPatternArtifactSerializer
{
    private static readonly UTF8Encoding StrictUtf8 =
        new(
            encoderShouldEmitUTF8Identifier: false,
            throwOnInvalidBytes: true);

    public static string Serialize(
        AnalysisPatternArtifact artifact)
    {
        ArgumentNullException.ThrowIfNull(
            artifact);

        ValidateArtifact(
            artifact,
            validatePatternHash: true);

        return SerializeCore(
            artifact,
            includePatternArtifactVersion: true);
    }

    public static byte[] SerializeUtf8(
        AnalysisPatternArtifact artifact) =>
        StrictUtf8.GetBytes(
            Serialize(artifact));

    public static AnalysisPatternArtifact Load(
        ReadOnlySpan<byte> bytes)
    {
        string json;

        try
        {
            json =
                StrictUtf8.GetString(
                    bytes);
        }
        catch (DecoderFallbackException exception)
        {
            throw new InvalidOperationException(
                "Analysis pattern artifact is not valid UTF-8.",
                exception);
        }

        var artifact =
            Deserialize(
                json);

        var canonical =
            SerializeUtf8(
                artifact);

        if (!bytes.SequenceEqual(
                canonical))
        {
            throw new InvalidOperationException(
                "Analysis pattern artifact bytes are not canonical.");
        }

        return artifact;
    }

    public static AnalysisPatternArtifact Deserialize(
        string json)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(
            json);

        using var document =
            JsonDocument.Parse(
                json);

        var root =
            document.RootElement;

        var schemaVersion =
            root.GetProperty(
                "schemaVersion")
            .GetInt32();

        var sourceVersion =
            root.GetProperty(
                "sourceVersion")
            .GetInt32();

        var profileId =
            RequiredString(
                root,
                "profileId");

        var targetArtifactFileDigest =
            RequiredString(
                root,
                "targetArtifactFileDigest");

        var targetArtifactVersion =
            RequiredString(
                root,
                "targetArtifactVersion");

        var targetNetworkVersion =
            RequiredString(
                root,
                "targetNetworkVersion");

        var embeddedArtifactEncoding =
            RequiredString(
                root,
                "embeddedArtifactEncoding");

        var embeddedArtifact =
            RequiredString(
                root,
                "embeddedArtifact");

        var rules =
            root.GetProperty(
                    "rules")
                .EnumerateArray()
                .Select(
                    ReadRule)
                .ToArray();

        var patternArtifactVersion =
            RequiredString(
                root,
                "patternArtifactVersion");

        var artifact =
            new AnalysisPatternArtifact(
                schemaVersion,
                sourceVersion,
                profileId,
                targetArtifactFileDigest,
                targetArtifactVersion,
                targetNetworkVersion,
                embeddedArtifactEncoding,
                embeddedArtifact,
                rules,
                patternArtifactVersion);

        ValidateArtifact(
            artifact,
            validatePatternHash: true);

        return artifact;
    }

    public static string ComputePatternArtifactVersion(
        AnalysisPatternArtifact artifact)
    {
        ArgumentNullException.ThrowIfNull(
            artifact);

        ValidateArtifact(
            artifact,
            validatePatternHash: false);

        var bytes =
            StrictUtf8.GetBytes(
                SerializeCore(
                    artifact,
                    includePatternArtifactVersion: false));

        return "sha256:" +
            Convert.ToHexString(
                SHA256.HashData(
                    bytes))
            .ToLowerInvariant();
    }

    public static byte[] DecodeEmbeddedArtifact(
        AnalysisPatternArtifact artifact)
    {
        ArgumentNullException.ThrowIfNull(
            artifact);

        if (!string.Equals(
                artifact.EmbeddedArtifactEncoding,
                "base64",
                StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "Unsupported embedded artifact encoding.");
        }

        try
        {
            return Convert.FromBase64String(
                artifact.EmbeddedArtifact);
        }
        catch (FormatException exception)
        {
            throw new InvalidOperationException(
                "Embedded artifact is not valid base64.",
                exception);
        }
    }

    private static string SerializeCore(
        AnalysisPatternArtifact artifact,
        bool includePatternArtifactVersion)
    {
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
            writer.WriteStartObject();
            writer.WriteNumber(
                "schemaVersion",
                artifact.SchemaVersion);
            writer.WriteNumber(
                "sourceVersion",
                artifact.SourceVersion);
            writer.WriteString(
                "profileId",
                artifact.ProfileId);
            writer.WriteString(
                "targetArtifactFileDigest",
                artifact.TargetArtifactFileDigest);
            writer.WriteString(
                "targetArtifactVersion",
                artifact.TargetArtifactVersion);
            writer.WriteString(
                "targetNetworkVersion",
                artifact.TargetNetworkVersion);
            writer.WriteString(
                "embeddedArtifactEncoding",
                artifact.EmbeddedArtifactEncoding);
            writer.WriteString(
                "embeddedArtifact",
                artifact.EmbeddedArtifact);

            writer.WritePropertyName(
                "rules");
            writer.WriteStartArray();

            foreach (var rule in
                     artifact.Rules
                         .OrderBy(
                             static item =>
                                 item.Id,
                             StringComparer.Ordinal))
            {
                WriteRule(
                    writer,
                    rule);
            }

            writer.WriteEndArray();

            if (includePatternArtifactVersion)
            {
                writer.WriteString(
                    "patternArtifactVersion",
                    artifact.PatternArtifactVersion);
            }

            writer.WriteEndObject();
            writer.Flush();
        }

        return StrictUtf8.GetString(
            stream.ToArray());
    }

    private static void WriteRule(
        Utf8JsonWriter writer,
        AnalysisRule rule)
    {
        writer.WriteStartObject();
        writer.WriteString(
            "id",
            rule.Id);
        writer.WriteString(
            "kind",
            rule.Kind.ToString());

        WriteOptionalMatch(
            writer,
            "match",
            rule.Match);
        WriteOptionalMatch(
            writer,
            "prerequisite",
            rule.Prerequisite);
        WriteOptionalMatch(
            writer,
            "target",
            rule.Target);
        WriteOptionalMatch(
            writer,
            "trigger",
            rule.Trigger);
        WriteOptionalMatch(
            writer,
            "begin",
            rule.Begin);
        WriteOptionalMatch(
            writer,
            "end",
            rule.End);

        writer.WritePropertyName(
            "correlateBy");
        writer.WriteStartArray();

        foreach (var key in
                 NormalizeCorrelation(
                     rule.CorrelateBy))
        {
            writer.WriteStringValue(
                key);
        }

        writer.WriteEndArray();

        WriteNullableNumber(
            writer,
            "minimum",
            rule.Minimum);
        WriteNullableNumber(
            writer,
            "maximumCount",
            rule.MaximumCount);
        WriteNullableNumber(
            writer,
            "maxLogicalNanoseconds",
            rule.MaxLogicalNanoseconds);
        WriteNullableNumber(
            writer,
            "maximumOpen",
            rule.MaximumOpen);

        writer.WriteEndObject();
    }

    private static void WriteOptionalMatch(
        Utf8JsonWriter writer,
        string propertyName,
        AnalysisMatch? match)
    {
        writer.WritePropertyName(
            propertyName);

        if (match is null)
        {
            writer.WriteNullValue();
            return;
        }

        writer.WriteStartObject();
        writer.WriteString(
            "recordType",
            match.RecordType.ToString());

        writer.WritePropertyName(
            "attributes");
        writer.WriteStartObject();

        foreach (var pair in
                 match.Attributes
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
        writer.WriteEndObject();
    }

    private static void WriteNullableNumber(
        Utf8JsonWriter writer,
        string propertyName,
        int? value)
    {
        writer.WritePropertyName(
            propertyName);

        if (value.HasValue)
        {
            writer.WriteNumberValue(
                value.Value);
        }
        else
        {
            writer.WriteNullValue();
        }
    }

    private static void WriteNullableNumber(
        Utf8JsonWriter writer,
        string propertyName,
        long? value)
    {
        writer.WritePropertyName(
            propertyName);

        if (value.HasValue)
        {
            writer.WriteNumberValue(
                value.Value);
        }
        else
        {
            writer.WriteNullValue();
        }
    }

    private static AnalysisRule ReadRule(
        JsonElement element)
    {
        var id =
            RequiredString(
                element,
                "id");

        var kindText =
            RequiredString(
                element,
                "kind");

        if (!Enum.TryParse<AnalysisRuleKind>(
                kindText,
                ignoreCase: false,
                out var kind) ||
            !Enum.IsDefined(
                typeof(AnalysisRuleKind),
                kind))
        {
            throw new InvalidOperationException(
                $"Unknown analysis rule kind '{kindText}'.");
        }

        return new AnalysisRule(
            id,
            kind,
            ReadOptionalMatch(
                element,
                "match"),
            ReadOptionalMatch(
                element,
                "prerequisite"),
            ReadOptionalMatch(
                element,
                "target"),
            ReadOptionalMatch(
                element,
                "trigger"),
            ReadOptionalMatch(
                element,
                "begin"),
            ReadOptionalMatch(
                element,
                "end"),
            element.GetProperty(
                    "correlateBy")
                .EnumerateArray()
                .Select(
                    static item =>
                        item.GetString() ??
                        throw new InvalidOperationException(
                            "Correlation key must be a string."))
                .ToArray(),
            ReadNullableInt(
                element,
                "minimum"),
            ReadNullableInt(
                element,
                "maximumCount"),
            ReadNullableLong(
                element,
                "maxLogicalNanoseconds"),
            ReadNullableInt(
                element,
                "maximumOpen"));
    }

    private static AnalysisMatch? ReadOptionalMatch(
        JsonElement parent,
        string propertyName)
    {
        var element =
            parent.GetProperty(
                propertyName);

        if (element.ValueKind ==
            JsonValueKind.Null)
        {
            return null;
        }

        var recordTypeText =
            RequiredString(
                element,
                "recordType");

        if (!Enum.TryParse<ExecutionLogRecordType>(
                recordTypeText,
                ignoreCase: false,
                out var recordType) ||
            !Enum.IsDefined(
                typeof(ExecutionLogRecordType),
                recordType))
        {
            throw new InvalidOperationException(
                $"Unknown execution-log record type '{recordTypeText}'.");
        }

        var attributes =
            new SortedDictionary<string, string>(
                StringComparer.Ordinal);

        foreach (var property in
                 element.GetProperty(
                         "attributes")
                     .EnumerateObject())
        {
            var value =
                property.Value.GetString()
                ?? throw new InvalidOperationException(
                    "Analysis match attribute values must be strings.");

            if (!attributes.TryAdd(
                    property.Name,
                    value))
            {
                throw new InvalidOperationException(
                    $"Duplicate match attribute '{property.Name}'.");
            }
        }

        return new AnalysisMatch(
            recordType,
            attributes);
    }

    private static int? ReadNullableInt(
        JsonElement parent,
        string propertyName)
    {
        var element =
            parent.GetProperty(
                propertyName);

        return element.ValueKind ==
            JsonValueKind.Null
            ? null
            : element.GetInt32();
    }

    private static long? ReadNullableLong(
        JsonElement parent,
        string propertyName)
    {
        var element =
            parent.GetProperty(
                propertyName);

        return element.ValueKind ==
            JsonValueKind.Null
            ? null
            : element.GetInt64();
    }

    private static void ValidateArtifact(
        AnalysisPatternArtifact artifact,
        bool validatePatternHash)
    {
        if (artifact.SchemaVersion !=
            AnalysisPatternVersions.ArtifactSchemaVersion)
        {
            throw new InvalidOperationException(
                "Unsupported analysis pattern artifact schema version.");
        }

        if (artifact.SourceVersion !=
            AnalysisPatternVersions.SourceVersion)
        {
            throw new InvalidOperationException(
                "Unsupported analysis pattern source version.");
        }

        if (string.IsNullOrWhiteSpace(
                artifact.ProfileId))
        {
            throw new InvalidOperationException(
                "Analysis profile ID must be non-empty.");
        }

        ValidateHash(
            artifact.TargetArtifactFileDigest,
            "target artifact digest");

        if (string.IsNullOrWhiteSpace(
                artifact.TargetArtifactVersion) ||
            string.IsNullOrWhiteSpace(
                artifact.TargetNetworkVersion))
        {
            throw new InvalidOperationException(
                "Analysis pattern target identity must be complete.");
        }

        var embedded =
            DecodeEmbeddedArtifact(
                artifact);

        var inspection =
            DeploymentArtifactInspector.Inspect(
                embedded);

        if (!inspection.IsValid ||
            inspection.Artifact is null)
        {
            throw new InvalidOperationException(
                "Embedded target artifact is invalid, noncanonical, or incompatible.");
        }

        if (!string.Equals(
                inspection.ArtifactFileDigest.Value,
                artifact.TargetArtifactFileDigest,
                StringComparison.Ordinal) ||
            !string.Equals(
                inspection.Artifact.ArtifactVersion.Value,
                artifact.TargetArtifactVersion,
                StringComparison.Ordinal) ||
            !string.Equals(
                inspection.Artifact.Network.Version.Value,
                artifact.TargetNetworkVersion,
                StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "Embedded target artifact identity does not match analysis pattern target identity.");
        }

        ValidateRules(
            artifact.Rules);

        if (validatePatternHash)
        {
            ValidateHash(
                artifact.PatternArtifactVersion,
                "pattern artifact version");

            var computed =
                ComputePatternArtifactVersion(
                    artifact);

            if (!string.Equals(
                    computed,
                    artifact.PatternArtifactVersion,
                    StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    "Analysis pattern artifact hash does not match canonical content.");
            }
        }
    }

    internal static void ValidateRules(
        IReadOnlyList<AnalysisRule> rules)
    {
        ArgumentNullException.ThrowIfNull(
            rules);

        var ids =
            new HashSet<string>(
                StringComparer.Ordinal);

        foreach (var rule in
                 rules)
        {
            if (string.IsNullOrWhiteSpace(
                    rule.Id) ||
                !ids.Add(
                    rule.Id))
            {
                throw new InvalidOperationException(
                    "Analysis rule IDs must be non-empty and unique.");
            }

            var correlation =
                NormalizeCorrelation(
                    rule.CorrelateBy);

            switch (rule.Kind)
            {
                case AnalysisRuleKind.Forbid:
                    Require(
                        rule.Match is not null,
                        "Forbid requires match.");
                    break;

                case AnalysisRuleKind.RequireCount:
                    Require(
                        rule.Match is not null,
                        "RequireCount requires match.");
                    Require(
                        rule.Minimum is >= 0,
                        "RequireCount minimum must be non-negative.");
                    Require(
                        rule.MaximumCount is null ||
                        rule.MaximumCount >= rule.Minimum,
                        "RequireCount maximum must be >= minimum.");
                    break;

                case AnalysisRuleKind.Before:
                    Require(
                        rule.Prerequisite is not null &&
                        rule.Target is not null,
                        "Before requires prerequisite and target.");
                    break;

                case AnalysisRuleKind.EventuallyAfter:
                    Require(
                        rule.Trigger is not null &&
                        rule.Target is not null,
                        "EventuallyAfter requires trigger and target.");
                    Require(
                        rule.MaxLogicalNanoseconds is null ||
                        rule.MaxLogicalNanoseconds >= 0,
                        "EventuallyAfter window must be non-negative.");
                    break;

                case AnalysisRuleKind.MaxOpen:
                    Require(
                        rule.Begin is not null &&
                        rule.End is not null,
                        "MaxOpen requires begin and end.");
                    Require(
                        rule.MaximumOpen is >= 0,
                        "MaxOpen maximum must be non-negative.");
                    break;

                default:
                    throw new InvalidOperationException(
                        "Unknown analysis rule kind.");
            }

            _ =
                correlation;
        }
    }

    private static string[] NormalizeCorrelation(
        IReadOnlyList<string>? values)
    {
        if (values is null ||
            values.Count == 0)
        {
            return [];
        }

        var result =
            values
                .Select(
                    value =>
                        string.IsNullOrWhiteSpace(
                            value)
                            ? throw new InvalidOperationException(
                                "Correlation keys must be non-empty.")
                            : value)
                .OrderBy(
                    static value =>
                        value,
                    StringComparer.Ordinal)
                .ToArray();

        if (result.Distinct(
                StringComparer.Ordinal)
            .Count() !=
            result.Length)
        {
            throw new InvalidOperationException(
                "Correlation keys must be unique.");
        }

        return result;
    }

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

    private static void ValidateHash(
        string value,
        string label)
    {
        if (string.IsNullOrWhiteSpace(
                value) ||
            !value.StartsWith(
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
            throw new InvalidOperationException(
                $"Invalid {label}.");
        }
    }

    private static string RequiredString(
        JsonElement element,
        string propertyName)
    {
        var value =
            element.GetProperty(
                    propertyName)
                .GetString();

        if (string.IsNullOrWhiteSpace(
                value))
        {
            throw new InvalidOperationException(
                $"Property '{propertyName}' must be a non-empty string.");
        }

        return value;
    }
}
