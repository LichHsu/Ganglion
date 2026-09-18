using System.Text;
using System.Text.Json;
using Ganglion.Deployment;
using Ganglion.LogSchema;

namespace Ganglion.Analysis;

public static class AnalysisPatternCompiler
{
    private static readonly UTF8Encoding StrictUtf8 =
        new(
            encoderShouldEmitUTF8Identifier: false,
            throwOnInvalidBytes: true);

    public static AnalysisPatternCompilationResult Compile(
        ReadOnlySpan<byte> sourceBytes,
        ReadOnlySpan<byte> targetArtifactBytes)
    {
        var diagnostics =
            new List<AnalysisPatternDiagnostic>();

        var inspection =
            DeploymentArtifactInspector.Inspect(
                targetArtifactBytes);

        if (!inspection.IsValid ||
            inspection.Artifact is null)
        {
            diagnostics.Add(
                new AnalysisPatternDiagnostic(
                    AnalysisPatternDiagnosticCodes.InvalidTargetArtifact,
                    "Target .gngc must be valid, compatible, and canonical."));

            return Result(
                diagnostics,
                null);
        }

        JsonDocument document;

        try
        {
            var source =
                StrictUtf8.GetString(
                    sourceBytes);

            document =
                JsonDocument.Parse(
                    source);
        }
        catch (Exception exception)
            when (exception is
                DecoderFallbackException or
                JsonException)
        {
            diagnostics.Add(
                new AnalysisPatternDiagnostic(
                    AnalysisPatternDiagnosticCodes.InvalidSource,
                    "Analysis source must be valid UTF-8 JSON."));

            return Result(
                diagnostics,
                null);
        }

        using (document)
        {
            try
            {
                var root =
                    document.RootElement;

                var sourceVersion =
                    root.GetProperty(
                        "sourceVersion")
                    .GetInt32();

                if (sourceVersion !=
                    AnalysisPatternVersions.SourceVersion)
                {
                    throw new InvalidOperationException(
                        "Unsupported analysis source version.");
                }

                var profileId =
                    root.GetProperty(
                            "profileId")
                        .GetString();

                if (string.IsNullOrWhiteSpace(
                        profileId))
                {
                    throw new InvalidOperationException(
                        "Profile ID must be non-empty.");
                }

                var rules =
                    root.GetProperty(
                            "rules")
                        .EnumerateArray()
                        .Select(
                            ReadSourceRule)
                        .OrderBy(
                            static rule =>
                                rule.Id,
                            StringComparer.Ordinal)
                        .ToArray();

                AnalysisPatternArtifactSerializer
                    .ValidateRules(
                        rules);

                var artifact =
                    new AnalysisPatternArtifact(
                        AnalysisPatternVersions.ArtifactSchemaVersion,
                        AnalysisPatternVersions.SourceVersion,
                        profileId,
                        inspection.ArtifactFileDigest.Value,
                        inspection.Artifact.ArtifactVersion.Value,
                        inspection.Artifact.Network.Version.Value,
                        "base64",
                        Convert.ToBase64String(
                            targetArtifactBytes),
                        rules,
                        string.Empty);

                artifact =
                    artifact with
                    {
                        PatternArtifactVersion =
                            AnalysisPatternArtifactSerializer
                                .ComputePatternArtifactVersion(
                                    artifact),
                    };

                return Result(
                    diagnostics,
                    artifact);
            }
            catch (Exception exception)
                when (exception is
                    InvalidOperationException or
                    ArgumentException or
                    FormatException or
                    OverflowException or
                    KeyNotFoundException or
                    JsonException)
            {
                diagnostics.Add(
                    new AnalysisPatternDiagnostic(
                        AnalysisPatternDiagnosticCodes.InvalidRule,
                        "Analysis source structure or rule contract is invalid."));

                return Result(
                    diagnostics,
                    null);
            }
        }
    }

    private static AnalysisRule ReadSourceRule(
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
                "Unknown analysis rule kind.");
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
            ReadOptionalStrings(
                element,
                "correlateBy"),
            ReadOptionalInt(
                element,
                "minimum"),
            ReadOptionalInt(
                element,
                "maximumCount"),
            ReadOptionalLong(
                element,
                "maxLogicalNanoseconds"),
            ReadOptionalInt(
                element,
                "maximumOpen"));
    }

    private static AnalysisMatch? ReadOptionalMatch(
        JsonElement parent,
        string propertyName)
    {
        if (!parent.TryGetProperty(
                propertyName,
                out var element) ||
            element.ValueKind ==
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
                "Unknown execution-log record type.");
        }

        var attributes =
            new SortedDictionary<string, string>(
                StringComparer.Ordinal);

        if (element.TryGetProperty(
                "attributes",
                out var attributesElement))
        {
            foreach (var property in
                     attributesElement.EnumerateObject())
            {
                var value =
                    property.Value.GetString()
                    ?? throw new InvalidOperationException(
                        "Match attribute values must be strings.");

                if (!attributes.TryAdd(
                        property.Name,
                        value))
                {
                    throw new InvalidOperationException(
                        "Duplicate match attribute.");
                }
            }
        }

        return new AnalysisMatch(
            recordType,
            attributes);
    }

    private static IReadOnlyList<string>?
        ReadOptionalStrings(
            JsonElement parent,
            string propertyName)
    {
        if (!parent.TryGetProperty(
                propertyName,
                out var element) ||
            element.ValueKind ==
                JsonValueKind.Null)
        {
            return null;
        }

        return element
            .EnumerateArray()
            .Select(
                static item =>
                    item.GetString() ??
                    throw new InvalidOperationException(
                        "Correlation keys must be strings."))
            .ToArray();
    }

    private static int? ReadOptionalInt(
        JsonElement parent,
        string propertyName)
    {
        if (!parent.TryGetProperty(
                propertyName,
                out var element) ||
            element.ValueKind ==
                JsonValueKind.Null)
        {
            return null;
        }

        return element.GetInt32();
    }

    private static long? ReadOptionalLong(
        JsonElement parent,
        string propertyName)
    {
        if (!parent.TryGetProperty(
                propertyName,
                out var element) ||
            element.ValueKind ==
                JsonValueKind.Null)
        {
            return null;
        }

        return element.GetInt64();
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
                $"Property '{propertyName}' must be non-empty.");
        }

        return value;
    }

    private static AnalysisPatternCompilationResult Result(
        IEnumerable<AnalysisPatternDiagnostic> diagnostics,
        AnalysisPatternArtifact? artifact) =>
        new(
            diagnostics
                .OrderBy(
                    static item =>
                        item.Code,
                    StringComparer.Ordinal)
                .ThenBy(
                    static item =>
                        item.Message,
                    StringComparer.Ordinal)
                .ToArray(),
            artifact);
}
