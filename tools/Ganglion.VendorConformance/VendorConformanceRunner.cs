using Ganglion.Adapters;
using Ganglion.Core;
using Ganglion.Hardware;
using Ganglion.Vendors.Abstractions;

namespace Ganglion.VendorConformance;

public static class VendorConformanceRunner
{
    public static VendorConformanceReport Run(
        Func<IVendorConformanceDriver> factory)
    {
        ArgumentNullException.ThrowIfNull(
            factory);

        var checks =
            new List<VendorConformanceCheck>();

        RunCheck(
            checks,
            "descriptor-and-bindings",
            () =>
                CheckDescriptorAndBindings(
                    factory()));

        RunCheck(
            checks,
            "connection-and-snapshot",
            () =>
                CheckConnectionAndSnapshot(
                    factory()));

        RunCheck(
            checks,
            "reconnect-and-queue-isolation",
            () =>
                CheckReconnectAndQueueIsolation(
                    factory()));

        RunCheck(
            checks,
            "m14-gateway-compatibility",
            () =>
                CheckGatewayCompatibility(
                    factory()));

        RunCheck(
            checks,
            "dispatch-or-recover-idempotency",
            () =>
                CheckDispatchRecovery(
                    factory()));

        RunCheck(
            checks,
            "outcome-and-reconciliation-evidence",
            () =>
                CheckOutcomeEvidence(
                    factory()));

        var identity =
            factory()
                .Adapter
                .Descriptor;

        return new VendorConformanceReport(
            SchemaVersion: 1,
            AdapterId:
                identity.AdapterId,
            ContractVersion:
                identity.ContractVersion,
            Passed:
                checks.All(
                    static check =>
                        check.Passed),
            Checks:
                checks.ToArray());
    }

    private static void CheckDescriptorAndBindings(
        IVendorConformanceDriver driver)
    {
        var adapter =
            driver.Adapter;

        Require(
            adapter.ConnectionState ==
                VendorConnectionState.Disconnected,
            "A fresh adapter must start Disconnected.");

        Require(
            !string.IsNullOrWhiteSpace(
                adapter.Descriptor.AdapterId),
            "AdapterId must be non-empty.");

        Require(
            !string.IsNullOrWhiteSpace(
                adapter.Descriptor.DisplayName),
            "DisplayName must be non-empty.");

        Require(
            adapter.Descriptor.ContractVersion ==
                VendorAdapterContract.Version,
            $"Adapter contract version must be '{VendorAdapterContract.Version}'.");

        var bindings =
            adapter.HardwareBindings;

        Require(
            bindings.Count > 0,
            "At least one hardware binding is required by this conformance fixture.");

        var signalIds =
            bindings
                .Select(
                    static binding =>
                        binding.SignalId.Value)
                .ToArray();

        Require(
            signalIds.All(
                static id =>
                    !string.IsNullOrWhiteSpace(
                        id)),
            "Hardware signal IDs must be non-empty.");

        Require(
            signalIds.Distinct(
                    StringComparer.Ordinal)
                .Count() ==
                signalIds.Length,
            "Hardware signal IDs must be unique.");

        Require(
            signalIds.SequenceEqual(
                signalIds.OrderBy(
                    static value =>
                        value,
                    StringComparer.Ordinal),
                StringComparer.Ordinal),
            "HardwareBindings must be returned in HardwareSignalId ordinal order.");

        Require(
            bindings.Any(
                binding =>
                    binding.SignalId ==
                    driver.PrimaryBooleanSignalId),
            "Primary conformance signal must exist in HardwareBindings.");

        Require(
            !adapter.TryReceiveIncremental(
                out _),
            "A fresh adapter must not expose an incremental frame.");
    }

    private static void CheckConnectionAndSnapshot(
        IVendorConformanceDriver driver)
    {
        var adapter =
            driver.Adapter;

        var mutationTime =
            NcsTime.FromMilliseconds(
                5);

        driver.SetBoolean(
            true,
            ObservationQuality.Unknown,
            mutationTime,
            41);

        Require(
            !adapter.TryReceiveIncremental(
                out _),
            "Disconnected signal mutation must not emit an incremental frame.");

        var connectTime =
            NcsTime.FromMilliseconds(
                6);

        var snapshot =
            adapter.Connect(
                new VendorConnectionRequest(
                    1,
                    connectTime));

        Require(
            adapter.ConnectionState ==
                VendorConnectionState.Connected,
            "Connect must transition the adapter to Connected.");

        Require(
            snapshot.ConnectionGeneration == 1,
            "Snapshot generation must match the connection request.");

        Require(
            snapshot.Sequence == 1,
            "The authoritative snapshot sequence must start at 1.");

        Require(
            snapshot.LogicalTimestamp ==
                connectTime,
            "Snapshot logical timestamp must match the connection request.");

        var snapshotIds =
            snapshot.Values
                .Select(
                    static value =>
                        value.SignalId.Value)
                .ToArray();

        Require(
            snapshotIds.SequenceEqual(
                snapshotIds.OrderBy(
                    static value =>
                        value,
                    StringComparer.Ordinal),
                StringComparer.Ordinal),
            "Snapshot values must use HardwareSignalId ordinal order.");

        var primary =
            snapshot.Values.Single(
                value =>
                    value.SignalId ==
                    driver.PrimaryBooleanSignalId);

        Require(
            primary.Value,
            "Reconnect snapshot must expose the authoritative disconnected mutation.");

        Require(
            primary.Quality ==
                ObservationQuality.Unknown,
            "Snapshot must preserve observation quality.");

        Require(
            primary.CorrelationSequence == 41,
            "Snapshot must preserve correlation sequence.");

        Require(
            !adapter.TryReceiveIncremental(
                out _),
            "Connect must not synthesize an incremental frame.");

        driver.SetBoolean(
            false,
            ObservationQuality.Bad,
            NcsTime.FromMilliseconds(
                7),
            42);

        if (!adapter.TryReceiveIncremental(
                out var frame) ||
            frame is null)
        {
            throw new InvalidOperationException(
                "Connected signal mutation must emit one incremental frame.");
        }

        Require(
            frame.ConnectionGeneration == 1 &&
            frame.Sequence == 2,
            "First incremental frame must use generation 1 sequence 2.");

        Require(
            frame.SignalId ==
                driver.PrimaryBooleanSignalId &&
            !frame.Value &&
            frame.Quality ==
                ObservationQuality.Bad &&
            frame.LogicalTimestamp ==
                NcsTime.FromMilliseconds(
                    7) &&
            frame.CorrelationSequence == 42,
            "Incremental frame must preserve signal/value/quality/time/correlation.");

        Require(
            !adapter.TryReceiveIncremental(
                out _),
            "One mutation must emit exactly one incremental frame.");
    }

    private static void CheckReconnectAndQueueIsolation(
        IVendorConformanceDriver driver)
    {
        var adapter =
            driver.Adapter;

        adapter.Connect(
            new VendorConnectionRequest(
                1,
                NcsTime.Zero));

        driver.SetBoolean(
            true,
            ObservationQuality.Good,
            NcsTime.FromMilliseconds(
                1),
            51);

        adapter.Disconnect();
        adapter.Disconnect();

        Require(
            adapter.ConnectionState ==
                VendorConnectionState.Disconnected,
            "Disconnect must be idempotent.");

        RequireThrows(
            () =>
                adapter.Connect(
                    new VendorConnectionRequest(
                        1,
                        NcsTime.FromMilliseconds(
                            2))),
            "Reconnect with the previous generation must be rejected.");

        RequireThrows(
            () =>
                adapter.Connect(
                    new VendorConnectionRequest(
                        0,
                        NcsTime.FromMilliseconds(
                            2))),
            "Generation zero must be rejected.");

        var snapshot =
            adapter.Connect(
                new VendorConnectionRequest(
                    2,
                    NcsTime.FromMilliseconds(
                        3)));

        Require(
            snapshot.ConnectionGeneration == 2 &&
            snapshot.Sequence == 1,
            "A newer generation must reconnect with snapshot sequence 1.");

        Require(
            !adapter.TryReceiveIncremental(
                out _),
            "Queued frames from an old generation must not leak across reconnect.");
    }

    private static void CheckGatewayCompatibility(
        IVendorConformanceDriver driver)
    {
        var adapter =
            driver.Adapter;

        var gateway =
            new HardwareSensoryGateway(
                adapter.HardwareBindings);

        var snapshot =
            adapter.Connect(
                new VendorConnectionRequest(
                    1,
                    NcsTime.Zero));

        gateway.BeginConnection(
            1);

        var snapshotResult =
            gateway.ApplySnapshot(
                snapshot);

        Require(
            snapshotResult.Status ==
                HardwareIngressStatus.Accepted,
            "HardwareSensoryGateway must accept the adapter snapshot without special handling.");

        driver.SetBoolean(
            true,
            ObservationQuality.Good,
            NcsTime.FromMilliseconds(
                1),
            61);

        if (!adapter.TryReceiveIncremental(
                out var frame) ||
            frame is null)
        {
            throw new InvalidOperationException(
                "Gateway conformance mutation did not emit a frame.");
        }

        var result =
            gateway.AcceptIncremental(
                frame);

        Require(
            result.Status ==
                HardwareIngressStatus.Accepted,
            "HardwareSensoryGateway must accept a normal adapter incremental frame.");

        Require(
            result.SemanticInputs.Count == 1,
            "A Boolean frame must produce exactly one semantic input for the configured primary signal.");
    }

    private static void CheckDispatchRecovery(
        IVendorConformanceDriver driver)
    {
        var adapter =
            driver.Adapter;

        var intent =
            Intent(
                "idempotency",
                71);

        var first =
            adapter.DispatchOrRecover(
                intent);

        var second =
            adapter.DispatchOrRecover(
                intent);

        Require(
            first.Kind ==
                ActionDispatchResolutionKind.Created,
            "First DispatchOrRecover must create a new external execution.");

        Require(
            second.Kind ==
                ActionDispatchResolutionKind.Existing,
            "Repeated DispatchOrRecover must adopt the existing external execution.");

        Require(
            first.Receipt ==
                second.Receipt,
            "Repeated DispatchOrRecover must return the same receipt.");

        Require(
            !string.IsNullOrWhiteSpace(
                first.Receipt.ExecutionId.Value) &&
            first.Receipt.IntentId ==
                intent.Id &&
            first.Receipt.CorrelationSequence ==
                intent.CorrelationSequence,
            "Dispatch receipt identity must match the ActionIntent.");

        RequireThrows(
            () =>
                adapter.Dispatch(
                    intent),
            "Fresh Dispatch for an already-owned ActionIntent must be rejected.");

        var missing =
            adapter.Reconcile(
                new ActionExecutionReconciliationRequest(
                    new ActionExecutionId(
                        "vendor-conformance:missing"),
                    Intent(
                        "missing",
                        72),
                    null,
                    null));

        Require(
            missing.Disposition ==
                ActionExecutionReconciliationDisposition.Missing &&
            missing.Outcomes.Count == 0,
            "Unknown execution reconciliation must return Missing with no fabricated evidence.");
    }

    private static void CheckOutcomeEvidence(
        IVendorConformanceDriver driver)
    {
        var adapter =
            driver.Adapter;

        var intent =
            Intent(
                "evidence",
                81);

        var resolution =
            adapter.DispatchOrRecover(
                intent);

        var receipt =
            resolution.Receipt;

        var completed =
            Outcome(
                receipt,
                "completed",
                ActionOutcomeStatus.Completed,
                NcsTime.FromMilliseconds(
                    30));

        var accepted =
            Outcome(
                receipt,
                "accepted",
                ActionOutcomeStatus.Accepted,
                NcsTime.FromMilliseconds(
                    20));

        Require(
            driver.RecordOutcome(
                completed) ==
                HardwareOutcomeRecordStatus.Accepted,
            "First valid outcome evidence must be accepted.");

        Require(
            driver.RecordOutcome(
                accepted) ==
                HardwareOutcomeRecordStatus.Accepted,
            "Second valid outcome evidence must be accepted.");

        Require(
            driver.RecordOutcome(
                accepted) ==
                HardwareOutcomeRecordStatus.DuplicateIgnored,
            "Exact duplicate outcome evidence must be idempotently ignored.");

        RequireThrows(
            () =>
                driver.RecordOutcome(
                    accepted with
                    {
                        Detail =
                            "conflicting",
                    }),
            "Conflicting duplicate outcome evidence must be rejected.");

        var reconciliation =
            adapter.Reconcile(
                new ActionExecutionReconciliationRequest(
                    receipt.ExecutionId,
                    intent,
                    null,
                    null));

        Require(
            reconciliation.Disposition ==
                ActionExecutionReconciliationDisposition.Confirmed,
            "Known execution reconciliation must return Confirmed.");

        Require(
            reconciliation.Outcomes.SequenceEqual(
                new[]
                {
                    accepted,
                    completed,
                }),
            "Reconciliation evidence must be ordered by LogicalTimestamp then ActionOutcomeId.");
    }

    private static ActionIntent Intent(
        string suffix,
        ulong correlationSequence) =>
        new(
            new ActionIntentId(
                $"vendor-conformance:{suffix}"),
            new ActionBindingId(
                $"vendor-conformance:{suffix}:binding"),
            "ConformanceAction",
            new ResourceId(
                "ConformanceResource"),
            "payload",
            NcsTime.Zero,
            1,
            correlationSequence,
            new NetworkVersion(
                "vendor-conformance"),
            0);

    private static ActionOutcome Outcome(
        ActionDispatchReceipt receipt,
        string suffix,
        ActionOutcomeStatus status,
        NcsTime timestamp) =>
        new(
            new ActionOutcomeId(
                $"{receipt.ExecutionId.Value}/{suffix}"),
            receipt.ExecutionId,
            receipt.IntentId,
            status,
            timestamp,
            receipt.CorrelationSequence);

    private static void RunCheck(
        ICollection<VendorConformanceCheck> checks,
        string name,
        Action action)
    {
        try
        {
            action();

            checks.Add(
                new VendorConformanceCheck(
                    name,
                    Passed: true));
        }
        catch (Exception exception)
        {
            checks.Add(
                new VendorConformanceCheck(
                    name,
                    Passed: false,
                    exception.Message));
        }
    }

    private static void Require(
        bool condition,
        string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(
                message);
        }
    }

    private static void RequireThrows(
        Action action,
        string message)
    {
        try
        {
            action();
        }
        catch
        {
            return;
        }

        throw new InvalidOperationException(
            message);
    }
}
