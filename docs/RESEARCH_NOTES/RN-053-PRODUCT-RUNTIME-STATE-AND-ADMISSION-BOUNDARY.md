# RN-053 — Product / Runtime State Separation and Semantic Admission Boundary

**Status:** Concluded — product services may choose/request control work but only explicit semantic admission creates control-relevant state; transport/UI/database state remains outside NCS  
**Research parent:** RFC-008 — Product Engineering Model  
**Date:** 2026-09-21  
**Implementation commitment:** None

---

## 1. Research Question

> Which product state must remain outside deterministic NCS semantics, and what exact admission boundary turns product-side Job/manual/recipe/mode actions into control-relevant semantic inputs without coupling HMI/product service availability to machine execution?

---

## 2. M20 Provides the Process-Boundary Precedent

M20 already establishes:

~~~text
operator client
    -> transport-neutral LocalControl request
    -> local named pipe
    -> LocalHost
    -> existing Ganglion semantic operation
~~~

with explicit rules:

~~~text
LocalHost owns production execution state
client does not own Runtime/Safety/Hardware objects
requestId has no semantic identity
transport timing does not enter logical time
protocol failure != production fault
UI/client restart does not redefine execution state
~~~

RFC-008 generalizes this architectural principle beyond the temporary M20 command set.

---

## 3. Three Product-State Classes

### P0 — Presentation / Convenience State

Examples:

~~~text
current UI page
selected table row
alarm filter
recipe editor draft cursor
window layout
recent-file list
localized text
~~~

Never NCS semantic state.

Loss/restart changes user experience only.

### P1 — Product Orchestration State

Examples:

~~~text
Job queue
production-order priority
recipe catalog
draft ProductParameterSet revisions
operator login/session
commissioning work-order context
alarm acknowledgement/history database
MES scheduling metadata
~~~

May influence **which request is proposed next**, but does not directly determine current Runtime/Procedure state.

### P2 — Admitted Control Context

Only after explicit semantic admission:

~~~text
JobActivationContext
ProductParameterSet identity bound to JobExecution
Manual OperationInvocation
mode/authorization context required for a decision
other declared semantic input/context
~~~

These become deterministic/evidence-bearing control context.

---

## 4. Admission Is the Authority Boundary

Accepted flow:

~~~text
Product state / user choice
    -> construct canonical semantic request
    -> validate identity/type/domain/authorization prerequisites
    -> explicit admission
    -> allocate/bind semantic occurrence identity
    -> immutable evidence-bound context
    -> existing Procedure / Operation / Runtime / Control / Safety semantics
~~~

Before admission:

~~~text
product proposal
~~~

After admission:

~~~text
historical semantic fact/context
~~~

Product-side mutable storage is no longer authoritative for that admitted occurrence.

---

## 5. Transport Envelope Is Not Semantic Identity

M20 explicitly states:

~~~text
requestId supplied by client
requestId has no Runtime semantic identity/dedupe meaning
~~~

RFC-008 preserves this.

Future:

~~~text
HTTP request ID
named-pipe request ID
UI command object ID
message bus delivery ID
~~~

must not automatically become:

~~~text
JobExecutionId
OperationInvocationId
ActionIntentId
~~~

Semantic identities are allocated/derived by the semantic admission contract.

---

## 6. Job Queue Is Not Runtime State

A scheduler may maintain:

~~~text
Job A
Job B
Job C
priority/order
~~~

and choose A next.

Once A is admitted as JobExecution J:

~~~text
J context is immutable
J execution no longer depends on queue row contents
~~~

Reordering/deleting B/C cannot alter J.

Editing the database row for A cannot rebind J.

---

## 7. Recipe Catalog / Drafts Are Not Active Configuration

Product system may contain:

~~~text
ProductA v3
ProductA v4 draft
ProductB
~~~

Only the explicitly selected/validated ProductParameterSet identity bound at Job admission becomes execution context.

Later catalog edits do not affect the active Job.

---

## 8. Alarm State Is Downstream Product State

RN-052 AlarmInstance acknowledgement/latch/history remains P1 product state unless a future explicit control requirement says otherwise.

Therefore:

~~~text
alarm DB unavailable
alarm viewer crashes
ack history service restarts
~~~

must not change underlying Runtime/Safety/Equipment semantics.

Alarm source evidence remains in the authoritative control/evidence layers.

---

## 9. Operator Session Is Not Persistent Physical Authority

Authentication/authorization service may decide whether to admit a manual request.

Once the request is admitted:

~~~text
actor identity / product authorization result
    -> evidence context
~~~

but future ActionIntent still requires fresh Safety evaluation.

Logout/disconnect does not rewrite already-produced historical evidence.

For continued-presence operations such as deferred hold-to-run Jog, a future explicit ongoing authority semantic would be required.

---

## 10. Mode Changes

Operating mode has two layers:

~~~text
UI/display mode selection
    P0/P1 only

mode used by product authorization or Safety/control decision
    must become explicit admitted/current decision context
~~~

A product service cannot silently change a database `Mode=Manual` field and thereby alter physical authority.

Mode changes that matter must cross a versioned/evidence-bearing semantic boundary.

---

## 11. Product-Service Failure

Once a Job/Procedure/ActionExecution is active:

~~~text
HMI crash
recipe service crash
alarm service crash
scheduler restart
client named-pipe disconnect
~~~

does not by itself:

~~~text
stop Runtime
cancel external execution
clear Alarm source facts
change active ProductParameterSet
change Safety policy
resolve recovery
~~~

unless an explicit accepted semantic contract defines such dependency.

This prevents product UX availability from becoming hidden machine-control semantics.

---

## 12. Runtime Must Not Poll Mutable Product State

Rejected architecture:

~~~text
Runtime/Procedure step
    -> query recipe DB for current value
    -> query UI service for mode
    -> query Job queue for next branch
~~~

because those mutable external stores become undeclared execution state.

Accepted:

~~~text
product state
    -> explicit validated admission/context snapshot
    -> deterministic execution
~~~

New product information can enter only through another declared semantic input/context boundary.

---

## 13. Read Models / Clients

Product clients may consume:

~~~text
health
Job status
Alarm projections
execution/evidence views
diagnostics
~~~

through stable facades.

Read models may be rebuilt/restarted without owning the control truth.

This supports RFC-009's later read-only Causal Twin direction.

---

## 14. IPC Is Mechanism, Admission Contract Is Semantics

Current named pipe is one local transport.

RFC-008 does not make named pipes part of the product semantic model.

Future UI/client transport may change while preserving:

~~~text
request validation
semantic admission
identity allocation
authority checks
evidence binding
~~~

Transport-specific retries/delivery behavior must never silently create duplicate semantic admissions.

Exact idempotency API is future design.

---

## 15. Conclusion

**Hypothesis result: EXPLICIT SEMANTIC ADMISSION BOUNDARY SUPPORTED.**

Accepted architecture:

~~~text
P0 Presentation state
P1 Product orchestration state
        ↓ explicit request
Semantic Admission Boundary
        ↓
P2 immutable admitted control context
        ↓
Procedure / Runtime / Control / Safety
~~~

Product clients/services can fail/restart without redefining already-admitted control semantics.

Mutable product stores are never hidden Runtime state.

No admission API, IPC extension, Job service, database schema, authorization implementation, or UI is authorized.

---

## 16. Next RFC-008 Research Question

> Does one complete ProductA scenario — recipe selection, Job activation, automatic Procedure, manual commissioning/Teach revision, alarm projection, recovery, and evidence — fit RN-049 through RN-053 without adding another semantic primitive or bypass path?

Use that scenario as the final promotion test before RFC-008 closure.

---

## 17. Reopening Conditions

Reopen RN-053 if a representative product feature requires continuous product-service state to be normative control state, if a Job cannot continue safely across client/product-service restart, or if the semantic admission boundary cannot prevent transport retries from duplicating physical/control requests.