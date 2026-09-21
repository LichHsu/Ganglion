# RN-050 — Job Activation, Execution Context, and Recovery Boundary

**Status:** Concluded — first Job model is one immutable activation context around one top-level Procedure invocation; Job is not a second execution engine  
**Research parent:** RFC-008 — Product Engineering Model  
**Date:** 2026-09-21  
**Implementation commitment:** None

---

## 1. Research Question

> What is the minimum Job/activation lifecycle needed to bind one ProductParameterSet, operator/mode context, Procedure/Operation invocation, and resulting evidence without turning product orchestration into a second Runtime?

---

## 2. First Canonical Job Model

Use one minimal semantic unit:

~~~text
JobExecution
    immutable JobActivationContext
    -> one top-level Procedure invocation
    -> existing Procedure / Runtime / Control / Safety path
    -> terminal Job result/evidence
~~~

First canonical rule:

> one JobExecution activates exactly one top-level Procedure instance.

A composite Procedure may contain all subordinate Operations required by the Job.

This avoids inventing a parallel workflow scheduler above RFC-003.

---

## 3. Job Is Context, Not Execution Semantics

Job owns/binds:

~~~text
JobExecution identity
ProductParameterSet identity
target top-level Procedure / Operation definition
Equipment Definition identity
Bound Semantic Configuration identity
Deployment Binding identity
initial product/initiator context
~~~

Job does **not** own:

~~~text
step ordering
await semantics
deadlines
ActionIntent generation
arbitration
Safety authorization
physical dispatch
effect truth
~~~

Those remain in RFC-003 / existing Runtime-Control-Safety / RFC-005 semantics.

---

## 4. Activation Boundary

Conceptual sequence:

~~~text
Product-side Job request
    -> validate immutable JobActivationContext
    -> bind JobExecution identity
    -> bind ProductParameterSet
    -> invoke one top-level Procedure
    -> causal control begins
~~~

Everything that can change the deterministic meaning of this Job must be fixed/evidence-bound before the first causal Procedure step that consumes it.

Reject:

~~~text
start Procedure
then silently replace recipe values
~~~

---

## 5. Minimal Lifecycle Boundaries

Do not start with a large Job state machine.

First semantic boundaries are sufficient as:

~~~text
Prepared
    context validated but no Procedure invocation admitted

Active
    Job context is immutable and top-level Procedure is active

Closed(result)
    no new Procedure/Operation invocation may be admitted under this JobExecution
~~~

`Closed(result)` may later distinguish product-relevant terminal results, but RFC-008 does not invent cancellation semantics absent an underlying control contract.

---

## 6. Job Result Follows Procedure Evidence

Job must not synthesize success merely because product UI reached an end screen.

At minimum:

~~~text
Job completion
    depends on declared top-level Procedure terminal semantics
    + any explicit product completion requirement
~~~

and must preserve:

~~~text
Procedure terminal result
relevant ActionExecution/effect evidence
Contract findings where required
~~~

Product-layer `Completed` cannot upgrade unknown/ambiguous physical effect evidence.

---

## 7. ProductParameterSet Binding

RN-049 ProductParameterSet is selected before activation and becomes immutable for this JobExecution.

Conceptually:

~~~text
JobExecution J
    parameterSet = P
~~~

Changing P means:

~~~text
new activation context
not
mutating active J
~~~

A future system may permit a Job to explicitly invoke subordinate Operations with values derived from P, but the derivation must be deterministic and definition-bound.

---

## 8. Machine Semantic Configuration Is Not Rebound by Job

Job activation binds the already-active I2 MachineSemanticConfiguration identity.

Default rule:

~~~text
Job selects product values
Job does not silently switch machine semantic tuning
~~~

If a product truly requires an I2 change:

~~~text
close/quiesce current semantic activation
activate new I2 under its own explicit boundary
then start Job
~~~

unless a future versioned transition contract proves a safe alternative.

---

## 9. Recovery Must Preserve the Same Job

After crash/restart:

~~~text
same JobExecution identity
same ProductParameterSet identity
same I1/I2/I3 context
same ProcedureInstance recovery context
~~~

must be restored/reconciled.

Forbidden recovery behavior:

~~~text
read latest recipe selection from UI/database
-> bind it to an already-started Job
~~~

Recovery must resume historical evidence/context, not current operator preferences.

---

## 10. RecoveryReady Still Applies

RFC-005 RN-031 remains authoritative:

~~~text
ExecutionReady
+ ObservationReady
= RecoveryReady
~~~

A recovered Job cannot resume ordinary causal progression merely because the Job record itself was restored.

Job recovery does not bypass physical/execution reconciliation.

---

## 11. Initiator Identity Is Attribution, Not Cached Authority

Job may bind:

~~~text
initiatedBy operator/service identity
initial requested operating mode
product/order reference
~~~

for audit/product context.

But:

~~~text
Job initiated by Alice
!=
all future physical actions remain authorized by Alice forever
~~~

Each physical actuation still passes current arbitration/Safety semantics.

Manual/commissioning authority is researched separately.

---

## 12. Operating Mode

Operating mode can affect allowed control behavior, so it must not live only as UI state.

First boundary:

~~~text
mode shown in UI
    presentation

mode used to permit/restrict action
    explicit authority/control context
    evidence-bound at the relevant decision
~~~

Job may record initial mode context, but later mode changes require their own explicit evidence/context.

Do not assume Job-start mode is valid for the entire Job.

---

## 13. Product-Side State Outside the NCS

These may remain outside deterministic NCS semantics unless explicitly admitted:

~~~text
job queue
production-order priority
recipe browser state
draft recipe edits
historical job search
operator UI navigation
MES scheduling metadata
~~~

They influence control only when converted into an explicit admitted Job/Operation request or other defined context.

Thus a product scheduler may choose **which** Job to request next without becoming part of Runtime semantic state.

---

## 14. No Second Workflow Engine

Rejected:

~~~text
Product Job state machine
    independently advances Clamp/Vacuum/Move steps
while
RFC-003 Procedure also advances them
~~~

Accepted:

~~~text
Job
    selects immutable context
    invokes Procedure once
    observes Procedure/evidence lifecycle
~~~

Procedure remains the causal orchestration semantic.

---

## 15. Evidence Consequence

RFC-007 Run Evidence Core for a Job-oriented run should be able to bind:

~~~text
JobExecution identity
ProductParameterSet identity
top-level Procedure identity/instance
I1/I2/I3 identities
initiator/product context where required
terminal Job result
~~~

Exact record/container representation is not selected.

---

## 16. Conclusion

**Hypothesis result: MINIMAL JOB ACTIVATION CONTEXT SUPPORTED.**

First Job model:

~~~text
Prepared
-> Active(one immutable context + one top-level Procedure instance)
-> Closed(result)
~~~

Job is a product/evidence boundary, not a second Runtime or Procedure engine.

Restart preserves the same Job context; UI/database current values cannot rebind an active historical Job.

No Job API/schema, queue, scheduler, persistence table, host patch, Procedure implementation, or MES integration is authorized.

---

## 17. Next RFC-008 Research Question

> What is the minimum manual/commissioning authority path so Jog, Teach, mechanism control, and engineer-triggered operations use normal ActionIntent/Safety/recovery/evidence semantics without pretending they are automated Jobs?

---

## 18. Reopening Conditions

Reopen RN-050 if a representative production unit requires multiple independently controlled top-level Procedures under one atomic Job identity, if product scheduling itself must be deterministic NCS semantics, or if recovery cannot preserve Job/Procedure/parameter identity without a stronger lifecycle model.