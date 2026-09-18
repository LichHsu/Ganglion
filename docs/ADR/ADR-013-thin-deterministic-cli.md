# ADR-013: CLI as a Thin Deterministic Build Shell

**Status:** Accepted

## Decision

M8 introduces `Ganglion.Cli` as a thin filesystem/command-line shell around the existing Ganglion compiler.

The CLI produces the existing canonical compiled artifact directly as `.gngc` and may emit a deterministic verification-report envelope.

It does not introduce a second compiler, package model, deployment protocol, runtime host, or machine connection.

## Rationale

CI and deployment pipelines need a stable executable interface, while compiler/runtime semantics are already implemented and tested as libraries.

Keeping the CLI thin avoids semantic duplication and preserves one source of truth for parsing, verification, hashing, and canonical artifact serialization.

## Consequences

- Runtime SemanticVersion remains 0.4.
- CompilerVersion remains 1.2.0.
- Artifact schema remains 2.
- CLI version is independent and informational.
- Remote deployment/signing/activation require later designs.
