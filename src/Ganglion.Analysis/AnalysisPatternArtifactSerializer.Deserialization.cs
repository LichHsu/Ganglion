using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Ganglion.Deployment;
using Ganglion.LogSchema;

namespace Ganglion.Analysis;

public static partial class AnalysisPatternArtifactSerializer
{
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
