# RN-034 — Post-RFC-005 Next Research Dependency Selection

**Status:** Concluded — RFC-004 Deterministic Model Explorer selected as next active research topic  
**Date:** 2026-09-21  
**Implementation commitment:** None

---

## Decision

Activate:

~~~text
RFC-004 Deterministic Model Explorer
~~~

Keep:

~~~text
RFC-007 Evidence / Assurance Model
    Proposed
~~~

## Basis

Repository priority lists Deterministic Model Explorer in P0 identity-forming/viability research, while Evidence Bundle is P1.

RFC-004 dependencies are now satisfied:

~~~text
RFC-001 causal/explanation semantics    Accepted
RFC-003 bounded Contract semantics      Accepted
RFC-005 physical-effect/fault semantics Accepted
~~~

RFC-007 is also unblocked, but remains downstream packaging/assurance work.

## First RFC-004 question

> What exact semantic state participates in explorer deduplication so two search nodes may be merged only when every future bounded behavior relevant to accepted RFC-003/RFC-005 properties is equivalent?

Start with state identity before search algorithms, partial-order reduction, or counterexample minimization.

No implementation is authorized.