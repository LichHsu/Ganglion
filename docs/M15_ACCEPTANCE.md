# M15 Acceptance Contract

**Status:** Design complete — implementation gate  
**Owner:** `docs/SDD/22_PRODUCTION_HOST_KERNEL.md`

## M15-A — Fresh startup

Valid artifact+manifest with empty checkpoint store MUST Start to Ready, create no execution, and write one initial recovery checkpoint.

## M15-B — Invalid deployment fails before side effects

Invalid artifact/manifest MUST fault with ActivationFailure and perform no dispatcher create, hardware connection, or checkpoint overwrite.

## M15-C — Recovery startup enters Recovering

Valid checkpoint MUST restore lifecycle state and Start to Recovering without implicit reconcile or dispatch.

## M15-D — Terminal recovery becomes Ready

A restored terminal-only checkpoint followed by explicit Reconcile MUST persist checkpoint and transition to Ready.

## M15-E — Pending recovery stays Recovering

Confirmed non-terminal external execution MUST persist partial recovery state and remain Recovering.

## M15-F — Recovery failure faults host

Missing/ambiguous/invalid reconciliation evidence MUST transition host to Faulted with RecoveryFailure.

## M15-G — Checkpoint is legal while Reconciling

A restored Reconciling lifecycle session MUST create a recovery checkpoint without changing state or external evidence.

## M15-H — Hardware snapshot admission is durable

Ready host applies valid M14 snapshot, submits emitted SemanticInputs, and writes recovery checkpoint before returning Accepted.

## M15-I — Hardware protocol fault faults host

M14 sequence/generation/snapshot fault MUST transition host to Faulted and MUST NOT run runtime work for the faulting frame.

## M15-J — Hardware input does not implicitly run control

After accepted hardware input, Runtime logical work remains pending until explicit RunUntilQuiescent.

## M15-K — Runtime run persists before success

Successful RunUntilQuiescent MUST write a newer checkpoint before returning.

## M15-L — Control fault propagates

Lifecycle runtime/control failure MUST transition host to Faulted with ControlFault.

## M15-M — Outcome ingress is durable

Accepted or duplicate external ActionOutcome MUST persist checkpoint before successful return.

## M15-N — Outcome can finish recovery

Valid terminal known outcome submitted while Recovering MUST persist and transition host to Ready.

## M15-O — Checkpoint write failure is fail-stop

A store WriteAtomic exception after otherwise valid mutation MUST fault host with CheckpointWriteFailure.

No later mutating operation is accepted.

## M15-P — Atomic file store round trip

FileRecoveryCheckpointStore writes bytes, reads the same bytes, overwrites atomically through the fixed temp path, and leaves no stale temp after success.

## M15-Q — Graceful stop persists and does not actuate

Stop from Ready/Recovering MUST write final checkpoint, stop lifecycle state, disconnect hardware, and create no new external execution/outcome.

## M15-R — Health is passive and stable

Repeated Health reads MUST not change checkpoint bytes, control state, hardware state, dispatcher count, or runtime logical time.

## M15-S — Host determinism

Two hosts with byte-identical artifact/manifest/checkpoint and identical injected dependencies/caller operations MUST produce equivalent host state, health, checkpoint bytes, control evidence, and faults.

## M15-T — Dependency/version/regression gate

ProductionHostContractVersion MUST be 1.

Runtime remains 0.4; RuntimeSession, ControlSession, ActionLifecycle, Recovery, Hardware Integration contracts remain 1.

Ganglion.Production MUST NOT depend on Simulation, Compiler, Authoring, or CLI.

M1-M14 tests and deployment CLI smoke remain green.

## Exit criteria

M15 is complete only when M15-A through M15-T pass, full CI is green, and README/ROADMAP/SDD/ADR reflect the production host kernel.
