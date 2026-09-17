# Safety Boundary

Ganglion's neural runtime is not a safety-certified controller. This document defines the architectural separation required from the first implementation.

## Principle

```text
Neural computation decides intent.
Deterministic safety decides permission.
```

No neuron, synapse, weight, threshold, circuit, plugin, DSL construct, or runtime configuration may bypass the safety boundary for an action classified as safety-relevant.

## Path to actuation

```text
Neural output
  -> ActionIntent
  -> Safety Kernel
      -> Allowed -> Action Executor
      -> Denied  -> explicit SafetyDecision / diagnostic event
```

## Hard-safety examples

The following belong outside neural decision semantics when applicable:

- Emergency stop and STO chains
- Certified guard-door/relay behavior
- Hard travel limits
- Certified safe speed / safe position functions
- Safety PLC logic
- Certified collision protection
- Hard authorization/operating-mode boundaries
- Any machine-specific requirement whose failure can create unacceptable physical risk

## Neural interlocks are still useful

A network may contain inhibitory neurons for `DoorOpen`, `CollisionRisk`, or `AxisAlarm` so ordinary control behavior naturally suppresses unsafe intent. That is defense in depth and improves control semantics, but it does not replace the deterministic safety gate.

## Safety Kernel requirements

The future safety kernel should be:

- Deterministic and directly testable.
- Free of learned/adaptive weights.
- Explicit about input context and rule version.
- Able to explain every denial/authorization.
- Fail-closed when required safety context is missing or invalid.
- Independent of UI availability and neural observability features.

## Runtime failure behavior

A neural runtime fault must not imply that hardware should continue or stop automatically; that policy belongs to the integration/safety layer. The runtime emits a structured fault, and the surrounding system applies an explicit machine policy.

## Non-claim

This architecture document does not claim compliance with any functional-safety standard. Certification strategy, required hardware, diagnostic coverage, SIL/PL targets, and jurisdiction-specific obligations are separate engineering work.
