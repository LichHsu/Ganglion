using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Ganglion.Deployment;
using Ganglion.LogSchema;

namespace Ganglion.Analysis;

public static partial class AnalysisPatternArtifactSerializer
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
}
