# M28 Acceptance — Product Activation Context

**Status:** Proposed
**Owner:** docs/SDD/35_PRODUCT_ACTIVATION_CONTEXT.md
**Research basis:** RFC-008 / RN-049 / RN-050 / RN-053 / RN-054 / RN-055

- **M28-A** — canonical ProductParameterSetId and immutable ProductParameterSet contracts exist.
- **M28-B** — ProductParameterSet v1 supports only explicit Boolean, Int64, Decimal, and String scalar bindings.
- **M28-C** — ProductParameterSet rejects empty identity, duplicate parameter names, invalid scalar encodings, and ambiguous values.
- **M28-D** — canonical ProductParameterSet identity/content is culture-, path-, time-, iteration-, and UI-independent.
- **M28-E** — M28 preserves I2 machine semantic configuration vs I4 ProductParameterSet separation.
- **M28-F** — ProductParameterSet cannot mutate Safety policy/authority or active machine semantic configuration.
- **M28-G** — JobExecutionId is explicit deterministic semantic occurrence identity and is not a transport/UI/process/random identity.
- **M28-H** — JobActivationContext immutably binds JobExecutionId, ProductParameterSet, target ProcedureDefinitionId, and active artifact/equipment identity context.
- **M28-I** — one M28 JobExecution activates exactly one top-level ProcedureInstance.
- **M28-J** — Job activation reuses M25 StartProcedure and does not implement a second Procedure/Runtime scheduler.
- **M28-K** — M28 permits at most one Active JobExecution in the owning session.
- **M28-L** — invalid parameter set, unknown/ambiguous Procedure, incompatible artifact identity, or failed Procedure activation fails admission.
- **M28-M** — Job lifecycle is bounded to Prepared / Active / Closed and introduces no cancel/pause/retry/reschedule semantics.
- **M28-N** — Procedure Completed deterministically closes Job as Completed.
- **M28-O** — Procedure Failed deterministically closes Job as Failed and preserves failure reason.
- **M28-P** — Job completion cannot bypass or upgrade Safety, lifecycle, effect, or recovery truth.
- **M28-Q** — admitted ProductParameterSet identity and values cannot change during one JobExecution.
- **M28-R** — active Job execution never polls mutable UI/database/queue/catalog state for semantic values.
- **M28-S** — recovery preserves the same JobExecutionId, ProductParameterSet identity/values, ProcedureDefinitionId, and ProcedureInstanceId.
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
- **M28-AF** — recovery tests cover active Job checkpoint/restore and stale-checkpoint external-dispatch safety.
- **M28-AG** — full M1-M27 regression suite remains green.
- **M28-AH** — Cross-run Determinism and Performance Characterization gates remain green.
- **M28-AI** — final acceptance evidence records checkpoint/log/artifact/schema impacts, explicitly stating unchanged contracts where applicable.
