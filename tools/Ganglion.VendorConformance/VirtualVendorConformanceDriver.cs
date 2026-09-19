using Ganglion.Adapters;
using Ganglion.Core;
using Ganglion.Hardware;
using Ganglion.Vendors.Abstractions;
using Ganglion.Vendors.Virtual;

namespace Ganglion.VendorConformance;

public sealed class VirtualVendorConformanceDriver
    : IVendorConformanceDriver
{
    private static readonly HardwareSignalId PrimarySignal =
        new(
            "sensor");

    private readonly VirtualVendorAdapter vendor =
        new(
            [
                new VirtualBooleanSignalDefinition(
                    new HardwareBooleanChannelBinding(
                        PrimarySignal,
                        new BooleanSensoryBinding(
                            new SemanticInputBindingId(
                                "Conformance::sensor"),
                            SensoryBindingMode.LevelWithReconciliation,
                            new NeuronId(
                                "Conformance::SensorTrue"),
                            new NeuronId(
                                "Conformance::SensorFalse"),
                            new NeuronId(
                                "Conformance::SensorUnknown"))),
                    false,
                    ObservationQuality.Good),
            ]);

    public IVendorAdapter Adapter =>
        vendor;

    public HardwareSignalId PrimaryBooleanSignalId =>
        PrimarySignal;

    public void SetBoolean(
        bool value,
        ObservationQuality quality,
        NcsTime logicalTimestamp,
        ulong? correlationSequence = null) =>
        vendor.SetBoolean(
            PrimarySignal,
            value,
            quality,
            logicalTimestamp,
            correlationSequence);

    public HardwareOutcomeRecordStatus RecordOutcome(
        ActionOutcome outcome) =>
        vendor.RecordOutcome(
            outcome);
}
