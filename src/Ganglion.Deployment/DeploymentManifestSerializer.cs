using System.Text;
using System.Text.Json;
using Ganglion.Compiler;
using Ganglion.Core;

namespace Ganglion.Deployment;

public static class DeploymentManifestSerializer
{
    public const int SchemaVersion = 1;

    public static string Serialize(
        DeploymentManifest manifest)
    {
        ArgumentNullException.ThrowIfNull(manifest);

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
            writer.Flush();
        }

        return Encoding.UTF8.GetString(
            stream.ToArray());
    }

    public static DeploymentManifest Deserialize(
        string json)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(json);

        using var document =
            JsonDocument.Parse(json);

        var root = document.RootElement;

        var schemaVersion =
            root.GetProperty("schemaVersion")
                .GetInt32();

        if (schemaVersion != SchemaVersion)
        {
            throw new InvalidOperationException(
                "Unsupported deployment manifest schema version.");
        }

        return new DeploymentManifest(
            schemaVersion,
            new ArtifactFileDigest(
                RequiredString(
                    root,
                    "artifactFileDigest")),
            new ArtifactVersion(
                RequiredString(
                    root,
                    "artifactVersion")),
            new NetworkVersion(
                RequiredString(
                    root,
                    "networkVersion")),
            root.GetProperty(
                    "compiledArtifactSchemaVersion")
                .GetInt32(),
            RequiredString(
                root,
                "compilerVersion"),
            RequiredString(
                root,
                "runtimeSemanticVersion"),
            RequiredString(
                root,
                "authoringLanguageVersion"),
            RequiredString(
                root,
                "standardLibraryVersion"));
    }

    private static string RequiredString(
        JsonElement element,
        string propertyName) =>
        element.GetProperty(propertyName)
            .GetString()
        ?? throw new InvalidOperationException(
            $"Missing string property '{propertyName}'.");
}
