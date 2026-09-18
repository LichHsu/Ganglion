# Specification Governance

**Status:** Normative governance policy  
**Baseline:** SDD v1.0

## Purpose

Ganglion is specification-first. AI-generated or human-written code must not silently invent semantics. Every behavior must have one owning specification and one clear conflict-resolution path.

## Authority order

When two sources conflict, apply this precedence:

1. `docs/EXECUTION_SEMANTICS.md`
2. `docs/SAFETY_BOUNDARY.md`
3. This specification-governance document
4. `docs/DOMAIN_MODEL.md`
5. Normative sections of `docs/SDD/`
6. Accepted ADRs in `docs/ADR/`
7. `docs/TESTING.md`
8. Milestone design/acceptance documents
9. `docs/ARCHITECTURE.md`
10. `docs/ROADMAP.md`
11. `docs/VISION.md`
12. `README.md`
13. Existing implementation

Tests are executable evidence, not permission to override a higher-order specification. If code/tests disagree with a higher-order normative document, the work item must explicitly resolve the inconsistency.

## Requirement language

- **MUST / MUST NOT** — normative invariant.
- **SHOULD / SHOULD NOT** — expected design; deviations require an ADR.
- **MAY** — optional implementation choice.
- Descriptive examples are non-normative unless explicitly marked otherwise.

## Change classes

### Semantic change
Changes scheduler order, spike/neuron behavior, determinism, snapshot/replay meaning, or other execution behavior.

Required work:
1. update `EXECUTION_SEMANTICS.md`;
2. increment semantic version as appropriate;
3. add/modify acceptance tests;
4. add an ADR when compatibility or migration is affected;
5. update SDD references in the same change.

### Safety-boundary change
Changes what may reach actuation, safety inputs, fail-closed behavior, or neural/safety responsibilities.

Required work:
1. update `SAFETY_BOUNDARY.md`;
2. add an ADR;
3. add deterministic safety tests;
4. update M4 or later integration design.

### Architectural change
Changes module responsibilities or dependency direction without changing execution semantics.

Required work:
1. update the owning SDD document;
2. add an ADR when the change is durable or cross-cutting;
3. update `11_PROJECT_STRUCTURE.md`.

### Implementation-only change
Refactoring/optimization with no externally observable semantic change.

Required work:
1. preserve all acceptance/equivalence tests;
2. no spec version bump required.

## Single-owner rule

Do not define the same normative rule in multiple files. Secondary documents should link to the owner and describe consequences, not restate the rule in divergent wording.

## Milestone gate

Before a milestone begins coding, it MUST have:
- explicit scope/non-scope;
- public contracts or conceptual interfaces;
- data/sequence/time semantics;
- failure semantics;
- acceptance tests;
- specification impact list.

A coding agent must stop and update design first if implementation requires an undefined semantic choice.
