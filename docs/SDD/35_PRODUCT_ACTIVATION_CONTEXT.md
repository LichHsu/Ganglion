# Product Activation Context — M28

**Status:** Proposed / implementation gate
**Date:** 2026-09-29
**Runtime SemanticVersion:** remains 0.4
**Acceptance gate:** docs/M28_ACCEPTANCE.md
**Research basis:** RFC-008, RN-049, RN-050, RN-053, RN-054, RN-055

## 1. Purpose

M28 promotes the research-complete first Product Engineering activation boundary into one bounded pure-software semantic slice.

~~~text
ProductParameterSet
    + JobActivationContext
    -> JobExecution
    -> exactly one top-level ProcedureInstance
    -> existing Operation / ActionIntent / Safety / recovery path
~~~

M28 binds immutable product/job context to one already-supported Procedure occurrence without creating a second workflow engine.

## 2. Authority boundary

Product state may choose or request work, but Product/Job semantics have no physical authority.

Every physical action still follows:

~~~text
JobExecution
    -> top-level ProcedureInstance
    -> OperationInvocation
    -> ActionIntent
    -> arbitration
    -> fresh Safety
    -> dispatch / recovery / effect evidence
~~~

M28 MUST NOT:
- issue hardware commands directly;
- bypass Procedure, ActionIntent, arbitration, Safety, dispatch, or recovery;
- treat ProductParameterSet selection as Safety authorization;
- turn a Job queue or scheduler into Runtime semantic state;
- read mutable product/UI/database state after Job activation to redefine an active Job.

## 3. First canonical model

~~~text
ProductParameterSetId
ProductParameterSet
JobExecutionId
JobActivationContext
JobExecutionState
JobExecutionResult
~~~

A JobExecution activates exactly one top-level ProcedureDefinition and owns exactly one resulting ProcedureInstance occurrence.

First lifecycle:

~~~text
Prepared
Active
Closed
~~~

No cancellation, pause, retry, reschedule, multi-Procedure atomic Job, queue, or priority semantics exist in M28.

## 4. ProductParameterSet

A ProductParameterSet is an immutable identity-bearing set of canonical product/job values.

M28 v1 value domain is intentionally bounded to deterministic scalar values:

~~~text
Boolean
Int64
Decimal
String
~~~

Each binding has a stable ordinal parameter name, explicit scalar kind, canonical value, no ambient default lookup, and no mutable in-place update.

A valid ProductParameterSet MUST:
- bind the target's immutable I1-declared I4 parameter schema as specified below;
- have the content-derived identity specified below;
- contain unique parameter names using ordinal comparison;
- preserve canonical deterministic ordering;
- reject invalid scalar encodings;
- be immutable after construction.

### 4.1 Declaration binding and admission

The schema is the immutable I1 parameter declaration for the target top-level Procedure, bound to the active EquipmentDefinitionVersion and ArtifactVersion. Its identity is the tuple (EquipmentDefinitionVersion, ArtifactVersion, ProcedureDefinitionId); changing a declaration requires a new semantic/artifact identity. The admitted context MUST preserve this tuple and the exact declaration used for validation.

Each declaration specifies an ordinal name, one v1 scalar kind, I4 classification, and an explicit allowed domain. Boolean permits both values or an explicit subset; Int64/Decimal use inclusive lower/upper bounds within their scalar domain; String permits all valid strings or an explicit ordinal set. All declared bindings are required in v1; optional bindings and implicit defaults are not authorized.

PrepareJob MUST reject unknown names, missing declared bindings, kind mismatches, values outside the declared domain, and declarations classified as I2. An empty binding set is valid only for an explicitly empty I4 schema. ActivateJob MUST verify that the frozen schema/target/artifact identity still matches the active context.

Schema metadata is static definition context, not an arbitrary caller-supplied dictionary or mutable product-service lookup. If the current authoring/artifact model cannot carry these declarations, its owning specifications and versioned formats MUST be updated before implementation; existing artifacts MUST NOT be silently reinterpreted as declaring arbitrary I4 parameters.

### 4.2 Canonical content identity

ProductParameterSetId MUST be the lowercase hexadecimal SHA-256 digest of the following canonical bytes, prefixed with `pps1:`.

Encode each token as an unsigned 64-bit little-endian UTF-8 byte length followed by its strict UTF-8 bytes. The ordered token sequence is:
1. the domain/version token `Ganglion.ProductParameterSet.v1`;
2. the schema identity's EquipmentDefinitionVersion, ArtifactVersion, and ProcedureDefinitionId, using their canonical representations;
3. the binding count as invariant unsigned decimal text;
4. for each binding in ordinal name order: name, exact kind token (`Boolean`, `Int64`, `Decimal`, or `String`), and canonical scalar text.

Boolean text is `true` or `false`. Int64 uses invariant base-10 text without a plus sign or leading zeros; zero is `0`. Decimal uses exact System.Decimal-range values, invariant plain base-10 text without exponent or plus sign, removes fractional trailing zeros and an empty decimal point, and canonicalizes negative zero to `0`. String preserves its exact Unicode scalar sequence without normalization; invalid surrogate sequences are rejected. Names use the same strict string encoding. Length prefixes prevent delimiter ambiguity.

Construction MUST compute the ID from validated bindings; admission and restore MUST recompute and verify any supplied/persisted ID. Equivalent canonical content has the same ID; a changed schema, name, kind, or canonical value changes the digest input. A detected same-ID/different-content conflict MUST fail closed rather than overwrite existing content. Attribution/product/order strings do not participate in parameter-set identity.

M28 does not authorize parameter substitution into Operation payloads, dynamic topology, or mutable machine configuration. Parameter bindings are admitted immutable Job context/evidence in this slice.

## 5. I2 / I4 separation

M28 preserves the RFC-008 split:

~~~text
I2 MachineSemanticConfiguration
    !=
I4 ProductParameterSet / Job invocation context
~~~

ProductParameterSet MUST NOT change deployed Network/Artifact semantics in place, change SafetyPolicy identity, alter machine debounce/watchdog/control tuning, or become a generic mutable configuration dictionary.

## 6. JobActivationContext

JobActivationContext is complete before activation and contains at minimum:
- JobExecutionId;
- ProductParameterSet identity/content;
- target top-level ProcedureDefinitionId;
- active EquipmentDefinitionVersion;
- active ArtifactVersion / NetworkVersion context available from the activated artifact;
- optional initiator attribution string;
- optional product/order reference string.

Initiator/product references are attribution only. They are not cached actuation authority.

JobActivationContext becomes complete and immutable when PrepareJob crosses its checkpoint fence, before activation. It includes the schema identity/declaration from section 4.1 and the semantic occurrence sequence from section 7. Activation MUST NOT allocate or replace its JobExecutionId or parameter bindings.

## 7. JobExecution identity

JobExecutionId is deterministic semantic occurrence identity.

It MUST NOT derive from wall clock, random GUID, process ID, transport request ID, UI object identity, or ambient mutable storage. The explicitly governed checkpoint counter below is authoritative occurrence state, not ambient product-service storage.

The owning session's Job admission boundary is the sole allocator. PrepareJob validates the complete request and the single-job slot before allocating the next positive UInt64 JobOccurrenceSequence. The counter is scoped to the owning session's persisted checkpoint lineage, starts at 1 for a fresh session, and is distinct from M25 Procedure activationSequence and transport/request counters. IDs are scoped to that lineage; cross-session/global uniqueness is not claimed.

JobExecutionId is `job1:` plus the lowercase hexadecimal SHA-256 digest of length-prefixed strict UTF-8 tokens encoded as in section 4.2: `Ganglion.JobExecution.v1`, EquipmentDefinitionVersion, ArtifactVersion, NetworkVersion, ProcedureDefinitionId, ProductParameterSetId, and JobOccurrenceSequence in invariant unsigned decimal text.

PrepareJob atomically persists the immutable Prepared context and next counter value before returning success. Validation rejection consumes no sequence. Overflow rejects preparation before mutation; sequences MUST NOT wrap or be reused in the lineage. Persistence failure faults the host and returns no success; recovery uses only the last authoritative checkpoint.

Only one Prepared or Active Job may occupy the v1 slot; a second PrepareJob is rejected without allocation. Activation consumes the existing Prepared context. Duplicate activation is rejected without allocating another Job or Procedure, including a second activation of a Closed occurrence. A rejected activation leaves the Prepared context unchanged unless the host faults; it introduces no automatic retry or replacement occurrence. A Closed Job releases the slot for a newly prepared occurrence with the next sequence.

Restore preserves Prepared/Active/Closed context and the next counter, and MUST NOT reset or reallocate them. Equivalent admitted preparation sequences from equivalent checkpoint-lineage state and canonical context MUST reproduce equivalent identities. Independent fresh sessions may repeat scoped IDs; aggregation MUST retain session-lineage provenance rather than claim global uniqueness.

## 8. Activation

~~~text
Immutable, checkpointed Prepared context
    -> revalidate active artifact/schema/context and single-job slot
    -> create one top-level Procedure occurrence through the M25 activation path
    -> bind Job -> ProcedureInstanceId and Procedure -> owning JobExecutionId
    -> atomically persist both sides and Active state in one checkpoint
    -> publish activation success
    -> permit existing Procedure progression
~~~

Activation MUST fail before visible success if parameter set is invalid, target Procedure is unknown/ambiguous, active artifact identity does not match requested context, Procedure activation fails, or another incompatible active Job already owns the single-job M28 slot.

M28 permits at most one Prepared or Active JobExecution per owning session. Preparation is the single bounded admission slot, not a queue.

The M28 activation adapter MUST reuse M25 Procedure construction/identity semantics inside the existing production checkpoint boundary. It MUST NOT call the current publicly checkpointing StartProcedure, allow its Procedure-only checkpoint to commit, and then persist Job ownership in a second call. Stage the ownership relation before one shared commit; no Operation admission, external dispatch, or caller-visible activation success is permitted before that commit.

Validation/Procedure construction failure before commit leaves no durable active ownership. Checkpoint failure faults the host, exposes no success, and forbids further progression until normal recovery. Recovery may observe only the previously committed Prepared state or the complete active Job/Procedure relation; missing, contradictory, or partial ownership fails closed. Terminal Job state derived from Procedure MUST also cross the same checkpoint as the Procedure terminal state before visible success.

## 9. Procedure ownership

Job is context, not execution semantics. For a Job-owned Procedure, ownership is a durable one-to-one relation in both directions; neither side may be committed alone.

M28 MUST reuse M25. Job does not independently implement step ordering, await semantics, logical deadlines, Operation invocation, ActionIntent projection, Safety evaluation, or dispatch/recovery.

## 10. Terminal mapping

A JobExecution closes exactly once.

~~~text
Procedure Completed -> Job Closed(Completed)
Procedure Failed    -> Job Closed(Failed)
~~~

The Job MUST preserve the Procedure terminal result/reason and MUST NOT upgrade Safety, effect, or recovery truth.

## 11. Recovery

Recovery MUST validate the schema/content digest, occurrence counter, and reciprocal Job/Procedure ownership before allowing progression. A Prepared Job restores as Prepared without creating a Procedure. A committed Active Job restores its existing Procedure; restore is not activation.

Across restart, recovery MUST preserve the same JobExecutionId, ProductParameterSet identity/values, target Procedure identity, ProcedureInstanceId, and terminal/non-terminal Job state.

Recovery MUST NOT read a current recipe from UI/database and rebind an active historical Job, allocate a replacement ProcedureInstance for an already-active recovered Job, duplicate an external action, or bypass M13-M25 recovery/reconciliation gates.

## 12. Evidence/read model

M28 must expose deterministic read state sufficient to distinguish JobExecutionId, Job lifecycle state, ProductParameterSetId, canonical admitted parameter bindings, target ProcedureDefinitionId, owned ProcedureInstanceId, and terminal Job result/reason.

No existing unrelated ID may be overloaded as JobExecutionId.

## 13. Public/API boundary

M28 may expose a minimal caller-facing surface conceptually equivalent to PrepareJob, ActivateJob, DescribeJob, with execution continuing through the existing Procedure path. PrepareJob accepts target/context/parameter input without a caller-selected JobExecutionId and returns the checkpointed immutable context. ActivateJob identifies that stored Prepared occurrence and MUST reject a caller-modified context. DescribeJob is read-only; transport request identities do not provide semantic deduplication.

No queue, scheduler, MES, database, remote API, multi-user service, RBAC system, or product catalog is authorized.

## 14. Product-service separation

P0/P1 product state remains outside NCS control semantics. Only explicitly admitted immutable JobActivationContext becomes P2 control-relevant context.

Runtime/Procedure MUST NOT poll product services for current recipe, queue, operator, or mode state.

## 15. Determinism

Equivalent admitted M28 context plus equivalent active artifact/procedure state MUST produce equivalent ProductParameterSet canonical identity, JobExecutionId, ProcedureInstance binding, lifecycle transitions, terminal result, checkpoint/recovery result, and canonical read output.

Determinism MUST NOT depend on culture, timezone, filesystem path, dictionary iteration, UI timing, wall clock, randomness, or thread scheduling.

## 16. Compatibility

M28 must preserve M1-M27 behavior, Runtime SemanticVersion 0.4, M25 Procedure authority and recovery, M13-M16 no-duplicate-dispatch guarantees, Safety authority, LocalCore Owner/Client placement, M19 verifier independence, M26/M27 report semantics, and the deployment/hardware pause.

## 17. Explicit non-scope

M28 does not add:
- parameter substitution into Operation payloads;
- arbitrary expressions;
- mutable ProductParameterSet;
- machine semantic configuration hot-switching;
- Job queue;
- scheduler/priority;
- multiple concurrent Jobs;
- multiple top-level Procedures per Job;
- cancellation/pause/retry;
- Alarm engine;
- CommissioningSession;
- Teach storage;
- hold-to-run Jog;
- recipe database/catalog service;
- RBAC/user management;
- MES/SECS integration;
- remote management;
- hardware/vendor work;
- Web UI.

## 18. Implementation order

1. commit SDD + acceptance + ADR;
2. define canonical ProductParameterSet scalar model and identity;
3. define JobExecutionId / JobActivationContext / lifecycle contracts;
4. integrate atomic Job/Procedure ownership with existing M25 activation and its checkpoint fence before permitting progression;
5. map Procedure terminal state to Job terminal state;
6. validate Prepared/Active/Closed recovery, occurrence counters, and reciprocal ownership through the existing persistence fence;
7. expose deterministic read/admission surface;
8. add identity, activation, terminal, recovery, and no-duplicate-dispatch tests;
9. run full M1-M27 regression and close acceptance evidence.

## 19. Stop conditions

Stop implementation and revise specification if work requires a second workflow engine, direct Job-to-Operation or Job-to-hardware bypass, mutable recipe reads during an active Job, ProductParameterSet changing Safety authority, implicit retry/cancel/reschedule, wall-clock lifecycle semantics, ambiguous Job/Procedure identity, unsafe recovery, Runtime semantic change without governance, or database/queue/scheduler/remote/hardware scope.

## 20. Exit

M28 exits only when every item in docs/M28_ACCEPTANCE.md passes with full M1-M27 regression green and all checkpoint/log/artifact/schema impacts are explicitly recorded.

## 21. Specification impacts before implementation

This PR defines admission contracts only; it does not claim that existing authoring/artifact/checkpoint formats already implement them. Before adding semantic code, record the exact authoring/artifact representation of I1 I4 declarations and the checkpoint representation of Prepared context, JobOccurrenceSequence, reciprocal ownership, and terminal state. Update the affected owning format specifications and compatibility/migration rules in the same implementation work item. A checkpoint with missing required M28 ownership/counter/schema data MUST NOT be silently treated as a valid active Job checkpoint.

Runtime SemanticVersion remains 0.4. No new ExecutionLog records, parameter consumption/substitution, or changes to M19/M26/M27 report semantics are authorized by these admission rules. Any required log/schema expansion must be governed separately before implementation. Existing M27 closure and final evidence remain complete.
