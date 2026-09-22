# RN-008 — WHY(ActionIntent) Completeness and Evidence Frontier

**Status:** Concluded — completeness is query- and scope-relative; evidence frontiers must remain explicit  
**Research parent:** RFC-001 — Causal Execution Model  
**Date:** 2026-09-21  
**Implementation commitment:** None

---

## 1. Research Question

RN-005 separated execution provenance from actual causality.
RN-006 selected query-semantic parity rather than exact storage parity.
RN-007 established the minimum typed vocabulary and identity discipline.

RN-008 asks:

> What does a complete WHY(ActionIntent) answer mean when Ganglion has multiple evidence surfaces, retention boundaries, and trust boundaries?

The goal is to avoid two errors:

~~~text
too weak:
    any backward slice is called complete

too strong:
    complete means proving the entire physical world's causal history
~~~

---

## 2. Core Decision

Completeness is relative to an explicit query contract and evidence scope.

A result can be complete for Runtime provenance while intentionally not claiming:

- pre-admission physical truth;
- vendor truthfulness;
- operator intent;
- actual causality;
- facts outside retention;
- facts not represented by the selected evidence surface.

Therefore a bare Complete label is insufficient.

Conceptually:

~~~text
Complete(
    Query = WHY(ActionIntent),
    Scope = declared provenance scope
)
~~~

The exact API/type is out of scope.

---

## 3. Provenance Scopes

### S0 — Runtime provenance

Question:

> Why did Runtime produce the source spike that projected ActionIntent I?

Required path:

~~~text
ActionIntent
→ SourceSpike
→ retained Runtime contributors
→ Runtime external/root spike(s)
~~~

A Runtime external spike with no Runtime predecessor is a valid S0 root.

It means root of Runtime provenance, not physical root cause.

### S1 — Semantic ingress

Question:

> Which admitted SemanticInput occurrence(s) entered Runtime and led to ActionIntent I?

Required path:

~~~text
SemanticInput occurrence
→ admitted-as
Runtime root Spike
→ Runtime provenance
→ ActionIntent
~~~

S1 is stronger than S0.

Current live admission flow can observe SemanticInput → allocated Spike because RuntimeInputGateway returns the Spike.

Immutable log v1 does not directly preserve that occurrence identity relation.

### S2 — Observation evidence

Question:

> Which external hardware/vendor observation evidence produced the admitted SemanticInput?

Conceptual path:

~~~text
Hardware/vendor observation evidence
→ SemanticInput
→ Runtime provenance
→ ActionIntent
~~~

S2 crosses the adapter/evidence boundary.

Completeness depends on the actual adapter evidence and retained identity links.

It still does not prove that the physical world was truthful.

### S3 — Physical truth / actual cause

Question:

> What actually caused the physical condition that ultimately led to this action?

This is outside the base RFC-001 provenance guarantee.

It may require RFC-005 physical-effect semantics, stronger evidence authority, domain assumptions, and counterfactual actual-cause semantics.

---

## 4. Canonical Product Scope

For the first product-level positive query:

~~~text
WHY(ActionIntent)
~~~

RN-008 selects:

> S1 Semantic ingress as the target semantic completeness scope.

Reason:

- S0 is useful for Runtime debugging but stops inside the execution engine.
- Ganglion is an equipment-control platform; product explanation should normally reach the admitted semantic input boundary.
- S1 does not overclaim physical truth.
- S1 is vendor-independent.
- S2 can later extend the explanation when adapter evidence matures.

Therefore:

~~~text
S0 = valid Runtime-only explanation
S1 = target complete WHY(ActionIntent) provenance
S2 = stronger optional observation-evidence extension
S3 = separate physical/actual-cause research
~~~

This is a research conclusion, not an implementation requirement.

---

## 5. Result States

For a declared query and scope:

### Complete

All required typed provenance links are present to a valid root for that scope.

### Partial

Some justified provenance is present, but traversal stops before the required root.

The answer must expose the evidence frontier.

### Unavailable

The evidence surface cannot establish the query subject or the first required relation.

### Invalid / Contradictory

Evidence fails integrity, identity, ordering, or consistency constraints.

These names are research vocabulary only.

---

## 6. Evidence Frontiers

A Partial result must terminate explicitly.

### RuntimeRoot

A valid external/root spike with no predecessor inside Runtime.

Valid terminal for S0.

### RetentionBoundary

Older required provenance is outside the retained evidence.

Meaning:

> history unavailable beyond this point

not:

> no earlier provenance existed.

### SchemaBoundary

The selected evidence format never recorded the required link.

Current example:

~~~text
ExecutionLogSchemaVersion 1
does not directly record
SemanticInput occurrence → allocated external Spike.Sequence
~~~

### TrustBoundary

Ganglion records an external observation but cannot prove underlying physical truth beyond the declared adapter/assurance boundary.

### AmbiguousIdentityBoundary

Evidence exists but cannot uniquely identify one predecessor/relation.

Current candidate:

~~~text
Outcome → FeedbackInput
when only shared CorrelationSequence remains
~~~

### IntegrityBoundary

Evidence is inconsistent or invalid.

This produces Invalid/Contradictory, not Partial.

---

## 7. Typed Root Semantics

The word root must remain scoped.

~~~text
RuntimeRoot
    no predecessor inside Runtime provenance

SemanticIngressRoot
    admitted SemanticInput occurrence

ObservationEvidenceRoot
    external observation/frame/snapshot evidence

PhysicalRootCause
    not defined by base RFC-001
~~~

A RuntimeRoot must never be presented as a physical root cause.

---

## 8. Complete S1 WHY(ActionIntent)

For target scope S1, a complete positive answer requires at minimum:

1. the ActionIntent identity is established;
2. its SourceSpikeSequence is established;
3. direct retained-contributor relations are available recursively;
4. every relevant Runtime root spike is identified;
5. every such Runtime root is linked to its admitted SemanticInput occurrence;
6. intentional retention/trust limitations outside S1 are declared rather than hidden;
7. no integrity/identity contradiction exists.

It does not require:

- proving necessity of every contributor;
- WHY-NOT reasoning;
- Safety authorization history;
- physical truth;
- counterfactual actual causality.

Those belong to different queries/layers.

---

## 9. Multiple Roots Are Normal

A complete explanation may have several ingress roots.

Example:

~~~text
WHY MoveAxis?

ActionIntent
← Move source spike
← contributors:
    WaferStable
    ClampClosed
    VacuumEstablished
    AxisReady
← multiple admitted SemanticInput roots
~~~

Completeness does not require selecting one privileged cause.

The scalar CauseSequence must not be used to invent such a privilege.

---

## 10. Completeness Is Not Minimality or Actual Causality

A complete execution-provenance slice can contain contributors that are not counterfactually necessary.

Therefore:

~~~text
complete provenance
≠ minimal causal explanation
≠ actual cause set
~~~

A future question such as:

> Which subset was necessary or sufficient?

belongs to actual-causality/counterfactual research.

---

## 11. WHY Requested Is Not WHY Permitted

WHY(ActionIntent) answers:

> Why did the semantic control model request this action?

It does not answer:

> Why was it allowed?

Those should remain composable but distinct:

~~~text
WhyRequested
WhySelected
WhyPermitted
WhatExecution
WhatOutcomeIsKnown
~~~

This preserves the Runtime / arbitration / Safety / execution authority boundaries.

---

## 12. Current Evidence-Surface Implications

### Live Runtime/session

Strongest current surface.

Can plausibly answer S0 and may answer S1 when admission pairing remains available in live operation context.

Historical retention of all SemanticInput occurrence pairings is not currently a formal contract.

### Runtime snapshot

Strong for S0 because Runtime provenance is preserved.

It does not independently establish S1 when SemanticInput occurrence linkage is absent.

### Recovery checkpoint

Designed for restart/reconciliation, not as a complete historical explanation archive.

Its completeness must be judged only for queries whose evidence it retains.

### Immutable execution log v1

Strong for cross-boundary control facts.

For WHY(ActionIntent), it preserves ActionIntent → SourceSpike and scalar primary cause references, but not:

- full multi-input Runtime contributors;
- direct SemanticInput occurrence → root Spike relation.

Therefore current immutable log v1 is potentially:

~~~text
Partial(S1)
~~~

not equivalent to Complete(S1).

---

## 13. Historical Explanation Rule

Offline explanation must never silently upgrade a narrower scope into a broader claim.

Conceptual example:

~~~text
WHY(ActionIntent MoveAxis)
Requested scope: S1 SemanticIngress

Known:
  MoveAxis projected-from Move spike
  retained Runtime provenance ...

Frontier:
  SchemaBoundary at Runtime root spike
  SemanticInput occurrence linkage unavailable

Result:
  Partial(S1)
~~~

This is more honest than converting an incomplete frozen log into an unqualified causal statement.

---

## 14. Bounded Retention

RFC-001 requires bounded retention.

Therefore completeness cannot mean keep all evidence forever.

A future evidence profile may declare:

~~~text
supported query scope
retention interval
known evidence frontiers
~~~

Conceptual example:

~~~text
Complete(S1) guaranteed for ActionIntents in retained interval [T0, T1].
Earlier provenance terminates at RetentionBoundary.
~~~

No retention policy is selected here.

---

## 15. Conclusion

**Hypothesis result: SUPPORTED.**

For RFC-001:

> Complete WHY(ActionIntent) means complete for a declared provenance scope, not complete knowledge of physical reality.

The first product-level target is:

~~~text
WHY(ActionIntent)
Scope = S1 SemanticIngress
~~~

A Runtime-only explanation ending at external root spikes can be Complete(S0) while remaining Partial(S1).

Evidence gaps must terminate at explicit frontiers, never guessed edges.

This provides a stable semantic target without selecting storage, API, log schema, retention implementation, or UI.

No implementation or schema change is authorized.

---

## 16. Next RFC-001 Decision

With provenance meaning, evidence parity, identity scope, vocabulary, and completeness bounded, the first semantic research phase can now ask:

> Is the base execution-provenance model sufficiently defined to conclude RFC-001 at research level, while deferring WHY-NOT, actual causality, and physical-effect truth to their owning research layers?

If yes, further semantic expansion should stop.

---

## 17. Reopening Conditions

Reopen RN-008 if:

- product requirements demand a canonical scope other than S1;
- SemanticInput occurrence identity/evidence changes materially;
- retention requirements make S1 systematically impossible or unaffordable;
- RFC-005 changes the observation/effect trust boundary;
- actual causality is intentionally promoted into the base WHY contract.

Do not reopen merely because a richer log or UI becomes available.
