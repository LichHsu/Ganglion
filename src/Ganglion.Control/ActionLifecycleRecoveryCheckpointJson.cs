using System.Text;
using System.Text.Json;
using Ganglion.Control;

namespace Ganglion.Recovery;

public static class ActionLifecycleRecoveryCheckpointJson
{
    public const int FormatVersion = 1;

    private static readonly JsonSerializerOptions Options =
        new()
        {
            PropertyNamingPolicy =
                JsonNamingPolicy.CamelCase,
            WriteIndented = false,
        };

    public static string Serialize(
        ActionLifecycleRecoveryCheckpoint checkpoint)
    {
        ArgumentNullException.ThrowIfNull(checkpoint);

        return JsonSerializer.Serialize(
            new Envelope(
                FormatVersion,
                checkpoint),
            Options);
    }

    public static byte[] SerializeUtf8(
        ActionLifecycleRecoveryCheckpoint checkpoint) =>
        Encoding.UTF8.GetBytes(
            Serialize(checkpoint));

    public static ActionLifecycleRecoveryCheckpoint
        Deserialize(
            string json)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(json);

        var envelope =
            JsonSerializer.Deserialize<Envelope>(
                json,
                Options)
            ?? throw new InvalidOperationException(
                "Recovery checkpoint JSON produced a null envelope.");

        if (envelope.FormatVersion !=
            FormatVersion)
        {
            throw new InvalidOperationException(
                $"Unsupported recovery checkpoint format version '{envelope.FormatVersion}'.");
        }

        return envelope.Checkpoint
            ?? throw new InvalidOperationException(
                "Recovery checkpoint JSON did not contain a checkpoint.");
    }

    public static ActionLifecycleRecoveryCheckpoint
        Deserialize(
            ReadOnlySpan<byte> utf8Json) =>
        Deserialize(
            Encoding.UTF8.GetString(
                utf8Json));

    private sealed record Envelope(
        int FormatVersion,
        ActionLifecycleRecoveryCheckpoint? Checkpoint);
}
