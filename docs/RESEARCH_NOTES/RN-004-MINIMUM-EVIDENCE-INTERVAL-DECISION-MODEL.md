# RN-004 — Minimum-Evidence Interval Decision Model

**Status:** Concluded — bounded evidence can gate deeper RFC-011 measurement  
**Research parent:** RFC-011 — Execution Performance and Physical Timing  
**Date:** 2026-09-21  
**Implementation commitment:** None

---

## 1. Research Question

RN-002 defined the Job/control-tax model. RN-003 established that public/vendor timing examples cannot substitute for target-equipment evidence.

RN-004 asks:

> Can conservative lower/upper bounds make the first RFC-011 viability/priority decision, so precise measurement is requested only for terms whose uncertainty can change the conclusion?

The goal is not to avoid measurement. It is to avoid measuring dimensions that cannot change the decision.

---

## 2. Job-Throughput Model

For one concrete C1 deployment candidate:

~~~text
T_req
    maximum acceptable Job critical-path cycle time
    from the actual equipment/throughput requirement

B
    non-Ganglion critical-path time
    after valid overlap/concurrency accounting

G
    Ganglion blocking time on the Job critical path

T = B + G
~~~

For early research:

~~~text
B ∈ [B_min, B_max]
G ∈ [G_min, G_max]
~~~

Every bound must retain evidence provenance.

---

## 3. Throughput Decision Cases

### T1 — Runtime cannot solve the cycle problem

If:

~~~text
B_min > T_req
~~~

then even G = 0 cannot satisfy the cycle target.

Conclusion:

> Runtime optimization cannot make this Job meet the requirement.

The next uncertainty is physical process, resource scheduling, architecture, or the requirement boundary.

### T2 — Conservative total bound already meets the target

If:

~~~text
B_max + G_max <= T_req
~~~

then the Job cycle target is satisfied throughout the stated evidence envelope.

Conclusion:

> Job-cycle viability does not justify deeper Runtime optimization research.

Reaction deadlines, overload, recovery timing, or tails may still remain separate questions.

### T3 — Current path definitely misses, and Ganglion could matter

If:

~~~text
B_min < T_req

and

B_min + G_min > T_req
~~~

then the current path is definitely over target while removing some Ganglion time could theoretically change the result.

Conclusion:

> Tighten B/G evidence and quantify the required Ganglion reduction before selecting a hotspot.

### T4 — Evidence straddles the decision

If the current total interval crosses T_req:

~~~text
[B_min + G_min,
 B_max + G_max]
~~~

then refine only the variable whose uncertainty can move the result across the target.

Do not automatically measure every C1 component more precisely.

---

## 4. Required Software Reduction

For sufficiently tight values:

~~~text
T = B + G
T > T_req
B < T_req
~~~

the minimum Ganglion reduction required is:

~~~text
Delta_G_required
    = T - T_req
~~~

If all Ganglion blocking work were uniformly accelerated by factor s:

~~~text
G_new = G / s
~~~

the idealized minimum speedup required is:

~~~text
s_required
    = G / (T_req - B)
~~~

This is a feasibility bound, not an implementation recommendation.

For a candidate cost center occupying fraction f of G:

~~~text
X = f × G
~~~

If:

~~~text
Delta_G_required > X
~~~

then deleting that candidate completely still cannot close the cycle gap.

Conclusion:

> That cost center cannot be the standalone solution.

---

## 5. Reaction-Path Interval Model

For each deadline-bearing observation → dispatch edge:

~~~text
D
    required physical response deadline

V
    ingress/egress/vendor-boundary time not owned by Ganglion

G_edge
    Ganglion synchronous contribution

R = V + G_edge
~~~

Use:

~~~text
V ∈ [V_min, V_max]
G_edge ∈ [G_edge_min, G_edge_max]
~~~

### R1 — Bounded path meets deadline

If:

~~~text
V_max + G_edge_max <= D
~~~

then the stated bounded path meets the deadline.

### R2 — Non-Ganglion path alone misses deadline

If:

~~~text
V_min > D
~~~

then even zero Ganglion execution time cannot repair the response path.

Conclusion:

> Investigate vendor/fieldbus/device architecture or the requirement boundary, not Runtime optimization.

### R3 — Evidence straddles deadline

If:

~~~text
[V_min + G_edge_min,
 V_max + G_edge_max]
~~~

crosses D, refine the uncertain term that can move the result across the deadline.

Do not automatically decompose the entire Runtime.

---

## 6. Minimum Evidence Set

For Job throughput, the first evidence request needs only:

~~~text
T_req
B_min / B_max
G_min / G_max
~~~

For each deadline-bearing edge:

~~~text
D
V_min / V_max
G_edge_min / G_edge_max
~~~

This is smaller than demanding full per-component distributions before the first decision.

---

## 7. Bound Provenance

Possible sources include:

~~~text
requirement / contract
vendor guaranteed maximum/minimum
engineering calculation
commissioning measurement
HIL trace
production trace
controlled benchmark
synthetic sensitivity assumption
~~~

Important:

- synthetic bounds support sensitivity only;
- a measured sample maximum is not automatically a guaranteed upper bound;
- a vendor typical value is not automatically a worst-case bound;
- median/P50 data must not be presented as a hard upper bound.

---

## 8. Decision-Driven Measurement Rule

When an interval straddles a decision boundary:

~~~text
measure the variable whose uncertainty can move the result
~~~

not:

~~~text
measure every available metric
~~~

Example:

~~~text
T_req known
B tightly bounded
G wide / unknown
~~~

Measure Ganglion end-to-end blocking time.

But if:

~~~text
G tightly bounded
B wide because physical settling is unknown
~~~

another Runtime benchmark has low information value.

Measure the physical path instead.

This is the RFC-011 value-of-information rule.

---

## 9. Tail / Jitter Escalation

Interval reasoning controls when L5 tail/jitter research becomes necessary.

Escalate when:

- the requirement itself is worst-case/tail based;
- the upper bound comes from insufficient samples;
- average timing passes but slack is small;
- GC/background work may widen G materially;
- vendor/network timing has meaningful variance;
- overload changes the path.

Do not run a dedicated-host P99 campaign merely because P99 is generally interesting.

---

## 10. C1 Application Without Inventing Numbers

For C1 TransferCell, the evidence slots are:

~~~text
T_req
    target transfer-cycle requirement

B
    clamp/vacuum/motion/settling/resource critical path

G
    blocking Ganglion work that extends that path

D_move?
    deadline, if any, for an observation → MoveAxis dispatch edge

V_move
    ingress + egress/vendor boundary contribution

G_move
    Ganglion synchronous contribution to that edge
~~~

These values are not currently established.

RN-004 therefore makes no C1 viability claim.

---

## 11. Conclusion

**Hypothesis result: SUPPORTED.**

Conservative interval evidence can gate deeper RFC-011 research.

The next research artifact should not be another generalized performance benchmark. It should be a target-specific evidence record that supplies or bounds the small set of values needed to evaluate T1–T4 and R1–R3.

Research order:

~~~text
requirement boundary
→ conservative physical/control bounds
→ determine whether decision already resolves
→ refine only the interval that straddles the decision
→ attribute Runtime hotspots only if Ganglion remains decision-relevant
~~~

No universal numeric threshold is introduced.

No implementation is authorized.

---

## 12. Reopening Conditions

Reopen RN-004 if:

- interval reasoning is too coarse for an actual target decision;
- concurrency makes B + G invalid for a target Job;
- the requirement is probabilistic/statistical and cannot be represented conservatively by these bounds;
- distributed timing/correlation becomes part of the control boundary;
- a real deployment exposes a missing decision-changing variable.

Do not reopen merely because more precise measurements become available.
