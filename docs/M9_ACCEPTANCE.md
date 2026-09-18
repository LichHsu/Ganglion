# M9 Acceptance Contract

**Status:** Design complete — implementation gate  
**Owner:** `docs/SDD/16_DEPLOYMENT_INTEGRITY_AND_COMPATIBILITY.md`

## M9-A — Canonical artifact validates

Compile a valid `.gngc` with the current CLI, inspect its exact bytes, and validate successfully.

Result MUST expose exact ArtifactFileDigest, ArtifactVersion, NetworkVersion, and current compatibility metadata.

## M9-B — Embedded hash corruption is rejected

Modify semantic content inside a `.gngc` without recomputing its embedded ArtifactVersion/NetworkVersion.

Validation MUST fail with `GNG6001` and no deployable result.

## M9-C — Semantically valid but non-canonical JSON is rejected

Take a valid artifact and add insignificant JSON whitespace without changing semantic content.

Deserialization may succeed, but deployment validation MUST fail with `GNG6002 NonCanonicalArtifact`.

## M9-D — Runtime semantic incompatibility

Construct a content-valid canonical artifact targeting an unsupported RuntimeSemanticVersion.

Validation MUST expose the parsed artifact and fail with `GNG6003`.

## M9-E — Deterministic file digest

Repeated inspection of identical artifact bytes MUST produce the same lowercase `sha256:<hex>` ArtifactFileDigest.

Changing one artifact byte MUST change the digest.

## M9-F — Deterministic manifest generation

Generate two manifests from identical artifact bytes.

The `.gngm` bytes MUST be identical and contain matching artifact/network/file identities and version provenance.

## M9-G — Manifest round trip

Canonical manifest serialize -> deserialize -> serialize MUST produce byte-identical output.

## M9-H — Manifest mismatch

Validate a correct artifact against a manifest generated for a different artifact.

Validation MUST fail with `GNG6008`.

## M9-I — Non-canonical manifest rejected

Add insignificant whitespace to an otherwise valid manifest.

Strict manifest validation MUST fail with `GNG6007`.

## M9-J — Failed manifest command does not overwrite

Pre-create a manifest output with sentinel bytes, then run `ganglion manifest` against an invalid artifact.

Exit code MUST be 1 and sentinel bytes MUST remain unchanged.

## M9-K — CLI inspect/validate deterministic output

Repeated `inspect --format json` and `validate --format json` calls on the same artifact MUST emit byte-identical JSON output.

No path, timestamp, process, user, or machine metadata may appear.

## M9-L — Version command

`ganglion version` MUST report CLI 1.1.0 while Compiler 1.2.0, Runtime 0.4, Artifact schema 2, Language 1, and Standard Library 1 remain unchanged.

## M9-M — CI smoke and regressions

CI MUST compile the example, generate a manifest, and validate artifact+manifest.

M1-M8 tests and CLI smoke remain green.

## Exit criteria

M9 is complete only when M9-A through M9-M pass, full CI is green, and README/ROADMAP/SDD/ADR reflect the implemented integrity/compatibility boundary.
