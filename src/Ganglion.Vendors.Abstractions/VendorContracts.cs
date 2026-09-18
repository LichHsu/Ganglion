using System.Diagnostics.CodeAnalysis;
using Ganglion.Adapters;
using Ganglion.Core;
using Ganglion.Hardware;

namespace Ganglion.Vendors.Abstractions;

public static class VendorAdapterContract
{
    public const string Version = "1";
}

public sealed record VendorAdapterDescriptor(
    string AdapterId,
    string DisplayName,
    string ContractVersion);

public enum VendorConnectionState
{
    Disconnected = 0,
    Connected = 1,
}

public sealed record VendorConnectionRequest(
    ulong ConnectionGeneration,
    NcsTime LogicalTimestamp);

public interface IVendorAdapter
    : IRecoverableActionDispatcher
{
    VendorAdapterDescriptor Descriptor { get; }

    IReadOnlyList<HardwareBooleanChannelBinding>
        HardwareBindings { get; }

    VendorConnectionState ConnectionState { get; }

    HardwareBooleanSnapshotFrame Connect(
        VendorConnectionRequest request);

    void Disconnect();

    bool TryReceiveIncremental(
        [NotNullWhen(true)]
        out HardwareBooleanIncrementalFrame? frame);
}
