# Authoring and Compilation — M5 Boundary

**Status:** Directional boundary; detailed M5 design required before implementation

## Goal

Provide an industrial authoring language that compiles user intent into immutable Ganglion artifacts without adding special behavior to the runtime.

```text
Industrial DSL / visual model
   -> parser/model
   -> semantic validation
   -> compiler
   -> Neural IR / NetworkDefinition
   -> binding manifest
   -> symbol/debug map
   -> runtime
```

## Compiler outputs

A future compiler SHOULD emit:
- immutable NetworkDefinition;
- stable neuron/synapse IDs;
- external sensory bindings;
- action-intent bindings;
- symbol/source map for diagnostics;
- compiler diagnostics;
- deterministic artifact hash/version.

## Separation

The authoring model may use industrial terms such as Sensor, Condition, Gate, Timer, State, Action, Inhibit, Latch, Watchdog, Sequence.

The runtime does not need to know these source-language constructs after compilation unless represented by standard semantic definitions.

## Deterministic build

Given identical source, compiler version, referenced libraries, and options, compilation SHOULD produce identical canonical artifacts and stable IDs.

## Non-goals until M5 detailed design

Do not choose parser technology, visual graph library, file format, code generator, or UI framework yet. Those are implementation choices below this boundary.
