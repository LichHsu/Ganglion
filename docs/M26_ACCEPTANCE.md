# M26 Acceptance — Capability Usage Profile

**Status:** PASS — M26-A through M26-AQ satisfied  
**Owner:** `docs/SDD/33_CAPABILITY_USAGE_PROFILE.md`  
**Architecture:** `docs/ADR/ADR-032-capability-usage-profile.md`  
**Final evidence:** `docs/M26_FINAL_ACCEPTANCE_EVIDENCE.md`

- **M26-A** — Capability Catalog v1 exists as an explicit deterministic catalog with unique stable IDs; it is not derived from reflection, assembly discovery, route discovery, or source keyword scanning.
- **M26-B** — Capability Usage Report Contract v1 keeps Applicability, EvidenceAvailability, and Usage as separate fields, requires exactly one assessment per catalog capability, and enforces their invariants including resolution of Applicable + Complete evidence to Used or NotUsed.
- **M26-C** — `NotUsed` can be emitted only for an Applicable capability with Complete evidence and zero direct authored/configured occurrences.
- **M26-D** — a capability unavailable in the active input grammar is reported as NotApplicable/Undetermined rather than NotUsed.
- **M26-E** — the catalog contains implemented user-facing capabilities only; deferred/research Roadmap features are not represented as missing/unused rows.
- **M26-F** — analysis of `ganglion 1;` source covers every M26 v1 low-level capability: pulse input, boolean edge/level input, accumulator, leaky accumulator, connection, timeout, watchdog, debounce, latch, sequence, and action.
- **M26-G** — analysis of Equipment v2 covers Role, Observation edge/level, Condition, Operation, and Procedure declarations.
- **M26-H** — Procedure analysis covers invoke, await, bounded await, complete, and fail steps with deterministic direct occurrence counts.
- **M26-I** — Project analysis covers deployment presence, Virtual Vendor, observation bindings, Safety policy/context, local composition, Analysis section, and all five existing M19 rule kinds.
- **M26-J** — generated compiler/runtime structures never cause a source-level capability to be marked Used unless a direct applicable authored/configured occurrence exists.
- **M26-K** — standalone v1 capabilities are NotApplicable rather than NotUsed for an Equipment v2/Project input, while Equipment/Project capabilities are NotApplicable for standalone v1 input as defined by the catalog.
- **M26-L** — invalid source/project input produces deterministic existing validation findings and no authoritative Capability Usage Report.
- **M26-M** — M26 reuses existing Authoring/Compiler/Project parsing and validation; no regex/keyword/browser feature scanner exists.
- **M26-N** — the report exposes deterministic entity profiles for the initial M26 entity kinds using existing canonical semantic identities where available.
- **M26-O** — the report exposes deterministic static relationships for module dependency, Observation->Role, Condition->Observation, Operation->Role, Procedure->Operation/Condition, deployment binding, and Analysis rule record-type relationships as applicable.
- **M26-P** — Procedure relationship evidence preserves exact step position without inventing or overloading ProcedureInstanceId, OperationInvocationId, CorrelationSequence, or another runtime identity.
- **M26-Q** — per-Operation and per-Condition Procedure reference counts are available, and zero references are not labeled as proof that the entity is unused.
- **M26-R** — required Procedure shape metrics include step/invoke/await/bounded-await/complete/fail counts, max step count, max bounded logical duration, and distinct referenced Operation/Condition counts.
- **M26-S** — required Project metrics include deployment binding/Safety-fact counts and Analysis rule totals/by-kind counts.
- **M26-T** — required generated executable metrics include network neuron/synapse/sensory-binding/action-binding counts.
- **M26-U** — reachability, zero-delay-cycle, resource-contention, and module-dependency metrics reuse the existing M7 NetworkVerificationReport and do not duplicate M7 algorithms or GNG5xxx diagnostics.
- **M26-V** — NotUsed capability rows produce no compiler warning/error and do not alter Advisory/Strict verification behavior.
- **M26-W** — canonical JSON serialization is deterministic, versioned, UTF-8, stable-order, and excludes current time, random IDs, process identity, absolute source paths, and ProjectSession revision.
- **M26-X** — semantically equivalent inputs differing only in path/comments/whitespace and irrelevant source ordering produce byte-identical canonical Capability Usage Report JSON where existing language semantics consider them equivalent.
- **M26-Y** — human-readable report ordering is deterministic and makes Used, NotUsed, NotApplicable, and Undetermined visually/textually distinct without assigning severity to NotUsed.
- **M26-Z** — `ganglion capabilities <input>... [--format text|json]` reuses existing deterministic CLI source discovery, writes no source/generated file, and is not a build/deployment prerequisite.
- **M26-AA** — a Project Document input is analyzed as one self-contained Project and cannot be mixed with standalone source inputs in one report.
- **M26-AB** — `GET /api/project/capabilities` is read-only, analyzes the current ProjectSession revision server-side, and performs no Save, Build, activation, LocalCore command, or file write.
- **M26-AC** — an invalid current Project draft does not return a fabricated authoritative profile; existing Project diagnostics remain visible.
- **M26-AD** — the Web Profile surface consumes typed JSON only; browser JavaScript does not parse or serialize `.ganglion`.
- **M26-AE** — the Profile UI follows `DESIGN.md`, presents capability inventory/structure without a completion gauge/percentage/ranking, treats NotUsed as neutral information, and explicitly separates Project Profile from Live execution state.
- **M26-AF** — the existing M24 Analysis page remains the M19 rule-authoring surface; M26 Profile does not redefine Analysis rule semantics or verifier results.
- **M26-AG** — `Ganglion.Analysis` gains no Runtime/Hosting/Control/Safety/Hardware/Production/LocalCore mutation dependency; M19 observer independence remains intact.
- **M26-AH** — M26 introduces CapabilityCatalogVersion 1 and CapabilityUsageReportContractVersion 1 while Runtime SemanticVersion remains `0.4`.
- **M26-AI** — Runtime snapshot, Authoring v1/v2 semantics, Project Format v1, compiled artifact schemas 2/3/4, Deployment Manifest, recovery/checkpoint contracts, ExecutionLog schema 1, Analysis Pattern contracts, and LocalCore contracts remain compatible.
- **M26-AJ** — deterministic tests cover every initial catalog capability at least once as Used and at least one applicable NotUsed case per capability group.
- **M26-AK** — tests prove generated Equipment/Procedure lowering does not falsely mark low-level v1 capabilities Used.
- **M26-AL** — tests prove zero Procedure reference count is reported descriptively without an unused/dead warning.
- **M26-AM** — tests cover invalid input, mixed Project/standalone input, duplicate catalog IDs, assessment invariant violations, and deterministic serialization.
- **M26-AN** — WebApi tests cover current-revision profile refresh, invalid-draft behavior, read-only behavior, and Project/Live visual/state separation.
- **M26-AO** — full M1-M25 regression suite remains green.
- **M26-AP** — Cross-run Determinism and Performance Characterization gates remain green.
- **M26-AQ** — final acceptance evidence records catalog/report/API/version impacts and explicitly records all unchanged runtime/recovery/log/Safety contracts.
