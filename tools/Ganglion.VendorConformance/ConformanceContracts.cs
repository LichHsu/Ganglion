using Ganglion.Adapters;
using Ganglion.Core;
using Ganglion.Hardware;
using Ganglion.Vendors.Abstractions;

namespace Ganglion.VendorConformance;

public interface IVendorConformanceDriver
{
    IVendorAdapter Adapter { get; }

    HardwareSignalId PrimaryBooleanSignalId { get; }

    void SetBoolean(
        bool value,
        ObservationQuality quality,
        NcsTime logicalTimestamp,
        ulong? correlationSequence = null);

    HardwareOutcomeRecordStatus RecordOutcome(
        ActionOutcome outcome);
}

public sealed record VendorConformanceCheck(
    string Name,
    bool Passed,
    string? Detail = null);

public sealed record VendorConformanceReport(
    int SchemaVersion,
    string AdapterId,
    string ContractVersion,
    bool Passed,
    IReadOnlyList<VendorConformanceCheck> Checks);
