# Deployment Integrity and Compatibility — M9

**Status:** Implemented normative design — M9 Complete  
**Runtime SemanticVersion:** remains 0.4  
**CompilerVersion:** remains 1.2.0  
**CompiledArtifactSchema:** remains 2  
**Acceptance gate:** `docs/M9_ACCEPTANCE.md`

## 1. Purpose

M9 defines the offline trust boundary between a produced `.gngc` artifact and any future runtime host or deployment transport.

Before an artifact is considered deployable, Ganglion must be able to prove locally that:

- the file is valid compiled-artifact schema;
- embedded NetworkVersion and ArtifactVersion match its semantic content;
- the file bytes are the canonical serialization of that content;
- the artifact targets supported runtime/language/standard-library versions;
- an optional deterministic deployment manifest matches the exact artifact bytes.

M9 performs no remote deployment and no hardware activation.

## 2. Project

M9 introduces:

```text
src/Ganglion.Deployment/
```

Dependencies:

```text
Ganglion.Deployment
  -> Ganglion.Compiler
```

It MUST NOT depend on Runtime, Safety, Simulation, hardware drivers, database providers, network transports, or CLI.

The deployment library owns artifact inspection, compatibility policy, file-digest identity, deployment manifest serialization, and manifest verification.

## 3. Validation layers

Validation runs in this order.

### Layer 1 — artifact schema and content integrity

The artifact bytes are strict UTF-8 and must deserialize through `CanonicalArtifactSerializer.Deserialize`.

That existing operation verifies:

- supported compiled artifact schema;
- NetworkVersion content hash;
- ArtifactVersion content hash;
- NetworkDefinition validity.

Any failure becomes a deterministic M9 validation finding.

### Layer 2 — canonical byte representation

After successful deserialization, the artifact is serialized again with `CanonicalArtifactSerializer.Serialize`.

The resulting UTF-8 bytes MUST be byte-for-byte identical to the supplied `.gngc` bytes.

Semantically equivalent JSON containing whitespace, reordered properties, alternate numeric formatting, BOM, or trailing newline is not a canonical deployment artifact.

### Layer 3 — deployment compatibility

A valid canonical artifact is compatible with the current deployment baseline when:

```text
CompiledArtifactSchema = 2
RuntimeSemanticVersion = 0.4
AuthoringLanguageVersion = 1
StandardLibraryVersion = 1
```

CompilerVersion is recorded as provenance but is not an exact compatibility gate as long as the canonical schema/content/runtime target are supported.

This allows an artifact produced by a compatible compiler release to remain deployable after compiler-only analysis/tooling changes.

## 4. Artifact file digest

M9 adds a byte-level artifact file identity:

```text
ArtifactFileDigest = "sha256:" + lowercase_hex(SHA256(exact .gngc bytes))
```

ArtifactFileDigest differs conceptually from ArtifactVersion:

- ArtifactVersion hashes canonical deployment-relevant semantic content according to compiler rules;
- ArtifactFileDigest hashes the exact canonical file bytes.

For a valid canonical artifact both are deterministic, but they remain separate version domains.

## 5. Deployment manifest

The manifest extension is:

```text
.gngm
```

Manifest schema version 1:

```text
schemaVersion
artifactFileDigest
artifactVersion
networkVersion
compiledArtifactSchemaVersion
compilerVersion
runtimeSemanticVersion
authoringLanguageVersion
standardLibraryVersion
```

The manifest MUST NOT contain:

- timestamp;
- absolute/relative artifact path;
- username;
- machine name;
- process ID;
- CI run ID;
- git commit;
- arbitrary environment metadata.

Those values may belong in an external release system but are excluded from deterministic M9 provenance.

## 6. Canonical manifest serialization

`DeploymentManifestSerializer` emits compact UTF-8 JSON with fixed property order and no BOM/newline.

Deserializing and reserializing a valid canonical manifest MUST reproduce identical bytes.

Non-canonical manifest bytes are rejected by strict manifest verification in the same way as `.gngc` bytes.

## 7. Validation findings

M9 defines stable deployment validation codes:

```text
GNG6001 InvalidArtifact
GNG6002 NonCanonicalArtifact
GNG6003 RuntimeSemanticIncompatible
GNG6004 AuthoringLanguageIncompatible
GNG6005 StandardLibraryIncompatible
GNG6006 InvalidManifest
GNG6007 NonCanonicalManifest
GNG6008 ManifestMismatch
```

All M9 findings are errors for deployment validation.

Findings are immutable and deterministically ordered by:

```text
Code ordinal
Message ordinal
```

The deployment library does not reuse compiler source spans because `.gngc` validation is artifact-based, not source-based.

## 8. Inspection result

Conceptual contract:

```text
ArtifactInspectionResult
  IsValid
  Findings[]
  Artifact?
  ArtifactFileDigest?
  Manifest?
```

`Artifact` is populated only after schema/content-integrity validation succeeds.

`ArtifactFileDigest` is populated for every successfully read byte sequence regardless of semantic validity.

A compatibility finding does not erase the successfully deserialized artifact; callers may inspect its metadata while still treating it as non-deployable.

## 9. Manifest generation

A manifest may be generated only from an artifact that passes all three validation layers.

Manifest generation is a pure transformation from validated canonical artifact bytes and parsed artifact metadata.

It does not read wall clock, git, environment variables, current user, or machine identity.

## 10. Manifest verification

Given artifact bytes plus manifest bytes:

1. validate artifact;
2. validate canonical manifest;
3. compare manifest artifactFileDigest;
4. compare ArtifactVersion;
5. compare NetworkVersion;
6. compare all version/provenance fields.

Every mismatch produces `GNG6008 ManifestMismatch`.

Manifest verification does not modify the artifact.

## 11. CLI commands

M9 extends `ganglion` with:

### inspect

```text
ganglion inspect <artifact.gngc> [--format text|json]
```

Validates and reports artifact metadata without writing files.

### manifest

```text
ganglion manifest <artifact.gngc> --output <file.gngm> [--format text|json]
```

Writes a deterministic deployment manifest only when the artifact is fully valid and compatible.

### validate

```text
ganglion validate <artifact.gngc> [--manifest <file.gngm>] [--format text|json]
```

Without `--manifest`, performs artifact validation only.

With `--manifest`, performs artifact plus exact manifest verification.

M8 process exit codes remain unchanged:

```text
0 success
1 artifact/manifest validation failure
2 CLI usage error
3 filesystem/input/output error
4 unexpected internal failure
```

## 12. Report output

M9 artifact commands emit a deterministic artifact-validation report envelope.

Conceptual JSON schema:

```text
schemaVersion: 1
success
artifactFileDigest?
artifactVersion?
networkVersion?
compiledArtifactSchemaVersion?
compilerVersion?
runtimeSemanticVersion?
authoringLanguageVersion?
standardLibraryVersion?
findings[]
manifest?
```

No path or timestamp is included.

Text format is a deterministic projection of the same fields.

## 13. Write safety

`ganglion manifest` MUST validate completely before writing output.

If validation fails and the requested `.gngm` file already exists, the existing file remains byte-for-byte unchanged.

Parent directories are not implicitly created.

## 14. Versioning

M9 changes no existing semantic/compiler/artifact version:

```text
CLI = 1.1.0
CompilerVersion = 1.2.0
Runtime SemanticVersion = 0.4
SnapshotFormatVersion = 2
CompiledArtifactSchema = 2
AuthoringLanguageVersion = 1
StandardLibraryVersion = 1
DeploymentManifestSchema = 1
```

CLI advances because its command surface changes.

ArtifactFileDigest and DeploymentManifestSchema are new independent domains.

## 15. Security boundary

M9 proves deterministic integrity and compatibility. It does not prove publisher identity.

M9 does NOT implement digital signatures, certificates, key management, trust stores, or authorization.

Cryptographic signing may be added later as a separate design on top of the exact-byte ArtifactFileDigest.

## 16. Non-scope

M9 does not implement:

- remote upload;
- runtime host;
- machine activation;
- rollback;
- signature/private-key handling;
- artifact registry;
- source archive embedding;
- git provenance;
- SBOM generation;
- functional-safety certification.

## 17. CI

Repository CI adds smoke coverage after M8 smoke:

```text
ganglion manifest <compiled .gngc> --output <temporary .gngm>
ganglion validate <compiled .gngc> --manifest <temporary .gngm> --format json
```

## 18. Implementation order

```text
1. Ganglion.Deployment project
2. validation finding/result models
3. strict artifact byte inspection
4. compatibility policy
5. artifact byte SHA-256 digest
6. deployment manifest model/serializer
7. manifest verification
8. CLI inspect/manifest/validate commands
9. M9 acceptance tests
10. CI smoke
11. docs synchronization
```
