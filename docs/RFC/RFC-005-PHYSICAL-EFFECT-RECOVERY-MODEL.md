# RFC-005 — Physical Effect and Recovery Model

**Status:** Proposed  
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

- Which lifecycle stages are universal?
- What evidence is authoritative for each stage?
- How is effect identity tied to command parameters?
- Can one effect satisfy multiple commands?
- How are partial effects represented?
- How are long-running actions reconciled?
- How are manual interventions represented?
- When is an authoritative device snapshot sufficient?
- How does logical time apply to recovered external evidence?
- What must remain explicitly unknowable?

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

Deepen M13 semantics instead of importing generic workflow retry semantics.

## 12. Decision

Not decided.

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

## Rust-inspired research hooks

Explicitly research:

- IDEA-027 — move/consume semantics for one-shot physical authority
- IDEA-028 — explicit unsafe boundary around hardware/FFI/actuation
- IDEA-029 — marker capabilities for dispatch/recovery-safe values
- IDEA-030 — exhaustive outcome/state modeling
- IDEA-031 — minimal runtime/allocation discipline
- IDEA-032 — fatal-failure/panic policy
- IDEA-035 — optional Rust implementation at hardware/real-time edges

A particularly important experiment is whether an AuthorizedAction/ActuationCapability can be structurally single-consumption even when the reference implementation remains C#.
