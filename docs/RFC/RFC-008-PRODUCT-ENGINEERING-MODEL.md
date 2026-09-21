# RFC-008 — Product Engineering Model

**Status:** Researching  
**Research ID:** R8  
**Date:** 2026-09-20  
**Implementation commitment:** None  
**Direction baseline:** docs/GANGLION_EVOLUTION_DIRECTION_BASELINE.md

## 1. Problem

A standalone equipment-control platform needs engineering and operations concepts beyond the deterministic runtime.

Adding them carelessly could weaken Ganglion's identity or duplicate JohnnyArchive.

## 2. Motivation

Real equipment development requires:

~~~text
Recipe / product parameters
Alarm definition/history
Manual mechanism control
Jog / Teach / Locations
Speed profiles
IO / Axis monitoring
Operating modes
Operator authorization context
Commissioning
~~~

Ganglion should research how these map into deterministic, safety-gated, evidence-native semantics.

## 3. JohnnyArchive as Product Inspiration

Useful lessons include Equipment Design, CheckRule, recipe overlays, Alarm Define/History, Mechanism Control, Location/Speed management, TestPlan, runtime facades, and real HAL/vendor integration experience.

This RFC does not propose copying JohnnyArchive implementation types.

## 4. Candidate Product Concepts

Parameter Set:

~~~text
Control Definition
      +
Typed / versioned Parameter Set
      ↓
Validated Activation
~~~

Alarm Projection:

~~~text
SemanticFault / SafetyDenied / RecoveryAmbiguous / EffectMismatch
      ↓
Alarm Policy
      ↓
Alarm Instance / History
~~~

Auditable Commissioning:

~~~text
Engineer command
      ↓
Manual ActionIntent
      ↓
mode / operator context
      ↓
Safety
      ↓
physical lifecycle
      ↓
evidence
~~~

## 5. Key Research Questions

- Which parameters may change without a new control artifact?
- How are parameter schemas and identities versioned?
- How are operating modes represented without leaking UI state into Runtime?
- How are operator identity/authorization recorded?
- Which manual operations must use the normal ActionIntent path?
- How are Teach operations evidenced?
- What is an alarm versus a diagnostic finding?
- How do verifier findings relate to operational alarms?
- Which product state must remain outside the deterministic NCS?

## 6. Must Preserve

Manual UI cannot bypass Safety, recipe changes cannot silently mutate semantic topology, alarms/history cannot affect execution, HMI failure cannot redefine semantics, and convenience cannot bypass recovery/evidence rules.

## 7. Non-goals

Cloning JohnnyArchive WPF, choosing a database, full MES/SECS scope, full user-management design, or certification roles.

## 8. Cross-RFC Dependencies

Requires RFC-002 and RFC-005, consumes RFC-007, and feeds RFC-009.

## 9. Promotion Criteria

Parameter Set boundaries, manual authority path, alarm projection, runtime/product separation, and one complete commissioning/recipe/alarm scenario must be clear.

## 10. Current Recommendation

Continue RFC-008 in **Convergence** mode.

RN-048 selected RFC-008 after RFC-007 closure because RFC-009 depends on it and RFC-010 lacks a concrete trigger.

First locked question:

> Which engineering/product values may vary by product/job/recipe without redefining the control artifact, and what identity/activation boundary keeps those values deterministic, auditable, and unable to silently mutate topology or Safety authority?

Reuse RFC-002 I1/I2/I3/I4 identity semantics.

## 11. Decision

Not decided.

Active evidence note:

- `docs/RESEARCH_NOTES/RN-048-POST-RFC007-NEXT-RESEARCH-SELECTION.md`

No Product API, recipe service, database, UI, authorization system, or runtime mutation mechanism is authorized.

## Cross-domain research hooks

Explicitly research:

- IDEA-010 — Typestate/protocol-state enforcement
- IDEA-011 — Capability-based authority for manual actions
- IDEA-021 — MBSE / digital-thread traceability
- IDEA-022 — Graceful degradation / degraded operating modes
- IDEA-023 — Fault containment / common-cause independence

Product usability must not silently weaken semantic or authority boundaries.

## Type-system and trusted-boundary research hooks

Explicitly research:

- IDEA-027 — single-owner/one-shot authority for manual commands
- IDEA-028 — prevent engineering tooling from bypassing trusted actuation boundaries
- IDEA-029 — marker/capability constraints for client operations
- IDEA-032 — explicit product behavior after fatal host failure

Manual and commissioning paths are strong candidates for authority-safe APIs.

## Job-throughput research hooks

Explicitly research:

- IDEA-050 — Job-level throughput / physical dwell
- IDEA-051 — maintainability / single-language cost
- IDEA-055 — intra-Job critical-path optimization
- IDEA-056 — inter-Job pipelining
- IDEA-057 — resource-aware scheduling / utilization
- IDEA-058 — cycle estimation / optimization guidance

A future engineering surface should help engineers optimize the machine critical path, not merely display Runtime benchmark metrics.
