using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Ganglion.Deployment;
using Ganglion.LogSchema;

namespace Ganglion.Analysis;

public static partial class AnalysisPatternArtifactSerializer
{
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
}
