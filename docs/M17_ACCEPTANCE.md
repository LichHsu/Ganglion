# M17 Acceptance Contract

**Status:** Complete — validated by CI  
**Owner:** `docs/SDD/24_PLUGGABLE_VENDOR_AND_VIRTUAL_VENDOR.md`

## M17-A — Contract identity

VendorAdapterContractVersion MUST be 1 and a Virtual Vendor descriptor MUST expose stable non-empty adapter identity with that contract version.

## M17-B — Binding order and immutability

Construct a vendor with bindings supplied in non-canonical order.

`HardwareBindings` MUST return HardwareSignalId ordinal order and caller mutation of source collections/results MUST NOT change adapter binding identity.

## M17-C — Connect produces canonical authoritative snapshot

Connect generation 1.

Snapshot MUST use generation 1, sequence 1, supplied logical timestamp, and current signal values sorted by HardwareSignalId.

## M17-D — Disconnected mutation appears only in reconnect snapshot

Change a signal while disconnected.

No incremental frame may be available.

After Connect with a newer generation, the authoritative snapshot MUST contain the changed state.

## M17-E — Connected mutation produces next frame

After snapshot sequence 1, one SetBoolean MUST queue exactly one generation-matching sequence-2 incremental frame preserving explicit timestamp/quality/correlation.

## M17-F — Incremental queue is deterministic and non-blocking

Multiple connected signal mutations MUST be returned exactly once in mutation order; after draining, TryReceiveIncremental returns false immediately.

## M17-G — Unknown signal is rejected

SetBoolean for an unconfigured HardwareSignalId MUST be rejected without sequence/state corruption.

## M17-H — Reconnect requires newer generation

After generation 1, reconnect with generation 1 or zero MUST be rejected. A strictly newer generation succeeds and restarts snapshot sequence at 1.

## M17-I — Old queued frames do not leak across reconnect

Frames queued in a disconnected previous generation MUST not be delivered after a newer Connect snapshot.

## M17-J — Raw frame fault injection is transparent

Queue a deliberately stale/gap/conflicting raw frame through the Virtual Vendor diagnostic operation.

TryReceiveIncremental MUST return the supplied frame value-equal; Virtual Vendor MUST NOT silently repair it.

## M17-K — Fresh action dispatch creates once

Dispatch a new ActionIntent through IVendorAdapter/IRecoverableActionDispatcher.

Exactly one deterministic non-empty ExecutionId is created.

## M17-L — DispatchOrRecover is idempotent

Repeated DispatchOrRecover for the same ActionIntentId MUST return Existing with the same receipt and external create count unchanged.

## M17-M — Recorded outcomes reconcile deterministically

Record multiple valid outcomes out of order.

Reconcile MUST return Confirmed and normalize evidence by LogicalTimestamp then ActionOutcomeId.

## M17-N — Outcome duplicate behavior is explicit

Exact duplicate outcome recording MUST be idempotent; same ActionOutcomeId with different content MUST be rejected.

## M17-O — Unknown execution reconciles Missing

Reconcile an ActionExecutionId not owned by the Virtual Vendor.

Disposition MUST be Missing with no fabricated outcome.

## M17-P — M14 gateway accepts Virtual Vendor output

Feed the Virtual Vendor snapshot and incremental frame into HardwareSensoryGateway using the adapter's own HardwareBindings.

They MUST satisfy normal M14 reconciliation/observation semantics without special-case code.

## M17-Q — Production composition works through interface only

Construct GanglionProductionHost with `vendor.HardwareBindings` and the same vendor instance as `IRecoverableActionDispatcher`.

Drive one Virtual Vendor observation through the existing production APIs and prove an allowed ActionIntent creates one vendor execution.

No GanglionProduction code change may depend on the concrete Virtual Vendor type.

## M17-R — Two Virtual Vendors are deterministic

Identical definitions, connect/mutation/action/outcome sequences MUST produce value-equivalent snapshots, frames, receipts, reconciliation evidence, and counts.

## M17-S — Dependency/background audit

The assembly containing `IVendorAdapter` (currently `Ganglion.Hardware`) and the Virtual Vendor assembly MUST NOT reference Runtime, Hosting, Control, Safety, Production, Simulation, Compiler, Authoring, Release, CLI, network/vendor SDKs, and reference code MUST contain no wall-clock/background execution requirement.

## M17-T — Regression/version gate

VendorAdapterContractVersion MUST be 1.

Ganglion v1.0.0 release baseline and all M1-M16 tests/CLI/release smoke remain unchanged and green.

## Exit criteria

M17 is complete only when M17-A through M17-T pass, full CI is green, and docs identify Virtual Vendor as the replaceable semantic-reference implementation rather than a unit-test mock.
