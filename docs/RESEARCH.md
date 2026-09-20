# Research Index

**Status:** Active research index  
**Authority:** Informational index only; does not authorize implementation.

Ganglion is in maintenance-by-default lifecycle after M20. This index tracks formally recognized research topics derived from `GANGLION_EVOLUTION_DIRECTION_BASELINE.md`.

## Governance

Ideas enter through `RESEARCH_BACKLOG.md`.

A topic becomes an RFC only when it is worth structured research.

An RFC may end as:

- Accepted for design
- Needs more research
- Deferred
- Rejected
- Superseded / Merged

Implementation may begin only after an accepted direction is converted into an owning SDD plus an explicit acceptance contract under the existing project lifecycle rules.

## Research topics

| ID | Topic | RFC | Status | Implementation commitment |
| --- | --- | --- | --- | --- |
| R1 | Causal Execution Model | RFC-001 | Proposed | No |
| R2 | Equipment Semantic Model | RFC-002 | Proposed | No |
| R3 | Control Contract Model | RFC-003 | Proposed | No |
| R4 | Deterministic Model Explorer | RFC-004 | Proposed | No |
| R5 | Physical Effect / Recovery Model | RFC-005 | Proposed | No |
| R6 | Engineering Diagnostics Model | RFC-006 | Proposed | No |
| R7 | Evidence / Assurance Model | RFC-007 | Proposed | No |
| R8 | Product Engineering Model | RFC-008 | Proposed | No |
| R9 | Studio / Causal Twin Model | RFC-009 | Proposed | No |
| R10 | External Formal / AI / Attestation | RFC-010 | Proposed | No |

## Status vocabulary

- **Proposed** — identified as a structured research topic but not yet investigated enough for a recommendation.
- **Researching** — active research or design comparison is underway.
- **Accepted** — direction is accepted for conversion into one or more SDD proposals.
- **Needs Research** — important unresolved questions block a recommendation.
- **Deferred** — valid topic, but there is no current trigger to continue.
- **Rejected** — researched and intentionally not pursued.
- **Superseded** — replaced by another RFC or direction.
- **Merged** — absorbed into another RFC.

## Promotion rule

A topic may move from RFC to SDD only when the RFC explicitly addresses:

1. product value;
2. architecture fit;
3. determinism impact;
4. safety impact;
5. replay/snapshot impact;
6. recovery/physical-effect impact;
7. artifact/versioning impact;
8. independent verification impact;
9. compatibility/migration impact;
10. remaining open questions and accepted limitations.

No RFC number implies a milestone number.
