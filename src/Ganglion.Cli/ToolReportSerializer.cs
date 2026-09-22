using System.Text;
using System.Text.Json;
using Ganglion.Authoring;
using Ganglion.Compiler;

namespace Ganglion.Cli;

public static class ToolReportSerializer
{
    public const int SchemaVersion = 1;

    public static string Serialize(
        CompilationResult result,
        VerificationMode mode)
    {
        ArgumentNullException.ThrowIfNull(result);

        using var stream = new MemoryStream();

        using (var writer = new Utf8JsonWriter(
                   stream,
                   new JsonWriterOptions
                   {
                       Indented = false,
                       SkipValidation = false,
                   }))
        {
            writer.WriteStartObject();
            writer.WriteNumber("schemaVersion", SchemaVersion);
            writer.WriteString(
                "compilerVersion",
                result.Artifact?.CompilerVersion ??
                    GanglionCompiler.CompilerVersion);
            writer.WriteString(
                "runtimeSemanticVersion",
                GanglionCompiler.SupportedRuntimeSemanticVersion);
            writer.WriteString(
                "verificationMode",
                mode.ToString());
            writer.WriteBoolean(
                "success",
                !result.Diagnostics.Any(
                    static diagnostic =>
                        diagnostic.Severity == DiagnosticSeverity.Error));

            if (result.Artifact is { } artifact)
            {
                writer.WriteString(
                    "artifactVersion",
                    artifact.ArtifactVersion.Value);
            }

            if (result.NetworkVersion is { } networkVersion)
            {
                writer.WriteString(
                    "networkVersion",
                    networkVersion.Value);
            }

            writer.WritePropertyName("diagnostics");
            writer.WriteStartArray();

            foreach (var diagnostic in result.Diagnostics)
            {
                writer.WriteStartObject();
                writer.WriteString("code", diagnostic.Code);
                writer.WriteString(
                    "severity",
                    diagnostic.Severity.ToString());
                writer.WriteString(
                    "message",
                    diagnostic.Message);
                writer.WriteString(
                    "sourcePath",
                    diagnostic.SourcePath);
                writer.WriteNumber(
                    "start",
                    diagnostic.Span.Start);
                writer.WriteNumber(
                    "length",
                    diagnostic.Span.Length);
                writer.WriteEndObject();
            }

            writer.WriteEndArray();
            writer.WritePropertyName(
                "verificationReport");

            if (result.VerificationReport is null)
            {
                writer.WriteNullValue();
            }
            else
            {
                WriteVerificationReport(
                    writer,
                    result.VerificationReport);
            }

            writer.WriteEndObject();
            writer.Flush();
        }

        return Encoding.UTF8.GetString(
            stream.ToArray());
    }

    public static string FormatText(
        CompilationResult result,
        VerificationMode mode)
    {
        ArgumentNullException.ThrowIfNull(result);

        var lines = new List<string>
        {
            $"compiler={result.Artifact?.CompilerVersion ?? GanglionCompiler.CompilerVersion}",
            $"runtime={GanglionCompiler.SupportedRuntimeSemanticVersion}",
            $"verification={mode}",
            $"success={!result.Diagnostics.Any(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)}",
        };

        if (result.Artifact is { } artifact)
        {
            lines.Add(
                $"artifactVersion={artifact.ArtifactVersion.Value}");
        }

        if (result.NetworkVersion is { } networkVersion)
        {
            lines.Add(
                $"networkVersion={networkVersion.Value}");
        }

        foreach (var diagnostic in result.Diagnostics)
        {
            lines.Add(
                $"{diagnostic.SourcePath}({diagnostic.Span.Start},{diagnostic.Span.Length}) {diagnostic.Severity} {diagnostic.Code}: {diagnostic.Message}");
        }

        if (result.VerificationReport is { } report)
        {
            lines.Add(
                $"reachable={report.ReachableNeuronIds.Count}");
            lines.Add(
                $"unreachable={report.UnreachableNeuronIds.Count}");
            lines.Add(
                $"zeroDelayCycles={report.ZeroDelayCycles.Count}");
            lines.Add(
                $"actions={report.ActionReachability.Count}");
            lines.Add(
                $"resourceContentionGroups={report.ResourceContentionGroups.Count}");
            lines.Add(
                $"moduleDependencies={report.ModuleDependencies.Count}");
        }

        return string.Join(
            Environment.NewLine,
            lines);
    }

    private static void WriteVerificationReport(
        Utf8JsonWriter writer,
        NetworkVerificationReport report)
    {
        writer.WriteStartObject();

        WriteStringArray(
            writer,
            "reachableNeuronIds",
            report.ReachableNeuronIds.Select(
                static id => id.Value));

        WriteStringArray(
            writer,
            "unreachableNeuronIds",
            report.UnreachableNeuronIds.Select(
                static id => id.Value));

        writer.WritePropertyName("zeroDelayCycles");
        writer.WriteStartArray();
        foreach (var cycle in report.ZeroDelayCycles)
        {
            writer.WriteStartObject();
            WriteStringArray(
                writer,
                "neuronIds",
                cycle.NeuronIds.Select(
                    static id => id.Value));
            WriteStringArray(
                writer,
                "synapseIds",
                cycle.SynapseIds.Select(
                    static id => id.Value));
            writer.WriteEndObject();
        }
        writer.WriteEndArray();

        writer.WritePropertyName("actionReachability");
        writer.WriteStartArray();
        foreach (var action in report.ActionReachability)
        {
            writer.WriteStartObject();
            writer.WriteString(
                "actionBindingId",
                action.ActionBindingId.Value);
            writer.WriteString(
                "sourceNeuronId",
                action.SourceNeuronId.Value);
            writer.WriteString(
                "status",
                action.Status.ToString());
            writer.WriteEndObject();
        }
        writer.WriteEndArray();

        writer.WritePropertyName("resourceContentionGroups");
        writer.WriteStartArray();
        foreach (var group in report.ResourceContentionGroups)
        {
            writer.WriteStartObject();
            writer.WriteString(
                "resourceId",
                group.ResourceId.Value);
            WriteStringArray(
                writer,
                "actionBindingIds",
                group.ActionBindingIds.Select(
                    static id => id.Value));
            writer.WriteEndObject();
        }
        writer.WriteEndArray();

        writer.WritePropertyName("moduleDependencies");
        writer.WriteStartArray();
        foreach (var dependency in report.ModuleDependencies)
        {
            writer.WriteStartObject();
            writer.WriteString(
                "sourceModule",
                dependency.SourceModule);
            writer.WriteString(
                "targetModule",
                dependency.TargetModule);
            writer.WriteEndObject();
        }
        writer.WriteEndArray();

        writer.WriteEndObject();
    }

    private static void WriteStringArray(
        Utf8JsonWriter writer,
        string propertyName,
        IEnumerable<string> values)
    {
        writer.WritePropertyName(propertyName);
        writer.WriteStartArray();

        foreach (var value in values)
        {
            writer.WriteStringValue(value);
        }

        writer.WriteEndArray();
    }
}
