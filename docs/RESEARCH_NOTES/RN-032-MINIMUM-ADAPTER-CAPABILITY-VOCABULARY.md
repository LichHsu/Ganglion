# RN-032 — Minimal Adapter Capability Vocabulary for Recovery and Effect Claims

**Status:** Concluded — adapter guarantees are independent semantic capabilities, not ordinal assurance levels  
**Research parent:** RFC-005 — Physical Effect / Recovery Model  
**Date:** 2026-09-21  
**Implementation commitment:** None

---

## 1. Research Question

> What minimum adapter capability declarations are required to state which recovery/effect guarantees a deployment can actually claim, without inventing ordinal assurance levels?

Capabilities are derived only from RN-028 through RN-031.

---

## 2. Reject Ordinal Assurance Levels

Do not define:

~~~text
Level 1 / Level 2 / Level 3
Bronze / Silver / Gold
basic / advanced / certified
~~~

because the required guarantees are independent dimensions.

An adapter may support:

~~~text
authoritative level snapshots
but not per-command effect evidence
~~~

or:

~~~text
restart-safe execution identity
but no meaningful Started notification
~~~

Neither capability set is a simple greater/lesser assurance ordering.

---

## 3. C1 — RestartSafeDispatch

Semantic claim:

> repeated post-crash replay of the same deterministic ActionIntentId cannot create a second external execution when restart-safe dispatch is claimed.

Requires the external boundary equivalent of:

~~~text
durable ActionIntentId lookup
+ create-once mapping
+ Existing/Created resolution
~~~

This is the semantic capability behind current M13 `DispatchOrRecover`.

Mechanism names such as `SupportsIdempotencyKey` are implementation-oriented; the capability claim should describe the guarantee.

---

## 4. C2 — ExecutionReconciliation

Semantic claim:

> a previously known ActionExecution can be queried after restart with an explicit knowledge result.

Required result classes remain:

~~~text
Confirmed
Missing
Ambiguous
~~~

and any returned lifecycle evidence remains E1.

This capability does not imply:

~~~text
effect confirmation
current Equipment state
~~~

---

## 5. C3 — AuthoritativeObservationEpoch

Semantic claim:

> after connection/restart, the adapter can establish a complete current observation epoch for reconciled level inputs and maintain ordered observation continuity for that epoch.

This subsumes the semantic purpose of:

~~~text
authoritative snapshot
connection generation
monotonic/global frame sequence
gap detection
~~~

as one externally meaningful capability.

Do not expose low-level sequencing mechanisms as separate assurance ranks unless a later deployment requirement needs them independently.

C3 is the capability needed for RN-031 `ObservationReady`.

---

## 6. C4 — LifecycleEvidence

Semantic claim:

> the adapter can report one or more defined E1 lifecycle evidence kinds for an ActionExecution.

This is parameterized by supported evidence kinds rather than split into a hierarchy:

~~~text
Accepted?
Started?
Completed?
Failed?
Cancelled?
~~~

M12 permits omitted intermediate statuses, so absence of `Accepted` or `Started` support does not reduce the adapter to a lower ordinal level.

A deployment requirement may explicitly require one evidence kind.

---

## 7. C5 — ExecutionBoundEffectEvidence

Semantic claim:

> the adapter/evidence source can emit A2 effect evidence explicitly associated with one ActionExecution under a declared authority.

Requires:

~~~text
stable execution/effect association
named effect subject
evidence provenance/quality/time
~~~

This may be implemented through:

~~~text
device-native execution identity
direct ActionExecution identity
or another unambiguous crosswalk
~~~

but the mechanism is not itself the semantic capability.

C5 is required for per-command effect confirmation.

---

## 8. C6 — RecoverableExecutionBoundEffectEvidence

Semantic claim:

> C5 effect evidence can be recovered/reconciled after restart without guessing or relying only on temporal proximity.

C5 does not imply C6.

An adapter may provide execution-bound effect evidence live but be unable to query it after a crash.

If post-restart continuation requires per-command effect confirmation, C6 is required.

---

## 9. Capabilities Deliberately Not Added

Do not add first-layer capabilities for:

~~~text
SupportsCommandAcceptanceEvidence
SupportsExecutionStartEvidence
SupportsCompletionEvidence
~~~

as separate boolean assurance levels.

These are represented by C4 supported lifecycle evidence kinds.

Do not add:

~~~text
SupportsDeviceExecutionIdentity
~~~

as a semantic claim by itself.

Device execution identity is one mechanism that may support C1/C2/C5/C6.

Do not add:

~~~text
SupportsPhysicalTruth
~~~

because E3 authority must remain claim-specific and concrete; a generic boolean would overstate what an adapter can prove.

---

## 10. Requirement-to-Capability Mapping

~~~text
restart-safe no-duplicate dispatch
    -> C1 RestartSafeDispatch

recover pending execution after restart
    -> C2 ExecutionReconciliation

re-establish level Conditions after restart
    -> C3 AuthoritativeObservationEpoch

require Started/Completed/etc. lifecycle fact
    -> C4 LifecycleEvidence with required kind

require this execution produced/owns effect evidence
    -> C5 ExecutionBoundEffectEvidence

require same per-execution effect claim after crash
    -> C6 RecoverableExecutionBoundEffectEvidence
~~~

---

## 11. Action-Class Examples

### Discrete set-state

~~~text
Clamp.Close
~~~

A state-based deployment may require:

~~~text
C1 + C2 + C3
~~~

without C5/C6.

A per-command confirmation requirement additionally needs C5 and, if recovery must preserve it, C6.

### Motion

~~~text
MoveTo(Process)
~~~

May use:

~~~text
C4 Started/Completed
+ C3 current position/settled observation
~~~

and only needs C5/C6 when position/effect evidence must be attributed to the exact execution.

### Long-running process

May require C3 for current process measurements and C4 terminal lifecycle evidence.

History-dependent per-execution process evidence may require C5/C6.

---

## 12. Unsupported Capability Behavior

Capabilities are requirements, not optimistic hints.

If a deployment/Operation requires a capability the selected adapter cannot provide:

~~~text
deployment/activation must not claim the guarantee
~~~

and a recovery path must not silently degrade to:

~~~text
temporal proximity
CorrelationSequence guessing
blind retry
assume Completed means effect
assume Missing means no effect
~~~

Future design may reject deployment statically or fail closed operationally depending on when the mismatch is discoverable.

RN-032 does not choose the enforcement surface.

---

## 13. Relationship to RFC-007

RFC-007 may later package:

~~~text
which capabilities were required
which adapter declared/provided them
which evidence demonstrated the corresponding claims
~~~

but RFC-007 should not invent stronger capability semantics.

RN-032 therefore supplies an upstream semantic inventory to Evidence/Assurance research.

---

## 14. Conclusion

**Hypothesis result: INDEPENDENT CAPABILITY SET SUPPORTED; ASSURANCE LEVELS REJECTED.**

First capability vocabulary:

~~~text
C1 RestartSafeDispatch
C2 ExecutionReconciliation
C3 AuthoritativeObservationEpoch
C4 LifecycleEvidence(kinds)
C5 ExecutionBoundEffectEvidence
C6 RecoverableExecutionBoundEffectEvidence
~~~

These describe explicit technical guarantees rather than vendor prestige or certification-like scores.

No capability enum/API, manifest schema, adapter interface, deployment validation, evidence bundle, or certification profile is authorized.

---

## 15. Next RFC-005 Research Question

> Are RN-028 through RN-032 sufficient to close the first RFC-005 Physical Effect / Recovery research direction against its promotion criteria, or does one decision-bearing semantic gap remain?

Do not expand capability vocabulary during closure unless a promotion criterion cannot be answered.

---

## 16. Reopening Conditions

Reopen RN-032 if a concrete adapter requires a semantically independent guarantee not expressible by C1-C6, if two capabilities prove inseparable across all supported integrations, or if a deployment requirement needs a generic E3 authority declaration that can be stated without overclaim.