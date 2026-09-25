# ADR-029 — One .ganglion File Is One Equipment Project Document

**Status:** Accepted  
**Date:** 2026-09-25  
**Related:** M21 Equipment semantics, M22 usability pilot, M23 Equipment Project Document v1

## Context

Ganglion currently exposes several source/config/generated files around one Equipment. That is technically workable but makes the user reason about artifacts instead of the Equipment being engineered.

The desired user workflow is that one configuration file represents one complete Equipment configuration snapshot. Development, test, and production are independent copies such as:

```text
stocker.dev.ganglion
stocker.test.ganglion
stocker.prod.ganglion
```

Promotion is ordinary Save As/copy/rename followed by explicit edits.

## Decision

A `.ganglion` Project Document is the user-facing project anchor for one Equipment configuration.

Project Document Format v1 uses:

```text
ganglion project 1;
```

and contains one required Equipment section plus optional deployment and analysis sections.

Generated `.gngc`, `.gngm`, `.gngp`, `local-host.json`, and `operator-ui.json` remain rebuildable outputs. Runtime checkpoint and execution-log data remain runtime evidence.

File naming suffixes have no Ganglion semantics. There is no built-in dev/test/prod inheritance, overlay, profile, or automatic synchronization model.

Existing Authoring v1/v2 and Analysis Source v1 semantics remain authoritative within their domains.

## Consequences

- The Equipment, not a collection of generated files, becomes the user mental anchor.
- A Project file can be moved between machines/environments as one editable engineering unit.
- Environment-specific copies may intentionally diverge; Ganglion identifies semantic changes through existing deterministic identities rather than synchronization rules.
- Desktop/CLI tooling can open one Project and derive Design/Operate/Observe/Analysis surfaces from it.
- Section-level import/export may be added later as explicit replacement operations without requiring inheritance or a template language.
