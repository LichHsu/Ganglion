# M22 Stocker Pilot

This directory contains the committed Equipment Pilot Seed v1 for the M22 pure-software stocker pilot.

Physical context represented by the seed:

- 3 motion axes: X, Y, Z;
- 3 stocker faces;
- 8 rows × 4 columns per face;
- 96 slot roles total;
- deterministic Virtual Vendor signals for axis-ready observations;
- leaf MoveX / MoveY / MoveZ operations;
- Safety facts used by later allow/deny pilot validation.

Slot roles describe equipment structure only. They do not introduce inventory state, Procedure, Job, recipe, retry, or motion-sequence semantics.

Generate the runnable project into an existing output directory:

```bash
dotnet run --project src/Ganglion.Cli/Ganglion.Cli.csproj -- \
  generate examples/M22/Stocker.seed.json \
  --output-dir <directory>
```

The generated project contains:

```text
Stocker.ganglion
Stocker.gngc
Stocker.gngm
local-host.json
Stocker.gnga
operator-ui.json
```

Generated Virtual Vendor binding/neuron identities come from the compiled EquipmentProjection.
