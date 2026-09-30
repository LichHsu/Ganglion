# M28 Acceptance — Product Activation Context

**Status:** Proposed
**Owner:** docs/SDD/35_PRODUCT_ACTIVATION_CONTEXT.md
**Research basis:** RFC-008 / RN-049 / RN-050 / RN-053 / RN-054 / RN-055

- **M28-A** — canonical ProductParameterSetId and immutable ProductParameterSet contracts exist.
- **M28-B** — ProductParameterSet v1 supports only explicit Boolean, Int64, Decimal, and String scalar bindings.
- **M28-C** — ProductParameterSet rejects undeclared/missing names, wrong kinds, out-of-domain values, I2 bindings, duplicate names, invalid scalar encodings, and supplied-ID/content mismatch under SDD 35 section 4.
- **M28-D** — SDD 35 section 4.2 canonical bytes and schema-bound content addressing produce identical IDs for equivalent content, distinct inputs for changed content, and fail closed on detected same-ID/different-content conflicts.
- **M28-E** — M28 preserves I2 machine semantic configuration vs I4 ProductParameterSet separation.
- **M28-F** — ProductParameterSet cannot mutate Safety policy/authority or active machine semantic configuration.
- **M28-G** — the sole owning-session PrepareJob allocator and checkpoint-lineage UInt64 sequence follow SDD 35 section 7; activation/restore never allocate, validation rejection consumes no sequence, and overflow fails before mutation.
- **M28-H** — PrepareJob returns only after complete immutable context and its next sequence are atomically persisted; activation uses that exact ID/context.
- **M28-I** — one M28 JobExecution activates exactly one top-level ProcedureInstance.
- **M28-J** — Job activation reuses M25 StartProcedure and does not implement a second Procedure/Runtime scheduler.
- **M28-K** — the owning session has at most one Prepared or Active Job; second preparation and duplicate activation allocate no additional Job/Procedure occurrence.
- **M28-L** — invalid parameter set, unknown/ambiguous Procedure, incompatible artifact identity, or failed Procedure activation fails admission.
- **M28-M** — Job lifecycle is bounded to Prepared / Active / Closed and introduces no cancel/pause/retry/reschedule semantics.
- **M28-N** — Procedure Completed deterministically closes Job as Completed.
- **M28-O** — Procedure Failed deterministically closes Job as Failed and preserves failure reason.
- **M28-P** — Job completion cannot bypass or upgrade Safety, lifecycle, effect, or recovery truth.
- **M28-Q** — admitted ProductParameterSet identity and values cannot change during one JobExecution.
- **M28-R** — active Job execution never polls mutable UI/database/queue/catalog state for semantic values.
- **M28-S** — restore preserves Prepared/Active/Closed Job context, schema/content identity, the next occurrence counter, and reciprocal ownership; Prepared restore creates no Procedure and Active restore preserves the existing occurrence.
- **M28-T** — restart does not re-read latest recipe/product state into an already-started Job.
- **M28-U** — restart before/after Procedure Operation dispatch preserves M13-M25 no-duplicate-dispatch guarantees.
- **M28-V** — recovery ambiguity fails closed and does not allocate replacement Job/Procedure occurrence identity.
- **M28-W** — deterministic read state exposes JobExecutionId, Job state, ProductParameterSetId, canonical bindings, target Procedure, ProcedureInstanceId, and terminal result.
- **M28-X** — no correlation/request/transport identity is overloaded as JobExecutionId.
- **M28-Y** — initiator/product/order references are attribution only and never cached physical authority.
- **M28-Z** — Runtime SemanticVersion remains 0.4.
- **M28-AA** — M19 verifier independence remains unchanged unless separately governed log additions are explicitly accepted.
- **M28-AB** — M26 static Capability Usage Profile semantics are unchanged.
- **M28-AC** — M27 NotObservedInEvidence semantics are unchanged.
- **M28-AD** — M28 adds no parameter substitution, arbitrary expressions, Job queue, scheduler, multi-Job concurrency, Alarm, Commissioning, Teach storage, Jog, database, RBAC, MES, remote API, or hardware work.
- **M28-AE** — deterministic tests cover parameter canonicalization, duplicate binding rejection, Job activation, Procedure completion/failure mapping, duplicate activation rejection, and incompatible context rejection.
- **M28-AF** — fault-injection tests cover preparation/activation/terminal checkpoint failures and crash boundaries; durable state never contains partial Job/Procedure ownership, persistence failure forbids progression, and stale-checkpoint external-dispatch safety is preserved.
- **M28-AG** — full M1-M27 regression suite remains green.
- **M28-AH** — Cross-run Determinism and Performance Characterization gates remain green.
- **M28-AI** — final acceptance evidence records checkpoint/log/artifact/schema impacts, explicitly stating unchanged contracts where applicable.
- **M28-AJ** — immutable I1 I4 schema identity/declarations and any authoring/artifact/checkpoint format impacts are governed before coding; activation and terminal ownership use the shared production fence specified in SDD 35 sections 8–11.
