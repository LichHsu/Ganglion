# RN-059 — Semantic Evidence Versus High-Rate Telemetry Boundary

**Status:** Concluded — control-relevant information must cross an explicit semantic admission/projection boundary; high-rate telemetry may remain a separate observational plane  
**Research parent:** RFC-009 — Studio / Causal Twin Model  
**Date:** 2026-09-21  
**Implementation commitment:** None

---

## 1. Research Question

> What belongs in the semantic read/evidence model versus high-rate telemetry, so Causal Twin remains causally/evidentially precise without forcing every encoder sample or waveform into immutable execution evidence?

---

## 2. Two Observational Planes

Accepted first split:

~~~text
Semantic Evidence Plane
    control/effect/verification-relevant semantic facts

Telemetry Plane
    high-rate observational samples/metrics not required by
    the accepted control/evidence claim
~~~

These planes may be displayed together but have different authority and retention requirements.

---

## 3. Semantic Evidence Plane

Includes facts required to understand/replay/verify accepted semantics, such as:

~~~text
admitted SemanticInput / Observation evidence
Condition truth/occurrence evidence
Procedure / Operation / ActionIntent identities
Safety decisions
ActionExecution lifecycle
recovery/reconciliation evidence
RFC-005 effect evidence
Job/ProductParameterSet context
Alarm source/projection evidence
Contract / verifier findings
~~~

These participate in accepted semantic/evidence identities and frontiers.

---

## 4. Telemetry Plane

Examples:

~~~text
high-rate encoder samples
servo current waveform
temperature trend sampled faster than control semantics require
CPU/runtime counters
vendor diagnostic registers
oscilloscope-like traces
network latency samples
UI-only trend points
~~~

when they do not affect the control/verification claim.

Telemetry may be lossy/downsampled/retained differently by product policy, provided no accepted semantic claim silently depends on discarded samples.

---

## 5. Governing Promotion Rule

If information can change:

~~~text
Procedure progression
Condition truth
ActionIntent generation
arbitration/Safety decision
Contract verdict
RFC-005 effect/recovery claim
Job completion semantics
~~~

then it is **not merely telemetry**.

It must cross an explicit deterministic semantic admission/projection boundary and become evidence-visible at the strength required by that claim.

---

## 6. Runtime Must Not Read Hidden Telemetry

Rejected:

~~~text
Runtime Condition
    reads current value from telemetry cache
    but cache samples are not admitted/evidenced
~~~

because replay/verification cannot reconstruct the same decision.

Accepted:

~~~text
raw sensor/telemetry stream
    -> declared adapter/projection
    -> SemanticInput / Observation / Condition evidence
    -> deterministic control
~~~

The raw stream itself need not always enter the core evidence set.

---

## 7. Raw Samples Are Not Always Mandatory

Example:

~~~text
10 kHz pressure samples
    -> deterministic adapter
    -> PressureBelowThreshold occurrence
~~~

If the accepted claim requires only the threshold occurrence and the adapter's authority/projection contract is sufficient:

~~~text
retained semantic threshold evidence
may be sufficient
~~~

without retaining every 10 kHz sample.

This mirrors RFC-005's rule that evidence strength is claim-relative.

---

## 8. When Raw/Window Evidence Becomes Required

Raw or summarized high-rate data becomes required evidence when the claim depends on properties not reconstructable from the semantic projection alone.

Examples:

~~~text
vibration stayed below X for entire 200 ms interval
overshoot never exceeded Y
temperature waveform met a ramp profile
position settled within tolerance without excursion
~~~

Then the assessment must require either:

~~~text
A. the relevant retained sample/window evidence
or
B. an authority-bearing deterministic summary/attestation
   whose semantics explicitly prove the required property
~~~

Do not pretend a final Condition bit proves an unrecorded waveform property.

---

## 9. Telemetry-Derived Summary

A semantic summary may replace raw samples only when its contract defines:

~~~text
source signal identity
time/window semantics
coverage/completeness
quality/gap handling
deterministic aggregation/projection
summary meaning
version/identity
~~~

Examples:

~~~text
MaxTemperatureOverWindow
SettledWithinTolerance
NoSampleGapDuringDwell
RMSVibrationWithinBand
~~~

Exact summary vocabulary is domain-specific and not part of RFC-009 first primitives.

---

## 10. Gaps

Telemetry gap handling is claim-specific.

If telemetry is UI-only:

~~~text
gap -> chart gap / stale telemetry
~~~

If an accepted semantic summary requires complete sample coverage:

~~~text
gap -> summary Unknown / invalid / evidence frontier
~~~

according to its declared semantics.

Never interpolate across a gap and treat the interpolation as observed evidence.

---

## 11. Twin Display

A Causal Twin may overlay:

~~~text
semantic timeline
+ telemetry chart
~~~

but must distinguish:

~~~text
semantic/evidence fact
raw telemetry observation
downsampled visualization
interpolated/rendered value
~~~

Visual interpolation is presentation only.

---

## 12. Time Domains

Telemetry may carry source/device/wall-clock timestamps different from Ganglion logical time.

Therefore each telemetry series must declare its time domain/alignment basis when correlated with semantic evidence.

Do not silently equate:

~~~text
device sample timestamp
host receipt time
Ganglion logical time
UI wall clock
~~~

Exact multi-time synchronization remains a later design concern unless a claim depends on it.

---

## 13. Historical Evidence

RFC-007 allows optional claim-specific external evidence objects.

A telemetry archive may therefore be content-addressed and linked to a Run Evidence Core/Assessment without becoming mandatory core evidence for every run.

Absence of optional telemetry:

~~~text
does not invalidate claims that do not require it
~~~

but produces Partial/Unavailable when a later assessment explicitly requires that telemetry.

---

## 14. High-Rate Streaming Does Not Need Immutable Log Record Per Sample

The semantic model does not require:

~~~text
one M18 ExecutionLogRecord per encoder sample
~~~

for all telemetry.

That would create storage/throughput cost without semantic value.

Only control/evidence-relevant projections need durable semantic evidence according to their claim requirements.

---

## 15. Causal Graph Boundary

Pure telemetry has no automatic causal edge into WHY/WHY-NOT graphs.

When admitted/projection evidence contributes to a Condition/Operation:

~~~text
semantic projection/evidence relation
~~~

provides the causal/provenance bridge.

Do not infer causal contribution from chart timing alone.

---

## 16. Conclusion

**Hypothesis result: DUAL SEMANTIC-EVIDENCE / TELEMETRY PLANE SUPPORTED.**

Accepted rule:

~~~text
control-relevant or claim-relevant data
    -> explicit semantic projection/admission
    -> evidence according to required claim strength

high-rate observational data not used by semantics
    -> telemetry plane
    -> optional retention/display
~~~

Raw high-rate samples are retained only when the target semantic/assurance claim requires them or no sufficient authority-bearing summary exists.

No telemetry protocol, historian, time-series database, downsampling algorithm, signal schema, or streaming implementation is authorized.

---

## 17. Next RFC-009 Research Question

> With authority, synchronization, provenance, and telemetry boundaries fixed, are the RFC-009 promotion criteria research-complete, or is a separate source/topology/timeline data contract still semantically necessary before closure?

Do not choose a UI framework during closure.

---

## 18. Reopening Conditions

Reopen RN-059 if a representative control feature requires direct high-rate telemetry access that cannot be expressed through a deterministic semantic projection, if a target assessment requires continuous-signal guarantees not representable by retained windows/summaries, or if telemetry retention cost becomes a decision blocker.