# ADR-009: Deterministic Offline Compiler and Canonical Artifact Hashing

**Status:** Accepted

## Decision

The M5 compiler is a pure offline transformation over explicitly supplied source units.

It produces canonical serialized artifacts and derives:

```text
NetworkVersion  = SHA-256(canonical executable neural network)
ArtifactVersion = SHA-256(canonical deployment-relevant compiled artifact)
```

Both are represented as lowercase `sha256:<hex>`.

## Rationale

A deterministic content-addressed artifact supports reproducible builds, exact deployment identity, cacheability, auditability, and reliable replay/version correlation.

Separating NetworkVersion from ArtifactVersion permits non-neural binding changes to be detected without falsely claiming the neural topology changed.

## Consequences

Comments, whitespace, file paths, source spans, diagnostics, and source-map display locations do not affect either hash.

Action/sensory binding changes affect ArtifactVersion.

Neural topology/parameter changes affect both NetworkVersion and ArtifactVersion.

The compiler must use invariant numeric formatting and deterministic canonical ordering.
