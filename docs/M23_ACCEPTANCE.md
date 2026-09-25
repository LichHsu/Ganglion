# M23 Acceptance — Equipment Project Document v1

**Status:** Complete — M23-A through M23-AH PASS  
**Owner:** `docs/SDD/30_EQUIPMENT_PROJECT_DOCUMENT.md`  
**Final evidence:** `docs/M23_FINAL_ACCEPTANCE_EVIDENCE.md`

M23 is complete only when all items below pass.

- **M23-A** — `ganglion project 1;` is recognized as Project Document Format v1 without reinterpreting `ganglion 1;` or `ganglion 2;`.
- **M23-B** — Project v1 requires exactly one Equipment section and rejects missing, duplicate, and unknown top-level sections deterministically.
- **M23-C** — Project Equipment syntax reuses Authoring v2 semantics and produces the same canonical `EquipmentDefinition` / `EquipmentDefinitionVersion` for equivalent Equipment content.
- **M23-D** — Project containment does not change NetworkVersion, Operation identities, or Runtime semantic behavior for equivalent Equipment content.
- **M23-E** — deployment is optional; a Project without deployment can still build canonical Equipment artifact/manifest/operator descriptor outputs.
- **M23-F** — M23 deployment accepts the existing Virtual Vendor adapter ID `virtual` and deterministically rejects unsupported adapter IDs.
- **M23-G** — each deployment Observation binding references one declared Equipment Observation.
- **M23-H** — a deployment section requires exactly one binding for every Equipment Observation and rejects duplicate/missing bindings.
- **M23-I** — HardwareSignalId values are non-empty and unique using ordinal comparison.
- **M23-J** — Virtual Vendor startup value, quality, and optional correlation are projected to the existing local-host contract without changing Equipment semantic identity.
- **M23-K** — Safety policy version and required facts project to the existing `SafetyPolicy` contract.
- **M23-L** — startup Safety context projects to the existing `SafetyContextSnapshot` contract; invalid validity intervals fail before output.
- **M23-M** — local connection generation is non-zero, max steps is positive, pipe name is non-empty, and initial logical time is represented using existing logical-time semantics.
- **M23-N** — generated local-host binding IDs, sensory mode, and neuron IDs are resolved from compiled `EquipmentProjection`, not authored in the Project.
- **M23-O** — artifact/manifest/checkpoint/log paths and outcome-feedback generated IDs are deterministic generated configuration, not Project source fields.
- **M23-P** — Project analysis maps exactly onto existing M19 Analysis Source v1 rule kinds/fields; M23 introduces no second verifier semantic model.
- **M23-Q** — generated `.gnga` is accepted by the existing `AnalysisPatternCompiler`.
- **M23-R** — generated `.gngp` is compiled against the exact Project-generated canonical `.gngc`.
- **M23-S** — `project-build` validates and compiles the entire Project before writing any output file.
- **M23-T** — Equipment-only build emits `<Equipment>.gngc`, `<Equipment>.gngm`, and `operator-ui.json`.
- **M23-U** — deployment additionally emits compatible `local-host.json`.
- **M23-V** — analysis additionally emits canonical `<Equipment>.gnga` and `<Equipment>.gngp`.
- **M23-W** — generated output names derive from Equipment name; source names such as `.dev.ganglion`, `.test.ganglion`, and `.prod.ganglion` have no semantic meaning.
- **M23-X** — repeated build of identical Project bytes/toolchain produces byte-identical generated outputs.
- **M23-Y** — invalid Project input produces deterministic diagnostics and no partial generated files.
- **M23-Z** — the committed Stocker Project fixture represents the existing M22 Stocker Equipment/Virtual Vendor/Safety/analysis pilot without depending on Seed at Project build time.
- **M23-AA** — Project-built Stocker starts through the existing LocalHost/LocalCore owner path and preserves the M22 allowed/denied Operation behavior.
- **M23-AB** — Project-built Stocker preserves restart/recovery no-duplicate-dispatch behavior covered by M22.
- **M23-AC** — M22 Seed remains compatibility/test tooling only and is not referenced as Project semantic/runtime authority.
- **M23-AD** — Runtime SemanticVersion remains `0.4`; compiled Equipment artifact schema remains 3; Deployment Manifest schema remains 1; Analysis Source/Pattern schemas remain 1.
- **M23-AE** — Safety authority, recovery authority, checkpoint format, snapshot format, and ExecutionLog schema are unchanged.
- **M23-AF** — legacy `compile`/`verify` behavior for Authoring v1/v2 remains compatible.
- **M23-AG** — full M1-M22 regression suite passes.
- **M23-AH** — cross-run determinism and performance characterization gates remain green.
