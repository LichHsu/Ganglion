# Build and Deployment Tooling — M8

**Status:** Implemented normative design — M8 Complete  
**Runtime SemanticVersion:** remains 0.4  
**CompilerVersion:** remains 1.2.0  
**Acceptance gate:** `docs/M8_ACCEPTANCE.md`

## 1. Purpose

M8 turns the existing library-only authoring/compiler stack into a deterministic command-line build surface usable by engineers, CI, and deployment pipelines.

"Deployment tooling" in M8 means producing and validating immutable deployment artifacts. M8 does not connect to machines, upload artifacts, activate hardware, or bypass the Safety Kernel.

## 2. Project

M8 introduces:

```text
src/Ganglion.Cli/
```

The executable command name is:

```text
ganglion
```

The CLI may depend on Ganglion.Authoring and Ganglion.Compiler. It MUST NOT depend on Ganglion.Runtime, Ganglion.Safety, Ganglion.Simulation, hardware drivers, databases, or network transports.

## 3. Commands

### compile

```text
ganglion compile <input>... --output <file.gngc> [--strict] [--report <file.json>] [--format text|json]
```

Behavior:

1. discover source files deterministically;
2. read all source files as strict UTF-8;
3. call GanglionCompiler exactly once;
4. optionally write the verification report;
5. if compilation succeeds, write CanonicalArtifactSerializer output to the requested `.gngc` file;
6. if compilation fails, do not create or overwrite the requested artifact.

`--strict` maps to `VerificationMode.Strict`. Absence maps to Advisory.

### verify

```text
ganglion verify <input>... [--strict] [--report <file.json>] [--format text|json]
```

The same compiler pipeline runs, but no compiled artifact file is written.

In Advisory mode, warnings do not make verify fail.

In Strict mode, GNG5xxx findings are promoted by the compiler and therefore produce a failing exit code.

### version

```text
ganglion version
```

Prints the current CLI/compiler/runtime/artifact compatibility matrix in a stable text form.

## 4. Inputs

Each `<input>` is either:

- one `.ganglion` file; or
- one directory.

Directory inputs are searched recursively for files whose extension is exactly `.ganglion` under ordinal case-sensitive comparison.

All discovered files are normalized with `Path.GetFullPath` and separators converted to `/`, de-duplicated, then sorted ordinally before reading.

The SourceText display path is normalized relative to the CLI working directory using `/` separators when possible.

Input discovery order from the operating system MUST NOT influence compilation.

A compilation with zero discovered source files is a CLI input error.

## 5. Encoding

Source files MUST be valid UTF-8.

UTF-8 BOM is accepted and removed by the decoder.

Invalid UTF-8 is an I/O/input failure; the compiler is not invoked with replacement characters.

Compiled artifact output is UTF-8 without BOM and contains exactly the canonical JSON string returned by CanonicalArtifactSerializer.

## 6. Deployment artifact

The deployment artifact extension is:

```text
.gngc
```

It is the existing canonical compiled artifact schema; M8 introduces no second packaging model.

M8 does not add timestamps, machine names, build IDs, absolute output paths, or other environment-specific metadata to the artifact.

Therefore the same source/compiler/options produce byte-identical `.gngc` content.

## 7. Verification report file

`--report <file.json>` writes a deterministic M8 report envelope.

Conceptual schema:

```text
schemaVersion: 1
compilerVersion
runtimeSemanticVersion
verificationMode
success
diagnostics[]
verificationReport
artifactVersion?    // present when artifact exists
networkVersion?     // present when a valid network/artifact exists
```

Diagnostics and report collections preserve their compiler-defined deterministic order.

The report is build metadata and does not participate in NetworkVersion or ArtifactVersion.

## 8. Console formats

`--format text` is the default.

`--format json` emits the same report envelope as a single compact JSON object to standard output.

For compile, the output artifact content never depends on console format.

Diagnostic text must be deterministic for the same normalized input paths and compiler version.

No ANSI color is emitted in v1.

## 9. Exit codes

Stable process exit codes:

```text
0  command completed successfully
1  compiler/verification diagnostics contain Error
2  command-line usage error
3  filesystem/input/output error
4  unexpected internal tool failure
```

Advisory warnings alone return 0.

`version` returns 0.

## 10. Output write rules

The CLI MUST NOT write the compiled artifact until compiler success is known.

If compilation fails and an output artifact already exists, that existing file MUST remain byte-for-byte unchanged.

Parent output directories are not implicitly created in v1. A missing parent directory is an I/O error.

Writing `--report` is permitted when Strict verification blocks the artifact because the verification report still exists.

## 11. Determinism

CLI semantic output MUST NOT depend on:

- filesystem enumeration order;
- current culture;
- timezone;
- wall clock;
- random values;
- process ID;
- machine name;
- terminal width or color capability.

The tool may use ordinary filesystem APIs for discovery and writing. Those side effects are outside runtime semantics.

## 12. API boundary

The CLI is an orchestration shell.

It MUST NOT duplicate:

- parsing;
- semantic validation;
- topology verification;
- artifact hashing;
- canonical artifact serialization.

Those stay owned by Ganglion.Authoring/Ganglion.Compiler.

CLI-only responsibilities are argument parsing, deterministic file discovery, strict UTF-8 I/O, presentation, exit-code mapping, and output-file policy.

## 13. CI usage

The repository CI gains a CLI smoke step after tests:

```text
ganglion compile examples/TransferCell.ganglion --strict --output <temporary artifact>
ganglion verify examples/TransferCell.ganglion --strict --format json
```

The smoke step validates that the executable path remains usable. Generated smoke artifacts are not committed.

## 14. Versioning

M8 changes no semantic/artifact version domain:

```text
Runtime SemanticVersion = 0.4
SnapshotFormatVersion = 2
CompilerVersion = 1.2.0
CompiledArtifactSchema = 2
AuthoringLanguageVersion = 1
StandardLibraryVersion = 1
```

The CLI has an independent tool version, initially `1.0.0`. Tool version is informational and is not hashed into compiled artifacts.

## 15. Non-scope

M8 does not implement:

- remote deployment;
- device discovery;
- SSH/HTTP upload;
- artifact signing;
- package registry;
- rollback/activation;
- live machine state inspection;
- hardware credentials/secrets;
- runtime hosting;
- graphical editor;
- compiler daemon/watch mode.

Those require separate designs.

## 16. Implementation order

```text
1. CLI project and command parser
2. deterministic source discovery / UTF-8 reader
3. report envelope + deterministic serializer
4. compile command
5. verify command
6. version command
7. output/exit-code failure policies
8. acceptance tests
9. CI smoke step
10. docs synchronization
```
