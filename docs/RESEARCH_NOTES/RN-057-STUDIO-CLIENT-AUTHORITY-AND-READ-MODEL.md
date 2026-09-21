# RN-057 — Studio / Causal Twin Client Authority and Read-Model Boundary

**Status:** Concluded — observation, analysis, authoring, and control are separate authority surfaces; Causal Twin is read-only by default  
**Research parent:** RFC-009 — Studio / Causal Twin Model  
**Date:** 2026-09-21  
**Implementation commitment:** None

---

## 1. Research Question

> What client authority classes and data contracts let Studio/Causal Twin clients inspect live or historical semantic state, causality, source provenance, evidence frontiers, and product context without gaining accidental control authority or coupling UI availability to execution?

---

## 2. M20 Process-Boundary Precedent

M20 already establishes:

~~~text
LocalHost
    sole owner of Runtime / Safety / Hardware / checkpoint / log state

LocalControl client
    explicit request/response boundary

future UI
    must not depend on LocalHost internals
~~~

RFC-009 keeps that ownership rule and adds richer read/analysis projections.

---

## 3. Authority Is Surface-Specific, Not Application-Specific

Reject:

~~~text
Studio application = trusted
therefore every Studio feature may read/write/control
~~~

Accepted:

~~~text
one application process
may consume multiple explicit authority surfaces
~~~

Each surface has independent semantics and permissions.

---

## 4. O1 — Observer Surface

Purpose:

~~~text
live health/state/timeline
Equipment topology
current controller-known Conditions
Job/ProductParameterSet context
Alarm projections
execution/evidence summaries
~~~

Authority:

~~~text
read-only
~~~

O1 cannot:

~~~text
submit Job
invoke Operation
acknowledge as control authority
change recipe/configuration
modify Safety context
dispatch action
resolve recovery
~~~

UI/twin crash/restart has no control consequence.

---

## 5. O2 — Diagnostic / Analysis Surface

Purpose:

~~~text
WHY
WHY-NOT
FirstDivergence
offline Contract verification
Run Evidence Core inspection
historical replay / explorer findings
~~~

Authority:

~~~text
derived analysis only
~~~

O2 consumes frozen/live-copied evidence and accepted semantic identities.

It cannot mutate the production session merely because an analysis result exists.

---

## 6. O3 — Engineering Authoring Surface

Purpose:

~~~text
edit Equipment/control source
edit ProductParameterSet drafts
edit AlarmPolicy drafts
inspect compilation/deployment artifacts
prepare commissioning changes
~~~

Authority:

~~~text
offline/draft artifact creation
~~~

Editing a draft does not activate it.

Activation/deployment remains a separate explicit boundary.

---

## 7. O4 — Product / Commissioning Control Surface

Purpose:

~~~text
admit Job request
request bounded manual Operation
submit explicit mode/product authorization context
acknowledge/reset Alarm projection where allowed
request other accepted product actions
~~~

Authority:

~~~text
command-capable upstream request surface
~~~

O4 still cannot bypass:

~~~text
semantic admission
ActionIntent
arbitration
fresh Safety
recovery/effect evidence
~~~

RFC-008 remains authoritative for product/manual control semantics.

---

## 8. Same UI May Use O1 + O4, But Contracts Stay Separate

A commissioning console may show live state and provide command buttons.

That does not justify one ambiguous API such as:

~~~text
StudioSession.DoAnything(...)
~~~

Instead:

~~~text
read model facade
    O1

control request facade
    O4
~~~

remain independently versioned/auditable.

This reduces accidental control authority in purely observational clients.

---

## 9. First Self-Describing Read Model

A read model must expose canonical semantic subjects rather than requiring clients to reverse-engineer generated Runtime topology.

Minimum conceptual sections:

~~~text
Session / Run identity
artifact + Equipment/configuration identity
EquipmentRole topology / containment
Observation / Condition / Operation identities
typed semantic relations
current controller-known values/quality/time
JobExecution / ProductParameterSet context
ActionIntent / ActionExecution lifecycle summary
Safety/recovery status
Alarm projection state
source/projection metadata
evidence frontier/availability metadata
~~~

Generated Neuron/Spike identities may remain inspectable as lower-level detail, not the primary UI semantic model.

---

## 10. Read Model Is a Projection, Not Control Truth

Live UI data may lag.

Therefore every live projection needs an explicit observation watermark/context such as:

~~~text
session/run identity
logical timestamp / sequence frontier
observation epoch/generation where relevant
source evidence identity
projection contract version
~~~

Clients must not interpret:

~~~text
last displayed value
=
current physical truth
~~~

without its quality/freshness/evidence context.

---

## 11. Historical Read Model

Historical inspection binds:

~~~text
Run Evidence Core identity
exact evidence objects
Assessment identities where displayed
selected logical/evidence boundary
~~~

Historical UI reconstruction must not call live production components to fill gaps.

Missing evidence remains Partial/Unavailable/frontier under RFC-007.

---

## 12. Live and Historical Use the Same Semantic Subjects

Prefer:

~~~text
EquipmentRole / Observation / Condition / Operation
JobExecution / AlarmInstance
ActionExecution / SafetyDecision
provenance/effect evidence
~~~

as shared subject identities across live and historical views.

Transport/storage representation may differ.

This enables topology/timeline/causal views to align without separate UI-only identity systems.

---

## 13. Simulation / Exploration Must Be Explicitly Separate

RFC-004 counterexample/replay or future simulation branches must carry origin such as:

~~~text
HistoricalEvidence
LiveProjection
Simulation
ModelExploration
~~~

Never overlay simulated state as if it were observed production truth.

A branch may start from historical evidence, but all post-branch facts remain simulated/model evidence.

---

## 14. Source Provenance

Client-facing source navigation uses:

~~~text
canonical Equipment semantic identity
-> generated execution identity
-> source provenance projection
~~~

from RFC-001/RFC-002 accepted mappings.

Clients must not guess source meaning from generated ID naming conventions.

---

## 15. Observer-Specific Disclosure

RFC-007 Redacted Evidence Views and trust/evidence frontiers apply to Studio clients.

Different clients may receive different read-model projections:

~~~text
operator
engineer
auditor
vendor support
~~~

without changing the underlying Run Evidence Core.

Absence due to disclosure policy must remain distinguishable from Unknown/unavailable evidence.

---

## 16. LocalControl Is Not the Final Read Model

M20 LocalControl v1 exposes a small manual/status command set.

RFC-009 does not require stuffing rich topology/timeline/evidence data into that v1 contract.

A future stable client facade may evolve separately while preserving:

~~~text
Runtime owner isolation
transport independence
explicit authority split
versioned contracts
~~~

---

## 17. Conclusion

**Hypothesis result: SEPARATE AUTHORITY SURFACES + SEMANTIC READ MODEL SUPPORTED.**

First authority classes:

~~~text
O1 Observer
O2 Diagnostic/Analysis
O3 Engineering Authoring
O4 Product/Commissioning Control
~~~

Causal Twin is O1/O2 and read-only by default.

Control ability exists only through explicit O4 contracts and still passes RFC-008/RFC-003/Safety/recovery boundaries.

No UI framework, IPC/API implementation, auth system, read-model schema, streaming protocol, or LocalControl v2 is authorized.

---

## 18. Next RFC-009 Research Question

> What minimum synchronization contract lets topology, current state, causal graph, timeline, source mapping, Job/Alarm context, and evidence frontiers all point to the same semantic boundary instead of displaying internally inconsistent snapshots?

---

## 19. Reopening Conditions

Reopen RN-057 if a required Causal Twin feature genuinely needs actuation authority in the observer surface, if one client contract cannot separate read and command privileges without operational failure, or if stable semantic subjects cannot support both live and historical read models.