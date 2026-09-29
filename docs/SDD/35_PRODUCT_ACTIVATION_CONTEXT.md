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
- have a non-empty stable identity;
- contain unique parameter names using ordinal comparison;
- preserve canonical deterministic ordering;
- reject invalid scalar encodings;
- be immutable after construction.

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

JobActivationContext becomes immutable when JobExecution becomes Active.

## 7. JobExecution identity

JobExecutionId is deterministic semantic occurrence identity.

It MUST NOT derive from wall clock, random GUID, process ID, transport request ID, UI object identity, or ambient mutable storage.

Equivalent activation sequence plus equivalent canonical target context MUST reproduce equivalent JobExecution identity.

## 8. Activation

~~~text
Prepared context
    -> validate active artifact/context
    -> allocate/bind JobExecutionId
    -> bind ProductParameterSet
    -> StartProcedure(top-level Procedure)
    -> bind resulting ProcedureInstanceId
    -> Active
~~~

Activation MUST fail before visible success if parameter set is invalid, target Procedure is unknown/ambiguous, active artifact identity does not match requested context, Procedure activation fails, or another incompatible active Job already owns the single-job M28 slot.

M28 permits at most one Active JobExecution per owning session.

## 9. Procedure ownership

Job is context, not execution semantics.

M28 MUST reuse M25. Job does not independently implement step ordering, await semantics, logical deadlines, Operation invocation, ActionIntent projection, Safety evaluation, or dispatch/recovery.

## 10. Terminal mapping

A JobExecution closes exactly once.

~~~text
Procedure Completed -> Job Closed(Completed)
Procedure Failed    -> Job Closed(Failed)
~~~

The Job MUST preserve the Procedure terminal result/reason and MUST NOT upgrade Safety, effect, or recovery truth.

## 11. Recovery

Across restart, recovery MUST preserve the same JobExecutionId, ProductParameterSet identity/values, target Procedure identity, ProcedureInstanceId, and terminal/non-terminal Job state.

Recovery MUST NOT read a current recipe from UI/database and rebind an active historical Job, allocate a replacement ProcedureInstance for an already-active recovered Job, duplicate an external action, or bypass M13-M25 recovery/reconciliation gates.

## 12. Evidence/read model

M28 must expose deterministic read state sufficient to distinguish JobExecutionId, Job lifecycle state, ProductParameterSetId, canonical admitted parameter bindings, target ProcedureDefinitionId, owned ProcedureInstanceId, and terminal Job result/reason.

No existing unrelated ID may be overloaded as JobExecutionId.

## 13. Public/API boundary

M28 may expose a minimal caller-facing surface conceptually equivalent to PrepareJob, ActivateJob, DescribeJob, with execution continuing through the existing Procedure path.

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
4. integrate one Active JobExecution with existing M25 Procedure activation;
5. map Procedure terminal state to Job terminal state;
6. preserve/recover admitted Job context through existing persistence fence;
7. expose deterministic read/admission surface;
8. add identity, activation, terminal, recovery, and no-duplicate-dispatch tests;
9. run full M1-M27 regression and close acceptance evidence.

## 19. Stop conditions

Stop implementation and revise specification if work requires a second workflow engine, direct Job-to-Operation or Job-to-hardware bypass, mutable recipe reads during an active Job, ProductParameterSet changing Safety authority, implicit retry/cancel/reschedule, wall-clock lifecycle semantics, ambiguous Job/Procedure identity, unsafe recovery, Runtime semantic change without governance, or database/queue/scheduler/remote/hardware scope.

## 20. Exit

M28 exits only when every item in docs/M28_ACCEPTANCE.md passes with full M1-M27 regression green and all checkpoint/log/artifact/schema impacts are explicitly recorded.
