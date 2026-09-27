# M25 Final Acceptance Evidence — Procedure Semantic Slice

**Status:** PASS — M25-A through M25-AH satisfied  
**Closure date:** 2026-09-27  
**Owner:** `docs/SDD/32_PROCEDURE_SEMANTIC_SLICE.md`  
**Acceptance:** `docs/M25_ACCEPTANCE.md`  
**Implementation PRs:** #81 — recovery/checkpoint integration; #82 — final recovery closure

## Final implementation

M25 adds the first bounded Procedure semantic slice on top of canonical Equipment semantics.

The implemented Procedure model contains only:

```text
ProcedureDefinition
ProcedureInstance
OperationInvocation

InvokeOperation
AwaitCondition
AwaitConditionWithin
Complete
Fail
```

Procedure execution remains deterministic and caller-driven. Operation invocation continues through the existing Equipment Operation projection into SemanticInput / Runtime / ActionIntent, then through arbitration, Safety, asynchronous dispatch/recovery, and effect evidence. No second scheduler, executor path, or Procedure-specific physical authority was added.

## Acceptance evidence

- **M25-A / B / C** — canonical Procedure definitions use stable identity, finite ordered steps, explicit terminal steps, canonical Operation/Condition references, and validation rejects unsupported or invalid definitions.
- **M25-D / E / F / G / Y** — `ProcedureInstanceId` and `OperationInvocationId` are explicit deterministic occurrence identities. Repeated Procedure activation and repeated invocation of the same Operation remain distinct. `CorrelationSequence` remains context only.
- **M25-H / I / O / AB / AC** — Procedure Operation invocation reuses the existing Equipment lowering/admission path and existing Runtime -> ActionIntent -> arbitration -> Safety -> dispatch/recovery authority. No direct executor/hardware path or second runtime engine was introduced.
- **M25-J / K / L / M / N** — Procedure condition progression preserves Satisfied / Unsatisfied / Unknown, supports already-satisfied levels, uses logical time for bounded waits, fails explicitly on timeout, and terminates exactly once without implicit retry.
- **M25-P / Q / R / S** — Authoring v2 supports only the bounded Procedure vocabulary; canonical compilation preserves deterministic generated identities, byte-stable equivalent output, Procedure definitions, projections, and reference mappings.
- **M25-T** — Runtime SemanticVersion remains `0.4`.
- **M25-U** — restart-critical Procedure state crosses the existing lifecycle recovery checkpoint through an additive optional `ProcedureRuntimeCheckpoint`, preserving activated Procedure instance identities, current step, logical wait deadline, last OperationInvocationId, instance state, and terminal result.
- **M25-V** — stale-checkpoint crash/restart after external dispatch replays the same deterministic ActionIntentId through the existing `DispatchOrRecover` path and does not create a second external execution.
- **M25-W** — ambiguous recovery enters the existing fail-stop recovery fault path, preserves the restored Procedure step unchanged, and rejects further Procedure progression. Corrupt/internally inconsistent Procedure checkpoint state is rejected before reconciliation or external dispatch.
- **M25-X** — Procedure read evidence distinguishes ProcedureDefinition, ProcedureInstance, current/waiting step, last OperationInvocation, logical wait deadline, state, and terminal result.
- **M25-Z / AA / AD** — M19 verifier independence and M22-M24 LocalCore/Project/Web boundaries remain unchanged. M25 adds no Job/ProductParameterSet, Alarm, Jog, persistent product database, remote management, real hardware/vendor work, or owner election/transfer.
- **M25-AE / AF** — deterministic test coverage includes invoke -> await -> complete, already-satisfied wait, bounded timeout, repeated same Operation invocation, Safety/control rejection coverage through existing control tests, checkpoint round-trip, stale-dispatch restart, ambiguous recovery, and corrupt checkpoint rejection. Full M1-M24 regression remains green.
- **M25-AG** — Cross-run Determinism and Performance Characterization gates pass on the final functional change set.
- **M25-AH** — schema/version/checkpoint/log impacts are recorded below.

## Recovery validation

`M25ProcedureRecoveryTests` proves:

1. current Procedure step, wait deadline, last OperationInvocationId, state, and result round-trip through `ActionLifecycleRecoveryCheckpointJson`;
2. a stale checkpoint persisted after Procedure Operation admission but before the external dispatch receipt is durably captured can restart and replay the existing deterministic runtime intent without duplicate external creation;
3. ambiguous external execution reconciliation fails closed with `ExecutionAmbiguousDuringReconciliation` and does not advance the Procedure;
4. inconsistent Procedure checkpoint state is rejected during restore before reconciliation or external dispatch.

Procedure recovery intentionally adds no independent retry, dispatch ledger, idempotency key, or recovery scheduler.

## Implementation validation

Validation of the final functional change set at commit `3efd2ab42247c9136f189813c32856b6a20af4d4`:

- CI run `36291491169` — PASS; **496/496 tests**, 0 failed; CLI compile/verify/manifest/deployment, release-baseline, and WebApi local smoke PASS.
- Cross-run Determinism run `36291491254` — PASS.
- Performance Characterization run `36291491125` — PASS.

Closure-only documentation commits made after these runs do not change executable code or validation workloads.

## Compatibility and schema impact

| Contract / format | M25 result |
| --- | --- |
| Runtime SemanticVersion | **unchanged: 0.4** |
| Runtime snapshot format | **unchanged** |
| RuntimeSessionContractVersion | **unchanged: 1** |
| ActionLifecycle / RecoveryContractVersion | **unchanged: 1** |
| RecoveryCheckpointFormatVersion | **unchanged: 1** |
| Recovery checkpoint payload | additive optional Procedure runtime state; legacy/no-Procedure JSON omits the field and preserves frozen v1 bytes |
| Compiled artifact schema | **Procedure artifacts use schema 4**; existing schema 2 legacy and schema 3 Equipment artifacts remain supported |
| Safety authority | **unchanged** |
| ExecutionLog schema | **unchanged: 1** |
| M19 verifier execution independence | **unchanged** |
| LocalCore / named-pipe / WebApi contracts | **unchanged** |
| Deployment/hardware posture | **unchanged: paused** |

The frozen v1 compatibility golden-signature gate remains green. M25 therefore adds Procedure-specific compiled metadata and optional recovery state without changing frozen v1 runtime/recovery/log contract versions.

## Closure

M25 exits with M25-A through M25-AH satisfied and the full pre-M25 regression baseline green.

No later feature milestone is promoted by this closure. Repository posture returns to maintenance-by-default; deployment/hardware-dependent work remains paused until a concrete target/test environment and separately governed milestone exist.
