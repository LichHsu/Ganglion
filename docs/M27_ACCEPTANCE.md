# M27 Acceptance — Design–Execution Evidence Reconciliation

**Status:** PASS — M27-A through M27-AP satisfied  
**Owner:** `docs/SDD/34_DESIGN_EXECUTION_EVIDENCE_RECONCILIATION.md`  
**Architecture:** `docs/ADR/ADR-033-design-execution-evidence-reconciliation.md`  
**Research basis:** `docs/M27_CANDIDATE_DESIGN_EXECUTION_EVIDENCE.md`, `docs/M27_OVERENGINEERING_REVIEW.md`

- **M27-A** — M27 accepts exactly one valid `ganglion project 1` input plus one frozen `.gnglog`; the Project must contain Analysis v1 and is validated/generated through the existing M23 path.
- **M27-B** — the current Project is analyzed through M26 without redefining Capability Usage semantics or modifying CapabilityUsageReportContractVersion 1.
- **M27-C** — the generated Project Analysis Pattern is the exact M19 pattern over the current canonical target artifact; M27 does not invent a second target-binding mechanism.
- **M27-D** — execution-log parsing, UTF-8/canonical-line validation, hash-chain validation, generic conformance, target-artifact validation, and pattern evaluation reuse M19 StaticLogVerifier authority.
- **M27-E** — verifier/reconciler internals share one canonical parsed-record pipeline; M27 does not duplicate the log parser or verifier algorithms.
- **M27-F** — an authoritative reconciliation report is emitted only when immutable-log IntegrityStatus is Pass and M26 ArtifactVersion/NetworkVersion, generated target artifact/pattern identity, and log ArtifactActivated identity agree exactly.
- **M27-G** — artifact identity mismatch never falls back to names, payloads, resources, paths, timestamps, or heuristic similarity.
- **M27-H** — M27 introduces DesignExecutionEvidenceReportContractVersion 1 as an independent offline report contract.
- **M27-I** — Runtime SemanticVersion remains `0.4`, ExecutionLogSchemaVersion remains `1`, LogVerifierContractVersion remains `1`, Analysis Pattern versions remain `1`, and compiled artifact schemas remain 2/3/4.
- **M27-J** — Observation evidence maps canonical Equipment Observation InputBindingId only to `SemanticInputAccepted.bindingId`.
- **M27-K** — each supported Observation resolves to Observed when one or more direct matching records exist, otherwise NotObservedInEvidence when evidence is Complete.
- **M27-L** — Observation record sequences are distinct, ascending, deterministic, and refer only to the supplied immutable log.
- **M27-M** — Operation evidence maps canonical Equipment Operation ActionBindingIds to `ActionIntentProduced.bindingId`.
- **M27-N** — Operation lifecycle evidence follows only existing explicit `intentId` / `executionId` references across ArbitrationDecision, SafetyDecision, ActionDispatched, and ActionOutcomeAccepted records.
- **M27-O** — Operation reconciliation does not reinterpret arbitration, Safety, dispatch, or outcome status; it reports existing immutable facts and record locations.
- **M27-P** — an Operation with no matching ActionIntentProduced is NotObservedInEvidence, not unused, unreachable, untested, failed, or never executed.
- **M27-Q** — AnalysisRule evidence uses exact M19 RuleId identity.
- **M27-R** — when M19 PatternStatus is NotEvaluated, including GenericStatus failures with intact log integrity/target identity, each Project Analysis rule is NotEvaluated while direct immutable Observation/Operation evidence may still be reported.
- **M27-S** — otherwise a rule with exact M19 Pattern findings is Fail, and a rule with no Pattern finding is Pass; M27 runs no second rule engine.
- **M27-T** — M27 carries through existing M19 finding record sequences without inventing synthetic violating records.
- **M27-U** — EvidenceAvailability and ObservationState are separate dimensions; Observed requires Complete evidence plus direct records, NotObservedInEvidence requires Complete evidence plus zero direct records, and Unavailable requires Undetermined.
- **M27-V** — Undetermined is never silently converted to NotObservedInEvidence.
- **M27-W** — M27 v1 does not claim ProcedureDefinition/ProcedureInstance/OperationInvocation/Step execution from current log evidence.
- **M27-X** — M27 v1 does not reconstruct Condition Satisfied/Unsatisfied/Unknown from spikes, inputs, time, or replay.
- **M27-Y** — M27 does not assign runtime observation state to the full M26 Capability Catalog and does not treat compiler-generated runtime structure as authored capability exercise.
- **M27-Z** — the canonical evidence JSON is deterministic, versioned, UTF-8 without BOM, fixed-order, invariant-formatted, and excludes current time, random/process/machine/user identity, absolute paths, and ProjectSession revision.
- **M27-AA** — byte-identical Project/log evidence produces byte-identical canonical JSON across repeated runs and culture/timezone differences.
- **M27-AB** — text output is deterministic and clearly distinguishes Observed, NotObservedInEvidence, Undetermined, Pass, Fail, and NotEvaluated without assigning severity to NotObservedInEvidence.
- **M27-AC** — `ganglion evidence <project.ganglion> --log <execution.gnglog> [--format text|json]` is read-only, writes no generated/report files, performs no activation/LocalCore call, and rejects unsupported output/report options.
- **M27-AD** — invalid Project, absent Analysis section, malformed/noncanonical log, invalid hash chain/IntegrityStatus failure, or exact target identity mismatch produces no authoritative DesignExecutionEvidenceReport; unrelated GenericStatus or PatternStatus failures remain report data.
- **M27-AE** — successful CLI reconciliation is not converted into a conformance/coverage gate; once canonical integrity and exact target identity permit a report, Observed/NotObserved counts plus M19 Generic/Pattern Pass/Fail/NotEvaluated content do not change M27 success or create a quality score/recommendation.
- **M27-AF** — no WebApi/UI surface is required in v1; browser code remains unchanged by the milestone unless a later reviewed slice explicitly promotes it.
- **M27-AG** — M27 adds no Runtime/Hosting/Control/Safety/Hardware/Production/LocalCore/LocalHost/Vendor execution dependency or callback to evidence analysis.
- **M27-AH** — no ExecutionLog record type/schema change is introduced.
- **M27-AI** — no database/history/cross-run aggregation, graph/query framework, background watcher, agent protocol, or automatic source modification is introduced.
- **M27-AJ** — tests cover positive Observation evidence, absent Observation evidence, positive Operation/lifecycle evidence, absent Operation evidence, rule Pass/Fail/NotEvaluated association, and all invariant states.
- **M27-AK** — tests cover wrong Project/log artifact, wrong network/artifact identity, noncanonical/tampered log, unknown/unmatched bindings, and prove no heuristic fallback.
- **M27-AL** — tests prove Procedure/Condition non-inference even when indirect runtime records could tempt reconstruction.
- **M27-AM** — `Ganglion.LogVerifier` remains independent from LocalHost/Production/Runtime/Control/Safety/Hardware/Vendor execution assemblies and M19 verification behavior remains regression-identical.
- **M27-AN** — full M1-M26 regression remains green.
- **M27-AO** — Cross-run Determinism and Performance Characterization gates remain green.
- **M27-AP** — final acceptance evidence records M27 report/CLI/dependency/version impacts and explicitly records all unchanged Runtime/Safety/recovery/ExecutionLog/M26 contracts.
