# Source Layout

No implementation is committed yet. The first code generation should follow this planned decomposition:

```text
src/
├─ Ganglion.Core/           # Pure semantic contracts/value types
├─ Ganglion.Runtime/        # Deterministic reference runtime
├─ Ganglion.Simulation/     # Virtual time and scenario runner
├─ Ganglion.Circuits/       # Reusable neural/temporal circuits
├─ Ganglion.Adapters/       # Sensory and action boundary contracts
├─ Ganglion.Safety/         # Deterministic intent authorization
└─ Ganglion.Observability/  # Trace, snapshot, replay, explanation
```

Create projects incrementally according to `docs/ROADMAP.md`. Do not scaffold all layers with speculative abstractions before M1 semantics are proven.
