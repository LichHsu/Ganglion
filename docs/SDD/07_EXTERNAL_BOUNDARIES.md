# External Boundaries — M4 Detailed Design

**Status:** Implemented normative design — M4 Complete  
**Implementation baseline:** M4-A through M4-G validated by CI

## Goal

Create the first deterministic closed loop around the neural runtime without allowing physical systems to mutate neuron state or allowing neurons to actuate hardware directly.

```text
External observation
 -> ISensoryAdapter
 -> SemanticInput
 -> Runtime
 -> output spike
 -> ActionIntent binding
 -> deterministic ActionArbiter
 -> ISafetyKernel
 -> SafetyDecision
 -> IActionExecutor
 -> ActionOutcome
 -> outcome adapter
 -> SemanticInput
```

## 1. Sensory boundary

### ExternalObservation

Raw observations are adapter-specific and are not part of runtime semantics. They may contain vendor/raw payload, physical timestamp, quality, connection generation, or source metadata.

### SemanticInput

Adapters MUST convert observations into an immutable runtime-facing semantic input request with at least:

```text
SourceNeuronId
LogicalTimestamp
Strength
CorrelationKey/CorrelationSequence input
InputKind / semantic binding identity
```

The adapter MUST NOT hold a reference allowing direct NeuronState mutation.

### Edge and level semantics

Every sensory binding MUST declare one of:

- **EdgeOnly** — occurrence has meaning only when observed.
- **LevelWithReconciliation** — persistent external state must be reconstructed after startup/reconnect.

For LevelWithReconciliation, the adapter MUST obtain an authoritative current snapshot and emit deterministic reconciliation input before normal incremental events are considered synchronized.

Late subscription/restart MUST NOT rely on a historical edge to infer a persistent level.

### Quality and stale input

Invalid/unknown physical quality MUST be represented explicitly. An adapter MUST NOT silently turn unknown into false/zero. Policy may map unknown quality into a dedicated semantic input.

## 2. Action-intent projection

A generated spike does not directly execute an action. An immutable action binding maps a designated output source to an `ActionIntent`.

Action projection MUST be a deterministic pure transformation of:
- output spike;
- immutable binding definition;
- immutable referenced command parameters/context.

Action projection MUST NOT consume runtime scheduler sequence numbers. Intent identity is a separate deterministic identity derived from stable binding identity plus source execution identity.

Conceptual ActionIntent:

```text
ActionIntentId
BindingId
IntentType
TargetResourceId
Payload
LogicalTimestamp
SourceSpikeSequence
CorrelationSequence
NetworkVersion
Priority (explicit, deterministic)
```

## 3. Resource arbitration

Multiple intents may target the same physical resource. M4 MUST NOT use race timing or last-writer-wins.

The ActionArbiter receives a deterministic batch and orders/conflicts by:

```text
(LogicalTimestamp, Priority, TargetResourceId, ActionIntentId)
```

`Priority` is an integer where a lower numeric value has higher precedence. Equal-priority conflicts are resolved by ordinal `ActionIntentId`.

Resource policy is explicit:
- compatible intents may coexist only if policy says so;
- conflicting intents produce an explicit arbitration rejection/outcome;
- no executor call occurs for a rejected intent.

M4 should implement a minimal single-resource exclusive policy first.

## 4. Safety authorization

The arbiter-approved ActionIntent enters `ISafetyKernel` with an immutable `SafetyContextSnapshot`.

Output:

```text
SafetyDecision
  Allowed | Denied
  IntentId
  PolicyVersion
  ContextVersion
  ReasonCodes[]
```

Denied intents MUST NOT reach IActionExecutor.

Missing required safety context MUST fail closed according to the policy.

## 5. Execution boundary

`IActionExecutor` executes only an authorized action.

The executor is external to neural semantics. It may be virtual or physical.

Conceptual lifecycle:

```text
Accepted
Started
Completed
Failed
Cancelled
```

Executor outcomes are immutable `ActionOutcome` records. The executor MUST NOT mutate runtime state.

## 6. Outcome feedback

ActionOutcome may be mapped by an outcome adapter into SemanticInput, for example:

```text
MoveAccepted
MoveStarted
MoveCompleted
MoveFailed
ClampCommandRejected
```

This closes the loop without special runtime APIs.

Long-running operations MUST use a stable operation/execution identity derived from the authorized intent; completion must correlate to the initiating intent.

## 7. Time domains

Physical observation time and runtime logical time are distinct.

M4 MUST provide an explicit clock/timestamp mapping policy at the adapter boundary. Runtime code still does not read wall-clock time.

Simulation uses explicit virtual time and avoids physical timestamps entirely.

## 8. Reconnect and restart

An adapter reconnect has a new connection generation. For level sources:

1. pause synchronized status for that source;
2. fetch current authoritative values;
3. emit reconciliation inputs;
4. mark generation synchronized;
5. begin incremental delivery.

For action executors, restart/reconnect MUST NOT assume an in-flight command's status. The integration layer must query/reconcile or emit Unknown/Failed according to the executor contract.

## 9. M4 module placement

```text
Ganglion.Core
  ActionIntent / IDs / shared immutable envelopes where broadly shared

Ganglion.Adapters
  ISensoryAdapter
  SemanticInput boundary
  sensory binding/encoding
  action bindings
  ActionArbiter contract/reference policy
  IActionExecutor
  ActionOutcome
  virtual boundary helpers as appropriate

Ganglion.Safety
  ISafetyKernel
  SafetyContextSnapshot
  SafetyPolicyVersion
  SafetyDecision
  deterministic reference policy

Ganglion.Simulation
  VirtualSensorSource
  VirtualActionExecutor
  closed-loop scenario harness
```

Runtime MUST remain free of concrete hardware and Safety dependencies.

## 10. M4 acceptance scenarios

### M4-A Sensory conversion
A virtual level sensor reconciles to ON after startup and produces the expected semantic input without direct state mutation.

### M4-B Reconnect reconciliation
A level changes while adapter is disconnected. On reconnect, the current level is reconstructed even though the original edge was missed.

### M4-C Allowed action
Output spike -> ActionIntent -> arbitration -> safety Allowed -> virtual executor -> Completed outcome -> semantic feedback.

All IDs, ordering, and outputs are deterministic across repeated runs.

### M4-D Denied action
Identical intent with safety context violating a policy produces Denied with stable reason code and no executor invocation.

### M4-E Missing safety context
Required context is absent/stale. Policy fails closed and no executor invocation occurs.

### M4-F Resource conflict
Two same-time intents target one exclusive resource. Explicit deterministic arbitration selects/rejects according to policy independent of task/thread scheduling.

### M4-G Executor failure feedback
Allowed action reaches executor; executor returns Failed; failure becomes a correlated ActionOutcome and can be encoded back into semantic input.

## 11. Non-goals for M4

- real hardware vendor APIs;
- distributed adapters;
- hard real-time guarantees;
- functional-safety certification;
- automatic retry policy;
- complex multi-resource planning;
- persistence database;
- UI;
- learning.
