# Source Layout

The implementation is organized by deterministic execution, safety, physical I/O, recovery, tooling, and offline verification boundaries.

```text
src/
├─ Ganglion.Equipment/        # Canonical high-level Equipment semantic contracts
├─ Ganglion.Core/             # Pure execution contracts and value types
├─ Ganglion.Runtime/          # Deterministic reference runtime
├─ Ganglion.Circuits/         # Reusable neural/temporal circuits
├─ Ganglion.Simulation/       # Virtual time and deterministic simulation
├─ Ganglion.Adapters/         # Semantic input/action boundary contracts
├─ Ganglion.Safety/           # Deterministic ActionIntent authorization
├─ Ganglion.Authoring/        # Ganglion DSL lexer/parser and diagnostics
├─ Ganglion.Compiler/         # Canonical .gngc compilation and verification
├─ Ganglion.Deployment/       # Artifact/manifest integrity and compatibility
├─ Ganglion.Hosting/          # Validated runtime-session orchestration
├─ Ganglion.Control/          # Safety-gated action orchestration
├─ Ganglion.Recovery/         # Recovery checkpoint serialization
├─ Ganglion.Hardware/         # Vendor-neutral physical integration boundary
├─ Ganglion.Production/       # Headless production host kernel
├─ Ganglion.Release/          # Compatibility/version metadata
├─ Ganglion.Vendors.Virtual/  # Deterministic reference vendor adapter
├─ Ganglion.LogSchema/        # Immutable execution-log schema
├─ Ganglion.LocalControl/     # LocalHost control protocol/client contracts
├─ Ganglion.ControlCli/       # ganglionctl local control CLI
├─ Ganglion.LocalCore/        # Application-facing Owner/Client placement facade
├─ Ganglion.LocalHost/        # Thin standalone Owner carrier
├─ Ganglion.Operator/         # Local metadata-driven operator surface
├─ Ganglion.Analysis/         # Offline .gnga -> .gngp compiler
├─ Ganglion.LogVerifier/      # Independent frozen-log verifier
└─ Ganglion.Cli/              # Build/deployment CLI
```

The repository has completed M0-M22 and is maintenance-by-default. New feature milestones require an owning SDD and acceptance contract before implementation.

See `docs/ARCHITECTURE.md` for dependency rules and `docs/PROJECT_LIFECYCLE.md` for lifecycle policy.
