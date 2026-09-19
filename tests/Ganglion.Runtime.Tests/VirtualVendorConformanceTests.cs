using Ganglion.Adapters;
using Ganglion.Core;
using Ganglion.Hardware;
using Ganglion.Vendors.Abstractions;
using Ganglion.Vendors.Virtual;

namespace Ganglion.Runtime.Tests;

public sealed class VirtualVendorConformanceTests
{
    [Fact]
    public void ContractIdentityAndBindings() =>
        VendorAdapterConformanceSuite
            .ContractIdentityAndBindings(
                Create);

    [Fact]
    public void ConnectReturnsCanonicalAuthoritativeSnapshot() =>
        VendorAdapterConformanceSuite
            .ConnectReturnsCanonicalAuthoritativeSnapshot(
                Create);

    [Fact]
    public void DisconnectedMutationAppearsOnlyInSnapshot() =>
        VendorAdapterConformanceSuite
            .DisconnectedMutationAppearsOnlyInSnapshot(
                Create);

    [Fact]
    public void ConnectedMutationProducesExactNextFrame() =>
        VendorAdapterConformanceSuite
            .ConnectedMutationProducesExactNextFrame(
                Create);

    [Fact]
    public void IncrementalQueueIsDeterministicAndNonBlocking() =>
        VendorAdapterConformanceSuite
            .IncrementalQueueIsDeterministicAndNonBlocking(
                Create);

    [Fact]
    public void ReconnectRequiresNewGenerationAndDropsOldQueue() =>
        VendorAdapterConformanceSuite
            .ReconnectRequiresNewGenerationAndDropsOldQueue(
                Create);

    [Fact]
    public void OutputIsAcceptedByHardwareGateway() =>
        VendorAdapterConformanceSuite
            .OutputIsAcceptedByHardwareGateway(
                Create);

    [Fact]
    public void DispatchOrRecoverIsIdempotent() =>
        VendorAdapterConformanceSuite
            .DispatchOrRecoverIsIdempotent(
                Create);

    [Fact]
    public void ReconciliationDistinguishesOwnedAndMissingExecution() =>
        VendorAdapterConformanceSuite
            .ReconciliationDistinguishesOwnedAndMissingExecution(
                Create);

    [Fact]
    public void ProductionCompositionUsesOnlyVendorContract() =>
        VendorAdapterConformanceSuite
            .ProductionCompositionUsesOnlyVendorContract(
                Create);

    [Fact]
    public void IdenticalAdaptersProduceEquivalentEvidence() =>
        VendorAdapterConformanceSuite
            .IdenticalAdaptersProduceEquivalentEvidence(
                Create);

    private static IVendorAdapterConformanceHarness Create(
        IEnumerable<VendorConformanceSignalDefinition>
            definitions) =>
        new VirtualVendorHarness(
            definitions);

    private sealed class VirtualVendorHarness
        : IVendorAdapterConformanceHarness
    {
        private readonly VirtualVendorAdapter
            vendor;

        public VirtualVendorHarness(
            IEnumerable<VendorConformanceSignalDefinition>
                definitions)
        {
            vendor =
                new VirtualVendorAdapter(
                    definitions.Select(
                        static definition =>
                            new VirtualBooleanSignalDefinition(
                                definition.Binding,
                                definition.InitialValue,
                                definition.InitialQuality,
                                definition.InitialCorrelationSequence)));
        }

        public IVendorAdapter Adapter =>
            vendor;

        public int ExternalCreateCount =>
            vendor.ExternalCreateCount;

        public IReadOnlyList<ActionDispatchReceipt>
            Executions =>
            vendor.Executions;

        public void SetBoolean(
            HardwareSignalId signalId,
            bool value,
            ObservationQuality quality,
            NcsTime logicalTimestamp,
            ulong? correlationSequence = null) =>
            vendor.SetBoolean(
                signalId,
                value,
                quality,
                logicalTimestamp,
                correlationSequence);
    }
}
