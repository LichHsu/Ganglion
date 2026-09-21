# RN-051 — Manual Commissioning Authority Path and Jog Frontier

**Status:** Concluded — discrete manual/commissioning operations fit normal Operation→ActionIntent→Safety semantics; true hold-to-run Jog requires additional control/recovery semantics  
**Research parent:** RFC-008 — Product Engineering Model  
**Date:** 2026-09-21  
**Implementation commitment:** None

---

## 1. Research Question

> What is the minimum manual/commissioning authority path so engineer-triggered operations, Teach, mechanism control, and Jog cannot bypass normal ActionIntent/Safety/recovery/evidence semantics?

---

## 2. Manual Request Is Not Physical Authority

First path:

~~~text
Engineer / Commissioning client
    -> ManualOperationRequest
    -> product authorization / mode check
    -> canonical Equipment Operation invocation
    -> normal deterministic projection
    -> ActionIntent
    -> arbitration
    -> fresh Safety evaluation
    -> dispatch / lifecycle / effect evidence
~~~

Manual UI/client code must not call a physical dispatcher directly.

---

## 3. Commissioning Session Is Context, Not Capability

A manual/commissioning session may bind:

~~~text
CommissioningSession identity
operator/engineer identity
purpose / work-order context
operating mode context
target deployment identity
~~~

for audit and product authorization.

But:

~~~text
valid CommissioningSession
!=
permission to actuate anything
~~~

Each physical operation still requires current operation validity, arbitration, and Safety authorization.

Do not cache one Safety Allow for the session.

---

## 4. Product Authorization and Safety Are Independent

Product authorization answers:

> may this human/client request this engineering operation?

Safety answers:

> may this concrete ActionIntent actuate now under the current Safety policy/context?

Accepted composition:

~~~text
product authorization
AND
Safety authorization
~~~

Neither replaces the other.

RFC-008 does not design RBAC/users/roles; it only establishes the separation.

---

## 5. Discrete Manual Operations

Operations such as:

~~~text
Clamp.Open
Clamp.Close
Vacuum.Enable
Vacuum.Disable
Axis.Home
Axis.MoveTo(CommissioningLocation)
bounded relative move
~~~

fit the normal Operation/ActionIntent path when their semantics are already defined.

They do not need an automated Job wrapper.

Each invocation has its own identity/evidence and may be grouped by CommissioningSession for audit.

---

## 6. Manual Operation Recovery

Once dispatched, a manual operation becomes a normal ActionExecution.

Therefore:

~~~text
UI/client crashes
operator disconnects
commissioning client restarts
~~~

must not cause blind redispatch or erase the external execution.

M13/RFC-005 reconciliation/evidence rules remain authoritative.

A new UI session may observe/reconcile the existing execution; it does not own the physical truth.

---

## 7. Operator Presence Is Not Implicit

A one-shot manual request proves only that the request was admitted at one boundary.

It does not prove:

~~~text
operator is still holding a button
operator is still present
network/client connection is still alive
continuous permission remains valid
~~~

Any operation whose safety semantics require continued human presence needs an explicit ongoing authority model.

---

## 8. True Hold-to-Run Jog Does Not Fit Current One-Shot Lifecycle

Industrial Jog commonly means:

~~~text
motion continues only while operator maintains an enabling/hold condition
release/loss of authority must stop motion predictably
~~~

Current Ganglion M12/M13 baseline provides:

~~~text
one-shot ActionIntent
asynchronous execution
no universal cancellation command
Stop() does not cancel pending executions
restart reconciliation rather than assumed stop
~~~

Therefore a single one-shot `JogStart` ActionIntent cannot safely imply:

~~~text
continue until UI button release
~~~

because UI disconnect/restart/recovery semantics would be undefined.

---

## 9. Two Distinct Jog Meanings

### J1 — Bounded Manual Increment

Example:

~~~text
MoveRelative(+0.1 mm)
MoveRelative(-0.1 mm)
~~~

Each command is a discrete bounded Operation.

This fits existing semantics.

### J2 — Hold-to-Run Continuous Jog

Requires additional semantics such as one of:

~~~text
authority lease + renewal + expiry
deadman/enable Condition with fail-safe stop semantics
explicit start/stop/cancel lifecycle
bounded motion pulse repeatedly re-authorized
~~~

Exact design is not selected.

J2 is a genuine control/recovery problem, not merely a UI event.

---

## 10. Teach Is Two Separate Authority Domains

Teach is not one magical UI write.

Conceptually:

~~~text
A. position equipment
    -> manual Operation(s)
    -> normal ActionIntent / Safety / physical evidence

B. capture/configure value
    -> read controller-known Observation/Condition/value
    -> create candidate configuration binding
    -> validate + assign new semantic/configuration identity
~~~

Physical movement and configuration mutation must remain separately evidenced.

---

## 11. Teach Location Classification

A taught value's identity scope depends on its declared meaning.

Examples:

~~~text
machine calibration/location used across products
    -> likely I2 MachineSemanticConfiguration or I3 deployment/calibration binding

product-specific target/location
    -> ProductParameterSet / I4 Job value
~~~

Teach UI must not decide the scope from where the button appears.

The declaration/model determines the identity class.

---

## 12. Teach Does Not Mutate Active Semantics In Place

Capturing a taught value creates:

~~~text
candidate new configuration / parameter-set revision
~~~

not:

~~~text
silent mutation of an active Job/controller
~~~

Activation follows RN-049/RN-050 identity boundaries.

If the taught value is I2 and stateful control already uses the previous value, a fresh semantic activation boundary is required absent an explicit migration contract.

---

## 13. Operating Mode

Commissioning/Manual/Auto mode that affects allowed operations must be explicit authority context.

Rejected:

~~~text
UI page = Manual
therefore manual actuation allowed
~~~

Accepted:

~~~text
explicit mode context
-> product authorization
-> Safety context/policy as applicable
-> evidence
~~~

UI presentation is only a projection.

---

## 14. Evidence Requirements

For each manual/commissioning action, evidence should be able to bind:

~~~text
CommissioningSession identity if used
requesting actor/client identity where required
operating mode / product authorization context
OperationInvocation identity
ActionIntent / SafetyDecision
ActionExecution lifecycle
RFC-005 effect/observation evidence
configuration revision for Teach capture/activation
~~~

Exact log/schema representation remains unselected.

---

## 15. Conclusion

**Hypothesis result: MANUAL AUTHORITY PATH SUPPORTED; TRUE HOLD-TO-RUN JOG EXPOSES A REAL SEMANTIC GAP.**

Discrete manual/commissioning operations fit the normal Ganglion authority path and do not require a second manual execution engine.

Teach is explicitly split into physical positioning and versioned configuration capture/activation.

True hold-to-run Jog cannot be honestly claimed using only the current one-shot ActionIntent/lifecycle semantics.

No commissioning API, RBAC model, Jog implementation, cancellation protocol, lease mechanism, Teach storage schema, or UI is authorized.

---

## 16. Product-Scope Decision Required

RFC-008 now needs one product-scope decision:

~~~text
Option A — First-phase RFC-008 requires only discrete bounded manual motion.
           True hold-to-run Jog is deferred to a later explicit
           control/recovery research trigger.

Option B — True hold-to-run Jog is a first-phase product requirement.
           RFC-008 must treat this as a blocker and reopen/extend
           RFC-003/RFC-005 control/recovery semantics before closure.
~~~

This is not safely decidable from repository mechanics alone; it determines first-phase product scope.

---

## 17. Next Research After Decision

If Option A:

> continue to Alarm Projection versus diagnostic/verifier findings.

If Option B:

> pause RFC-008 breadth and research a hold-to-run authority/stop/recovery contract first.

---

## 18. Reopening Conditions

Reopen the discrete manual path if a representative commissioning action cannot be expressed as a canonical Equipment Operation through normal Safety/recovery/evidence semantics, or if operator/product authorization must directly participate in physical authority rather than remaining an independent upstream gate.