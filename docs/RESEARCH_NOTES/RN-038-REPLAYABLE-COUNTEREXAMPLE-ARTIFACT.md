# RN-038 — Replayable Counterexample Artifact and Minimal Reduction Policy

**Status:** Concluded — counterexamples replay from exact context + initial state + ordered external-choice journal; no semantic reducer is required in the first explorer  
**Research parent:** RFC-004 — Deterministic Model Explorer  
**Date:** 2026-09-21  
**Implementation commitment:** None

---

## 1. Research Question

> What minimum replay artifact must accompany a counterexample so it can reproduce the violation without rerunning search, and what deterministic reduction is safe before replay equivalence has been established?

---

## 2. Replay Must Not Depend on Search Internals

A counterexample is a selected execution witness, not a snapshot of the search engine.

Do not require:

~~~text
frontier queue
visited-state table
hash buckets
parent graph
search statistics
discarded branches
~~~

to replay the violation.

---

## 3. Minimum Counterexample Context

A replay artifact must bind the exact immutable context required to interpret the witness:

~~~text
artifact / Network identity
canonical Equipment / semantic configuration identity when applicable
property / Contract identity
explorer semantic version
external/fault/physical model identity
domain identity / declared bounds
initial-state identity
~~~

If replay starts from a checkpoint/recovery state rather than a clean initial state, the exact initial checkpoint/model state must be bound.

---

## 4. Ordered External-Choice Journal

The witness contains the exact ordered sequence of externally chosen semantic operations.

Conceptually:

~~~text
InjectSemanticInput
AdvanceToBoundary
SelectSafetyContext
InjectFault
ModelDispatchResolution
ModelActionOutcome
ModelEquipmentObservation
ModelReconciliationResult
ModelExternalIntervention
~~~

Only operation kinds actually supported by the selected exploration model appear.

The journal records logical times/semantic boundaries and canonical parameter values required for deterministic replay.

---

## 5. Internal Runtime Work Is Recomputed

The witness does not record every internal Runtime event as an input script.

Replay feeds the external-choice journal back through the same deterministic semantic engine/model.

Internal:

~~~text
microsteps
generated spikes
scheduled events
ActionIntent projection
contract-monitor transitions
~~~

are reproduced, not prescribed as external facts.

This avoids making the counterexample dependent on one internal trace serialization.

---

## 6. Expected Replay Result

The artifact binds the expected selected finding:

~~~text
Property/Contract identity
violation kind
semantic violation boundary
optional normalized final/violation state identity
~~~

Replay succeeds only if the same semantic property violation is reproduced under the same context.

Exact presentation text, search node number, or queue ordinal is not normative.

---

## 7. Replay Uses No Physical Authority

Counterexample replay runs against:

~~~text
ReferenceRuntime / deterministic control semantics
+ virtual/explorer external model
~~~

and never dispatches to a real vendor/device.

Explorer/replay output has no Safety or physical authority.

This preserves RFC-004's Safety boundary and M19-style analysis separation.

---

## 8. Production Runtime Need Not Change

Existing Ganglion already provides:

~~~text
snapshot / restore
deterministic sequence identity
simulation operation journal/replay
virtual vendor/reference boundaries
~~~

The first explorer can therefore consume/instantiate existing deterministic semantics offline.

RFC-004 does not require the production Runtime to know that exploration exists.

Future explorer-specific state adapters may be needed, but no explorer callback belongs in ordinary production execution.

---

## 9. First Reduction Policy

Do not introduce an automatic semantic deletion/minimization algorithm in the first explorer.

RN-037 already guarantees the selected witness has minimum external decision depth under the normative traversal order.

First-version reduction is limited to canonical normalization that does not remove semantic choices.

Examples:

~~~text
canonical ordering/encoding
omit search-only metadata
collapse representation-only no-ops if replay semantics prove they are no-ops
~~~

Do not delete/reorder external semantic operations merely because the violation still looks plausible.

---

## 10. Future Optional Reducer

A later reducer may attempt operation deletion or simplification only by deterministic replay validation.

Conceptual rule:

~~~text
propose candidate simplification in canonical order
-> replay from exact initial context
-> accept only if the same target property violation is reproduced
~~~

Reducer output must never replace the original witness unless replay equivalence is demonstrated.

This is optional later work, not required for the first semantic direction.

---

## 11. Recovery / Physical Witnesses

For RFC-005 scenarios the journal must preserve the externally selected evidence facts, for example:

~~~text
DispatchOrRecover -> Existing
Reconcile -> Ambiguous
authoritative snapshot values/quality
execution-bound effect evidence
manual/external intervention
~~~

Replay reproduces the modeled evidence semantics; it does not claim the modeled physical scenario occurred on a real machine.

---

## 12. Deterministic Artifact Identity

A future counterexample artifact should have deterministic content identity over its canonical semantic content.

Exact container/serialization/hash format is not selected.

Wall-clock timestamps, file paths, machine names, random GUIDs, and search runtime duration must not participate in semantic witness identity.

---

## 13. Conclusion

**Hypothesis result: EXTERNAL-CHOICE JOURNAL REPLAY SUPPORTED; AUTOMATIC MINIMIZER DEFERRED.**

Minimum replay content:

~~~text
exact ExplorationContext
+ exact initial semantic state
+ ordered external-choice journal
+ expected property violation identity
~~~

Search internals are excluded.

Existing deterministic Runtime/simulation semantics are sufficient as the replay execution authority; production Runtime remains explorer-blind.

No counterexample file format, serializer, reducer implementation, explorer callback, Runtime change, or vendor integration is authorized.

---

## 14. Next RFC-004 Research Question

> Is RFC-004 semantically ready for closure, or is promotion still blocked by its explicit requirement to demonstrate at least one useful ordering/timing bug discovery with a bounded explorer prototype?

Closure assessment should separate semantic completeness from empirical prototype evidence.

---

## 15. Reopening Conditions

Reopen RN-038 if a counterexample cannot replay without search-internal state, if deterministic replay of modeled external choices is insufficient for a required property, or if representative witnesses are unusably large despite shortest decision-depth selection.