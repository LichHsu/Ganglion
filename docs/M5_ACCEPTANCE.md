# M5 Acceptance Contract

**Status:** Design complete — implementation gate  
**Owner:** `docs/SDD/08_AUTHORING_AND_COMPILATION.md`

M5 is complete only when all required scenarios below pass deterministically.

## M5-A — Minimal pulse graph compilation

Given:

```text
ganglion 1;

module Demo {
    input pulse A;
    input pulse B;
    neuron C accumulator threshold 1.0;
    connect A_C: A -> C weight 0.4 delay 0ms;
    connect B_C: B -> C weight 0.7 delay 0ms;
}
```

Compiler output MUST contain stable IDs:

```text
Demo::A
Demo::B
Demo::C
Demo::A_C
Demo::B_C
```

and an executable NetworkDefinition equivalent to the hand-built M1 graph.

## M5-B — Deterministic build

Compile identical semantic source repeatedly.

The following MUST be byte-identical:

- canonical artifact serialization;
- NetworkVersion;
- ArtifactVersion;
- generated IDs;
- symbol map generated-target IDs.

## M5-C — Source-order independence

Provide the same source modules to the compiler in different array/file-discovery orders.

Canonical artifact bytes, NetworkVersion, and ArtifactVersion MUST be identical.

## M5-D — Cosmetic-source independence

Change only:

- whitespace;
- comments;
- physical file path.

Executable artifact content, NetworkVersion, and ArtifactVersion MUST remain identical.

Source diagnostic/source-map display paths MAY differ.

## M5-E — Boolean sensory binding

Compile:

```text
input bool Door mode level {
    true -> DoorClosed;
    false -> DoorOpen;
    unknown -> DoorUnknown;
};
```

Output MUST contain:

- three stable source-neuron IDs;
- one LevelWithReconciliation sensory binding;
- explicit unknown-quality mapping.

No implicit false mapping is allowed for unknown quality.

## M5-F — Standard temporal circuits

Compile one each of:

- timeout;
- watchdog;
- debounce;
- latch;
- sequence.

For each construct:

- generated IDs MUST follow the reserved deterministic scheme;
- resulting network content MUST be equivalent to the current Ganglion.Circuits reference lowering;
- generated definitions MUST be represented in the symbol map.

## M5-G — Action binding

Compile an action declaration.

Output MUST contain an ActionBinding with exact:

- binding ID;
- source neuron ID;
- intent string;
- resource string;
- payload;
- priority.

No SafetyDecision or executor invocation may occur during compilation.

## M5-H — Stable diagnostic behavior

Invalid programs MUST produce deterministic diagnostic code/order for at least:

- unsupported language version;
- syntax error;
- duplicate symbol;
- unknown symbol;
- invalid threshold;
- invalid duration;
- empty sequence;
- invalid action definition.

If any Error diagnostic exists, `Artifact` MUST be null.

## M5-I — Version separation

Starting from one valid program:

1. change a synapse weight;
2. compile again.

Both NetworkVersion and ArtifactVersion MUST change.

Then starting from the original program:

1. change only action payload;
2. compile again.

ArtifactVersion MUST change.
NetworkVersion MUST remain unchanged.

## M5-J — Canonical serialization round trip

Serialize a compiled artifact canonically, deserialize it using the supported artifact schema, and serialize again.

Canonical bytes MUST be identical.

## M5-K — Source-map coverage

Every compiler-generated neuron/synapse produced by timeout/watchdog/debounce/latch/sequence lowering MUST have at least one source-map entry referring to its owning source declaration.

Querying source maps MUST not alter compiled artifact/version output.

## M5-L — Execution equivalence

Compile a representative program containing:

- pulse inputs;
- accumulator;
- inhibition/excitation connections;
- watchdog or timeout;
- action binding.

Run the emitted NetworkDefinition and bindings through the existing M1-M4 reference runtime/closed-loop simulation.

The semantic spikes, ActionIntents, arbitration, safety decisions, outcomes, and final runtime snapshot MUST match an equivalent hand-built definition.

## M5-M — Culture/time independence

Compile under at least two non-invariant current cultures and different local timezone environments where CI permits.

Canonical artifact bytes and versions MUST remain identical.

No compiler behavior may read current wall-clock time for semantic output.

## M5-N — Qualified multi-module reference

Compile two modules where one references a symbol in another using `Module::Symbol`.

Compilation MUST succeed independent of source-unit input order.

An unqualified cross-module reference MUST produce UnknownSymbol.

## Exit criteria

M5 is complete only when:

- M5-A through M5-N pass;
- full solution CI is green;
- no runtime SemanticVersion change is required;
- ROADMAP and SDD are synchronized;
- compiler/artifact format decisions are recorded by ADR;
- README states the implemented authoring capabilities without claiming unsupported high-level rule semantics.
