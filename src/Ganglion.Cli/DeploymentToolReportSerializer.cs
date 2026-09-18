using System.Text;
using System.Text.Json;
using Ganglion.Compiler;
using Ganglion.Deployment;

namespace Ganglion.Cli;

public static class DeploymentToolReportSerializer
{
    public const int SchemaVersion = 1;

    public static string Serialize(
        ArtifactInspectionResult result)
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
            writer.WriteNumber(
                "schemaVersion",
                SchemaVersion);
            writer.WriteBoolean(
                "success",
                result.IsValid);
            writer.WriteString(
                "artifactFileDigest",
                result.ArtifactFileDigest.Value);

            if (result.Artifact is { } artifact)
            {
                writer.WriteString(
                    "artifactVersion",
                    artifact.ArtifactVersion.Value);
                writer.WriteString(
                    "networkVersion",
                    artifact.Network.Version.Value);
                writer.WriteNumber(
                    "compiledArtifactSchemaVersion",
                    CanonicalArtifactSerializer.SchemaVersion);
                writer.WriteString(
                    "compilerVersion",
                    artifact.CompilerVersion);
                writer.WriteString(
                    "runtimeSemanticVersion",
                    artifact.RuntimeSemanticVersion);
                writer.WriteString(
                    "authoringLanguageVersion",
                    artifact.AuthoringLanguageVersion);
                writer.WriteString(
                    "standardLibraryVersion",
                    artifact.StandardLibraryVersion);
            }

            writer.WritePropertyName("findings");
            writer.WriteStartArray();

            foreach (var finding in result.Findings)
            {
                writer.WriteStartObject();
                writer.WriteString(
                    "code",
                    finding.Code);
                writer.WriteString(
                    "message",
                    finding.Message);
                writer.WriteEndObject();
            }

            writer.WriteEndArray();
            writer.WritePropertyName("manifest");

            if (result.Manifest is null)
            {
                writer.WriteNullValue();
            }
            else
            {
                WriteManifest(
                    writer,
                    result.Manifest);
            }

            writer.WriteEndObject();
            writer.Flush();
        }

        return Encoding.UTF8.GetString(
            stream.ToArray());
    }

    public static string FormatText(
        ArtifactInspectionResult result)
    {
        ArgumentNullException.ThrowIfNull(result);

        var lines = new List<string>
        {
            $"success={result.IsValid}",
            $"artifactFileDigest={result.ArtifactFileDigest.Value}",
        };

        if (result.Artifact is { } artifact)
        {
            lines.Add(
                $"artifactVersion={artifact.ArtifactVersion.Value}");
            lines.Add(
                $"networkVersion={artifact.Network.Version.Value}");
            lines.Add(
                $"artifactSchema={CanonicalArtifactSerializer.SchemaVersion}");
            lines.Add(
                $"compiler={artifact.CompilerVersion}");
            lines.Add(
                $"runtime={artifact.RuntimeSemanticVersion}");
            lines.Add(
                $"authoringLanguage={artifact.AuthoringLanguageVersion}");
            lines.Add(
                $"standardLibrary={artifact.StandardLibraryVersion}");
        }

        foreach (var finding in result.Findings)
        {
            lines.Add(
                $"{finding.Code}: {finding.Message}");
        }

        if (result.Manifest is not null)
        {
            lines.Add(
                $"manifestSchema={result.Manifest.SchemaVersion}");
        }

        return string.Join(
            Environment.NewLine,
            lines);
    }

    private static void WriteManifest(
        Utf8JsonWriter writer,
        DeploymentManifest manifest)
    {
        writer.WriteStartObject();
        writer.WriteNumber(
            "schemaVersion",
            manifest.SchemaVersion);
        writer.WriteString(
            "artifactFileDigest",
            manifest.ArtifactFileDigest.Value);
        writer.WriteString(
            "artifactVersion",
            manifest.ArtifactVersion.Value);
        writer.WriteString(
            "networkVersion",
            manifest.NetworkVersion.Value);
        writer.WriteNumber(
            "compiledArtifactSchemaVersion",
            manifest.CompiledArtifactSchemaVersion);
        writer.WriteString(
            "compilerVersion",
            manifest.CompilerVersion);
        writer.WriteString(
            "runtimeSemanticVersion",
            manifest.RuntimeSemanticVersion);
        writer.WriteString(
            "authoringLanguageVersion",
            manifest.AuthoringLanguageVersion);
        writer.WriteString(
            "standardLibraryVersion",
            manifest.StandardLibraryVersion);
        writer.WriteEndObject();
    }
}
