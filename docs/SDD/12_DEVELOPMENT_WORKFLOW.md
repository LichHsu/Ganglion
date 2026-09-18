# Development Workflow

**Status:** Normative engineering workflow

## Milestone cycle

```text
System SDD baseline
   -> milestone detailed design
   -> acceptance tests/scenarios
   -> public contract skeleton
   -> implementation
   -> CI / semantic verification
   -> ADR + SDD synchronization
   -> milestone complete
```

## Before coding

For each milestone:
1. read AGENTS.md;
2. read specification governance;
3. read canonical execution/safety/domain specs;
4. read the milestone-owning SDD document;
5. list affected contracts and forbidden dependencies;
6. write acceptance tests or exact scenarios;
7. only then generate implementation.

## During coding

- prefer minimal diffs;
- do not introduce semantics through incidental implementation;
- do not use wall-clock waits in semantic tests;
- do not add scheduler special cases if a circuit/profile can express the behavior;
- keep deterministic reference behavior simple and inspectable;
- do not optimize before equivalence evidence exists.

## After coding

A milestone is not complete until:
- full solution CI is green;
- required acceptance scenarios pass;
- docs match implementation;
- any durable design decision has an ADR;
- ROADMAP status is updated;
- README reflects current capabilities without overstating future work.

## AI-agent handoff prompt

An AI coding agent should be told:

```text
Read AGENTS.md and docs/SDD/00_SPECIFICATION_GOVERNANCE.md first.
Treat docs/EXECUTION_SEMANTICS.md and docs/SAFETY_BOUNDARY.md as immutable contracts unless the work item explicitly changes them.
Read the owning milestone SDD.
Do not invent undefined semantics; update design first.
Implement only the current milestone scope and its acceptance tests.
```
