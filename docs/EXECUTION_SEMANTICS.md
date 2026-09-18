# Execution Semantics

**Version:** 0.4  
**Status:** Normative

This document defines Ganglion's core execution contract. Implementations must not change these rules for convenience or optimization.

## 1. Runtime model

Ganglion is a **deterministic temporal event computation runtime**. It does not require a global scan loop. Work occurs because scheduled events affect network state.

```text
Input -> schedule -> deliver -> integrate -> evaluate -> fire -> propagate
```

The fundamental concepts are logical time, spike, neuron, synapse, network, and scheduler.

## 2. Logical time

Runtime semantics use a monotonic logical clock represented as signed 64-bit nanoseconds:

```text
NcsTime = long nanoseconds
```

Nanoseconds are a representation unit, not a promise of physical nanosecond precision.

The semantic runtime must not directly use wall-clock APIs. Production adapters may map physical timestamps into logical time before injection.

Logical time never decreases. An event earlier than the runtime's committed time is rejected; the runtime must not silently retimestamp it.

## 3. Deterministic identity

Runtime-generated event and spike identities must be deterministic. Version 0.1 uses monotonically increasing execution sequence numbers scoped to an execution.

Do not generate semantic identities using random GUIDs, process-specific hashes, memory addresses, or wall-clock values.

Network-definition identities such as neuron and synapse IDs must be stable, immutable values supplied by the network definition.

## 4. Spike

A spike is an immutable propagation message. At minimum it carries:

```text
SpikeSequence
SourceId
TimestampNs
Microstep
Strength
CauseSequence?
CorrelationSequence
```

`Strength` is a deterministic numeric value. The reference runtime uses `decimal` for v0.1 semantic arithmetic.

A spike represents an occurrence, not persistent state. Persistent concepts such as `DoorIsOpen` belong in neuron/network state.

## 5. Neuron

A neuron is a deterministic state transition unit:

```text
(previous state, delivered inputs, logical time)
  -> (new state, zero or more firings)
```

Neuron state must be snapshotable, restorable, serializable, and inspectable. Semantic neurons may not depend on mutable static state, thread-local state, system time, or implicit randomness.

### 5.1 Reference integration model

The initial reference neuron uses explicit accumulation:

```text
Potential = PreviousPotential + sum(InputStrength * SynapseWeight)
```

It fires when:

```text
Potential >= Threshold
```

The default reset policy is `ResetToZero`.

Version 0.1 does **not** require implicit biological leak/decay. Temporal decay or expiration should initially be represented explicitly through temporal circuits. More biologically faithful neuron profiles may be added later as separate, versioned semantics.

### 5.2 Refractory period

A neuron may define a refractory duration. During the refractory interval it cannot fire. The reference accumulator profile does not integrate incoming values while refractory unless a neuron profile explicitly specifies otherwise.

### 5.3 Standard neuron profiles

Semantic version 0.4 defines four deterministic standard neuron profiles:

- `Accumulator`: the v0.1 integrate/threshold/reset behavior.
- `ResettableTimeout`: each delivered input increments a deterministic generation and schedules a temporal wakeup at `input time + TemporalDuration`. Only a wakeup whose generation still matches the neuron fires; older wakeups are stale and are ignored.
- `SetResetLatch`: positive batched contribution sets persistent potential to the neuron's threshold, negative contribution resets it to zero, and zero net contribution preserves the prior state. The neuron fires only on a transition from reset to set.
- `LeakyAccumulator`: an event-driven accumulator with deterministic quantized linear decay toward zero before each input batch is integrated.

A temporal wakeup is a generic scheduled neuron-evaluation event. Timer, debounce, and watchdog names do not receive scheduler privileges; they are circuit patterns built from these standard profiles and synapses.

For `ResettableTimeout`, a reset must be delivered strictly before its wakeup timestamp to invalidate that wakeup. An external spike at the exact wakeup timestamp reaches a zero-delay downstream target in a later microstep and therefore does not retroactively cancel the already-due wakeup.

### 5.4 LeakyAccumulator semantics

A `LeakyAccumulator` adds two immutable definition parameters:

```text
LeakAmount: decimal > 0
LeakInterval: NcsTime > 0
```

Its runtime state includes an independent `LeakAnchorAt`. The anchor is not the same concept as `LastEvaluatedAt`; frequent evaluations MUST NOT prevent elapsed leak quanta from accumulating.

Before a non-stale input batch at logical time `T` is integrated:

```text
ElapsedNs = T - LeakAnchorAt
LeakQuanta = floor(ElapsedNs / LeakIntervalNs)
LeakMagnitude = LeakAmount * LeakQuanta
```

Potential moves toward zero and never crosses zero because of leak alone:

```text
if PreviousPotential > 0:
    PotentialAfterLeak = max(0, PreviousPotential - LeakMagnitude)
else if PreviousPotential < 0:
    PotentialAfterLeak = min(0, PreviousPotential + LeakMagnitude)
else:
    PotentialAfterLeak = 0
```

The anchor advances only by complete quanta:

```text
LeakAnchorAt = LeakAnchorAt + LeakQuanta * LeakInterval
```

This preserves sub-interval remainder across arbitrarily frequent evaluations.

If the neuron is not refractory, the same-time input batch is then integrated exactly once:

```text
PotentialAfterIntegration = PotentialAfterLeak + sum(InputStrength * SynapseWeight)
Fired = PotentialAfterIntegration >= Threshold
```

If the neuron is refractory, incoming values are ignored using the same rule as `Accumulator`; leak/anchor advancement remains deterministic.

On firing, `ResetToZero` applies, `LeakAnchorAt` becomes the firing timestamp, and refractory behavior is identical to `Accumulator`.

Causal contributors retained from earlier batches remain associated while leaked potential remains non-zero. If leak reaches exactly zero before integrating the current batch, previously retained contributors are cleared before current-batch contributors are added.

Leak is lazy and event-driven. A `LeakyAccumulator` does not schedule periodic wakeups solely to decay. Because leak only moves potential toward zero, decay alone cannot cause a positive-threshold firing.

Semantic version 0.4 intentionally does not define exponential decay, floating-point transcendental functions, stochastic firing, adaptive leak, or online learning.

## 6. Synapse

A synapse is immutable within an execution and defines:

```text
SourceNeuronId
TargetNeuronId
Weight
DelayNs >= 0
Enabled
```

Contribution on delivery is:

```text
Contribution = Spike.Strength * Weight
```

Positive weight is excitatory; negative weight is inhibitory. Ordinary neural inhibition is not a substitute for hard safety enforcement.

## 7. Scheduler key

Every scheduled semantic event is ordered by the tuple:

```text
(TimestampNs, Microstep, Phase, TargetId, SourceId, Sequence)
```

Stable IDs use ordinal comparison. The reference phase order is:

```text
0 ExternalInput
1 SynapticDelivery
2 NeuronEvaluation
3 SpikeEmission
4 ActionIntent
5 Observation
```

Observable behavior must never depend on dictionary order, hash-set order, task scheduling, CPU timing, or race timing.

## 8. Same-time batching

All synaptic deliveries with the same `TimestampNs`, `Microstep`, and target neuron are collected before that neuron is evaluated for that microstep.

Example:

```text
A -> C +0.4
B -> C +0.7
```

If both arrive at the same timestamp and microstep, C integrates `+1.1` once and evaluates once. Insertion order cannot change the result.

## 9. Zero-delay propagation and microsteps

A synapse may have zero delay. Zero-delay propagation never calls the target neuron recursively.

If a neuron fires at `(T, M)`, then:

- a synapse with `DelayNs > 0` delivers at `(T + DelayNs, 0)`;
- a synapse with `DelayNs == 0` delivers at `(T, M + 1)`.

This creates deterministic propagation waves inside a single timestamp and prevents call-stack recursion from becoming part of semantics.

## 10. Positive-delay propagation

Positive delays schedule delivery at a future logical timestamp. When the runtime advances to that timestamp, microstep begins at zero.

The scheduler advances time only to the next pending event. A simulation may therefore jump directly between sparse events.

## 11. Feedback protection

Zero-delay cycles can create unbounded microsteps. Runtime configuration must define deterministic limits, including at least:

```text
MaxMicrostepsPerTimestamp
MaxEventsPerTimestamp
```

Recommended initial limits:

```text
MaxMicrostepsPerTimestamp = 1024
MaxEventsPerTimestamp = 1_000_000
```

Exceeding a limit produces a deterministic `PropagationCycleFault`. The runtime must not hang, silently drop events, or depend on a timeout measured by wall-clock time.

## 12. Fault semantics

A semantic runtime fault must include enough information for replay and diagnosis:

```text
FaultType
TimestampNs
Microstep
NeuronId?
SpikeSequence?
CorrelationSequence
NetworkVersion
CausalTraceReference
```

Core faults are observable data. They must not be caught and silently ignored.

## 13. Determinism contract

Given identical:

```text
Runtime semantic version
Network definition/version
Initial snapshot
External input stream
Execution configuration
```

Ganglion must produce identical:

```text
Generated spike stream
Neuron-state transitions
Action intents
Semantic faults
Final snapshot
```

The single-threaded reference runtime defines correctness.

## 14. Numeric rules

The v0.1 reference semantics use `decimal` for weights, strengths, potential, and thresholds. NaN and infinities therefore do not exist in the reference numeric domain.

Future high-performance numeric profiles may use another representation only if their semantic version and equivalence guarantees are explicit.

Threshold comparison is exact:

```text
Potential >= Threshold
```

## 15. Randomness

Implicit randomness is prohibited in v0.1. If a future neuron requires randomness, the PRNG, seed, and state must be explicit execution state and therefore snapshot/replay compatible.

## 16. Concurrency

The semantic model is a single logical thread. An implementation may parallelize work only if observable output is equivalent to the reference runtime. Version 0.1 should prioritize correctness over parallel throughput.

## 17. External input boundary

External systems may not directly mutate neuron state.

```text
External source -> encoder/adapter -> scheduled input -> runtime
```

Hardware, user actions, network messages, and simulation inputs all follow the same semantic entry path.

## 18. Sensory encoding

Raw physical values are outside the neural core. Domain adapters convert them into semantic input events/spikes such as:

```text
WaferDetected
DoorOpened
PressureEnteredNormalRange
PressureRising
AxisReachedPosition
```

Encoding policy belongs to the adapter/domain layer, not the scheduler.

## 19. Action intent

A neural firing cannot directly actuate hardware. Output behavior becomes an immutable `ActionIntent`, for example:

```text
MoveAxisIntent
SetDigitalOutputIntent
StartProcessIntent
RaiseAlarmIntent
```

The normal path is:

```text
Neural runtime -> ActionIntent -> Safety Kernel -> Action Executor -> Physical world
```

## 20. Safety boundary

Emergency stop, STO, certified doors/relays, hard motion limits, certified collision protection, hard authorization boundaries, and equivalent safety functions are not neural decisions.

The neural network may model corresponding inhibitory signals for ordinary behavior, but hard enforcement remains deterministic and external to neural computation.

## 21. Circuit semantics

Timer, watchdog, latch, debounce, sequence, logic gates, timeout, heartbeat, and ordinary interlock behavior should be reusable circuits composed from standard neuron profiles and synapses. A circuit receives no privileged scheduler behavior merely because it has a familiar industrial name.

Semantic version 0.2 uses these reference mappings:

- one-shot timeout: one input into a `ResettableTimeout` neuron;
- heartbeat/watchdog: repeated heartbeat inputs reset the same timeout generation;
- debounce: repeated signal activity resets the same timeout generation and the output fires after the quiet period;
- set/reset latch: positive set and negative reset synapses into a `SetResetLatch` neuron;
- simple timed sequence: an accumulator-neuron chain connected by positive-delay synapses.

## 22. Network immutability

A running network has an immutable `NetworkVersion`. Version 0.1 does not support live topology mutation or online weight/threshold learning.

Changing topology or immutable parameters creates a new network version and a new execution boundary.

## 23. Snapshot

A complete snapshot must contain enough state to resume deterministically, including:

```text
Semantic runtime version
Logical time
Current microstep if applicable
Network version
All neuron states
Pending scheduler events
Next deterministic sequence number
Per-timestamp execution counters
Execution configuration
Temporal generations
Causal provenance needed by pending/future firings
Explicit PRNG state if a future semantic version permits randomness
```

Restoring a snapshot and replaying identical subsequent operations must reproduce the original subsequent execution.

Semantic version 0.4 requires the reference runtime snapshot to preserve pending-event ordering, sequence identities, and `LeakAnchorAt` exactly. Snapshot format version 2 is the first format that contains the M6 leak state. Restore rejects a snapshot whose snapshot-format version, semantic version, or network version does not match the target runtime.

The v0.4 reference implementation snapshots healthy executions only. A faulted runtime remains diagnosable through its trace/fault record but is not restartable from a new snapshot.

## 24. Trace and replay

Recording may include external input, deliveries, neuron evaluations, temporal wakeups, firings, state transitions, action intents, and faults.

Trace identity is independent from semantic event/spike sequence allocation. Enabling or reading diagnostics must never consume semantic sequence numbers or alter scheduler ordering.

Every generated spike has a deterministic primary `CauseSequence` plus a diagnostic causality record that may contain multiple contributing spike sequences. Accumulator causality carries forward contributors while potential is retained and clears when the neuron resets after firing.

Deterministic replay must preserve the order of externally visible simulation operations, not merely sort all input spikes and inject them up front. This matters when execution and later injection are interleaved because generated events also consume deterministic sequence numbers.

Replay uses the same execution engine as production, but reads a recorded operation journal/virtual input and never performs real actuation.

## 25. Simulation

Simulation and production share the same semantic engine. The difference is the source of time/input and the destination of action intents.

Tests use virtual time. Semantic tests must never wait for wall-clock time.

The simulation API should support concepts equivalent to:

```text
AdvanceTo(time)
AdvanceBy(duration)
RunUntilIdle()
Inject(input)
Snapshot()
Restore(snapshot)
```

## 26. Passive observation

Logging, diagnostics, UI, tracing, and telemetry are passive observers. Enabling, capturing, querying, or serializing them must not alter semantic output, event sequence allocation, event order, or logical timing.

The reference runtime maintains a deterministic trace index that is separate from semantic sequence numbers. Trace/cause queries are read-only operations.

## 27. Required explanations

Diagnostics should eventually answer:

```text
Why did neuron X fire?
Why did neuron X not fire?
```

For a firing, provide causal input history. For a non-firing, provide at least potential, threshold, recent inputs, inhibition, and refractory state.

## 28. Acceptance scenarios

### A. Accumulation

```text
InputA -- +0.6 --> C
InputB -- +0.5 --> C
C threshold = 1.0
```

Input A at 10 ms produces potential 0.6. Input B at 15 ms produces 1.1; C fires at 15 ms. Replay must match exactly.

### B. Heartbeat timeout

A `ResettableTimeout` watchdog circuit is reset by heartbeat at 0, 500, and 900 ms. With a 1000 ms timeout, it must fire the timeout/alarm output at 1900 ms if no later heartbeat arrives. Stale wakeups at 1000 and 1500 ms are ignored deterministically.

### C. Same-time inhibition

```text
MoveRequest -> MoveNeuron +1.0
DoorOpen    -> MoveNeuron -2.0
Threshold = 1.0
```

Both inputs arrive in the same timestamp/microstep. They are batched, potential becomes -1.0, and MoveNeuron does not fire regardless of insertion order.

### D. Zero-delay cycle

A zero-delay cycle that produces unbounded firing must terminate with `PropagationCycleFault` at the configured deterministic limit.

## 29. Non-goals for semantic version 0.4

- Online learning / STDP
- Automatic weight, threshold, leak, or topology mutation
- GPU acceleration
- Distributed runtime / remote synapses
- Dynamic topology / hot swap
- Probabilistic neurons
- UI / graphical editor
- Hardware drivers
- Database persistence
- Safety certification

## 30. Implementation order

```text
1. Logical time and deterministic IDs
2. Scheduled event queue
3. Spike and synapse delivery
4. Neuron state/integration/evaluation
5. Zero-delay microsteps and cycle protection
6. Trace and faults
7. Snapshot/restore
8. Replay
9. Circuit library
10. Sensory/action adapters
11. Safety integration boundary
```

The governing rule is: **if a feature can be expressed through existing primitives and circuits, do not add a runtime special case.**
