# Vendor Adapter Conformance Suite

**Status:** Maintenance validation support  
**Product contract:** `IVendorAdapter` / VendorAdapterContractVersion 1 remains unchanged  
**Scope:** CI/simulator conformance before hardware-in-the-loop validation

## Purpose

A future real vendor adapter cannot be fully validated on ordinary GitHub-hosted runners unless those runners can reach the corresponding hardware or an authoritative vendor simulator.

The reusable conformance suite therefore separates two evidence layers:

1. contract/simulator evidence that can run in normal CI;
2. hardware-in-the-loop and field evidence that must run against real equipment.

The suite is test-only. It does not add methods to `IVendorAdapter` and does not require production code to expose simulation controls.

## Test harness boundary

A vendor test package supplies a small test harness that:

- exposes the adapter through `IVendorAdapter`;
- can drive a configured Boolean signal as if the vendor/device changed externally;
- exposes an external-create count and execution receipts for exactly-once dispatch assertions.

For Virtual Vendor this harness delegates to `SetBoolean`, `ExternalCreateCount`, and `Executions`. A future real adapter may implement the same test harness against its protocol simulator, fake SDK endpoint, or hardware-in-the-loop controller.

The harness is not a production interface.

## Shared CI conformance scenarios

`VendorAdapterConformanceSuite` verifies:

- stable non-empty adapter identity and contract version;
- canonical HardwareSignalId binding order;
- authoritative connect snapshot generation/sequence/timestamp/value/quality/correlation;
- disconnected mutation visible only through the next authoritative snapshot;
- connected mutation produces the exact next incremental frame;
- deterministic non-blocking incremental ordering;
- reconnect requires a strictly newer generation and prevents old queued frames leaking forward;
- adapter output is accepted by the unchanged M14 `HardwareSensoryGateway`;
- `DispatchOrRecover` is idempotent and externally creates once;
- reconciliation distinguishes owned execution from missing execution;
- `GanglionProductionHost` composes through `IVendorAdapter` only;
- two identically driven adapter instances produce equivalent deterministic evidence.

Virtual-Vendor-only diagnostics such as raw frame injection remain in the existing M17/maintenance tests and are intentionally not promoted into the generic conformance contract.

## Future real vendor package

A future package such as `Ganglion.Vendors.ModbusTcp` should provide, in its test project, a conformance harness backed by a deterministic Modbus simulator and invoke the same suite.

Passing this suite means the adapter satisfies Ganglion-side contract expectations under the supplied simulator. It does **not** claim field compatibility with a PLC, firmware version, SDK version, network, operating system, or timing environment.

## Hardware-in-the-loop exit evidence

Before a real vendor is described as field-validated, separate HIL evidence should cover at least:

- actual connect/reconnect and device reboot;
- authoritative startup/reconnect snapshot correctness;
- real network timeout/disconnect behavior;
- scan/update ordering and observed latency/jitter;
- physical command acknowledgement and no duplicate actuation across restart;
- outcome/reconciliation evidence after process and device faults;
- supported firmware/SDK/OS/device matrix.

HIL results must remain evidence about a named tested configuration rather than a general hard-real-time guarantee.
