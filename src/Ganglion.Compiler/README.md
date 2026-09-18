# Ganglion.Compiler

Deterministic offline compiler for Ganglion Authoring Language v1.

The compiler binds symbols, validates explicit DSL constructs, lowers them into existing Core/Circuits/Adapters contracts, produces stable symbolic IDs/source maps, canonically serializes compiled artifacts, and derives content-addressed NetworkVersion and ArtifactVersion values.

The compiler has no dependency on mutable runtime state, safety authorization, simulation, hardware, UI, database, timezone, culture, or wall-clock time.
