using System.Text.Json;
using Ganglion.Runtime;

namespace Ganglion.Simulation;

public static class RuntimeSnapshotJson
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
    };

    public static string Serialize(RuntimeSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        return JsonSerializer.Serialize(snapshot, Options);
    }

    public static RuntimeSnapshot Deserialize(string json)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(json);

        return JsonSerializer.Deserialize<RuntimeSnapshot>(json, Options)
            ?? throw new InvalidOperationException("Snapshot JSON produced a null snapshot.");
    }
}
