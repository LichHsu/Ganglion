# ADR-008: Stable Symbolic IDs for Compiled Artifacts

**Status:** Accepted

## Decision

M5 compiled executable IDs derive from fully-qualified symbolic names and deterministic compiler-owned generated paths.

User-visible IDs use forms such as:

```text
Module::Symbol
```

Compiler-generated IDs use reserved `$` segments derived from the owning symbol/operator/stable local semantic index.

IDs do not use source file path, line/column, declaration order across unrelated constructs, random GUIDs, or process-specific hashes.

## Rationale

Stable IDs are required for reproducible builds, diffable network artifacts, diagnostics, replay, and long-lived machine configuration.

Source location is too fragile because formatting/refactoring would otherwise change deployed identity.

## Consequences

User symbol renaming is an identity change.

Moving a declaration between source files without changing module/symbol identity is not an identity change.

The `$` character is reserved from user identifiers.
