# M14 Acceptance Contract

**Status:** Design complete — implementation gate  
**Owner:** `docs/SDD/21_HARDWARE_INTEGRATION_BOUNDARY.md`

## M14-A — Startup level snapshot

Begin generation 1 with one level binding.

A complete authoritative snapshot MUST emit one Reconciliation SemanticInput and transition to Ready.

## M14-B — Snapshot order is canonical

Provide the same complete multi-signal snapshot values in different input orders.

SemanticInput output order/signatures MUST be identical and sorted by HardwareSignalId ordinal.

## M14-C — Incremental frame after ready

Sequence S+1 for a known signal MUST produce one Observation SemanticInput carrying the same generation/logical timestamp/correlation.

## M14-D — Incremental before snapshot faults

After BeginConnection but before authoritative snapshot, incremental delivery MUST fault with SnapshotRequired and transition to Faulted.

## M14-E — Reconnect reconstructs missed level change

Disconnect after generation 1, change external level while disconnected, begin generation 2, and snapshot current state.

Generation-2 reconciliation MUST reflect the current value even though the edge was never delivered.

## M14-F — Stale generation ignored

After generation 2 is active, a delayed generation-1 incremental frame MUST return StaleIgnored without changing state or sequence.

## M14-G — Exact duplicate incremental is idempotent

Submit the exact same generation/sequence incremental twice.

Second submission MUST return DuplicateIgnored with no second SemanticInput.

## M14-H — Conflicting duplicate faults

Reuse the last accepted sequence with different frame content.

Gateway MUST fault with ConflictingDuplicateFrame.

## M14-I — Sequence gap faults

After sequence 10, submit sequence 12.

Gateway MUST fault with SequenceGap and emit no SemanticInput.

## M14-J — Unknown signal faults

Snapshot or incremental reference to an unconfigured HardwareSignalId MUST fault with UnknownSignal.

## M14-K — Incomplete/duplicate snapshot faults

A level snapshot missing a required level binding or containing duplicate signal IDs MUST fail closed and remain unusable until a newer generation.

## M14-L — Unknown/bad quality remains explicit

Unknown or Bad quality MUST encode to the binding's UnknownQualitySourceNeuronId and preserve ObservationQuality.

## M14-M — Edge-only snapshot does not invent occurrence

Snapshot containing an EdgeOnly signal MUST emit no reconciliation SemanticInput for that signal.

A later incremental edge/value observation may emit normally.

## M14-N — Reference dispatcher fresh create

Dispatch a new ActionIntent through ReferenceRecoverableHardwareDispatcher.

Exactly one external execution record is created with deterministic non-empty ExecutionId.

## M14-O — Reference dispatcher idempotent recovery

Call DispatchOrRecover twice for the same ActionIntent.

First may be Created; subsequent call MUST be Existing with the same receipt and create count unchanged.

## M14-P — Reference dispatcher reconciliation

Record authoritative ActionOutcome evidence for a known execution.

Reconcile MUST return Confirmed and normalized outcomes in logical-time/ID order.

## M14-Q — Reference dispatcher duplicate outcome handling

Exact duplicate recorded outcome is idempotent.

Same ActionOutcomeId with different content MUST be rejected.

## M14-R — No implicit clock/background execution

Ganglion.Hardware reference implementation MUST not reference Ganglion.Runtime/Hosting/Control/Safety/Simulation and MUST not use DateTime.Now/UtcNow, Task.Delay, Thread.Sleep, timers, or background worker loops.

## M14-S — Determinism

Two gateways/dispatchers with identical bindings, connection/frame/action sequences MUST produce identical ingress results, receipts, reconciliation evidence, and faults.

## M14-T — Version/regression gate

HardwareIntegrationContractVersion MUST be 1.

Runtime remains 0.4; Recovery/ActionLifecycle/Control/RuntimeSession contracts remain 1.

M1-M13 tests and deployment CLI smoke remain green.

## Exit criteria

M14 is complete only when M14-A through M14-T pass, full CI is green, and README/ROADMAP/SDD/ADR reflect the vendor-neutral hardware boundary.
