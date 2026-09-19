using System.Buffers;
using System.Text;
using System.Text.Json;

namespace Ganglion.LocalControl;

public static class LocalControlJson
{
    public static string SerializeRequest(LocalControlRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var buffer = new ArrayBufferWriter<byte>();
        using (var writer = new Utf8JsonWriter(buffer))
        {
            writer.WriteStartObject();
            writer.WriteString("contractVersion", request.ContractVersion);
            writer.WriteString("requestId", request.RequestId);
            writer.WriteString("command", request.Command);
            writer.WriteStartObject("arguments");
            foreach (var pair in request.Arguments.OrderBy(static pair => pair.Key, StringComparer.Ordinal))
                writer.WriteString(pair.Key, pair.Value);
            writer.WriteEndObject();
            writer.WriteEndObject();
        }
        return Encoding.UTF8.GetString(buffer.WrittenSpan);
    }

    public static LocalControlRequest DeserializeRequest(string json)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(json);
        using var document = JsonDocument.Parse(json);
        var root = RequireObject(document.RootElement);
        return new LocalControlRequest(
            RequireString(root, "contractVersion"),
            RequireString(root, "requestId"),
            RequireString(root, "command"),
            ReadMap(root, "arguments"));
    }

    public static string SerializeResponse(LocalControlResponse response)
    {
        ArgumentNullException.ThrowIfNull(response);
        var buffer = new ArrayBufferWriter<byte>();
        using (var writer = new Utf8JsonWriter(buffer))
        {
            writer.WriteStartObject();
            writer.WriteString("contractVersion", response.ContractVersion);
            writer.WriteString("requestId", response.RequestId);
            writer.WriteBoolean("success", response.Success);
            writer.WriteStartObject("result");
            foreach (var pair in response.Result.OrderBy(static pair => pair.Key, StringComparer.Ordinal))
                writer.WriteString(pair.Key, pair.Value);
            writer.WriteEndObject();
            if (response.Error is null) writer.WriteNull("error");
            else writer.WriteString("error", response.Error);
            writer.WriteEndObject();
        }
        return Encoding.UTF8.GetString(buffer.WrittenSpan);
    }

    public static LocalControlResponse DeserializeResponse(string json)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(json);
        using var document = JsonDocument.Parse(json);
        var root = RequireObject(document.RootElement);
        if (!root.TryGetProperty("success", out var successElement) ||
            successElement.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
            throw new InvalidOperationException("Local-control response requires Boolean 'success'.");
        if (!root.TryGetProperty("error", out var errorElement))
            throw new InvalidOperationException("Local-control response requires 'error'.");
        string? error = errorElement.ValueKind switch
        {
            JsonValueKind.Null => null,
            JsonValueKind.String => errorElement.GetString(),
            _ => throw new InvalidOperationException("Local-control response 'error' must be a string or null."),
        };
        return new LocalControlResponse(
            RequireString(root, "contractVersion"),
            RequireString(root, "requestId"),
            successElement.GetBoolean(),
            ReadMap(root, "result"),
            error);
    }

    private static JsonElement RequireObject(JsonElement element)
    {
        if (element.ValueKind != JsonValueKind.Object)
            throw new InvalidOperationException("Local-control envelope must be a JSON object.");
        return element;
    }

    private static string RequireString(JsonElement root, string propertyName)
    {
        if (!root.TryGetProperty(propertyName, out var element) || element.ValueKind != JsonValueKind.String)
            throw new InvalidOperationException($"Local-control envelope requires string '{propertyName}'.");
        return element.GetString() ?? throw new InvalidOperationException($"Local-control envelope '{propertyName}' cannot be null.");
    }

    private static IReadOnlyDictionary<string, string> ReadMap(JsonElement root, string propertyName)
    {
        if (!root.TryGetProperty(propertyName, out var element) || element.ValueKind != JsonValueKind.Object)
            throw new InvalidOperationException($"Local-control envelope requires object '{propertyName}'.");
        var result = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var property in element.EnumerateObject())
        {
            if (property.Value.ValueKind != JsonValueKind.String)
                throw new InvalidOperationException($"Local-control map '{propertyName}' values must be strings.");
            if (!result.TryAdd(property.Name, property.Value.GetString() ?? string.Empty))
                throw new InvalidOperationException($"Duplicate local-control map key '{property.Name}'.");
        }
        return result;
    }
}
