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

### Resolved in RN-049

- Recipe/Product Parameter Set is not automatically RFC-002 I2 semantic configuration.
- I1 declares typed parameter meaning/domain and whether a value is machine semantic configuration or Job/invocation context.
- Machine/control tuning remains I2; ProductParameterSet is an immutable identity-bearing pre-binding of I4 Job/invocation values by default.
- A per-Job value may vary without redefining I1 only when the stable definition already declares its semantics/type/domain and consuming behavior.
- Changing I2 still changes deployed semantic identity and may require re-lowering/new artifact under the current architecture.
- ProductParameterSet selection is immutable for the activation interval and evidence-visible; no ambient mutable defaults are allowed.
- Product parameters cannot mutate or bypass Safety policy authority.
- Presentation-only recipe metadata remains outside deterministic control identity.

### Resolved in RN-050

- First Job model is one immutable JobActivationContext around exactly one top-level Procedure instance.
- Job is product/evidence context, not a second workflow/runtime engine.
- ProductParameterSet is immutable for the Job activation interval.
- Job binds existing I1/I2/I3 context and cannot silently switch machine semantic configuration.
- Recovery preserves the same JobExecution / parameter / Procedure identities and cannot re-read the latest UI/database recipe into an already-started Job.
- Job initiator identity is attribution, not cached physical authority.
- Operating mode that affects permissions is explicit decision context, not UI-only state.
- Product queue/scheduling/draft state remains outside the NCS until explicitly admitted as a Job/Operation request.

### Resolved in RN-051

- Manual/commissioning requests are upstream requests only; physical actuation still follows canonical Operation -> ActionIntent -> arbitration -> fresh Safety -> dispatch/recovery/evidence.
- CommissioningSession/operator/mode context is audit/product-authorization context, not reusable actuation authority.
- Product authorization and Safety authorization are independent required gates.
- Discrete manual Operations fit existing semantics and do not require an automated Job wrapper.
- UI/client crash does not cancel or erase an already-dispatched manual ActionExecution; normal recovery/reconciliation applies.
- Teach is split into physical positioning through normal authority and configuration capture that creates a new versioned candidate binding.
- Teach value identity depends on declared semantic role (I2/I3 versus product I4), not UI location.
- True hold-to-run Jog does not fit current one-shot ActionIntent/lifecycle semantics because continued operator presence, stop/cancel/lease, disconnect, and recovery behavior are undefined.

### Product-scope decision resolved — Option A

- First-phase RFC-008 supports discrete bounded manual motion.
- True hold-to-run Jog is deferred.
- RFC-003 / RFC-005 are not reopened for Jog semantics in this research cycle.
- Jog may reopen later only on an explicit product requirement for continued-presence/lease/stop/recovery semantics.

### Resolved in RN-052

- Alarm is a versioned product projection over authoritative semantic evidence, not a new control authority.
- Not every Safety denial, lifecycle failure, recovery ambiguity, or verifier finding automatically becomes an Alarm; AlarmPolicy decides projection.
- Alarm acknowledgement is orthogonal to source truth and cannot authorize actions, clear Safety denial, resume Procedure, or resolve recovery.
- Alarm clear requires declared semantic clear evidence; optional latch/reset affects only Alarm projection state.
- AlarmHistory is append-only derived product evidence and does not affect execution.
- Diagnostic/verifier findings remain distinct from operational alarms; offline findings may project to post-run engineering/non-conformance alarms but cannot retroactively affect completed control.
- AlarmPolicy changes create new projection identity rather than mutating historical control evidence.

### Resolved in RN-053

- Product state is partitioned into P0 presentation, P1 product orchestration, and P2 admitted control context.
- P0/P1 state remains outside deterministic NCS semantics until it crosses an explicit semantic admission boundary.
- Job queues, recipe catalogs/drafts, alarm acknowledgement/history, operator sessions, and UI state must not become hidden Runtime state.
- Once a Job/manual request is admitted, its semantic identity/context is immutable and no longer depends on mutable product database/UI values.
- Transport request IDs/timing are not semantic identities; M20 named-pipe separation is a mechanism precedent, not the semantic contract.
- HMI/product-service failure or restart does not redefine active Job/Procedure/ActionExecution state.
- Runtime/Procedure must not poll mutable product services for current recipe/mode/queue state; new information enters through declared semantic inputs/context.

### Resolved in RN-054

- One complete ProductA scenario fits the accepted model without a new execution primitive.
- ProductParameterSet selection becomes immutable Job context at semantic admission.
- Automatic work remains one top-level RFC-003 Procedure under JobExecution context.
- Crash/restart preserves the same Job/parameter/Procedure identities and still requires RFC-005 dual RecoveryReady.
- Commissioning/Teach uses bounded manual Operations through normal Safety/physical evidence, then creates a new versioned product-parameter revision rather than mutating the active Job.
- Alarm acknowledgement/clear remains downstream product projection over semantic evidence.
- Product/HMI service restart does not redefine active control state.
- A later Job may select the taught ProductParameterSet revision without changing historical Job evidence.

### Active next

- Perform RFC-008 closure assessment against promotion criteria under Option A Jog scope.
- Do not add product concepts unless a promotion criterion is genuinely unanswered.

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

RN-049 establishes ProductParameterSet as immutable pre-bound I4 Job/invocation context by default, separate from machine I2 semantic configuration.

RN-050 establishes one immutable JobActivationContext around one top-level Procedure invocation, with recovery preserving the same Job context.

RN-051 establishes the discrete manual/commissioning authority path; Option A defers true hold-to-run Jog.

RN-052 establishes Alarm as a product projection over semantic evidence, with acknowledgement/clear unable to rewrite underlying control facts.

RN-053 establishes explicit semantic admission from product orchestration into immutable control context.

RN-054 validates one complete recipe + Job + recovery + commissioning/Teach + Alarm scenario without adding another execution primitive.

The next active task is RFC-008 closure assessment.

## 11. Decision

Not decided.

Active evidence note:

- `docs/RESEARCH_NOTES/RN-048-POST-RFC007-NEXT-RESEARCH-SELECTION.md`
- `docs/RESEARCH_NOTES/RN-049-PRODUCT-PARAMETER-SET-AND-JOB-BINDING.md`
- `docs/RESEARCH_NOTES/RN-050-JOB-ACTIVATION-AND-RECOVERY-BOUNDARY.md`
- `docs/RESEARCH_NOTES/RN-051-MANUAL-COMMISSIONING-AUTHORITY-AND-JOG-FRONTIER.md`
- `docs/RESEARCH_NOTES/RN-052-ALARM-PROJECTION-AND-DIAGNOSTIC-BOUNDARY.md`
- `docs/RESEARCH_NOTES/RN-053-PRODUCT-RUNTIME-STATE-AND-ADMISSION-BOUNDARY.md`
- `docs/RESEARCH_NOTES/RN-054-COMPLETE-PRODUCTA-SCENARIO-VALIDATION.md`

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


User product-scope decision on 2026-09-21:

~~~text
Option A accepted
    discrete bounded manual motion in first phase
    true hold-to-run Jog deferred
~~~
