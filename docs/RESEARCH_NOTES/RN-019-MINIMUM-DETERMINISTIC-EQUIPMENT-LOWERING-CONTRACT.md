# RN-019 — Minimum Deterministic Equipment Lowering Contract

**Status:** Concluded — lowering must preserve equipment-level observable semantics and explicit projection identity, not generated topology shape  
**Research parent:** RFC-002 — Equipment Semantic Model  
**Date:** 2026-09-21  
**Implementation commitment:** None

---

## 1. Research Question

> What minimum contract must connect canonical EquipmentRole / Observation / Condition / Operation semantics to existing NetworkDefinition / SensoryBinding / ActionBinding execution identities?

The goal is to preserve deterministic execution, source-level diagnostics, and future compiler freedom without introducing a second execution engine.

---

## 2. Existing Ganglion Baseline

The current compiler already demonstrates several required properties:

- deterministic compilation and stable generated IDs;
- source-order and cosmetic-source independence for executable versions;
- standard constructs lower through Ganglion.Circuits into existing Runtime semantics;
- sensory declarations lower to SensoryBinding;
- action declarations lower to ActionBinding;
- SymbolMap records source-to-generated provenance;
- existing acceptance requires execution equivalence with hand-built lower-level definitions.

Therefore RFC-002 does not need a new execution mechanism. It needs a stronger semantic contract above the existing lowering path.

---

## 3. Prior-Art Constraint

Verified-compiler work such as CompCert treats compiler correctness primarily as semantic preservation: generated target behavior must correspond to allowed source behavior. It does not require source and target program structures to be identical.

References:

- https://compcert.org/doc/html/compcert.driver.Compiler.html
- https://compcert.org/man/manual001.html

W3C PROV likewise supports separately identified perspectives/entities connected by explicit relations rather than requiring one physical representation.

Reference:

- https://www.w3.org/TR/prov-primer/

RN-019 adopts neither formalism. The relevant principle is:

> preserve observable meaning and explicit correspondence; do not freeze implementation topology merely to preserve source-level identity.

---

## 4. Core Lowering Contract

For a canonical Equipment semantic model `E` and compiler/lowering version `L`, lowering must either:

~~~text
produce a deterministic executable projection X
plus a complete semantic projection mapping P

or

fail compilation explicitly
~~~

It must never silently approximate unsupported Equipment semantics.

Conceptually:

~~~text
E
  EquipmentRole
  Observation
  Condition
  Operation
  semantic relations
  I1 / I2 semantic values

       lower(E, L)
            ↓

X
  NetworkDefinition
  SensoryBindings
  ActionBindings

+

P
  canonical Equipment identity
      ↔ generated executable identities
~~~

`P` is a semantic projection contract, not merely a source-location map.

---

## 5. Required Invariant L1 — Deterministic Lowering

Given identical:

~~~text
Equipment Definition identity
Bound Semantic Configuration identity
lowering/compiler semantic version
relevant compile options
~~~

the compiler must produce identical canonical executable semantics and identical canonical projection relationships.

Source file location, whitespace, unrelated declaration order, process, locale, and wall clock must not affect the result.

This extends the existing M5 determinism rule to Equipment semantics.

---

## 6. Required Invariant L2 — Observable Semantic Preservation

The execution graph does not need to resemble the Equipment model structurally.

The required property is:

> when lower-level execution is projected through the declared mapping, the supported Equipment-level observable behavior matches the semantics of the canonical Equipment definition.

Relevant Equipment-level observables include:

~~~text
admitted Observation occurrence / quality
Condition satisfaction / non-satisfaction at a defined boundary
Operation request/invocation
leaf physical-operation ActionIntent projection
defined Operation progress/completion evidence where a contract provides it
~~~

RN-019 does not claim a formal proof system. It defines the research-level preservation target.

---

## 7. Required Invariant L3 — Many-to-Many Projection Is Allowed

Equipment concepts must not be forced into one-neuron-per-concept design.

Allowed forms include:

~~~text
one Equipment concept
    → multiple generated neurons/synapses/bindings

multiple Equipment concepts
    → shared lower-level execution machinery
        when semantic ownership/correspondence remains unambiguous

EquipmentRole
    → no dedicated Runtime node at all
~~~

The canonical semantic identity remains high-level even when lowering shape changes.

This preserves optimization/compiler freedom.

---

## 8. Required Invariant L4 — Bidirectional Diagnostic Correspondence

For generated execution that belongs to Equipment lowering, diagnostics need both directions conceptually:

~~~text
Equipment subject
    → generated identities needed to observe/explain it

generated execution evidence
    → canonical Equipment subject(s) that give it domain meaning
~~~

This does not require every generated helper node to be user-visible.

It requires enough explicit ownership/projection information to prevent diagnostics from guessing meaning from generated names or topology.

---

## 9. Primitive-Specific Projection Requirements

### EquipmentRole

Need:

~~~text
stable canonical Role identity
containment / ownership relations
links to owned Observations / Conditions / Operations
deployment/resource bindings where separately applicable
~~~

A Role does not require a dedicated NeuronId.

### Observation

Need an explicit path between:

~~~text
canonical Observation identity
↔ SemanticInputBinding / admitted source occurrence
↔ generated source neuron identity where applicable
~~~

ObservationQuality and admission semantics remain those of the existing adapter/input boundary.

### Condition

Need:

~~~text
canonical Condition identity
explicit semantic definition/relations
designated executable projection sufficient to determine
    condition occurrence/satisfaction under its declared semantics
mapping to generated helper identities as needed for diagnostics
~~~

A Condition may lower to a circuit fragment rather than one neuron.

`requires` and other domain relations remain canonical semantic facts; they must not be reconstructed from the generated graph.

### Operation

Need:

~~~text
canonical Operation identity/signature
invocation/request correspondence
target Role correspondence
leaf ActionBinding projection when it crosses the physical-action boundary
composite-operation projection sufficient for diagnostics
~~~

For a leaf physical operation:

~~~text
Operation
→ ActionBinding
→ ActionIntent
~~~

must be explicit.

For a composite Operation, detailed ordering/completion/deadline/failure semantics remain owned by RFC-003; RFC-002 only requires stable identity and projection hooks.

---

## 10. Relation-Specific Rule

Not every Equipment semantic relation needs a direct Runtime edge.

### Canonical high-level relations

~~~text
contains
requires
targets
composes
~~~

may remain canonical Equipment relations when their meaning is not identical to one executable edge.

### Executable dependence

`derives-from` may lower into executable dependence, but the high-level relation still remains explicit because generated topology can contain helper, inhibitory, temporal, or optimization edges.

Therefore:

> executable topology may implement a semantic relation, but it does not become the authority that defines that relation.

---

## 11. Required Invariant L5 — No Hidden Semantic Interpreter

All control behavior must still execute through existing versioned Ganglion semantics:

~~~text
NetworkDefinition
SensoryBinding
ActionBinding
Runtime / Control / Safety
~~~

Canonical Equipment semantics may guide compilation, verification, diagnostics, and evidence interpretation, but Runtime must not require a parallel Equipment interpreter to decide control behavior.

This preserves RFC-002's no-second-execution-engine constraint.

---

## 12. Required Invariant L6 — Lowering Changes Are Version-Bound

A future compiler may change generated topology while preserving Equipment-level observable semantics.

That is allowed only when deployment evidence can still identify:

~~~text
canonical Equipment definition/configuration
compiler/lowering semantics
generated executable artifact
projection correspondence
~~~

Therefore two executable graphs may be valid lowerings of the same Equipment model under different compiler/lowering versions.

They are not assumed byte-identical or NetworkVersion-identical.

Any claim of semantic equivalence across lowering versions must be established by the supported compiler/version contract, not by matching graph shape.

---

## 13. Required Invariant L7 — Optimization Must Preserve Projection Semantics

Future optimizations may:

~~~text
remove redundant helpers
fold invariant conditions
share generated subgraphs
simplify control graph
change internal generated IDs under a versioned lowering contract
~~~

provided they preserve:

~~~text
supported Equipment-level observable behavior
canonical Equipment identity
diagnostic/evidence projection completeness
Safety / authority boundaries
~~~

An optimization that preserves machine outputs but destroys the evidence needed for an accepted diagnostic contract is not semantically equivalent for Ganglion's full platform contract.

---

## 14. Required Invariant L8 — Evidence Frontier Remains Explicit

If an Equipment semantic subject cannot be fully reconstructed from a selected evidence surface, diagnostics must return the existing frontier semantics:

~~~text
Complete
Partial
Unavailable
Invalid / Contradictory
~~~

The compiler/projection mapping may establish what evidence would correspond to a Condition or Operation, but it cannot manufacture historical evidence that was not retained.

---

## 15. TransferCell Projection Sketch

Conceptually:

~~~text
Observation WaferDetected
    ↔ SemanticInputBinding
    ↔ admitted source spike

Condition WaferStable
    → debounce semantics
    ↔ generated resettable-timeout/circuit projection
    ↔ designated condition occurrence

Condition HasWafer
    → set/reset semantics
    ↔ generated latch projection

Condition CommunicationLost
    → watchdog semantics
    ↔ generated timeout projection

Operation TransferAxis.MoveTo(location)
    → target Role TransferAxis
    → leaf ActionBinding
    → ActionIntent

Operation Transfer
    → canonical composite Operation identity
    → detailed procedure semantics deferred to RFC-003
~~~

Low-level helper synapses/neuron IDs may remain implementation details while still being source/provenance mapped.

---

## 16. What Execution Equivalence Means

RN-019 rejects this as the long-term contract:

~~~text
same Equipment model
→ same exact generated graph forever
~~~

The stronger and more useful contract is:

~~~text
same Equipment semantics + same bound semantic configuration
under a declared lowering version
→ deterministic executable projection

and

supported Equipment-level observations of that execution
→ satisfy the canonical Equipment semantics
~~~

Exact graph identity remains meaningful within one compiler/lowering identity, but it is not the Equipment abstraction itself.

---

## 17. Conclusion

**Hypothesis result: SUPPORTED.**

The minimum deterministic lowering contract is based on semantic preservation plus explicit projection, not structural graph equivalence.

Required properties:

~~~text
L1 deterministic lowering
L2 Equipment-level observable semantic preservation
L3 many-to-many projection allowed
L4 bidirectional diagnostic correspondence
L5 no hidden second interpreter
L6 lowering/version binding
L7 optimization preserves semantic + evidence projections
L8 explicit evidence frontiers
~~~

This is compatible with the existing compiler architecture and leaves room for future structural optimization without sacrificing Equipment identity or diagnostics.

No source grammar, semantic IR schema, compiler implementation, optimizer, artifact schema, or Runtime change is authorized.

---

## 18. Next RFC-002 Research Question

RFC-002 promotion criteria now have research-level answers for vocabulary, artifact identity, parameter/configuration identity, deterministic lowering, and much of the source-provenance path.

The next narrow task should be an RFC-002 closure assessment:

> Is the remaining requirement — a complete Transfer Cell expressible without low-level neurons for ordinary logic — satisfied at RFC-002 semantic level, or is closure explicitly blocked on RFC-003 Operation/Contract semantics?

Do not design RFC-003 in the closure assessment; only identify the dependency boundary.

---

## 19. Reopening Conditions

Reopen RN-019 if a representative Equipment construct cannot be projected onto existing execution semantics, if diagnostics require a one-to-one mapping not supported here, if a future optimizer cannot preserve evidence projection while preserving behavior, or if Runtime requires Equipment-native interpretation to implement accepted semantics.

Do not reopen merely because a compiler changes its internal graph-generation strategy.