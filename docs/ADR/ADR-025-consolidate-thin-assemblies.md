# ADR-025 — Consolidate Thin Assemblies Only When the Boundary Has No Enforcement Value

**Status:** Accepted

## Context

Post-M19 review found that some physical project boundaries may carry more build and governance overhead than isolation value.

`Ganglion.Observability` contained one implementation file. Its code depends only on Core and Runtime read models, has no independent deployment cadence, package distribution, process boundary, persisted format, or trust boundary.

`Ganglion.Recovery` was evaluated at the same time, but its standalone assembly is materially different: the M13 regression gate inspects that assembly's references and requires recovery checkpoint serialization to remain independent of `Ganglion.Safety`. Folding it into Control would erase a real dependency firewall.

## Decision

- Compile the existing `Ganglion.Observability` namespace into the `Ganglion.Runtime` assembly.
- Preserve the `Ganglion.Observability` namespace, public type names, behavior, runtime semantics, and deterministic output.
- Keep `Ganglion.Recovery` as a separate assembly because its physical boundary enforces an existing dependency invariant.
- Do not infer that file count alone is sufficient reason to merge an assembly. A thin project remains justified when it enforces a dependency, trust, deployment, packaging, or compatibility boundary.

## Consequences

The solution has one fewer production assembly and one fewer project reference in the test graph. Existing source consumers can retain `using Ganglion.Observability`.

The review also converts a previously implicit rule into an explicit refactoring criterion: assembly consolidation is allowed only after checking the acceptance suite for physical dependency-boundary assertions.

No semantic, persisted-format, release, or compatibility version is changed by this decision.
