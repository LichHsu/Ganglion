# RN-048 — Post-RFC-007 Next Research Selection

**Status:** Concluded — RFC-008 Product Engineering Model selected as next active research topic  
**Date:** 2026-09-21  
**Implementation commitment:** None

---

## Decision

Activate:

~~~text
RFC-008 Product Engineering Model
~~~

Keep:

~~~text
RFC-009 Studio / Causal Twin
    Proposed — explicitly depends on RFC-008

RFC-010 External Formal / AI / Attestation
    Proposed — no concrete triggering use case yet
~~~

## Dependency Basis

RFC-008 requires/consumes:

~~~text
RFC-002 Equipment Semantic Model     Accepted
RFC-005 Physical Effect / Recovery   Accepted
RFC-007 Evidence / Assurance Model   Accepted
~~~

and feeds RFC-009.

RFC-009 explicitly says it should follow RFC-008 semantic stabilization.

RFC-010 promotion requires a concrete use case demonstrating a gap not already addressed by the core RFCs; no such trigger is currently established.

## First RFC-008 Question

> Which engineering/product values may vary by product/job/recipe without redefining the control artifact, and what identity/activation boundary keeps those values deterministic, auditable, and unable to silently mutate topology or Safety authority?

Reuse RFC-002 I1/I2/I3/I4 identity semantics rather than inventing a second parameter theory.

No Product API, recipe service, database, UI, or hot-reload implementation is authorized.