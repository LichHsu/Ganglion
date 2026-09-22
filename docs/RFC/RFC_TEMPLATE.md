# RFC-NNN — Title

**Status:** Proposed  
**Research ID:** R?  
**Date:** YYYY-MM-DD  
**Implementation commitment:** None

## 1. Problem

What concrete problem exists?

## 2. Motivation

Why does this matter for equipment control and Ganglion's product identity?

## 3. Existing Ganglion Baseline

What current contracts, artifacts, modules, and invariants are relevant?

## 4. External Prior Art

What existing products, standards, languages, or research solve related problems?

Do not claim uniqueness without comparison.

## 5. Proposed Conceptual Model

Describe the model without prematurely fixing C# API shape.

## 6. Alternatives

Compare viable alternatives, including "do nothing" where appropriate.

## 7. Determinism Impact

How could this affect logical time, scheduler ordering, stable identity, or repeatability?

## 8. Safety Impact

Can this affect physical authority, authorization, fail-closed behavior, or safety context?

## 9. Recovery / Physical-Effect Impact

Can this produce or interpret external side effects? How would restart/reconciliation behave?

## 10. Replay / Snapshot Impact

What state or evidence must survive snapshot, restore, and replay?

## 11. Artifact / Versioning Impact

Does this introduce or change a canonical artifact, schema, contract version, or content identity?

## 12. Verification Impact

What must static analysis, runtime evidence, or LogVerifier be able to prove/check?

## 13. Product / Engineering Value

What user-facing engineering capability becomes possible?

## 14. Open Questions

List unresolved questions explicitly.

## 15. Recommendation

One of:

- Accept for SDD design
- Needs more research
- Defer
- Reject
- Merge / supersede

## 16. Decision

Not decided until explicit review.

---

## Promotion checklist

Before conversion to SDD:

- [ ] Product value is concrete.
- [ ] Architecture fit is clear.
- [ ] Determinism impact is understood.
- [ ] Safety impact is understood.
- [ ] Recovery/side-effect behavior is understood.
- [ ] Replay/snapshot behavior is understood.
- [ ] Versioning/identity impact is understood.
- [ ] Verification impact is understood.
- [ ] Compatibility/migration requirements are identified.
- [ ] Non-goals are explicit.
