using System.Globalization;
using System.Text;
using System.Text.Json;

namespace Ganglion.Analysis;

public static class CapabilityUsageReportSerializer
{
    private static readonly UTF8Encoding StrictUtf8 =
        new(
            encoderShouldEmitUTF8Identifier: false,
            throwOnInvalidBytes: true);

    public static string Serialize(
        CapabilityUsageReport report)
    {
        ArgumentNullException.ThrowIfNull(
            report);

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
                "reportContractVersion",
                report.ReportContractVersion);
            writer.WriteNumber(
                "capabilityCatalogVersion",
                report.CapabilityCatalogVersion);
            writer.WriteString(
                "inputKind",
                report.InputKind.ToString());
            writer.WriteString(
                "artifactVersion",
                report.ArtifactVersion);
            writer.WriteString(
                "networkVersion",
                report.NetworkVersion);

            writer.WritePropertyName(
                "equipmentDefinitionVersion");

            if (report.EquipmentDefinitionVersion is
                { } equipmentDefinitionVersion)
            {
                writer.WriteStringValue(
                    equipmentDefinitionVersion);
            }
            else
            {
                writer.WriteNullValue();
            }

            writer.WritePropertyName(
                "capabilities");
            writer.WriteStartArray();

            foreach (var capability in
                     report.Capabilities)
            {
                WriteCapability(
                    writer,
                    capability);
            }

            writer.WriteEndArray();

            writer.WritePropertyName(
                "entities");
            writer.WriteStartArray();

            foreach (var entity in
                     report.Entities)
            {
                WriteEntity(
                    writer,
                    entity);
            }

            writer.WriteEndArray();

            writer.WritePropertyName(
                "relationships");
            writer.WriteStartArray();

            foreach (var relationship in
                     report.Relationships)
            {
                WriteRelationship(
                    writer,
                    relationship);
            }

            writer.WriteEndArray();

            writer.WritePropertyName(
                "metrics");
            writer.WriteStartArray();

            foreach (var metric in
                     report.Metrics)
            {
                WriteMetric(
                    writer,
                    metric);
            }

            writer.WriteEndArray();

            writer.WriteEndObject();
            writer.Flush();
        }

        return StrictUtf8.GetString(
            stream.ToArray());
    }

    public static byte[] SerializeUtf8(
        CapabilityUsageReport report) =>
        StrictUtf8.GetBytes(
            Serialize(
                report));

    public static string SerializeText(
        CapabilityUsageReport report)
    {
        ArgumentNullException.ThrowIfNull(
            report);

        var builder =
            new StringBuilder();

        builder.AppendLine(
            $"Capability Usage Report v{report.ReportContractVersion.ToString(CultureInfo.InvariantCulture)}");
        builder.AppendLine(
            $"Catalog: {report.CapabilityCatalogVersion.ToString(CultureInfo.InvariantCulture)}");
        builder.AppendLine(
            $"Input: {report.InputKind}");
        builder.AppendLine(
            $"Artifact: {report.ArtifactVersion}");
        builder.AppendLine(
            $"Network: {report.NetworkVersion}");
        builder.Append(
            "Equipment: ");
        builder.AppendLine(
            report.EquipmentDefinitionVersion ??
            "-");

        builder.AppendLine(
            "Capabilities:");

        foreach (var capability in
                 report.Capabilities)
        {
            builder.Append(
                "  ");
            builder.Append(
                DisplayState(
                    capability));
            builder.Append(
                " | ");
            builder.Append(
                capability.CapabilityId);
            builder.Append(
                " | applicability=");
            builder.Append(
                capability.Applicability);
            builder.Append(
                " | evidence=");
            builder.Append(
                capability.EvidenceAvailability);
            builder.Append(
                " | usage=");
            builder.Append(
                capability.Usage);
            builder.Append(
                " | count=");
            builder.Append(
                capability.OccurrenceCount.ToString(
                    CultureInfo.InvariantCulture));

            if (capability.EvidenceSubjects.Count >
                0)
            {
                builder.Append(
                    " | subjects=");
                builder.Append(
                    string.Join(
                        ",",
                        capability.EvidenceSubjects));
            }

            builder.AppendLine();
        }

        builder.AppendLine(
            "Entities:");

        foreach (var entity in
                 report.Entities)
        {
            builder.Append(
                "  ");
            builder.Append(
                entity.Kind);
            builder.Append(
                " | ");
            builder.Append(
                entity.Id);

            if (entity.Metrics.Count >
                0)
            {
                builder.Append(
                    " | metrics=");
                AppendMetrics(
                    builder,
                    entity.Metrics);
            }

            builder.AppendLine();
        }

        builder.AppendLine(
            "Relationships:");

        foreach (var relationship in
                 report.Relationships)
        {
            builder.Append(
                "  ");
            builder.Append(
                relationship.Kind);
            builder.Append(
                " | ");
            builder.Append(
                relationship.SourceId);
            builder.Append(
                " -> ");
            builder.Append(
                relationship.TargetId);

            if (relationship.Position is
                { } position)
            {
                builder.Append(
                    " | position=");
                builder.Append(
                    position.ToString(
                        CultureInfo.InvariantCulture));
            }

            builder.AppendLine();
        }

        builder.AppendLine(
            "Metrics:");

        foreach (var metric in
                 report.Metrics)
        {
            builder.Append(
                "  ");
            AppendMetric(
                builder,
                metric);
            builder.AppendLine();
        }

        return builder
            .ToString()
            .Replace(
                "\r\n",
                "\n",
                StringComparison.Ordinal);
    }

    private static void WriteCapability(
        Utf8JsonWriter writer,
        CapabilityAssessment capability)
    {
        writer.WriteStartObject();
        writer.WriteString(
            "capabilityId",
            capability.CapabilityId);
        writer.WriteString(
            "applicability",
            capability.Applicability.ToString());
        writer.WriteString(
            "evidenceAvailability",
            capability.EvidenceAvailability.ToString());
        writer.WriteString(
            "usage",
            capability.Usage.ToString());
        writer.WriteNumber(
            "occurrenceCount",
            capability.OccurrenceCount);

        writer.WritePropertyName(
            "evidenceSubjects");
        writer.WriteStartArray();

        foreach (var subject in
                 capability.EvidenceSubjects)
        {
            writer.WriteStringValue(
                subject);
        }

        writer.WriteEndArray();
        writer.WriteEndObject();
    }

    private static void WriteEntity(
        Utf8JsonWriter writer,
        CapabilityEntityProfile entity)
    {
        writer.WriteStartObject();
        writer.WriteString(
            "kind",
            entity.Kind.ToString());
        writer.WriteString(
            "id",
            entity.Id);

        writer.WritePropertyName(
            "metrics");
        writer.WriteStartArray();

        foreach (var metric in
                 entity.Metrics)
        {
            WriteMetric(
                writer,
                metric);
        }

        writer.WriteEndArray();
        writer.WriteEndObject();
    }

    private static void WriteRelationship(
        Utf8JsonWriter writer,
        CapabilityRelationship relationship)
    {
        writer.WriteStartObject();
        writer.WriteString(
            "kind",
            relationship.Kind.ToString());
        writer.WriteString(
            "sourceId",
            relationship.SourceId);
        writer.WriteString(
            "targetId",
            relationship.TargetId);

        writer.WritePropertyName(
            "position");

        if (relationship.Position is
            { } position)
        {
            writer.WriteNumberValue(
                position);
        }
        else
        {
            writer.WriteNullValue();
        }

        writer.WriteEndObject();
    }

    private static void WriteMetric(
        Utf8JsonWriter writer,
        CapabilityMetric metric)
    {
        writer.WriteStartObject();
        writer.WriteString(
            "id",
            metric.Id);
        writer.WriteNumber(
            "value",
            metric.Value);
        writer.WriteString(
            "unit",
            metric.Unit.ToString());
        writer.WriteEndObject();
    }

    private static string DisplayState(
        CapabilityAssessment capability) =>
        capability.Applicability ==
            CapabilityApplicability.NotApplicable
                ? "NotApplicable/Undetermined"
                : capability.EvidenceAvailability ==
                    CapabilityEvidenceAvailability.Unavailable
                    ? "Undetermined"
                    : capability.Usage.ToString();

    private static void AppendMetrics(
        StringBuilder builder,
        IReadOnlyList<CapabilityMetric> metrics)
    {
        for (var index = 0;
             index < metrics.Count;
             index++)
        {
            if (index > 0)
            {
                builder.Append(',');
            }

            AppendMetric(
                builder,
                metrics[index]);
        }
    }

    private static void AppendMetric(
        StringBuilder builder,
        CapabilityMetric metric)
    {
        builder.Append(
            metric.Id);
        builder.Append(
            '=');
        builder.Append(
            metric.Value.ToString(
                CultureInfo.InvariantCulture));
        builder.Append(
            ':');
        builder.Append(
            metric.Unit);
    }
}
