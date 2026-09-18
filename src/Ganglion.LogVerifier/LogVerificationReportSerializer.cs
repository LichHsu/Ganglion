using System.Text;
using System.Text.Json;

namespace Ganglion.LogVerifier;

public static class LogVerificationReportSerializer
{
    public static string Serialize(
        LogVerificationResult result)
    {
        ArgumentNullException.ThrowIfNull(
            result);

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
            writer.WriteBoolean(
                "isValid",
                result.IsValid);
            writer.WriteString(
                "logRootHash",
                result.LogRootHash);
            writer.WriteString(
                "patternArtifactVersion",
                result.PatternArtifactVersion);
            writer.WriteString(
                "targetArtifactFileDigest",
                result.TargetArtifactFileDigest);
            writer.WriteString(
                "integrityStatus",
                result.IntegrityStatus.ToString());
            writer.WriteString(
                "genericStatus",
                result.GenericStatus.ToString());
            writer.WriteString(
                "patternStatus",
                result.PatternStatus.ToString());

            writer.WritePropertyName(
                "findings");
            writer.WriteStartArray();

            foreach (var finding in
                     result.Findings)
            {
                writer.WriteStartObject();
                writer.WriteString(
                    "category",
                    finding.Category.ToString());
                writer.WriteString(
                    "ruleId",
                    finding.RuleId);
                writer.WriteString(
                    "code",
                    finding.Code);

                writer.WritePropertyName(
                    "recordSequence");

                if (finding.RecordSequence is
                    { } sequence)
                {
                    writer.WriteNumberValue(
                        sequence);
                }
                else
                {
                    writer.WriteNullValue();
                }

                writer.WritePropertyName(
                    "relatedRecordSequence");

                if (finding.RelatedRecordSequence is
                    { } related)
                {
                    writer.WriteNumberValue(
                        related);
                }
                else
                {
                    writer.WriteNullValue();
                }

                writer.WriteString(
                    "messageKey",
                    finding.MessageKey);
                writer.WriteEndObject();
            }

            writer.WriteEndArray();
            writer.WriteEndObject();
            writer.Flush();
        }

        return Encoding.UTF8.GetString(
            stream.ToArray());
    }
}
