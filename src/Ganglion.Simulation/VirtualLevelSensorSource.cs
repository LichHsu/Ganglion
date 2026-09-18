using Ganglion.Adapters;
using Ganglion.Core;

namespace Ganglion.Simulation;

public sealed class VirtualLevelSensorSource
{
    public VirtualLevelSensorSource(bool initialValue = false)
    {
        Value = initialValue;
    }

    public bool Value { get; private set; }
    public bool IsConnected { get; private set; }
    public ulong ConnectionGeneration { get; private set; }

    public BooleanObservation Connect(
        NcsTime logicalTimestamp,
        ObservationQuality quality = ObservationQuality.Good,
        ulong? correlationSequence = null)
    {
        if (IsConnected)
        {
            throw new InvalidOperationException("Virtual level sensor is already connected.");
        }

        if (ConnectionGeneration == ulong.MaxValue)
        {
            throw new OverflowException("Connection generation exhausted.");
        }

        ConnectionGeneration++;
        IsConnected = true;

        return new BooleanObservation(
            Value,
            quality,
            logicalTimestamp,
            ConnectionGeneration,
            true,
            correlationSequence);
    }

    public void Disconnect()
    {
        IsConnected = false;
    }

    public BooleanObservation? Set(
        bool value,
        NcsTime logicalTimestamp,
        ObservationQuality quality = ObservationQuality.Good,
        ulong? correlationSequence = null)
    {
        var changed = value != Value;
        Value = value;

        if (!IsConnected || !changed)
        {
            return null;
        }

        return new BooleanObservation(
            Value,
            quality,
            logicalTimestamp,
            ConnectionGeneration,
            false,
            correlationSequence);
    }
}
