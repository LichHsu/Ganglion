# RN-040 — Post-RFC-004 Next Research Selection

**Status:** Concluded — RFC-007 Evidence / Assurance Model selected as next active research topic  
**Date:** 2026-09-21  
**Implementation commitment:** None

---

## Decision

Activate:

~~~text
RFC-007 Evidence / Assurance Model
~~~

Reason:

- RFC-004 is deferred on empirical prototype evidence, not further semantics;
- RFC-007 dependencies RFC-001 / RFC-002 / RFC-003 / RFC-005 are now accepted;
- baseline places Evidence Bundle / assurance work in the next P1 layer after physical/recovery semantics;
- RFC-007 can now package accepted authority/identity semantics without inventing them.

## First question

> What is the minimum mandatory run-level evidence inventory that lets an offline investigator bind one physical/control run to the exact control semantics, Equipment/configuration semantics, Safety authority, adapter capabilities, recovery origin, execution evidence, and verification result without duplicating or overstating trust?

No evidence container/schema/crypto implementation is authorized.