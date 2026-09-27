# M26 Final Acceptance Evidence — Capability Usage Profile

**Status:** PASS — M26-A through M26-AQ satisfied  
**Closure date:** 2026-09-27  
**Owner:** `docs/SDD/33_CAPABILITY_USAGE_PROFILE.md`  
**Acceptance:** `docs/M26_ACCEPTANCE.md`  
**Architecture:** `docs/ADR/ADR-032-capability-usage-profile.md`  
**Implementation PRs:** #84 — governance sync; #85 — catalog/report contracts; #86 — Authoring v1 extraction; #87 — Equipment/Procedure extraction; #88 — Project extraction; #89 — structural profile; #90 — canonical serialization; #91 — CLI surface; #92 — WebApi/Profile surface; #93 — final acceptance and closure validation

## Final implementation

M26 adds deterministic, read-only capability introspection over the existing Ganglion authoring and Project authorities.

The delivered surfaces are:

```text
Capability Catalog v1
Capability Usage Report Contract v1
CapabilityUsageAnalyzer
canonical JSON + deterministic text serialization
ganglion capabilities <input>... [--format text|json]
GET /api/project/capabilities
read-only Project Profile page
```

The report separates direct authored/configured usage from compiler-generated executable structure. Applicability, evidence availability, and usage remain independent dimensions. Static analysis does not claim runtime exercise, and `NotUsed` is descriptive rather than diagnostic.

## Acceptance evidence

- **M26-A through E** — `CapabilityCatalogV1` is an explicit 35-entry catalog with stable lowercase IDs, validated uniqueness, explicit applicability/evidence domains, and only implemented user-facing capabilities. `CapabilityUsageReport.Create` enforces exact catalog coverage and the Applicable / EvidenceAvailability / Usage invariants.
- **M26-F through K** — Authoring v1, Equipment v2, Procedure, and Project extraction cover the complete initial catalog. Direct syntax/configuration drives capability usage; generated lowering does not mark low-level Authoring capabilities Used. Cross-language capabilities remain NotApplicable/Undetermined.
- **M26-L / M** — invalid standalone, Equipment, Procedure, Project, and Analysis inputs reuse existing compiler/project/M19 validation and produce no authoritative Capability Usage Report. CLI routing uses existing parsers and deterministic discovery rather than keyword/regex/browser scanning.
- **M26-N through U** — entity, relationship, Procedure-reference/depth, Project-configuration, executable-network, and M7 structural facts are projected deterministically. Procedure relationships preserve exact step position. M7 reachability/SCC/resource/module-dependency data comes from the existing `NetworkVerificationReport`; no competing verifier algorithm or GNG5xxx diagnostic path was introduced.
- **M26-V** — NotUsed remains report data only and does not alter compiler diagnostics or Advisory/Strict verification behavior.
- **M26-W through Y** — canonical JSON is versioned, fixed-order, UTF-8 without BOM, and excludes path/span/time/process/ProjectSession revision state. Equivalent Authoring, Equipment, and Project inputs produce byte-identical JSON where language semantics are equivalent. Text presentation is deterministic and culture-invariant, with Used / NotUsed / NotApplicable / Undetermined explicitly distinct and no severity assigned to NotUsed.
- **M26-Z / AA** — `ganglion capabilities` reuses deterministic CLI source discovery, supports text/JSON, writes no source/generated/report files, and rejects mixed Project + standalone input.
- **M26-AB through AF / AN** — `GET /api/project/capabilities` analyzes the current in-memory ProjectSession revision without Save, Build-cache mutation, LocalCore command, or file write. Invalid working drafts expose Project diagnostics and no report; repaired unsaved drafts refresh immediately. The read-only Profile consumes typed JSON, uses inventory/metrics/progressive entity and relationship views, contains no completion score/gauge/ranking, treats NotUsed neutrally, and remains visually and behaviorally separate from Live and the existing M19 Analysis authoring page.
- **M26-AG / AH** — final dependency tests reject Runtime, Hosting, Control, Safety, Hardware, Production, and LocalCore references from `Ganglion.Analysis`. CapabilityCatalogVersion remains 1, CapabilityUsageReportContractVersion remains 1, Runtime SemanticVersion remains `0.4`, and compiled artifact schemas remain 2/3/4.
- **M26-AI** — the frozen runtime snapshot, Authoring v1/v2 semantics, Project Format v1, Deployment Manifest, Safety authority, recovery/checkpoint, ExecutionLog schema 1, Analysis Pattern, and LocalCore compatibility gates remain unchanged and green.
- **M26-AJ through AM** — aggregate closure tests prove all 35 catalog entries are exercised at least once as Used, every catalog group has an Applicable + Complete + NotUsed case, all eight initial relationship kinds have structural evidence, zero Procedure reference count remains descriptive, generated lowering cannot contaminate authored usage, duplicate/invariant failures remain rejected, and deterministic serialization/mixed/invalid cases remain covered.
- **M26-AO** — the full M1-M25 regression suite remains green.
- **M26-AP** — independent Cross-run Determinism and Performance Characterization workflows pass on the final functional change set.
- **M26-AQ** — report/catalog/API/version impacts and unchanged runtime/recovery/log/Safety contracts are recorded below.

## Implementation validation

Validation of the final functional change set at commit `2fd6d8fa16372c1a309b47992a4405d451effe5d`:

- CI run `36303308621` — PASS; **553/553 tests**, 0 failed; CLI compile/verify/manifest/deployment, release-baseline, and WebApi local smoke PASS.
- Cross-run Determinism run `36303308622` — PASS.
- Performance Characterization run `36303308599` — PASS.

The Performance Characterization result remains observational; it does not define semantic thresholds or influence capability state.

Closure-only documentation commits made after these runs do not change executable code or validation workloads.

## Catalog and report contract

Capability Catalog v1 contains exactly 35 capabilities across:

```text
Authoring
Equipment
Procedure
Project Deployment
Project Analysis
```

The canonical report contract contains:

```text
ReportContractVersion
CapabilityCatalogVersion
InputKind
ArtifactVersion
NetworkVersion
EquipmentDefinitionVersion?
Capabilities[]
Entities[]
Relationships[]
Metrics[]
```

Application envelopes may add ProjectSession revision and diagnostics, but revision is not part of canonical report identity.

## Compatibility and version impact

| Contract / surface | M26 result |
| --- | --- |
| CapabilityCatalogVersion | **new: 1** |
| CapabilityUsageReportContractVersion | **new: 1** |
| CLI | additive read-only `capabilities` command |
| WebApi | additive read-only `GET /api/project/capabilities` |
| Web UI | additive read-only Project Profile page |
| Runtime SemanticVersion | **unchanged: 0.4** |
| Runtime snapshot format | **unchanged** |
| Authoring language v1/v2 semantics | **unchanged** |
| Project Document Format v1 | **unchanged** |
| Compiled artifact schemas | **unchanged: 2 / 3 / 4 remain supported** |
| Deployment Manifest | **unchanged** |
| Safety authority | **unchanged** |
| Recovery/checkpoint contracts | **unchanged** |
| ExecutionLog schema | **unchanged: 1** |
| Analysis Source/Pattern semantics | **unchanged** |
| M19 verifier independence | **unchanged** |
| LocalCore / named-pipe contracts | **unchanged** |
| Deployment/hardware posture | **unchanged: paused** |

## Closure

M26 exits with M26-A through M26-AQ satisfied.

Ganglion is complete through M26 and returns to maintenance-by-default. No later feature milestone is implicitly promoted. Deployment/hardware-dependent work remains paused until a concrete target/test environment and a separately governed specification/acceptance cycle exist.
