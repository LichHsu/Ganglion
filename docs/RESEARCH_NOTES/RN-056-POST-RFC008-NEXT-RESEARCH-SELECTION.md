# RN-056 — Post-RFC-008 Next Research Selection

**Status:** Concluded — RFC-009 Studio / Causal Twin selected as next active research topic  
**Date:** 2026-09-21  
**Implementation commitment:** None

---

## Decision

Activate:

~~~text
RFC-009 Studio / Causal Twin Model
~~~

Keep:

~~~text
RFC-010 External Formal / AI / Attestation
    Proposed — no concrete triggering use case yet
~~~

## Dependency Basis

RFC-009 explicitly depends on:

~~~text
RFC-001 Causal Execution          Accepted
RFC-002 Equipment Semantic Model Accepted
RFC-006 Engineering Diagnostics  Accepted
RFC-007 Evidence / Assurance     Accepted
RFC-008 Product Engineering      Accepted
~~~

Therefore its semantic prerequisites are now available.

## First RFC-009 Question

> What client authority classes and data contracts let read-only Studio/Causal Twin clients inspect live or historical semantic state, causality, source provenance, evidence frontiers, and product context without gaining accidental control authority or coupling UI availability to execution?

Start from authority/process/data boundaries before choosing WPF/Web/Avalonia or transport details.

No UI implementation is authorized.