# M11 Acceptance Contract

**Status:** Design complete — implementation gate  
**Owner:** `docs/SDD/18_SAFETY_GATED_CONTROL_COMPOSITION.md`

## M11-A — Allowed closed loop

Activate a valid artifact whose output produces one ActionIntent.

With a valid SafetyContextSnapshot, the selected intent MUST be allowed, executor invoked exactly once, its outcome encoded, and feedback submitted back to the runtime.

All IDs/correlations remain intact.

## M11-B — Safety denial prevents execution

Run the same intent with a context that violates one required safety fact.

A deterministic denied SafetyDecision MUST be returned and the executor invocation count MUST remain zero.

## M11-C — Missing safety context fails closed

Pass null safety context to a policy requiring facts.

Safety MUST deny and executor MUST not run.

## M11-D — Resource conflict is arbitrated as one batch

Produce two same-time ActionIntents targeting the same exclusive resource.

The entire M10 intent batch MUST be passed once to the arbiter.

Exactly one selected intent may proceed; the rejected intent MUST never reach Safety or executor.

## M11-E — Outcome feedback closes future logical loop

Executor returns a valid outcome at a future logical timestamp that maps to a feedback neuron.

RunUntilQuiescent MUST submit it as SemanticInput and later process that timestamp through the normal runtime scheduler.

No direct runtime mutation is allowed.

## M11-F — Invalid outcome intent identity faults control

Executor returns an ActionOutcome whose IntentId differs from the authorized intent.

The control session MUST transition to Faulted with InvalidExecutorOutcome.

The invalid outcome MUST NOT become feedback.

## M11-G — Invalid outcome correlation faults control

Executor returns an outcome with the wrong CorrelationSequence.

The session MUST fail-stop with InvalidExecutorOutcome and produce no feedback from that outcome.

## M11-H — Non-future outcome faults control

Executor returns an outcome whose LogicalTimestamp is less than or equal to the runtime's committed time.

The session MUST fail-stop deterministically before feedback submission.

## M11-I — Duplicate outcome ID faults control

One executor invocation returns two outcomes with the same ActionOutcomeId.

The session MUST fail-stop with InvalidExecutorOutcome.

## M11-J — Runtime semantic fault dominates

Cause the owned RuntimeSession to reach PropagationCycleFault.

The control session MUST become Faulted with ControlFault RuntimeFault and MUST perform no later executor invocation.

## M11-K — Quiescence guard

Use a deterministic executor/feedback configuration that can continue producing future runtime work.

When maxTimestampSteps is exhausted, the session MUST become Faulted with ControlCycleLimitExceeded rather than loop indefinitely or use wall-clock timeout.

## M11-L — Control determinism

Two independent control sessions with identical artifact, input, safety context, deterministic collaborators, and operation sequence MUST produce identical:

- runtime spikes/trace;
- arbitration decisions;
- SafetyDecisions;
- ActionOutcomes;
- feedback SemanticInputs;
- ControlFault/state.

## M11-M — Stale context remains fail-closed

RunUntilQuiescent uses one SafetyContextSnapshot whose validity expires before a later generated intent.

The later intent MUST be denied by the existing Safety Kernel as stale.

The control layer MUST NOT extend or replace the context.

## M11-N — Stop is non-actuating

Stop an Active control session before execution.

Stop MUST not call executor, create ActionOutcome, or inject feedback. Submit/run operations are rejected afterward.

## M11-O — Feedback admission failure is fail-stop

Configure outcome feedback so a produced SemanticInput cannot be admitted by the owned RuntimeSession.

The control session MUST transition to Faulted with FeedbackFailure and MUST NOT retry or bypass RuntimeInputGateway.

## M11-P — Quiescence observation has no extra execution

RunUntilQuiescent on a session whose final scheduled timestamp exactly equals the maxTimestampSteps boundary.

It MUST finish successfully when no further work remains and MUST NOT consume an additional timestamp merely to test quiescence.

## M11-Q — Dependency and version gate

Ganglion.Control MUST reference Hosting, Adapters, Safety, and Core but not Simulation, Compiler, Authoring, CLI, or hardware/vendor implementations.

ControlSessionContractVersion MUST be 1.

Runtime SemanticVersion remains 0.4 and RuntimeSessionContractVersion remains 1.

M1-M10 tests and deployment CI smoke remain green.

## Exit criteria

M11 is complete only when M11-A through M11-Q pass, full CI is green, and README/ROADMAP/SDD/ADR reflect the implemented safety-gated control composition.
