namespace Ganglion.Runtime;

public sealed record RuntimeConfiguration
{
    public uint MaxMicrostepsPerTimestamp { get; init; } = 1024;
    public ulong MaxEventsPerTimestamp { get; init; } = 1_000_000;
}
