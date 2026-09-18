# ADR-021: v1 Release Identity Is a Compatibility Matrix, Not Runtime SemanticVersion

**Status:** Accepted

## Decision

Ganglion v1.0.0 is a product release identity over a fixed compatibility matrix.

Runtime SemanticVersion remains 0.4.

A top-level Ganglion.Release component exposes the matrix from subsystem-owned public constants and serializes it deterministically.

## Rationale

Ganglion has intentionally independent version domains. Renaming Runtime SemanticVersion to 1.0 merely to match a product release would falsely imply an execution-semantics transition.

The release needs one human/product identity while preserving precise subsystem compatibility contracts.

## Consequences

- GanglionReleaseVersion begins at 1.0.0.
- Runtime snapshots/artifacts continue to target Runtime SemanticVersion 0.4.
- Release metadata is top-level and may depend downward; no semantic layer depends upward on Release.
- Future product releases may change one or more subsystem versions independently.
