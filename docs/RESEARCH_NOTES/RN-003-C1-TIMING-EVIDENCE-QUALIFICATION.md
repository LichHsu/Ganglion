# RN-003 — C1 Timing Evidence Qualification

**Status:** Concluded — public/vendor timing data is suitable for sensitivity framing, not deployment representativeness  
**Research parent:** RFC-011 — Execution Performance and Physical Timing  
**Date:** 2026-09-21  
**Implementation commitment:** None

---

## 1. Research Question

RN-002 established:

~~~text
C1 — TransferCell
~~~

as the first canonical semantic skeleton, but found no target-equipment physical timing requirements in the repository.

RN-003 asks:

> Can public industrial/vendor timing data safely substitute for target-equipment evidence when parameterizing C1 for RFC-011 Job-level control-tax research?

The purpose is to determine whether RFC-011 can continue toward a viability conclusion using generic "industry typical" timing numbers.

---

## 2. Decision Criterion

Public/vendor data would be sufficient for deployment-representative C1 parameterization only if the relevant timing quantities were stable enough across realistic configuration differences that a generic value or narrow envelope remained defensible.

Relevant C1 quantities include:

~~~text
vacuum establishment
clamp / pneumatic actuation
axis motion
axis settling
vendor ingress / egress
deadline-bearing response
~~~

If timing materially depends on device selection, stroke/path, load, pressure, dynamics, network, or project-specific requirements, public values may still support sensitivity research but cannot establish target viability.

---

## 3. Vacuum Evidence

SMC's ZB compact vacuum unit advertises, for that product family:

~~~text
valve response:
    5 ms

vacuum response:
    28 ms
~~~

Reference:

- SMC ZB Compact Vacuum Unit
- https://www.smcworld.com/webcatalog/en-jp/vacuum-equipment/vacuum-ejectors-vacuum-generators/ZB-E

A different SMC compact ejector family, ZA, documents a response-time example of approximately:

~~~text
40 ms
to -60 kPa
with an explicit nozzle and piping configuration
~~~

Reference:

- SMC ZA Compact Vacuum Ejector
- https://www.smcworld.com/catalog/en/vacuum/ZA-E/za-web_en/data/za-web_en.pdf

### Finding V1

Even within one vendor and one broad function, the published response quantity depends on product family and test/configuration conditions.

Therefore:

> "vacuum response time" is not one reusable industry constant.

The ZB/ZA values can help construct sensitivity cases.

They cannot establish the physical-establishment duration of C1's target Chuck/Vacuum without target hardware/configuration evidence.

---

## 4. Pneumatic / Clamp Evidence

SMC compact-cylinder documentation provides broad piston-speed ranges.

Examples include:

~~~text
CQS standard:
    approximately 30–400 mm/s

CQS smooth / many compact series:
    approximately 50–500 mm/s
~~~

Reference:

- SMC CQS Compact Cylinder
- https://www.smcworld.com/catalog/en/actuator/CQS-CDQS-E/7-3-2-p0791-0856-CQS_en/data/7-3-2-p0791-0856-CQS_en.pdf

SMC also documents specialty compact/high-speed products up to approximately:

~~~text
2500 mm/s
~~~

under stated product/stroke conditions.

Reference:

- SMC Specialty Cylinders web catalog
- https://www.smcworld.com/webcatalog/en-jp/air-cylinders/specialty-cylinders/?view=list

Several datasheets explicitly qualify speed as no-load or dependent on operating conditions.

### Finding P1

A cylinder speed specification is not itself an operation duration.

At minimum:

~~~text
travel time
    depends on stroke
    + achieved velocity profile
    + load
    + pressure / flow
    + cushioning / mechanics
    + sensing / confirmation
~~~

Therefore a generic "clamp time" cannot be derived honestly from one catalog speed number.

---

## 5. Motion / Settling Evidence

Beckhoff TwinCAT NC PTP documentation describes positioning in terms of:

~~~text
target position / path length
set velocity
acceleration
deceleration
jerk
~~~

Reference:

- Beckhoff TwinCAT NC PTP
- https://download.beckhoff.com/download/document/automation/twincat2/TX1250_NC_PTP_EN.pdf

Beckhoff's axis commissioning documentation additionally states that suitable acceleration/deceleration/jerk values depend heavily on the desired behavior, drive technology, machine properties, and load, and should be established through test runs.

Reference:

- Beckhoff TwinCAT NC Basics
- https://download.beckhoff.com/download/document/automation/twincat2/TwinCAT2_NC_Basics_EN.pdf

Beckhoff also exposes a configurable maximum permissible position-settling time for exact-stop monitoring rather than one universal settling duration.

Reference:

- Beckhoff P-AXIS-00532 — Maximum position settling time
- https://infosys.beckhoff.com/content/1033/tf5200_axis_position_monitoring/92801291.html

### Finding M1

There is no defensible generic `MoveAxis` duration for C1.

The duration is a function of a concrete motion profile and machine.

Settling is separately dependent on the actual mechanical/control response and acceptance window.

---

## 6. Response-Path Evidence

Industrial timing requirements may also be defined over an end-to-end physical path rather than an individual software component.

OPC UA Safety defines safety-function response time as worst-case elapsed time from actuation of a safety sensor until the corresponding safe state of the safety actuator is achieved, including fault/error conditions.

Reference:

- OPC Foundation — OPC UA Part 15: Safety
- https://reference.opcfoundation.org/specs/OPC-10000-15/3.1.1.10

RN-003 does not claim that C1 is a safety function or that this standard applies directly to Ganglion.

The relevance is methodological:

> an important response requirement may be project-specific and end-to-end; component-average timing cannot substitute for it.

---

## 7. Synthesis

The public evidence does **not** support a single reusable C1 timing profile.

It supports a stronger methodological conclusion:

~~~text
device category
≠
operation duration

catalog response
≠
target machine response

logical-time example
≠
physical timing requirement

component timing
≠
end-to-end deadline
~~~

Published vendor data contains useful parameters and example response measurements, but the quantities vary with:

- selected product family;
- nozzle / piping;
- stroke / path length;
- load;
- pressure / flow;
- acceleration / deceleration / jerk;
- machine mechanics;
- settling window;
- control tuning;
- network/fieldbus path;
- project-specific timing requirements.

---

## 8. What Public Data *Can* Be Used For

Public/vendor evidence remains useful for **sensitivity framing**.

Valid use:

~~~text
"Explore C1 behavior over physically plausible order-of-magnitude ranges
to determine which parameter must be measured accurately."
~~~

Invalid use:

~~~text
"Use a catalog example as C1's representative equipment timing
and declare Ganglion viable/non-viable."
~~~

For sensitivity research, every public number must preserve its provenance and test/configuration assumptions.

Do not average unrelated products into an invented "industry typical" value.

---

## 9. Evidence Qualification Levels

RN-003 classifies timing evidence for RFC-011:

### Q0 — Semantic/example value

Examples:

- DSL logical-time delay;
- documentation example timeout;
- synthetic simulation value.

Use:

- semantic tests;
- sensitivity exploration.

Not valid for deployment timing claims.

### Q1 — Public/vendor component specification

Examples:

- valve response;
- product-family vacuum response;
- cylinder speed envelope;
- configured motion dynamics.

Use:

- plausible sensitivity bounds;
- component-selection reasoning.

Not sufficient for target Job viability by itself.

### Q2 — Target-device/configuration evidence

Examples:

- selected actuator/vendor specification;
- selected axis motion profile;
- selected fieldbus/adapter timing;
- target equipment engineering calculation.

Use:

- C1 parameterization when assumptions match the intended deployment.

Still distinguish specification from measured field behavior.

### Q3 — Target-system measured evidence

Examples:

- commissioning trace;
- HIL measurement;
- production trace;
- named host/runtime/vendor/device configuration.

Use:

- actual Job critical-path and control-tax evidence;
- tail/jitter characterization when methodology supports it.

### Q4 — Deployment assurance evidence

Needed only for stronger deadline claims.

May include:

- deployment-specific WCET/schedulability argument;
- safety timing assurance where applicable;
- validated worst-case communication/device behavior.

RN-003 does not define how Q4 is proven.

---

## 10. Conclusion

**Hypothesis result: PUBLIC/VENDOR DATA IS INSUFFICIENT AS A SUBSTITUTE FOR TARGET-EQUIPMENT TIMING EVIDENCE.**

The evidence supports:

> Public industrial/vendor timing data can constrain sensitivity ranges and identify parameters worth measuring, but it cannot make C1 deployment-representative without matching target hardware, configuration, Job structure, and requirements.

Therefore RFC-011 should not create a generic "industry typical TransferCell" and use it for viability claims.

The preferred evidence path remains:

~~~text
L1 target requirement
+
L2 target critical-path / physical timing
↓
L3 minimum end-to-end Ganglion measurement
↓
only if decision-relevant:
L4 cost attribution
L5 tail / capacity / dedicated-host evidence
~~~

No additional Runtime benchmark is justified by RN-003.

---

## 11. Next Research Question

RN-003 narrows the remaining no-target-data option to one legitimate activity:

> Can sensitivity-only C1 analysis identify which missing target parameters have the highest decision value, without pretending to establish deployment viability?

That question may be answered analytically before requesting expensive HIL or commissioning measurements.

---

## 12. Reopening Conditions

Reopen RN-003 if:

- a cross-vendor standard establishes a timing parameter that is genuinely portable enough to replace target evidence for one C1 stage;
- Ganglion's target equipment class is narrowed enough that one certified/configured component profile becomes part of the deployment definition;
- new evidence shows that one public timing parameter is invariant across the configuration dimensions identified here.

Do not reopen merely because another vendor publishes another example timing number.
