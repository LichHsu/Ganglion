# M6 Acceptance Contract

**Status:** Design complete — implementation gate  
**Owner:** `docs/SDD/13_ADVANCED_NEURAL_SEMANTICS.md`

M6 is complete only when all scenarios below pass deterministically.

## M6-A — Existing profile compatibility

Run representative Accumulator, ResettableTimeout, and SetResetLatch networks under semantic version 0.4.

Their semantic spikes, firing timestamps, retained potential, refractory behavior, temporal generations, and causal outcomes MUST match the pre-M6 reference behavior for equivalent definitions and inputs.

## M6-B — Basic leaky accumulation

Given:

```text
threshold = 1.0
leak = 0.2 every 100ms
```

inject +0.6 at 0 ms, then +0.5 at 250 ms.

Before the second input, two leak quanta apply:

```text
0.6 - 0.4 = 0.2
0.2 + 0.5 = 0.7
```

The neuron MUST NOT fire.

Inject +0.4 at 260 ms. No additional complete leak quantum has elapsed, so potential becomes 1.1 and the neuron MUST fire at 260 ms.

## M6-C — Leak remainder survives frequent evaluations

Given `leak 0.2 every 100ms`, evaluate the same leaky neuron through inputs at 0 ms, 60 ms, and 120 ms.

The evaluation at 60 ms MUST NOT discard the first 60 ms of elapsed leak time.

At 120 ms exactly one complete 100 ms quantum MUST have applied, and the retained 20 ms remainder MUST remain represented by the leak anchor.

## M6-D — Negative potential decays toward zero

Drive a leaky neuron to negative potential using inhibitory input.

After sufficient elapsed leak quanta, its potential MUST approach/clamp to zero without crossing positive solely because of leak.

No spike may be emitted from decay alone.

## M6-E — Same-time batch invariance

Multiple excitatory/inhibitory deliveries reaching one LeakyAccumulator at the same timestamp/microstep MUST:

- apply leak exactly once;
- sum the batch exactly once;
- evaluate threshold exactly once;
- produce identical result for every insertion permutation.

## M6-F — Refractory compatibility

After a leaky neuron fires, inputs strictly inside its refractory interval MUST be ignored by the same rule as Accumulator.

The leak anchor/state evolution MUST remain deterministic and must not make an ignored refractory input contribute to a later firing.

## M6-G — Snapshot/restore leak continuity

Snapshot a healthy runtime while a LeakyAccumulator has non-zero retained potential and a leak anchor that leaves a sub-interval remainder.

Serialize/deserialize snapshot format version 2, restore, then continue with the same operation journal.

Generated spikes, evaluations, causality, and final snapshot MUST match uninterrupted execution exactly.

A mismatched snapshot-format version MUST be rejected.

## M6-H — Authoring/compiler lowering

Compile:

```text
neuron Evidence leaky
    threshold 1.0
    leak 0.2
    every 100ms;
```

Output MUST contain exactly one `LeakyAccumulator` with stable symbolic ID, exact threshold, exact LeakAmount, exact LeakInterval, and no generated timer/wakeup helper definition.

## M6-I — Leak parameters participate in content identity

Changing only LeakAmount MUST change NetworkVersion and ArtifactVersion.

Changing only LeakInterval MUST also change NetworkVersion and ArtifactVersion.

Comments, whitespace, and file path MUST remain version-invariant.

## M6-J — Invalid leaky definitions fail deterministically

Reject with stable diagnostic/validation behavior:

- leak amount <= 0;
- leak interval <= 0;
- missing leak amount;
- missing `every`;
- invalid duration;
- leaky definition with unsupported temporal configuration.

No artifact/runtime may be created from an invalid definition.

## M6-K — Numeric/culture determinism

Leaky compilation and execution MUST be identical across supported current cultures.

Runtime leak math uses `decimal`, integer nanosecond quotient, and checked arithmetic only.

No `double`, `float`, `Math.Exp`, wall-clock time, or implicit randomness may participate in semantic output.

## M6-L — Closed-loop deterministic use

Use a LeakyAccumulator as temporal evidence before an ActionBinding in the existing M4 closed-loop simulation.

Repeated runs with identical logical inputs MUST produce identical spike stream, ActionIntent stream, arbitration result, SafetyDecision, ActionOutcome, and final runtime snapshot.

The neural leak must not bypass safety authorization.

## M6-M — No observer effect

Reading current neuron state, trace, causality, snapshot, source map, or artifact metadata MUST NOT advance leak, change LeakAnchorAt, allocate semantic sequences, or otherwise change runtime output.

## Exit criteria

M6 is complete only when:

- M6-A through M6-M pass;
- full solution CI is green;
- runtime SemanticVersion is exactly 0.4;
- snapshot format version 2 is enforced;
- compiled artifact schema version 2 is enforced;
- compiler targets semantic version 0.4;
- M1-M5 regression tests remain green;
- ROADMAP/README/SDD/ADR are synchronized;
- no online learning, stochastic firing, or runtime topology mutation is introduced.
