# Ganglion RFCs

RFCs are research and architecture exploration documents.

They answer:

> Should Ganglion adopt this direction, and if so, what conceptual contract should a later SDD define?

They do **not** authorize implementation.

## Lifecycle

```text
Idea
  ↓
RESEARCH_BACKLOG.md
  ↓
RFC
  ├─ Rejected
  ├─ Deferred
  ├─ Needs Research
  └─ Accepted
        ↓
       SDD
        +
   Acceptance Contract
        ↓
   Design Review / PR
        ↓
   Implementation Plan
        ↓
   Implementation PR
```

## RFC requirements

Every RFC should cover:

- problem and motivation;
- current Ganglion baseline;
- external prior art where relevant;
- conceptual model;
- alternatives;
- determinism impact;
- safety impact;
- recovery / physical-effect impact;
- replay / snapshot impact;
- artifact / versioning impact;
- verification impact;
- product / engineering value;
- open questions;
- recommendation;
- decision/status.

## Status values

`Proposed`, `Researching`, `Accepted`, `Needs Research`, `Deferred`, `Rejected`, `Superseded`, `Merged`.

## Naming

```text
RFC-001-CAUSAL-EXECUTION-MODEL.md
RFC-002-EQUIPMENT-SEMANTIC-MODEL.md
...
```

RFC numbering is stable after publication. Numbers are not milestone numbers.

## Relationship to normative documents

RFCs are below normative execution semantics and accepted SDD/acceptance contracts.

If an RFC conflicts with current normative behavior, the RFC describes a proposal only until a later specification/versioning decision explicitly changes that behavior.
