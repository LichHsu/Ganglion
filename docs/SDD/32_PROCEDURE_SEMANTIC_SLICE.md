# Procedure Semantic Slice — M25

**Status:** Implemented normative design — M25 Complete  
**Date:** 2026-09-27  
**Runtime SemanticVersion:** remains `0.4`  
**Acceptance gate:** `docs/M25_ACCEPTANCE.md`  
**Research basis:** RFC-003 and RN-021 through RN-026

## 1. Purpose

M25 promotes the research-complete first Procedure direction into one bounded implementation slice.

A Procedure is a deterministic causal progression over canonical Equipment semantics:

```text
ProcedureInstance
    -> invoke Operation
    -> await Condition
    -> ordered next step
    -> terminal result
```

M25 exists to close the semantic gap between leaf Equipment Operations and future Job/Product activation without creating a second execution engine.

## 2. Authority boundary

Procedure progression is causal orchestration, but it has no direct physical authority.

Every Operation request still follows the existing path:

```text
Procedure
    -> canonical Equipment Operation invocation
    -> existing Authoring lowering / executable network
    -> ActionIntent
    -> arbitration
    -> Safety
    -> dispatch / recovery / evidence
```

Procedure MUST NOT:

- emit hardware commands directly;
- bypass ActionIntent, arbitration, Safety, dispatch, or recovery;
- treat an Operation request as physical completion;
- reinterpret Safety denial as success;
- become a replacement scheduler/runtime.

## 3. First semantic model

M25 introduces these canonical concepts:

```text
ProcedureDefinition
ProcedureStep
ProcedureInstance
ProcedureInstanceId
ProcedureResult
OperationInvocation
OperationInvocationId
```

A ProcedureDefinition contains an ordered finite list of steps.

M25 step kinds are only:

```text
InvokeOperation
AwaitCondition
AwaitConditionWithin
Complete
Fail
```

No general branch node, loop, arbitrary expression, script, callback, retry, compensation, parallel region, or dynamic topology exists in M25.

## 4. ProcedureDefinition

A ProcedureDefinition has:

- stable canonical Procedure identity;
- ordered finite steps;
- references only to canonical Equipment Operation / Condition identities;
- deterministic source order;
- no runtime-generated semantic defaults.

A valid definition MUST:

- have at least one step;
- have exactly one terminal path in the linear M25 model;
- end in `Complete` or `Fail`;
- not contain steps after a terminal step;
- reference existing Equipment identities;
- use non-negative bounded-await duration.

## 5. ProcedureInstance

Starting one ProcedureDefinition creates one ProcedureInstance.

ProcedureInstance state is bounded to:

```text
Created
Running
Waiting
Completed
Failed
```

The instance owns:

- ProcedureInstanceId;
- ProcedureDefinition identity/version;
- current step index;
- current wait state if any;
- OperationInvocation sequence state;
- terminal result when complete.

ProcedureInstance identity is semantic occurrence identity. It MUST NOT be derived from wall clock, process ID, random GUID, pipe name, or UI/request identity.

## 6. Operation invocation

Each `InvokeOperation` step creates one distinct OperationInvocation.

Identity chain:

```text
ProcedureInstance
    -> OperationInvocation
    -> ActionIntent
    -> ActionExecution
```

Repeated invocation of the same Operation creates distinct OperationInvocationIds.

`CorrelationSequence` remains context/grouping only and MUST NOT become ProcedureInstanceId or OperationInvocationId.

The Procedure layer requests the canonical Equipment Operation through the existing admission/lowering path. M25 MUST NOT create a second Operation implementation path.

## 7. Await Condition

`AwaitCondition` observes the canonical Equipment Condition state.

M25 condition truth domain is:

```text
Satisfied
Unsatisfied
Unknown
```

Rules:

- Good/current true level evidence -> Satisfied;
- Good/current false level evidence -> Unsatisfied;
- unavailable, bad, unknown, stale-invalid, or otherwise unjustified evidence -> Unknown;
- Unknown MUST NOT be coerced to Unsatisfied;
- a level Condition already Satisfied when entered completes the await immediately;
- a level Condition may retain accepted state according to existing Equipment evidence semantics;
- occurrence/edge semantics must not be reinterpreted as permanently true levels.

M25 does not add new freshness semantics. Existing evidence validity remains authoritative.

## 8. Bounded await

`AwaitConditionWithin` adds one logical-time deadline to an await.

The duration is an explicit non-negative logical nanosecond interval.

Deadline semantics:

- deadline anchor = logical time at which the await step becomes active;
- if the Condition becomes Satisfied at or before the deadline, the step succeeds;
- if the deadline is reached while the Condition is Unsatisfied or Unknown, the Procedure fails with an explicit timeout result;
- no wall-clock timeout participates in semantic decisions;
- external physical wall-clock claims remain out of scope.

This is Procedure progression timing, not the RFC-003 observational `ResponseWithin` contract.

## 9. Terminal result

A Procedure terminates exactly once with:

```text
Completed
Failed
```

Failure reason is explicit and deterministic, including at minimum:

- referenced Operation admission failed;
- Procedure progression integration fault;
- bounded await timeout;
- invalid/unavailable Procedure definition at activation.

Safety denial / dispatch failure remain existing control/lifecycle facts and must be surfaced distinctly when they cause Procedure progression failure.

M25 MUST NOT silently retry.

## 10. Lowering strategy

M25 MUST lower Procedure semantics into existing Ganglion execution semantics rather than introducing a second runtime engine.

The implementation may add Procedure-specific authoring/compiler metadata and reusable circuit patterns, but observable progression must be represented through the existing deterministic network/scheduler/input/action model.

The reference principle is:

```text
high-level Procedure
    -> deterministic lowering
    -> existing Runtime primitives
```

The Runtime MUST NOT gain a dependency on a mutable Product/Procedure service.

If implementation cannot express an M25 step through reusable deterministic lowering plus existing Equipment admission/evidence boundaries, implementation stops and this SDD must be revised before semantic code continues.

## 11. Authoring boundary

M25 may extend Equipment-first Authoring v2 with a bounded Procedure source surface.

The exact syntax is implementation-owned by this SDD, but it MUST represent only the first semantic model above.

Conceptual source:

```text
procedure LoadSlot {
    invoke ClampClose;
    await ClampClosed;
    invoke MoveIn;
    await within 5000000000 InPosition;
    complete;
}
```

Source syntax MUST NOT imply:

- arbitrary code;
- implicit retries;
- hidden branches;
- parallelism;
- ambient mutable variables.

Canonical Procedure identity and generated executable identities MUST be independent of source file path, source span, culture, current time, and unrelated declaration order.

## 12. Compilation / artifact boundary

M25 may extend the existing Equipment compiled artifact schema only through an explicitly versioned additive change.

Compiled Procedure metadata MUST preserve enough identity to map:

```text
ProcedureDefinition
ProcedureInstance
OperationInvocation
Operation
Condition
generated executable nodes
```

The compiler remains the lowering authority.

Runtime SemanticVersion remains `0.4` unless implementation proves an actual Runtime semantic change is required. Such a requirement is a stop condition and requires governance updates before code proceeds.

## 13. Execution evidence

M25 must make Procedure occurrence identity observable enough for deterministic testing and future evidence integration.

At minimum, accepted evidence must distinguish:

- ProcedureDefinition identity;
- ProcedureInstanceId;
- current/terminal Procedure state;
- OperationInvocationId;
- referenced Operation identity;
- wait Condition identity;
- terminal result/reason.

M25 MUST NOT overload existing unrelated IDs to simulate these identities.

Whether immutable ExecutionLog schema v1 changes is a specification-impact decision. If schema changes are required, the log owner must be revised in the same work item before implementation.

## 14. Recovery

M25 must preserve M13-M16 recovery authority.

Procedure progression MUST NOT resume in a way that can duplicate an external action across restart.

Any Procedure state needed to distinguish already-requested OperationInvocation from not-yet-requested progression must cross the existing checkpoint persistence fence or be deterministically reconstructable from already-authoritative state.

If safe restart cannot be proven without a new checkpoint format or lifecycle contract, implementation stops and the owning recovery specification must be revised before proceeding.

## 15. Public/API boundary

M25 implementation may expose a minimal caller-facing activation/read surface, but only after canonical semantics are implemented.

Conceptually:

```text
StartProcedure(procedureId)
DescribeProcedure(instanceId)
```

No remote API, Job queue, scheduler, persistence database, or multi-user service is authorized.

M25 does not require WebApi UI changes for acceptance.

## 16. Failure semantics

M25 fails explicitly for:

- unknown Procedure;
- invalid Procedure definition;
- missing Operation/Condition reference;
- duplicate canonical Procedure identity;
- illegal generated identity collision;
- invalid bounded-await duration;
- Procedure activation during an incompatible host state;
- Operation admission/control integration failure;
- bounded-await timeout;
- recovery ambiguity.

Failure must never be converted into implicit retry, alternate branch, or silent continuation.

## 17. Determinism

Equivalent canonical Procedure definitions plus equivalent accepted inputs/evidence MUST produce equivalent:

- ProcedureInstance identity allocation;
- OperationInvocation identity allocation;
- step progression;
- logical-time deadlines;
- generated executable identity;
- terminal result;
- checkpoint/recovery outcome.

Determinism MUST NOT depend on:

- wall clock;
- thread scheduling;
- hash iteration;
- random values;
- filesystem path;
- UI/client timing.

## 18. Compatibility

M25 must preserve:

- M1-M24 accepted behavior;
- Runtime SemanticVersion `0.4` unless governance explicitly authorizes otherwise;
- Safety authority;
- ActionIntent / arbitration / dispatch boundaries;
- M13 recovery/idempotency guarantees;
- Equipment Role/Observation/Condition/Operation semantics;
- M19 verifier independence;
- LocalCore Owner/Client placement boundaries;
- deployment/hardware pause.

## 19. Explicit non-scope

M25 does not add:

- branching;
- loops;
- parallel/concurrent Procedure regions;
- retry;
- compensation;
- cancellation;
- arbitrary scripts/expressions;
- Procedure-to-Contract generation;
- live contract verification;
- Job/ProductParameterSet runtime state;
- recipe catalog/database;
- Alarm engine;
- hold-to-run Jog;
- real hardware/vendor work;
- remote APIs or management;
- owner election/live transfer;
- graphical Procedure editor.

## 20. Implementation order

1. commit this SDD and M25 acceptance gate;
2. define canonical Procedure model and identities;
3. define bounded Authoring v2 Procedure syntax and validation;
4. lower Procedure steps deterministically to existing execution semantics;
5. preserve Equipment projection/source mapping for Procedure references;
6. add Procedure activation/progression integration through existing host/control boundaries;
7. persist/recover required Procedure occurrence state safely;
8. expose minimal read/admission surface if needed for testing/pilot;
9. add deterministic unit/integration/recovery/equivalence tests;
10. run full M1-M24 regression and close acceptance evidence.

## 21. Stop conditions

Stop implementation and revise specification before continuing if any implementation requires:

- a second scheduler/runtime engine;
- direct Procedure-to-hardware actuation;
- Safety bypass or cached Safety authority;
- hidden mutable Product/Job state;
- ambiguous Procedure/Operation occurrence identity;
- overloading CorrelationSequence as semantic identity;
- wall-clock Procedure semantics;
- implicit retry/cancel/compensation;
- unsafe recovery that can duplicate external actions;
- changing Runtime semantics without the required semantic-version/spec update;
- hardware/deployment work from the paused scope.

## 22. Exit

M25 exits only when every item in `docs/M25_ACCEPTANCE.md` passes with full M1-M24 regression green and all affected compatibility/recovery/evidence contracts are explicitly accounted for.
