# ADR-025 — Consolidate Thin Assemblies Without Changing Public Semantics

**Status:** Accepted

## Context

Post-M19 review found that some physical project boundaries were carrying substantially more build, dependency, and governance overhead than isolation value. In particular, `Ganglion.Observability` and `Ganglion.Recovery` each contained one implementation file and had no independent deployment cadence, package distribution, process boundary, or trust boundary.

The public namespaces and contracts remain useful. The separate assemblies do not currently provide equivalent value.

## Decision

- Compile the existing `Ganglion.Observability` namespace into the `Ganglion.Runtime` assembly.
- Compile the existing `Ganglion.Recovery` namespace into the `Ganglion.Control` assembly.
- Preserve namespace names, public type names, behavior, checkpoint format version, runtime semantics, and deterministic output.
- Remove the two standalone projects and their project references.
- Do not use this decision as precedent to merge safety, hardware, compiler, production, or verifier boundaries whose assembly separation enforces meaningful dependency or trust constraints.

## Consequences

The solution has two fewer production assemblies and a simpler dependency graph. Existing source consumers can retain their current `using Ganglion.Observability` and `using Ganglion.Recovery` directives.

Historical milestone documents may still describe the original M3/M13 project decomposition. Current project ownership is defined by `docs/SDD/11_PROJECT_STRUCTURE.md`.

No semantic, persisted-format, release, or compatibility version is changed by this decision.
