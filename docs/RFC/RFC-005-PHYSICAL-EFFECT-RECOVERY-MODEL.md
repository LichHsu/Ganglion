# RFC-005 — Physical Effect and Recovery Model

**Status:** Researching  
**Research ID:** R5  
**Date:** 2026-09-20  
**Implementation commitment:** None  
**Direction baseline:** docs/GANGLION_EVOLUTION_DIRECTION_BASELINE.md

## 1. Problem

M12-M15 model dispatch, outcomes, checkpoints, and restart reconciliation, but production equipment needs a clearer distinction between software command acceptance and observed physical effect.

## 2. Motivation

For physical systems:

~~~text
CommandAccepted
≠ ExecutionStarted
≠ EffectObserved
≠ OutcomeConfirmed
~~~

A crash between these stages cannot be resolved by blind retry.

## 3. Existing Ganglion Baseline

M13 already defines deterministic ActionIntentId, DispatchOrRecover, external idempotency requirements, ActionExecutionId, reconciliation, Confirmed/Missing/Ambiguous evidence, a hard Reconciling barrier, and fail-closed recovery.

M14-M17 add vendor-neutral hardware semantics and Virtual Vendor behavior.

## 4. Candidate Physical Effect Lifecycle

Research:

~~~text
IntentProduced
Authorized
DispatchRequested
CommandAccepted
PhysicalExecutionStarted
EffectObserved
OutcomeConfirmed
~~~

Possible exceptional concepts include Rejected, Unknown, Ambiguous, Lost, Aborted, and Superseded.

These names are not normative yet.

## 5. Key Research Questions

### Resolved in RN-028

- A universal linear `Accepted -> Started -> EffectObserved -> Confirmed` physical lifecycle is rejected.
- The first universal model is evidence-authority layered:
  - E0 Dispatch Boundary Evidence;
  - E1 External Execution Lifecycle Evidence;
  - E2 Controller-Observed Equipment Condition;
  - E3 Physical-Effect Truth.
- `Accepted / Started / Completed / Failed / Cancelled` are E1 lifecycle assertions; they do not automatically establish Equipment Condition or physical-effect truth.
- M13 reconciliation `Confirmed` means the external execution identity can be confirmed and may return lifecycle evidence; it does not mean physical effect confirmed.
- `Missing` and `Ambiguous` must not be reinterpreted as `nothing happened`; both remain fail-closed for non-terminal recovery.
- M14 authoritative snapshot can establish current controller-known Condition within its observation epoch, but not which command caused the state or the complete physical history.
- Execution reconciliation and hardware state reconciliation remain separate evidence channels.
- Recovery may add evidence but may not upgrade weaker evidence into a stronger claim without an explicit authority-bearing mapping.

### Resolved in RN-029

- Shared Condition state, temporal response evidence, and execution-bound effect evidence are distinct.
- A0 shared Condition state has no ActionExecution ownership.
- A1 temporal response evidence may satisfy an obligation opened by one ActionExecution but does not prove that execution caused the Condition.
- A2 execution-bound effect evidence requires an explicit authority-bearing identity relationship between effect evidence and ActionExecution.
- Current M14 hardware observations carry optional CorrelationSequence but no ActionExecutionId; CorrelationSequence/proximity/equipment-name matching is insufficient for A2.
- `effect-evidence-for` is an evidence association, not `caused-by` or actual-causality semantics.
- Manual/external intervention may satisfy a plain state/response Contract while still failing any stronger per-command effect-attribution requirement.
- One shared level may satisfy multiple A0/A1 obligations; A2 evidence is not reusable across executions unless the evidence authority explicitly says so.

### Active next

- What minimum physical-effect identity is needed for discrete set-state, motion/position, and long-running process actions?
- When is terminal `Completed` insufficient to represent recoverable physical reality?
- Which effect properties belong to shared Equipment Condition versus execution-bound effect evidence?
- Can partial/repeated/continuous effects fit one minimal model without inventing a universal effect object?

### Deferred until physical-effect identity is fixed

- effect identity tied to command parameters;
- one effect satisfying multiple commands;
- partial effects;
- manual interventions;
- adapter capability declarations / assurance profiles;
- cancellation/retry policy;
- physical timing/WCET;
- hybrid continuous-control semantics.

## 6. Adapter Assurance Direction

Research capability declarations such as:

~~~text
SupportsIdempotencyKey
SupportsExecutionLookup
SupportsCommandAcceptanceEvidence
SupportsExecutionStartEvidence
SupportsCompletionEvidence
SupportsAuthoritativeSnapshot
SupportsMonotonicFrameSequence
SupportsDeviceExecutionIdentity
~~~

Do not define assurance levels until concrete adapters justify them.

## 7. Must Preserve

Never guess unknown physical outcomes, never duplicate dispatch where restart-safe behavior is claimed, require current Safety for newly created dispatch, never reuse historical authorization for a new actuation, and never rewrite runtime history from ambiguous recovery evidence.

## 8. Non-goals

Vendor SDKs, generic retry policy, universal cancellation, or safety certification.

## 9. Cross-RFC Dependencies

RFC-001 links effects into causality. RFC-007 packages evidence. RFC-008 uses it for alarms/commissioning. RFC-009 visualizes it.

## 10. Promotion Criteria

The lifecycle must remain minimal/device-independent, M13 compatibility must be understood, evidence authority must be explicit, several distinct physical actions must fit the model, and Ambiguous must remain fail-closed.

## 11. Current Recommendation

Continue RFC-005 in **Convergence** mode.

RN-027 selected RFC-005 as the next active dependency because:

~~~text
North-Star requires recovery-safe physical-effect handling
RFC-004 consumes RFC-005 fault/effect semantics
RFC-007 consumes RFC-005 evidence authority/capabilities
~~~

Start from the existing dispatch/recovery/evidence boundary rather than a broad lifecycle catalog.

## 12. Decision

Not decided.

Active evidence notes:

- `docs/RESEARCH_NOTES/RN-027-POST-RFC003-NEXT-RESEARCH-DEPENDENCY-SELECTION.md`
- `docs/RESEARCH_NOTES/RN-028-PHYSICAL-EVIDENCE-AUTHORITY-LAYERS.md`

RN-028 establishes:

~~~text
E0 Dispatch Boundary Evidence
E1 External Execution Lifecycle Evidence
E2 Controller-Observed Equipment Condition
E3 Physical-Effect Truth
~~~

with a strict non-upgrade rule across layers unless an explicit evidence authority/mapping justifies the stronger claim.

RN-029 establishes:

~~~text
A0 Shared Condition State
A1 Temporal Response Evidence
A2 Execution-Bound Effect Evidence
C3 Actual Causality (separate / stronger)
~~~

A2 requires explicit authority-bearing effect-to-execution identity. Current CorrelationSequence/proximity is not sufficient.

The next active question is the minimum physical-effect identity needed across discrete set-state, motion/position, and long-running process actions.

No implementation, new lifecycle enum, retry policy, adapter assurance level, evidence bundle schema, explorer work, Runtime/log change, or Safety change is authorized.

## Cross-domain research hooks

Explicitly research:

- IDEA-002 — Diagnosability / safe diagnosability
- IDEA-003 — Epistemic state
- IDEA-004 — STPA control-action timing/duration hazards
- IDEA-009 — Physical/observation/logical time separation
- IDEA-010 — Typestate lifecycle enforcement
- IDEA-011 — Capability-based actuation authority
- IDEA-012 — Hybrid systems / Control Barrier Functions
- IDEA-014 — Runtime shields
- IDEA-015 — Model-based diagnosis
- IDEA-018 — Signal Temporal Logic / continuous evidence
- IDEA-019 — Fault Tree Analysis
- IDEA-020 — Runtime Assurance / Simplex
- IDEA-022 — Graceful degradation / resilience
- IDEA-023 — Fault containment / common-cause independence
- IDEA-026 — WCET / schedulability / physical timing assurance

This RFC is intentionally the main bridge from deterministic software semantics to uncertain, delayed, continuous, and failure-prone physical reality.

## Type-system and trusted-boundary research hooks

Explicitly research:

- IDEA-027 — move/consume semantics for one-shot physical authority
- IDEA-028 — explicit unsafe boundary around hardware/FFI/actuation
- IDEA-029 — transfer/sharing marker capabilities for dispatch/recovery-safe values
- IDEA-030 — exhaustive outcome/state modeling
- IDEA-031 — minimal runtime/allocation discipline
- IDEA-032 — fatal-failure/panic policy

A particularly important experiment is whether an AuthorizedAction/ActuationCapability can be structurally single-consumption within the C#/.NET implementation.