using Ganglion.Adapters;
using Ganglion.Hardware;

namespace Ganglion.Vendors.Virtual;

public sealed record VirtualBooleanSignalDefinition(
    HardwareBooleanChannelBinding Binding,
    bool InitialValue,
    ObservationQuality InitialQuality,
    ulong? InitialCorrelationSequence = null);
