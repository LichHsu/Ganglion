# ADR-025 — Consolidate Thin Assemblies Only When the Boundary Has No Enforcement Value

**Status:** Accepted

## Context

Post-M19 review found that some physical project boundaries carry more build and governance overhead than isolation value.

`Ganglion.Observability` contained one implementation file. Its code depends only on Core and Runtime read models, has no independent deployment cadence, package distribution, process boundary, persisted format, or trust boundary.

`Ganglion.Vendors.Abstractions` also contained one contract file and already depended on `Ganglion.Hardware` because `IVendorAdapter` exposes M14 hardware binding/frame types. Compiling the same namespace into Hardware therefore removes an assembly without adding a dependency edge or weakening the existing M14/M17 forbidden-dependency audit.

`Ganglion.Recovery` was evaluated at the same time, but its standalone assembly is materially different: the M13 regression gate inspects that assembly's references and requires recovery checkpoint serialization to remain independent of `Ganglion.Safety`. Folding it into Control would erase a real dependency firewall.

## Decision

- Compile the existing `Ganglion.Observability` namespace into the `Ganglion.Runtime` assembly.
- Compile the existing `Ganglion.Vendors.Abstractions` namespace into the `Ganglion.Hardware` assembly.
- Preserve both public namespaces, type names, behavior, and contract versions.
- Keep `Ganglion.Recovery` as a separate assembly because its physical boundary enforces an existing dependency invariant.
- Do not infer that file count alone is sufficient reason to merge an assembly. A thin project remains justified when it enforces a dependency, trust, deployment, packaging, or compatibility boundary.

## Consequences

The solution has two fewer production assemblies and fewer redundant project references. Existing source consumers can retain `using Ganglion.Observability` and `using Ganglion.Vendors.Abstractions`.

The review converts a previously implicit rule into an explicit refactoring criterion: assembly consolidation is allowed only after checking the acceptance suite for physical dependency-boundary assertions and confirming that the target assembly introduces no forbidden dependency edge.

No semantic, persisted-format, release, vendor-contract, or other compatibility version is changed by this decision.
