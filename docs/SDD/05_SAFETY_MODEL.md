# Safety Model

**Status:** Normative by reference

Canonical safety separation is owned by `docs/SAFETY_BOUNDARY.md`.

## Mandatory boundary

```text
Neural firing
   -> ActionIntent
   -> deterministic action arbitration
   -> Safety Kernel
      -> Denied: SafetyDecision
      -> Allowed: AuthorizedAction
   -> Executor
```

A neural network may suppress unsafe intent through inhibition, but no neural path may bypass deterministic authorization for an action classified as safety-relevant.

## M4 safety context

Safety evaluation MUST use an explicit immutable `SafetyContextSnapshot` containing:
- context version/revision;
- logical/observation freshness metadata;
- named safety facts required by the policy;
- operating/authority mode where applicable.

Missing, invalid, or stale required context MUST result in denial when the policy requires that fact.

## Determinism

For identical:
- ActionIntent;
- SafetyPolicyVersion;
- SafetyContextSnapshot;

the Safety Kernel MUST produce an identical SafetyDecision.

No learned weights, hidden mutable singleton state, wall-clock randomness, or UI state may participate in the decision.

## Scope statement

The initial `Ganglion.Safety` implementation is an architectural/testable authorization kernel, not a certification claim. Certified E-stop/STO/guard/safe-motion functions remain in appropriate dedicated hardware/controllers.
