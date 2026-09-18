# Advanced Neural Semantics — M6

**Status:** Implemented normative design — M6 Complete  
**Owning runtime contract:** `docs/EXECUTION_SEMANTICS.md` semantic version 0.4  
**Acceptance gate:** `docs/M6_ACCEPTANCE.md`

## 1. Purpose

M6 adds the first neuron profile whose computation depends on elapsed logical time without using an industrial timer abstraction.

The milestone exists to prove that Ganglion can express genuinely temporal neural evidence accumulation while retaining deterministic industrial properties: exact ordering, snapshot/replay, causal traceability, immutable networks, and no wall-clock dependence.

M6 is intentionally narrow. It does not attempt to become a general neuroscience simulator.

## 2. Scope

M6 adds:

- `NeuronKind.LeakyAccumulator`;
- immutable `LeakAmount` and `LeakInterval` neuron-definition parameters;
- runtime `LeakAnchorAt` state;
- quantized linear leak toward zero;
- snapshot/restore of leak state;
- authoring/compiler support for leaky neurons;
- canonical artifact/hash coverage for leak parameters;
- semantic version 0.4;
- snapshot format version 2;
- compiled artifact schema version 2.

M6 preserves existing behavior for:

- `Accumulator`;
- `ResettableTimeout`;
- `SetResetLatch`;
- synapses;
- scheduler ordering;
- same-time batching;
- zero-delay microsteps;
- action/safety boundaries.

## 3. Explicit non-scope

M6 MUST NOT add:

- online learning;
- STDP;
- reinforcement learning;
- runtime mutation of weights, thresholds, leak parameters, or topology;
- probabilistic firing;
- implicit PRNG use;
- exponential decay implemented through `double`/`Math.Exp`;
- scan-loop/tick-based decay;
- GPU/vectorized alternate runtime;
- distributed neurons/synapses;
- safety decisions inside neural dynamics.

Rate coding and population coding are not new runtime neuron kinds in M6. They may be represented later as adapter/circuit/authoring patterns if doing so requires no new scheduler semantics.

## 4. Why quantized linear leak

A continuous exponential LIF model introduces a transcendental numeric contract. Using platform floating-point math would weaken exact deterministic replay and canonical cross-machine behavior.

M6 therefore defines deterministic quantized linear decay:

```text
LeakAmount every LeakInterval
```

Example:

```text
leak 0.2 every 100ms
```

means each complete 100 ms quantum moves potential 0.2 toward zero.

The model is sparse: no event is scheduled merely because time passed.

## 5. Definition model

Conceptually:

```text
NeuronDefinition
  Id
  Kind
  Threshold
  RefractoryDuration
  ResetPolicy
  TemporalDuration
  LeakAmount
  LeakInterval
```

Validation:

- `LeakyAccumulator.Threshold > 0`;
- `LeakAmount > 0`;
- `LeakInterval > 0`;
- `TemporalDuration == 0`;
- refractory duration may be zero or positive;
- non-leaky neuron kinds MUST have `LeakAmount == 0` and `LeakInterval == 0`.

Unknown combinations are rejected before execution.

## 6. Runtime state

`NeuronState` gains:

```text
LeakAnchorAt: NcsTime
```

Initial value is `NcsTime.Zero`.

`LastEvaluatedAt` remains diagnostic/state history. It MUST NOT be reused as the leak anchor.

After firing, the leak anchor resets to the firing timestamp.

After a non-firing evaluation, the anchor advances only by completed leak quanta, not directly to current time.

## 7. Batch evaluation order

For `LeakyAccumulator`, one target batch is evaluated in this order:

```text
1. Read previous state.
2. Compute complete leak quanta since LeakAnchorAt.
3. Move prior potential toward zero.
4. If leaked potential reached zero, clear retained prior causality.
5. If refractory, ignore current batch contribution.
6. Otherwise integrate the complete same-time batch once.
7. Evaluate threshold once.
8. Fire/reset or retain state.
9. Record deterministic evaluation/trace data.
```

Leak MUST NOT be applied once per synaptic item inside a batch.

## 8. Negative potential

Leak is symmetric around zero:

- positive potential decreases toward zero;
- negative potential increases toward zero;
- leak never changes the sign by itself.

This matters because inhibitory history may leave negative potential.

## 9. Overflow/failure semantics

All decimal multiplication/addition and time arithmetic remain checked.

If leak arithmetic exceeds supported numeric/time range, execution MUST fail deterministically and MUST NOT silently saturate, wrap, switch numeric type, or depend on platform floating-point behavior.

Network-definition validation rejects impossible static parameter combinations before runtime where possible.

## 10. Causality

Existing accumulator causality rules extend to leaky accumulation.

Retained causes remain while some retained potential remains.

When intrinsic leak reduces the retained potential exactly to zero before current input integration, prior retained causes are cleared.

New current-batch causes are then added normally if the neuron is not refractory.

This makes the causal record represent evidence that can still affect a future firing.

## 11. Snapshot and replay

Snapshot format version 2 records `LeakAnchorAt`.

Restore requires exact match of:

- snapshot format version;
- runtime semantic version;
- network version.

A restored leaky neuron MUST produce byte/record-equivalent continuation for the same subsequent simulation operation journal.

Old semantic-version 0.3 snapshots are not implicitly migrated by the runtime.

Any future migration is an explicit offline transformation.

## 12. Authoring syntax

Ganglion Authoring Language v1 adds an additive neuron form:

```text
neuron Evidence leaky
    threshold 1.0
    leak 0.2
    every 100ms;
```

Optional refractory duration remains explicit:

```text
neuron Evidence leaky
    threshold 1.0
    leak 0.2
    every 100ms
    refractory 10ms;
```

No biological shorthand such as tau, membrane resistance, or stochastic noise is inferred.

## 13. Compiler lowering

The compiler lowers the source form directly to one `LeakyAccumulator` definition.

There is no hidden generated timer, periodic event, or auxiliary neuron.

Stable ID remains:

```text
Module::NeuronName
```

Changing `LeakAmount` or `LeakInterval` changes both `NetworkVersion` and `ArtifactVersion`.

Formatting/comments/path remain hash-invariant.

## 14. Version changes

M6 intentionally changes version domains:

```text
Runtime SemanticVersion: 0.3 -> 0.4
SnapshotFormatVersion: implicit/current -> 2
Compiled artifact schema: 1 -> 2
CompilerVersion: 1.0.0 -> 1.1.0
AuthoringLanguageVersion: remains 1
StandardLibraryVersion: remains 1
```

The standard-library version does not change because timeout/watchdog/debounce/latch/sequence lowering is unchanged.

The compiler targets runtime semantic version 0.4 after M6.

## 15. Backward semantic compatibility

For networks containing only the pre-M6 neuron kinds, semantic behavior under runtime 0.4 MUST match runtime 0.3 for the same logical inputs and equivalent network definitions, excluding version/schema metadata added by M6.

M6 does not redefine accumulator integration, refractory behavior, timeout generation semantics, latch semantics, scheduler order, or safety boundaries.

## 16. Observability

Existing evaluation records remain deterministic.

For a leaky evaluation, decay is derivable from:

```text
PotentialBefore
InputSum
PotentialAfterIntegration
NeuronDefinition leak parameters
LeakAnchorAt transition
Timestamp
```

No observer may cause leak to be applied; reading state/trace remains passive.

## 17. Performance constraints

Leak computation is O(1) per affected leaky-neuron batch.

Implementation MUST NOT loop once per elapsed leak quantum.

The semantic formula may use integer quotient plus checked decimal multiplication.

## 18. Safety boundary

Leaky dynamics may influence whether an `ActionIntent` is emitted.

They do not authorize that action.

All M4 arbitration/safety/executor boundaries remain unchanged.

## 19. Implementation impact

Expected modified areas:

```text
docs/EXECUTION_SEMANTICS.md
docs/DOMAIN_MODEL.md
src/Ganglion.Core
src/Ganglion.Runtime
src/Ganglion.Simulation
src/Ganglion.Authoring
src/Ganglion.Compiler
tests/Ganglion.Runtime.Tests
```

No new production project is required.

## 20. Implementation order

```text
1. Core definition/state additions
2. Network validation
3. Leaky runtime batch evaluation
4. Snapshot format/version support
5. Runtime semantic version bump
6. Parser/AST leaky syntax
7. Compiler lowering/canonical hash/serializer schema
8. M6 acceptance tests
9. Compatibility regression tests
10. README/ROADMAP final synchronization
```
