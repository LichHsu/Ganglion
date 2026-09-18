# ADR-014: Separate Semantic Artifact Identity from Exact File Identity

**Status:** Accepted

## Decision

Ganglion deployment validation maintains two different identities:

- `ArtifactVersion` — content identity defined by compiler canonical semantic fields;
- `ArtifactFileDigest` — SHA-256 of exact canonical `.gngc` bytes.

M9 deployment manifests bind both identities plus NetworkVersion and compatibility metadata.

CompilerVersion is provenance, not an exact deployment compatibility gate.

## Rationale

ArtifactVersion answers whether deployment-relevant semantic compiler content changed.

ArtifactFileDigest answers whether the exact transported file bytes changed.

Conflating these would make it impossible to distinguish semantic identity from transport/file integrity and would complicate future signing.

Compiler-only verification/tooling releases may change CompilerVersion without changing runtime compatibility or compiled schema, so exact compiler-version equality is not a sound deployment gate.

## Consequences

- Current deployability requires canonical file bytes.
- Manifests can later become the input to digital signatures without changing artifact semantics.
- Runtime semantic/language/standard-library compatibility remain explicit.
- M9 does not establish publisher identity; signing remains future work.
