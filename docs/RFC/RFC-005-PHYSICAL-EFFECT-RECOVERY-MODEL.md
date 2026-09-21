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

### Active first decision target

> After validated dispatch, what minimum distinctions must Ganglion preserve between external command acceptance, external execution lifecycle evidence, controller-observed Equipment Condition, and physical-effect truth so recovery never upgrades uncertain evidence into a stronger claim?

Audit this against existing M12-M15 behavior before inventing new lifecycle stages.

Questions inside this first boundary:

- Which distinctions are universal evidence/knowledge classes versus device-specific lifecycle stages?
- Which existing ActionOutcome statuses prove only external execution lifecycle facts?
- When can an authoritative hardware snapshot establish an Equipment Condition without proving which command caused it?
- What must remain Unknown or Ambiguous across crash/restart?
- Which claims may be reconstructed from reconciliation evidence and which must never be inferred?

### Deferred until the first boundary is fixed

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

Active evidence note:

- `docs/RESEARCH_NOTES/RN-027-POST-RFC003-NEXT-RESEARCH-DEPENDENCY-SELECTION.md`

Current first question:

> After validated dispatch, which distinctions are required between command acceptance, execution lifecycle evidence, observed Equipment Condition, and physical-effect truth so restart/recovery cannot turn uncertainty into a stronger claim?

No implementation, retry policy, adapter assurance level, evidence bundle schema, explorer work, or Safety change is authorized.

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