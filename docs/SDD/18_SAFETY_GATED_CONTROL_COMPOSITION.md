# Safety-Gated Control Composition — M11

**Status:** Implemented normative design — M11 Complete  
**Runtime SemanticVersion:** remains 0.4  
**RuntimeSessionContractVersion:** remains 1  
**Acceptance gate:** `docs/M11_ACCEPTANCE.md`

## 1. Purpose

M11 introduces the first production-oriented deterministic composition above `Ganglion.Hosting`.

It preserves the existing safety architecture while closing the local control loop:

```text
SemanticInput
  -> GanglionRuntimeSession
  -> ActionIntent batch
  -> IActionArbiter
  -> ISafetyKernel
  -> allowed ActionIntent
  -> IActionExecutor
  -> ActionOutcome
  -> OutcomeFeedbackAdapter
  -> SemanticInput
  -> GanglionRuntimeSession
```

M11 is orchestration only. It does not change neural execution semantics, safety policy semantics, or executor semantics.

## 2. Project

M11 introduces:

```text
src/Ganglion.Control/
```

Allowed dependencies:

```text
Ganglion.Control
  -> Ganglion.Hosting
  -> Ganglion.Adapters
  -> Ganglion.Safety
  -> Ganglion.Core
```

Ganglion.Control MUST NOT depend on:

- Ganglion.Simulation;
- Ganglion.Compiler;
- Ganglion.Authoring;
- Ganglion.Cli;
- vendor/hardware driver packages;
- network transports;
- databases.

It composes public contracts from existing modules and does not duplicate their logic.

## 3. Ownership

A `GanglionControlSession` owns one private `GanglionRuntimeSession`.

The mutable runtime session MUST NOT be publicly exposed.

The control session accepts:

- one `ValidatedRuntimeArtifact`;
- one `ISafetyKernel`;
- one `IActionExecutor`;
- one `OutcomeFeedbackAdapter`;
- optional `IActionArbiter`, defaulting to `ExclusiveResourceArbiter`.

M11 does not accept or reinterpret RuntimeConfiguration. Runtime configuration remains owned by the Hosting/Runtime activation boundary.

## 4. Lifecycle

Externally visible states:

```text
Active
Faulted
Stopped
```

A newly created control session is Active.

Runtime semantic faults or control-integration faults transition Active -> Faulted.

`Stop()` transitions Active -> Stopped.

Faulted and Stopped are terminal for one object.

No implicit restart, retry, failover, or hot replacement occurs.

## 5. Input admission

`Submit(SemanticInput)` delegates directly to the owned `GanglionRuntimeSession.Submit`.

Ganglion.Control adds no external-input queue and does not reinterpret sensory semantics.

Input is rejected unless the control session is Active.

## 6. Caller-driven execution

M11 remains caller-driven and synchronous.

Core operations:

```text
RunNextTimestamp(SafetyContextSnapshot? safetyContext)
RunUntilQuiescent(SafetyContextSnapshot? safetyContext, int maxTimestampSteps = 4096)
```

No background worker, timer, Task.Delay, Thread.Sleep, wall-clock polling, or implicit async loop is introduced.

`RunNextTimestamp` asks the owned runtime session to process exactly its next logical timestamp.

`RunUntilQuiescent` repeatedly invokes the same timestamp-step algorithm until:

- the runtime has no scheduled work; and
- processing the most recent outputs produced no feedback input.

The maximum step count is a deterministic guard against integration-level non-quiescence.

M11 adds one read-only M10 hosting projection:

```text
RuntimeSession.TryGetNextScheduledTime(out NcsTime)
```

It delegates to the existing ReferenceRuntime query and has no observer effect. It exists so the control layer can test quiescence without speculatively consuming an extra timestamp.

## 7. Intent batch processing

Every `RuntimeSessionStep.NewActionIntents` collection is one arbitration batch.

The control session MUST pass the entire batch to `IActionArbiter.Arbitrate` exactly once.

The control session MUST NOT pre-sort, drop, merge, or individually arbitrate intents before the arbiter.

All arbitration decisions are retained in returned control evidence.

Only `ArbitrationStatus.Selected` intents continue to safety evaluation.

Rejected intents MUST NOT reach safety or executor.

## 8. Safety evaluation

Each selected ActionIntent is passed exactly once to:

```text
ISafetyKernel.Evaluate(intent, safetyContext)
```

The exact caller-supplied immutable `SafetyContextSnapshot?` for that control step is used.

Ganglion.Control does not cache, refresh, infer, or read safety facts from wall clock or runtime internals.

A null/stale/future/incomplete context is handled solely by the Safety Kernel contract.

Only `SafetyDecision.Allowed == true` may reach `IActionExecutor`.

Denied intents MUST NOT execute.

## 9. Executor boundary

For every allowed intent, `IActionExecutor.Execute` is invoked exactly once.

M11 does not retry an executor call.

Returned ActionOutcomes are normalized deterministically by:

```text
(LogicalTimestamp, ActionOutcomeId ordinal)
```

before validation/feedback processing.

Each outcome MUST satisfy:

- IntentId equals the authorized intent ID;
- CorrelationSequence equals the authorized intent correlation;
- LogicalTimestamp is strictly greater than the runtime session's currently committed logical time;
- ActionOutcomeId is non-empty;
- ActionOutcomeStatus is a defined enum value;
- duplicate ActionOutcomeId values within the returned set are rejected.

Violation produces a control-integration fault. Invalid outcomes are not submitted to runtime.

## 10. Outcome feedback

Each valid ActionOutcome is passed exactly once to the configured `OutcomeFeedbackAdapter.Encode`.

If encoding returns null, the outcome remains recorded but produces no SemanticInput.

If encoding returns a SemanticInput, the control session submits it through its normal `Submit` path.

If encoding or feedback admission throws, the session fails-stop with FeedbackFailure. The failed feedback is not retried.

The feedback input therefore remains subject to all M10/runtime time and input rules.

No direct neuron-state mutation is allowed.

## 11. Control step result

Conceptual immutable result:

```text
ControlStep
  State
  CurrentTime
  RuntimeStep
  ArbitrationDecisions[]
  SafetyDecisions[]
  ActionOutcomes[]
  FeedbackInputs[]
  ControlFault?

ControlRunResult
  State
  CurrentTime
  Steps[]
  ControlFault?
```

A ControlStep represents one runtime timestamp operation. RunUntilQuiescent returns one ControlRunResult containing the ordered ControlStep sequence produced by that call.

Arrays contain evidence produced only by that control operation.

Evidence ordering is deterministic:

- runtime output order from M10;
- arbiter-returned decision order;
- safety decisions in selected-arbitration order;
- outcomes normalized by timestamp then ID;
- feedback in normalized outcome order.

## 12. Control faults

M11 introduces stable control-level fault kinds:

```text
RuntimeFault
ArbitrationFailure
SafetyEvaluationFailure
ExecutorFailure
InvalidExecutorOutcome
FeedbackFailure
ControlCycleLimitExceeded
```

A control fault is operational/integration evidence, not a Runtime SemanticFault.

Conceptual record:

```text
ControlFault
  Kind
  AtLogicalTime
  IntentId?
  RuntimeFault?
```

Arbitrary exception messages, stack traces, machine paths, process IDs, timestamps, or environment data MUST NOT become deterministic control-fault identity.

When a collaborator throws:

- the current control session transitions to Faulted;
- the exception may be retained as non-deterministic diagnostic detail outside the normative fault identity;
- no retry occurs.

## 13. Runtime semantic fault propagation

If the owned GanglionRuntimeSession becomes Faulted:

- GanglionControlSession becomes Faulted;
- ControlFault.Kind = RuntimeFault;
- the underlying SemanticFault remains available through the returned evidence/read-only diagnostics;
- no later arbitration/safety/executor work occurs for that session.

## 14. Quiescence algorithm

For each timestamp step:

1. call RuntimeSession.RunNextTimestamp;
2. if runtime faults, stop with RuntimeFault;
3. process that step's complete ActionIntent batch;
4. arbitrate once;
5. safety-evaluate selected intents;
6. execute allowed intents once;
7. validate/normalize outcomes;
8. encode and submit outcome feedback;
9. repeat on the next logical timestamp.

Before each iteration, the control layer uses RuntimeSession.TryGetNextScheduledTime. If no timestamp exists, it is quiescent without consuming runtime work.

If pending work exists after maxTimestampSteps successful timestamp advances, the session faults with ControlCycleLimitExceeded before consuming the next timestamp.

Feedback with future logical timestamps becomes ordinary scheduled runtime input and is handled by subsequent iterations.

## 15. Safety-context time behavior

`RunUntilQuiescent` uses the same immutable safety context for the entire call.

If later ActionIntents move beyond `SafetyContextSnapshot.ValidUntil`, the existing Safety Kernel will deny them as stale.

The control layer MUST NOT extend validity or silently request fresher context.

Applications requiring updated safety evidence should use repeated `RunNextTimestamp` calls and supply a new explicit snapshot.

## 16. Stop behavior

`Stop()` delegates stop intent to the owned runtime session only when it is still Active and then marks the control session Stopped.

Stop MUST NOT:

- synthesize ActionOutcome;
- invoke executor cancellation;
- generate feedback;
- create runtime events.

A second Stop is idempotent.

Stopping a Faulted control session leaves it Faulted.

## 17. Observability

Ganglion.Control may expose read-only copies of:

- Runtime session state/time/fault;
- generated spikes;
- runtime trace/evaluations/causality;
- cumulative arbitration decisions;
- cumulative safety decisions;
- cumulative ActionOutcomes;
- cumulative feedback SemanticInputs;
- control fault.

Reading diagnostics MUST have no observer effect.

## 18. Checkpoint boundary

M11 deliberately does NOT introduce a control-session checkpoint.

Reason: IActionExecutor may represent external side effects or in-flight operations that cannot be reconstructed from a runtime-only snapshot.

M10 RuntimeSessionCheckpoint remains valid only when a higher-level integration layer has independently established external quiescence/reconciliation.

Future persistent/restartable machine-control semantics require a separate milestone defining executor reconciliation and ownership.

## 19. Determinism contract

With identical:

- validated artifact;
- runtime configuration;
- input sequence;
- caller-supplied safety snapshots;
- deterministic arbiter;
- deterministic Safety Kernel;
- deterministic executor results;
- outcome-feedback binding;
- caller operation sequence;

GanglionControlSession MUST produce identical normative control evidence and runtime state.

The contract excludes arbitrary exception text and external side effects outside Ganglion's immutable evidence.

## 20. Versioning

M11 introduces:

```text
ControlSessionContractVersion = "1"
```

Unchanged:

```text
CLI = 1.1.0
CompilerVersion = 1.2.0
Runtime SemanticVersion = 0.4
RuntimeSessionContractVersion = 1
SnapshotFormatVersion = 2
CompiledArtifactSchema = 2
DeploymentManifestSchema = 1
AuthoringLanguageVersion = 1
StandardLibraryVersion = 1
```

The new contract version covers control orchestration only.

## 21. Non-scope

M11 does not implement:

- physical/vendor executors;
- executor reconnect/reconciliation;
- persistent control checkpoint;
- automatic retries;
- command cancellation;
- asynchronous completion callbacks;
- background daemon/service;
- HTTP/gRPC;
- remote activation;
- high availability;
- hot artifact replacement;
- functional-safety certification;
- UI.

## 22. Implementation order

```text
1. Ganglion.Control project
2. control lifecycle/fault/result contracts
3. owned RuntimeSession composition
4. intent-batch arbitration
5. safety gate
6. executor invocation and outcome validation
7. outcome feedback submission
8. RunNextTimestamp
9. RunUntilQuiescent guard
10. observability
11. M11 acceptance tests
12. docs synchronization
```
