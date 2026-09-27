# M27 Final Acceptance Evidence — Design–Execution Evidence Reconciliation

**Status:** PASS — M27-A through M27-AP satisfied  
**Closure date:** 2026-09-27  
**Owner:** `docs/SDD/34_DESIGN_EXECUTION_EVIDENCE_RECONCILIATION.md`  
**Acceptance:** `docs/M27_ACCEPTANCE.md`  
**Architecture:** `docs/ADR/ADR-033-design-execution-evidence-reconciliation.md`

## Final implementation

M27 adds deterministic, read-only reconciliation between one valid Project/M26 capability profile and one frozen immutable execution log.

Delivered surfaces:

```text
DesignExecutionEvidenceReportContractVersion 1
DesignExecutionReconciler
Observation evidence
Operation + explicit intent lifecycle evidence
AnalysisRule verification association
canonical JSON + deterministic text serialization
ganglion evidence <project.ganglion> --log <execution.gnglog> [--format text|json]
```

M27 reuses the M19 canonical parsed-log and verification authority. Exact artifact/binding/rule identities are required. Missing direct evidence remains `NotObservedInEvidence`; Procedure and Condition execution are not inferred.

## Acceptance evidence

- **M27-A through E** — Project v1 + Analysis v1, M26 capability analysis, generated M19 pattern, and the shared canonical execution-log pipeline are reused without a second parser or verifier.
- **M27-F / G** — authoritative reports require canonical integrity and exact capability/pattern/log target identity. Identity failure produces no partial report and never falls back to names, resources, payloads, paths, timestamps, or fuzzy matching.
- **M27-H / I** — DesignExecutionEvidenceReportContractVersion 1 is additive. Runtime SemanticVersion remains `0.4`; ExecutionLog schema and existing artifact/report contracts are unchanged.
- **M27-J through L** — Observation evidence joins exact InputBindingId to `SemanticInputAccepted.bindingId`; record sequences are distinct, sorted, and immutable-log derived.
- **M27-M through P** — Operation evidence joins exact ActionBindingId to `ActionIntentProduced.bindingId`, then follows only explicit intent/execution lifecycle identities. Missing intent evidence remains descriptive negative evidence.
- **M27-Q through T** — AnalysisRule evidence reuses exact M19 RuleId findings and Pass/Fail/NotEvaluated semantics. Generic verification failure leaves direct evidence available while rules become NotEvaluated.
- **M27-U through Y** — availability and observation state remain separate; Procedure/Condition execution is not reconstructed and compiler-generated structure is not treated as authored runtime exercise.
- **M27-Z through AB** — canonical JSON and text are deterministic, fixed-order, culture-invariant, and free of time/process/path/session-revision identity. Repeated reconciliation/serialization tests require byte-equivalent output.
- **M27-AC through AE** — `ganglion evidence` is read-only. Successful identity reconciliation returns success independently of observation counts or M19 Generic/Pattern result and introduces no score or coverage gate.
- **M27-AF through AI** — no WebApi/UI, Runtime callback, ExecutionLog schema change, database/history, watcher, graph/query framework, agent protocol, or source mutation was introduced.
- **M27-AJ through AM** — positive, negative, identity, non-inference, rule-state, lifecycle, deterministic serialization, and CLI acceptance cases are covered; LogVerifier remains outside execution authority.
- **M27-AN** — full solution regression is green.
- **M27-AO** — the existing independent Cross-run Determinism gate remains green and M27's own report tests cover deterministic reconciliation. Performance Characterization passes with an explicit M27 reconciliation measurement.
- **M27-AP** — report/CLI/dependency/version impact and unchanged runtime/recovery/log/Safety/M26 contracts are recorded below.

## Implementation validation

Final functional/harness change set:

- CI run `36317615386` — PASS at `07639418319a7d01cfa162147c88b35953ee614d`; full solution regression and existing smokes green.
- Cross-run Determinism run `36303575672` — PASS. M27 does not modify Runtime/LocalHost/Virtual Vendor execution semantics; M27-specific deterministic transformation is independently covered by report acceptance tests.
- Performance Characterization run `36325867490` — PASS at `88f61b168f25661659a04e310eabd0ac2b594987`.
- Performance artifact `ganglion-performance-36325867490`, artifact id `10934375181`, digest `sha256:b2566fb18d2f32531f050f2ea8b790d405ef37ebf2dd2d8ef3a43485481167c5`.

M27 characterization sample:

```text
design-execution-evidence-reconciliation
operations: 50
elapsedMilliseconds: 112.589
operationsPerSecond: 444.09311744486587
allocatedBytes: 46757688
allocatedBytesPerOperation: 935153.76
checksum: 200
```

The performance result is observational only. It defines no semantic or regression threshold.

## Compatibility and version impact

| Contract / surface | M27 result |
| --- | --- |
| DesignExecutionEvidenceReportContractVersion | **new: 1** |
| CLI | additive read-only `evidence` command |
| Capability Catalog / Usage Report | **unchanged: 1 / 1** |
| Runtime SemanticVersion | **unchanged: 0.4** |
| Runtime snapshot format | **unchanged** |
| Project Document Format v1 | **unchanged** |
| Compiled artifact schemas | **unchanged: 2 / 3 / 4** |
| Deployment Manifest | **unchanged** |
| Safety authority | **unchanged** |
| Recovery/checkpoint contracts | **unchanged** |
| ExecutionLog schema | **unchanged: 1** |
| Analysis Source/Pattern semantics | **unchanged** |
| M19 verifier authority | **unchanged; reused** |
| LocalCore / LocalHost / Vendor execution | **unchanged** |
| WebApi / Web UI | **unchanged** |
| Deployment/hardware posture | **unchanged: paused** |

## Closure

M27 exits with M27-A through M27-AP satisfied.

Ganglion is complete through M27 and returns to maintenance-by-default. Deployment/hardware-dependent work remains paused until a concrete target/test environment and a separately governed specification/acceptance cycle exist. Any later feature milestone requires explicit promotion.
