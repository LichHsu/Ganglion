# RN-060 — Stable Cross-View Semantic and Evidence Reference Contract

**Status:** Concluded — Twin cross-view links use typed, scope-aware semantic/evidence references; one universal global EntityId is rejected  
**Research parent:** RFC-009 — Studio / Causal Twin Model  
**Date:** 2026-09-21  
**Implementation commitment:** None

---

## 1. Research Question

> What stable reference contract lets topology, timeline, WHY/WHY-NOT, source provenance, Job/Alarm, and RFC-005 effect evidence point to the same subjects across live/historical views without inventing UI-only identity or collapsing distinct identity scopes?

---

## 2. Reject One Universal Global EntityId

Ganglion already has multiple intentional identity scopes:

~~~text
Equipment semantic definition identity
Neuron / generated execution identity
ActionIntentId
SafetyDecisionId
ActionExecutionId
JobExecution / ProcedureInstance / OperationInvocation
AlarmInstance
execution-log/evidence sequence
Run Evidence Core / outer run scope
~~~

These are not interchangeable.

Therefore RFC-009 rejects:

~~~text
EntityId = one global string for everything
~~~

as the semantic model.

A UI may use local rendering keys internally, but they have no semantic authority.

---

## 3. R1 — Definition Subject Reference

Use for stable semantic definitions such as:

~~~text
EquipmentRole
Observation
Condition
Operation
Procedure/Contract definition
ProductParameter declaration
AlarmDefinition
~~~

Conceptually:

~~~text
DefinitionSubjectRef
    semantic-definition context identity
    subject kind
    stable canonical subject identity
~~~

The context identity is the accepted RFC-002/RFC-003 semantic definition/configuration domain, not a UI project path.

---

## 4. R2 — Run Occurrence Reference

Use for run-scoped occurrences such as:

~~~text
JobExecution
ProcedureInstance
OperationInvocation
ActionIntent
SafetyDecision
ActionExecution
Condition occurrence
AlarmInstance
effect evidence occurrence
verification/diagnostic finding tied to one run
~~~

Conceptually:

~~~text
RunOccurrenceRef
    outer run/evidence scope
    occurrence kind
    occurrence identity
~~~

The outer scope is required because deterministic semantic identities may intentionally repeat under replay/recovery or across independent runs.

Do not assume any one existing occurrence ID is globally unique forever.

---

## 5. Live Versus Frozen Run Scope

For frozen historical evidence:

~~~text
outer scope
    -> Run Evidence Core identity
~~~

is the preferred durable scope.

For a live run before a final Run Evidence Core exists:

~~~text
outer scope
    -> live projection/session evidence scope
~~~

may be used as a temporary observational scope.

RFC-009 does not require adding a random SessionId to Runtime semantics.

On freeze/export, durable historical references bind the resulting evidence/run scope explicitly.

---

## 6. R3 — Evidence Object / Record Reference

Use when a view must point to exact evidence rather than only the semantic occurrence.

Conceptually:

~~~text
EvidenceRef
    Run Evidence Core / evidence-object identity
    evidence object role/content identity
    record/occurrence locator within that object
~~~

Examples:

~~~text
ExecutionLog record sequence
recovery reconciliation evidence item
authoritative snapshot/frame evidence
RFC-005 execution-bound effect record
RFC-007 Assessment finding
~~~

An EvidenceRef answers:

> where is the retained evidence for this displayed claim?

not:

> what semantic thing is this?

The latter remains R1/R2.

---

## 7. R4 — Source Provenance Reference

Source navigation must bind the exact deployed provenance projection.

Conceptually:

~~~text
SourceProvenanceRef
    exact artifact/source-provenance content identity
    semantic/generated subject reference
    source-map/provenance entry locator
~~~

Display fields may include:

~~~text
source path
symbol
span
human label
~~~

but path/span alone are not semantic identity.

This preserves RN-017's split between canonical Equipment semantics and source provenance metadata.

---

## 8. Typed Relations Connect References

Cross-view graph edges use accepted typed semantics rather than generic UI links.

Examples:

~~~text
contains
requires
targets
composes

admitted-from
retained-contributor-of
projected-as
authorized-by / denied-by
dispatched-as
reported-for
encoded-as

satisfies-obligation
effect-evidence-for
~~~

Do not render every relation semantically as:

~~~text
caused
~~~

because RFC-001/RFC-005 explicitly reserve stronger causality claims.

---

## 9. Topology View

Topology primarily uses R1 DefinitionSubjectRef.

Example:

~~~text
TransferCell
    contains TransferAxis
    contains Clamp

Transfer
    targets TransferAxis
~~~

Selecting a definition may query run occurrences R2 associated with it at the current SemanticProjectionBoundary.

---

## 10. Timeline View

Timeline uses R2 occurrences plus R3 evidence references.

Example:

~~~text
OperationInvocation O1
-> ActionIntent I1
-> SafetyDecision S1
-> ActionExecution E1
-> Condition occurrence C1
~~~

Each timeline item can navigate to exact retained evidence without using timeline row number as semantic identity.

---

## 11. WHY / WHY-NOT View

WHY/WHY-NOT query subject is an R2 occurrence or an R1 definition plus explicit expected occurrence/boundary, following RFC-001/RFC-006 semantics.

Returned edges carry typed provenance/blocker relations and explicit evidence frontiers.

UI node IDs are only rendering details.

---

## 12. Source View

Selecting an R1/R2 subject may resolve through canonical semantic/generated projections to R4 source provenance.

Historical source navigation must use the exact artifact/source provenance bound to that run.

Do not open the current workspace file and assume it corresponds to historical execution.

---

## 13. Effect / Physical View

RFC-005 distinctions remain explicit.

Example:

~~~text
ActionExecution E1          R2
Condition ClampClosed       R1
Effect evidence X1          R2/R3

X1 effect-evidence-for E1
X1 subject = ClampClosed
~~~

A current shared Condition state may have no exclusive ActionExecution owner.

The reference contract must allow that rather than forcing one fake parent edge.

---

## 14. Job / Alarm View

JobExecution and AlarmInstance are R2 occurrences.

ProductParameterSet / AlarmDefinition are stable definition/configuration references.

AlarmInstance links to:

~~~text
AlarmDefinition
source semantic evidence
ack/reset evidence
clear evidence
~~~

without becoming the source semantic fact.

---

## 15. Frontier Reference

When evidence is missing/unavailable, a view may display a `FrontierRef` conceptually identifying:

~~~text
query/scope
frontier kind/reason
last known semantic/evidence subject
required missing role/evidence class when known
~~~

A frontier is not a fake occurrence/entity.

It is a boundary on what the evidence supports.

---

## 16. Display Identity Is Separate

UI may assign:

~~~text
tree node key
React/component key
graph renderer node number
row index
tab ID
~~~

for local implementation convenience.

Those IDs must never be persisted/exported as Ganglion semantic references unless explicitly mapped to R1-R4 content.

---

## 17. Transport Independence

R1-R4 are semantic reference responsibilities, not wire-format requirements.

They may later be serialized over:

~~~text
named pipe
shared memory
local RPC
offline files
other approved transports
~~~

without changing identity meaning.

---

## 18. Conclusion

**Hypothesis result: TYPED SCOPE-AWARE CROSS-VIEW REFERENCES SUPPORTED.**

First reference classes:

~~~text
R1 DefinitionSubjectRef
R2 RunOccurrenceRef
R3 EvidenceRef
R4 SourceProvenanceRef
+ explicit FrontierRef
~~~

Cross-view links use accepted typed relations.

One global `EntityId`, UI row/node IDs, source paths, and transport request IDs are rejected as semantic identity.

No DTO schema, URI syntax, database key, RPC contract, graph format, or UI implementation is authorized.

---

## 19. Next RFC-009 Research Question

> Are RN-057 through RN-060 sufficient to close RFC-009 against client authority, self-describing metadata, runtime-independent UI contracts, and stable causal/source/effect data-contract promotion criteria?

Do not select a UI framework during closure.

---

## 20. Reopening Conditions

Reopen RN-060 if a representative cross-view navigation cannot preserve identity with R1-R4, if a run-scoped identity cannot be durably scoped without changing Runtime semantics, or if a required source/effect relation cannot be represented without introducing a genuinely new reference class.