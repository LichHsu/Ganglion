using System.Globalization;
using System.Text;
using System.Text.Json;

namespace Ganglion.LogVerifier;

public static class DesignExecutionEvidenceReportSerializer
{
    private static readonly UTF8Encoding StrictUtf8 =
        new(false, true);

    public static string Serialize(
        DesignExecutionEvidenceReport report)
    {
        ArgumentNullException.ThrowIfNull(report);

        using var stream = new MemoryStream();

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
                "reportContractVersion",
                report.ReportContractVersion);
            writer.WriteString(
                "artifactFileDigest",
                report.ArtifactFileDigest);
            writer.WriteString(
                "artifactVersion",
                report.ArtifactVersion);
            writer.WriteString(
                "networkVersion",
                report.NetworkVersion);
            writer.WriteString(
                "logRootHash",
                report.LogRootHash);

            writer.WritePropertyName("verification");
            writer.WriteStartObject();
            writer.WriteString(
                "integrityStatus",
                report.Verification.IntegrityStatus.ToString());
            writer.WriteString(
                "genericStatus",
                report.Verification.GenericStatus.ToString());
            writer.WriteString(
                "patternStatus",
                report.Verification.PatternStatus.ToString());
            writer.WriteEndObject();

            writer.WritePropertyName("entityEvidence");
            writer.WriteStartArray();

            foreach (var entity in report.EntityEvidence)
            {
                writer.WriteStartObject();
                writer.WriteString(
                    "kind",
                    entity.Kind.ToString());
                writer.WriteString(
                    "entityId",
                    entity.EntityId);
                writer.WriteString(
                    "evidenceAvailability",
                    entity.EvidenceAvailability.ToString());
                writer.WriteString(
                    "observationState",
                    entity.ObservationState.ToString());
                WriteSequences(
                    writer,
                    "recordSequences",
                    entity.RecordSequences);
                writer.WriteEndObject();
            }

            writer.WriteEndArray();

            writer.WritePropertyName("operationEvidence");
            writer.WriteStartArray();

            foreach (var operation in report.OperationEvidence)
            {
                writer.WriteStartObject();
                writer.WriteString(
                    "operationId",
                    operation.OperationId);
                writer.WriteString(
                    "evidenceAvailability",
                    operation.EvidenceAvailability.ToString());
                writer.WriteString(
                    "observationState",
                    operation.ObservationState.ToString());

                writer.WritePropertyName("intentEvidence");
                writer.WriteStartArray();

                foreach (var intent in operation.IntentEvidence)
                {
                    writer.WriteStartObject();
                    writer.WriteString(
                        "intentId",
                        intent.IntentId);
                    writer.WriteNumber(
                        "producedRecordSequence",
                        intent.ProducedRecordSequence);
                    WriteSequences(
                        writer,
                        "arbitrationRecordSequences",
                        intent.ArbitrationRecordSequences);
                    WriteSequences(
                        writer,
                        "safetyRecordSequences",
                        intent.SafetyRecordSequences);
                    WriteSequences(
                        writer,
                        "dispatchRecordSequences",
                        intent.DispatchRecordSequences);
                    WriteSequences(
                        writer,
                        "outcomeRecordSequences",
                        intent.OutcomeRecordSequences);
                    writer.WriteEndObject();
                }

                writer.WriteEndArray();
                writer.WriteEndObject();
            }

            writer.WriteEndArray();

            writer.WritePropertyName("analysisRuleEvidence");
            writer.WriteStartArray();

            foreach (var rule in report.AnalysisRuleEvidence)
            {
                writer.WriteStartObject();
                writer.WriteString(
                    "ruleId",
                    rule.RuleId);
                writer.WriteString(
                    "verificationState",
                    rule.VerificationState.ToString());

                writer.WritePropertyName("findings");
                writer.WriteStartArray();

                foreach (var finding in rule.Findings)
                {
                    writer.WriteStartObject();
                    writer.WriteString(
                        "code",
                        finding.Code);
                    WriteNullableSequence(
                        writer,
                        "recordSequence",
                        finding.RecordSequence);
                    WriteNullableSequence(
                        writer,
                        "relatedRecordSequence",
                        finding.RelatedRecordSequence);
                    writer.WriteString(
                        "messageKey",
                        finding.MessageKey);
                    writer.WriteEndObject();
                }

                writer.WriteEndArray();
                writer.WriteEndObject();
            }

            writer.WriteEndArray();
            writer.WriteEndObject();
            writer.Flush();
        }

        return StrictUtf8.GetString(
            stream.ToArray());
    }

    public static byte[] SerializeUtf8(
        DesignExecutionEvidenceReport report) =>
        StrictUtf8.GetBytes(
            Serialize(report));

    public static string SerializeText(
        DesignExecutionEvidenceReport report)
    {
        ArgumentNullException.ThrowIfNull(report);

        var builder = new StringBuilder();

        builder.AppendLine(
            $"Design Execution Evidence Report v{report.ReportContractVersion.ToString(CultureInfo.InvariantCulture)}");
        builder.AppendLine(
            $"ArtifactDigest: {report.ArtifactFileDigest}");
        builder.AppendLine(
            $"Artifact: {report.ArtifactVersion}");
        builder.AppendLine(
            $"Network: {report.NetworkVersion}");
        builder.AppendLine(
            $"LogRoot: {report.LogRootHash}");
        builder.AppendLine(
            $"Verification: integrity={report.Verification.IntegrityStatus} generic={report.Verification.GenericStatus} pattern={report.Verification.PatternStatus}");

        builder.AppendLine("Observations:");

        foreach (var entity in report.EntityEvidence)
        {
            builder.Append("  ");
            builder.Append(entity.Kind);
            builder.Append(" | ");
            builder.Append(entity.EntityId);
            builder.Append(" | evidence=");
            builder.Append(entity.EvidenceAvailability);
            builder.Append(" | state=");
            builder.Append(entity.ObservationState);
            AppendSequences(
                builder,
                "records",
                entity.RecordSequences);
            builder.AppendLine();
        }

        builder.AppendLine("Operations:");

        foreach (var operation in report.OperationEvidence)
        {
            builder.Append("  ");
            builder.Append(operation.OperationId);
            builder.Append(" | evidence=");
            builder.Append(operation.EvidenceAvailability);
            builder.Append(" | state=");
            builder.Append(operation.ObservationState);
            builder.AppendLine();

            foreach (var intent in operation.IntentEvidence)
            {
                builder.Append("    intent=");
                builder.Append(intent.IntentId);
                builder.Append(" | produced=");
                builder.Append(
                    intent.ProducedRecordSequence.ToString(
                        CultureInfo.InvariantCulture));
                AppendSequences(
                    builder,
                    "arbitration",
                    intent.ArbitrationRecordSequences);
                AppendSequences(
                    builder,
                    "safety",
                    intent.SafetyRecordSequences);
                AppendSequences(
                    builder,
                    "dispatch",
                    intent.DispatchRecordSequences);
                AppendSequences(
                    builder,
                    "outcome",
                    intent.OutcomeRecordSequences);
                builder.AppendLine();
            }
        }

        builder.AppendLine("AnalysisRules:");

        foreach (var rule in report.AnalysisRuleEvidence)
        {
            builder.Append("  ");
            builder.Append(rule.RuleId);
            builder.Append(" | state=");
            builder.Append(rule.VerificationState);
            builder.AppendLine();

            foreach (var finding in rule.Findings)
            {
                builder.Append("    ");
                builder.Append(finding.Code);
                builder.Append(" | record=");
                builder.Append(
                    FormatSequence(
                        finding.RecordSequence));
                builder.Append(" | related=");
                builder.Append(
                    FormatSequence(
                        finding.RelatedRecordSequence));
                builder.Append(" | message=");
                builder.Append(finding.MessageKey);
                builder.AppendLine();
            }
        }

        return builder
            .ToString()
            .Replace(
                "\r\n",
                "\n",
                StringComparison.Ordinal);
    }

    private static void WriteSequences(
        Utf8JsonWriter writer,
        string propertyName,
        IReadOnlyList<ulong> sequences)
    {
        writer.WritePropertyName(propertyName);
        writer.WriteStartArray();

        foreach (var sequence in sequences)
        {
            writer.WriteNumberValue(sequence);
        }

        writer.WriteEndArray();
    }

    private static void WriteNullableSequence(
        Utf8JsonWriter writer,
        string propertyName,
        ulong? sequence)
    {
        writer.WritePropertyName(propertyName);

        if (sequence is { } value)
        {
            writer.WriteNumberValue(value);
        }
        else
        {
            writer.WriteNullValue();
        }
    }

    private static void AppendSequences(
        StringBuilder builder,
        string label,
        IReadOnlyList<ulong> sequences)
    {
        builder.Append(" | ");
        builder.Append(label);
        builder.Append('=');

        if (sequences.Count == 0)
        {
            builder.Append('-');
            return;
        }

        builder.Append(
            string.Join(
                ",",
                sequences.Select(
                    static sequence =>
                        sequence.ToString(
                            CultureInfo.InvariantCulture))));
    }

    private static string FormatSequence(
        ulong? sequence) =>
        sequence?.ToString(
            CultureInfo.InvariantCulture) ??
        "-";
}
