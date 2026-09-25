# M23 Final Acceptance Evidence — Equipment Project Document v1

**Status:** PASS — M23-A through M23-AH satisfied  
**Closure date:** 2026-09-25  
**Owner:** `docs/SDD/30_EQUIPMENT_PROJECT_DOCUMENT.md`  
**Acceptance:** `docs/M23_ACCEPTANCE.md`  
**PR:** #52 — M23: add Equipment Project Document v1

## Final implementation

M23 establishes `ganglion project 1;` as the single-file user-facing Equipment Project Document. The required Equipment section reuses Authoring v2 semantics; optional deployment and analysis sections project onto the existing Virtual Vendor/local-host and M19 Analysis Source v1 contracts.

`ganglion project-build <file.ganglion> --output-dir <directory>` validates and compiles the complete Project in memory before writing outputs.

The committed pilot is `examples/M23/Stocker.dev.ganglion` and builds without Equipment Pilot Seed authority.

## Acceptance evidence

- **M23-A / B** — `M23ProjectDocumentTests` covers Project Format v1 parsing, deterministic invalid top-level handling, and legacy Authoring v2 independence.
- **M23-C / D** — `M23ProjectStockerPreservesEquipmentAndNetworkIdentity` proves the Project-contained Equipment preserves `EquipmentDefinitionVersion`, `NetworkVersion`, and Operation identities.
- **M23-E / S / T / Y** — `M23ProjectCliTests` proves Equipment-only outputs and all-or-nothing output behavior.
- **M23-F / G / H / I / L / M** — deployment validation covers vendor, Observation bindings, HardwareSignalId uniqueness, Safety validity, and local settings.
- **M23-J / N / O / U** — local-host generation resolves compiler-owned binding/mode/neuron identities from `EquipmentProjection`.
- **M23-K / AA** — Project-built Stocker preserves allowed dispatch and Safety denial behavior.
- **M23-P / Q / R / V** — Project analysis uses the existing Analysis Source v1 / `AnalysisPatternCompiler` path and binds `.gngp` to the exact generated `.gngc`.
- **M23-W / X** — generated names derive from Equipment name and repeated builds are byte-identical.
- **M23-Z / AC** — the committed Stocker Project builds directly; Seed remains M22 compatibility/test tooling.
- **M23-AB** — restart/reconciliation preserves execution identity without duplicate dispatch.
- **M23-AD / AE / AF / AG** — full regression and CLI/release smokes preserve Runtime SemanticVersion `0.4`, schema/version compatibility, Safety, recovery, checkpoint, and log contracts.
- **M23-AH** — dedicated Cross-run Determinism and Performance Characterization workflows pass.

## Validation

Implementation validation at PR head `a98e62af8dc612faea56885a84f37cc3f4318b59`:

- CI run `36117645157` — PASS; 455/455 tests, 0 failed, 0 skipped; compile/verify/manifest/deployment-validation/release-baseline smokes PASS.
- Cross-run Determinism run `36117645175` — PASS.
- Performance Characterization run `36117645159` — PASS.

## Compatibility result

M23 does not change Runtime SemanticVersion, Runtime scheduling, Safety authorization, restart/recovery authority, snapshot/checkpoint/log formats, or real-hardware support. Existing Authoring v1/v2 and M19 analysis semantics remain authoritative inside the Project container.

M23 completion does not promote M24. Repository posture returns to maintenance-by-default; deployment/hardware remains paused.
