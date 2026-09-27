# RN-056 — M25 Procedure Level-Await Lowering Gap

**Status:** Decision required before semantic implementation  
**Parent:** M25 Procedure Semantic Slice / RFC-003  
**Date:** 2026-09-27

## 1. Trigger

M25 implementation reached Procedure deterministic lowering.

The accepted first Procedure model requires:

~~~text
await C
~~~

for a persistent level Condition C.

RN-023 requires:

~~~text
C already Satisfied before await boundary
    -> progress immediately
~~~

The current Runtime network is sparse/event-driven.

Existing primitives include:

~~~text
Accumulator
ResettableTimeout
SetResetLatch
LeakyAccumulator
~~~

SetResetLatch can retain level state, but only emits a Spike when changing from reset to set.

There is no existing primitive that can query a latch that was already set before the Procedure step became active.

Therefore a direct network lowering such as:

~~~text
Condition true Spike
    -> await continuation
~~~

would silently change semantics to:

~~~text
wait for a new true transition after await entry
~~~

which is rejected by RN-023.

## 2. Confirmed constraint

The following must all remain true:

- Procedure progression is causal.
- await evaluates current persistent level truth.
- Unknown remains distinct from Unsatisfied.
- Procedure does not bypass Runtime/Control/Safety.
- Procedure does not become an unrelated workflow engine.
- CorrelationSequence remains context only.
- no hidden wall-clock polling.

## 3. Option A — Add one queryable level-state Runtime primitive

Introduce one explicitly versioned Runtime semantic primitive whose purpose is:

~~~text
level evidence
    -> retained Satisfied / Unsatisfied / Unknown state

probe
    -> emit deterministic result for current retained state
~~~

Procedure lowering then remains inside the existing executable model:

~~~text
Procedure step activation
    -> probe current Condition state
    -> immediate progress if Satisfied
    -> otherwise remain waiting
    -> later level-state change can progress
~~~

Bounded await can combine the same retained state with existing logical-time timeout primitives.

### Consequences

- preserves RFC-003 lowering direction;
- no second Procedure scheduler;
- already-satisfied await is exact;
- Condition state becomes directly reusable by future Contract/explorer work;
- requires an explicit Runtime semantic change;
- Runtime SemanticVersion must advance from 0.4;
- snapshot/artifact compatibility and release matrix must be revised deliberately.

## 4. Option B — Add a deterministic Procedure progression service above Runtime

Keep Runtime 0.4 unchanged.

A caller-driven Procedure component would maintain:

~~~text
ProcedureInstance
current step
current Condition truth
bounded-await deadline
OperationInvocation sequence
~~~

and would submit canonical Operations through the existing Runtime ingress.

It would consume existing Equipment read/evidence state to decide progression.

### Consequences

- smaller Runtime change surface;
- easier implementation;
- directly models ProcedureInstance state;
- but creates a second causal progression engine outside the existing executable network;
- weakens RN-021's accepted "lower into existing executable semantics" direction;
- creates a new recovery/checkpoint authority boundary;
- risks duplicating logical-time/evidence semantics between Runtime and Procedure layer.

## 5. Rejected shortcut — edge-only await

Rejected:

~~~text
await C
    -> wait for next C=true event
~~~

Reason:

- violates RN-023;
- fails already-satisfied level behavior;
- conflates level Condition with occurrence semantics.

## 6. Rejected shortcut — UI/host replay of current observation

Rejected as the semantic mechanism:

~~~text
await entry
    -> host reads current UI/read-model value
    -> host re-injects observation
~~~

Reason:

- mutable presentation/read state would influence execution semantics;
- creates hidden semantic authority outside the canonical input/evidence boundary;
- replay behavior across restart would become ambiguous.

## 7. Recommendation

**Option A is the architecture-consistent direction.**

M25 was promoted specifically because Procedure is intended to become a higher-level causal source that still lowers into Ganglion's existing deterministic executable semantics.

A narrowly defined queryable level-state primitive extends that model instead of introducing a second workflow runtime.

The change must be treated as a real Runtime semantic-version transition, not hidden inside compiler topology.

## 8. Decision required

Choose:

~~~text
A
    add one queryable level-state Runtime primitive
    revise M25/runtime compatibility
    continue Procedure lowering

B
    introduce caller-driven Procedure progression service
    revise RFC-003/M25 architecture
    keep Runtime 0.4
~~~

No Procedure lowering semantic code should continue until this choice is committed.
