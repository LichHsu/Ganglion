# M25 Acceptance — Procedure Semantic Slice

**Status:** PASS — M25-A through M25-AH satisfied  
**Owner:** `docs/SDD/32_PROCEDURE_SEMANTIC_SLICE.md`  
**Research basis:** RFC-003 / RN-021 through RN-026

- **M25-A** — a canonical ProcedureDefinition model exists with stable identity and only the bounded M25 step vocabulary.
- **M25-B** — valid Procedure definitions are finite, linear, terminate explicitly, and reject steps after terminal completion/failure.
- **M25-C** — Procedure references resolve only to canonical M21 Equipment Operation and Condition identities.
- **M25-D** — ProcedureInstanceId is deterministic semantic occurrence identity and is not derived from wall clock, random GUID, PID, IPC identity, or UI request identity.
- **M25-E** — repeated invocation of the same Procedure definition creates distinct deterministic ProcedureInstance occurrences under the owning activation sequence.
- **M25-F** — every InvokeOperation step creates a distinct OperationInvocationId even when invoking the same Operation definition repeatedly.
- **M25-G** — the identity chain ProcedureInstance -> OperationInvocation -> ActionIntent -> ActionExecution remains explicit; CorrelationSequence is not used as semantic occurrence identity.
- **M25-H** — Procedure Operation invocation reuses the existing canonical Equipment Operation admission/lowering path and adds no direct executor/hardware path.
- **M25-I** — Procedure actuation still crosses existing arbitration, Safety, dispatch, recovery, and effect-evidence boundaries.
- **M25-J** — AwaitCondition uses Satisfied / Unsatisfied / Unknown semantics and never coerces Unknown, Bad, unavailable, or invalid evidence to false.
- **M25-K** — entering AwaitCondition when a valid level Condition is already Satisfied progresses immediately and deterministically.
- **M25-L** — AwaitConditionWithin uses logical time only, accepts a non-negative bounded interval, succeeds at/before its deadline, and fails explicitly on timeout.
- **M25-M** — M25 introduces no wall-clock semantic timeout or Thread.Sleep/Task.Delay based progression.
- **M25-N** — Complete and Fail are terminal exactly once; no implicit retry, alternate branch, or continuation occurs after termination.
- **M25-O** — Procedure progression is lowered into existing deterministic execution semantics rather than implemented as a second independent scheduler/runtime.
- **M25-P** — Authoring v2 can express the bounded M25 Procedure vocabulary and rejects branching, loop, parallel, retry, compensation, arbitrary script, and unsupported constructs.
- **M25-Q** — Procedure generated identities are stable across source path/span changes, culture, current time, and unrelated declaration ordering.
- **M25-R** — canonical compile/recompile of equivalent Procedure source produces byte-identical Procedure-related compiled output.
- **M25-S** — compiled Procedure metadata preserves canonical mapping among Procedure definition, Operation/Condition references, and generated executable identities.
- **M25-T** — Runtime SemanticVersion remains `0.4` unless an explicitly approved semantic-spec change is committed before implementation requiring otherwise.
- **M25-U** — Procedure progression state required for restart safety crosses the existing durable persistence boundary or is deterministically reconstructable from authoritative state.
- **M25-V** — crash/restart during or after an Operation invocation cannot duplicate a previously dispatched external action.
- **M25-W** — recovery ambiguity fails closed and does not advance Procedure progression.
- **M25-X** — deterministic evidence/read state distinguishes ProcedureDefinition, ProcedureInstance, OperationInvocation, current/waiting step, and terminal result.
- **M25-Y** — no existing unrelated identity is overloaded to stand in for ProcedureInstanceId or OperationInvocationId.
- **M25-Z** — M19 verifier remains execution-independent; Procedure implementation does not load verifier rules/patterns into ordinary execution.
- **M25-AA** — M25 adds no Job/ProductParameterSet, Alarm engine, hold-to-run Jog, persistent product database, remote management, real hardware/vendor work, or owner election/transfer.
- **M25-AB** — Safety boundary and M11-M16 action lifecycle/recovery authority remain unchanged.
- **M25-AC** — M21 Equipment Role/Observation/Condition/Operation behavior remains compatible.
- **M25-AD** — M22-M24 LocalCore/Project/Web surfaces remain compatible unless an additive Procedure presentation change is separately accepted.
- **M25-AE** — deterministic tests cover at least: invoke -> await -> complete; already-satisfied await; bounded-await timeout; repeated same Operation invocation; Safety/control rejection; restart before/after dispatch boundary.
- **M25-AF** — full M1-M24 regression suite remains green.
- **M25-AG** — cross-run determinism and performance characterization gates remain green.
- **M25-AH** — final acceptance evidence records all schema/version/checkpoint/log impacts, including an explicit “unchanged” result where applicable.
