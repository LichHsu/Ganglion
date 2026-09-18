# Authoring and Compilation — M5 Detailed Design

**Status:** Implemented normative design — M5 Complete  
**Implementation baseline:** M5-A through M5-N plus compiler-target compatibility validated by CI  
**Language version:** Ganglion Authoring Language 1  
**Compiler baseline:** deterministic offline compiler

## Goal

M5 adds a deterministic industrial authoring layer that compiles human-authored source into the existing immutable Ganglion runtime and boundary artifacts.

M5 does not add new runtime semantics.

```text
*.ganglion source
  -> lexical/parser model
  -> AST
  -> symbol binding
  -> semantic validation
  -> lowering
  -> canonical compiled artifact
       ├─ NetworkDefinition
       ├─ sensory binding manifest
       ├─ action binding manifest
       ├─ symbol/source map
       ├─ version metadata
       └─ diagnostics
```

The compiler is an offline pure transformation. Given identical normalized source units, compiler version, language version, referenced standard-library version, and compiler options, it MUST produce identical canonical artifacts.

---

## 1. M5 scope

M5 implements:

- textual `.ganglion` source;
- parser/AST with source spans;
- deterministic symbol table;
- semantic validation;
- lowering to existing Ganglion Core/Circuits/Adapters contracts;
- stable symbolic IDs;
- canonical compiled artifact serialization;
- deterministic NetworkVersion and ArtifactVersion;
- diagnostics with stable codes and order;
- symbol/source map;
- compiler API;
- compiler tests and execution-equivalence tests.

M5 does not implement:

- visual graph editor;
- high-level procedural language;
- implicit PLC scan semantics;
- arbitrary expressions;
- `when A and B unless C` syntactic sugar;
- package manager;
- remote imports;
- real hardware configuration;
- safety-policy authoring;
- UI;
- online compilation inside a running runtime;
- live topology mutation.

---

## 2. Design principle: no hidden temporal semantics

The v1 authoring language is a declarative control-graph language.

Every source construct MUST lower to already-defined semantics in:

- `Ganglion.Core`;
- `Ganglion.Circuits`;
- `Ganglion.Adapters`.

The compiler MUST NOT invent implicit concepts such as:

- persistent Boolean level state;
- scan-cycle evaluation;
- implicit debounce;
- implicit timeout/window;
- last-value storage;
- hidden clock reads;
- auto-reset behavior not represented by an existing neuron/circuit.

For example, v1 intentionally does not define:

```text
when A and B unless C then Move
```

because the temporal meaning of A/B/C is ambiguous unless their persistence/window semantics are explicit.

Future source-level sugar MAY be added only after its exact lowering is specified and acceptance-tested.

---

## 3. Source unit and file rules

The standard file extension is:

```text
.ganglion
```

A source unit contains exactly one module.

Minimal form:

```text
ganglion 1;

module TransferCell {
    ...
}
```

Rules:

- language version declaration MUST be first non-comment declaration;
- one module per file;
- a compilation may contain multiple source units;
- module names MUST be globally unique within a compilation;
- source file path is diagnostic metadata only and MUST NOT participate in semantic IDs;
- source-unit input order MUST NOT affect compiled artifact content;
- UTF-8 is the canonical source encoding;
- identifiers are case-sensitive ordinal strings;
- identifiers MUST match `[A-Za-z_][A-Za-z0-9_]*`;
- `$` is reserved for compiler-generated symbols and forbidden in user identifiers;
- comments and whitespace are semantically insignificant.

M5 v1 has no import syntax. All source units supplied to one compilation belong to the same compilation universe.

---

## 4. Lexical values

### Identifier
Case-sensitive ordinal identifier.

### String
Double-quoted UTF-8 string with JSON-style escapes.

### Decimal
Invariant-culture base-10 decimal literal compatible with .NET `decimal`. Exponent notation is not supported in v1.

Examples:

```text
1
1.0
-0.25
0.600
```

### Integer
Invariant signed base-10 integer.

### Duration

Duration literals are exact non-negative integer values with one of:

```text
ns
us
ms
s
```

Examples:

```text
0ns
50ms
1000ms
2s
```

Lowering converts duration to checked signed 64-bit nanoseconds.

Fractional durations are not supported in v1.

---

## 5. v1 source grammar

The grammar below is normative at the construct level. Parser implementation technology is not prescribed.

```ebnf
compilation-unit  = "ganglion", integer, ";",
                    "module", identifier, "{",
                    { declaration },
                    "}" ;

declaration       = pulse-input
                  | bool-input
                  | neuron
                  | connect
                  | timeout
                  | watchdog
                  | debounce
                  | latch
                  | sequence
                  | action ;

pulse-input       = "input", "pulse", identifier, ";" ;

bool-input        = "input", "bool", identifier,
                    "mode", ("edge" | "level"),
                    "{",
                    "true", "->", identifier, ";",
                    "false", "->", identifier, ";",
                    "unknown", "->", identifier, ";",
                    "}", ";" ;

neuron            = "neuron", identifier, "accumulator",
                    "threshold", decimal,
                    [ "refractory", duration ],
                    ";" ;

connect           = "connect", identifier, ":",
                    symbol-ref, "->", symbol-ref,
                    "weight", decimal,
                    "delay", duration,
                    ";" ;

timeout           = "timeout", identifier,
                    "from", symbol-ref,
                    "duration", duration,
                    ";" ;

watchdog          = "watchdog", identifier,
                    "from", symbol-ref,
                    "timeout", duration,
                    ";" ;

debounce          = "debounce", identifier,
                    "from", symbol-ref,
                    "quiet", duration,
                    ";" ;

latch             = "latch", identifier,
                    "set", symbol-ref,
                    "reset", symbol-ref,
                    ";" ;

sequence          = "sequence", identifier,
                    "from", symbol-ref,
                    "delay", duration,
                    "steps", identifier,
                    { ",", identifier },
                    ";" ;

action            = "action", identifier,
                    "from", symbol-ref,
                    "intent", string,
                    "resource", string,
                    "payload", string,
                    [ "priority", integer ],
                    ";" ;

symbol-ref        = [ identifier, "::" ], identifier ;
```

The optional module qualifier is required only when referencing a symbol from another module.

---

## 6. Source constructs and lowering

### 6.1 `input pulse`

Example:

```text
input pulse Heartbeat;
```

Creates one externally injectable source neuron symbol:

```text
<Module>::Heartbeat
```

The compiler lowers the source neuron to the current reference-compatible input-source representation. It is classified in the symbol map as `ExternalPulseInput`.

No sensory adapter manifest is required for a generic pulse input.

### 6.2 `input bool`

Example:

```text
input bool Door mode level {
    true -> DoorClosed;
    false -> DoorOpen;
    unknown -> DoorUnknown;
};
```

Creates three externally injectable source neuron symbols and one sensory-binding manifest entry.

`mode level` lowers to `LevelWithReconciliation`.

`mode edge` lowers to `EdgeOnly`.

Unknown/bad quality MUST map to the explicit `unknown` source; it MUST NOT silently map to false.

### 6.3 `neuron ... accumulator`

Example:

```text
neuron MoveEvidence accumulator threshold 1.0 refractory 10ms;
```

Lowers directly to an `Accumulator` neuron definition with the current execution semantics.

### 6.4 `connect`

Example:

```text
connect wafer_move:
    WaferDetected -> MoveEvidence
    weight 0.6
    delay 0ms;
```

The explicit connection symbol is required in v1. The compiler does not generate user-visible low-level connection IDs from source order.

### 6.5 `timeout`

Example:

```text
timeout VacuumTimeout from VacuumStart duration 500ms;
```

Creates a source-visible output neuron named `VacuumTimeout` and lowers through the standard resettable-timeout circuit semantics.

### 6.6 `watchdog`

Example:

```text
watchdog CommLost from Heartbeat timeout 1000ms;
```

Creates a source-visible output neuron named `CommLost`.

It lowers to the existing heartbeat/watchdog circuit behavior and receives no scheduler privilege.

### 6.7 `debounce`

Example:

```text
debounce DoorStable from DoorChanged quiet 50ms;
```

Creates a source-visible output neuron named `DoorStable` and lowers to the existing debounce circuit behavior.

### 6.8 `latch`

Example:

```text
latch HasWafer set WaferDetected reset WaferRemoved;
```

Creates a source-visible output/state neuron named `HasWafer` and lowers to the existing set/reset latch circuit behavior.

### 6.9 `sequence`

Example:

```text
sequence Transfer
    from StartTransfer
    delay 10ms
    steps Clamp, Vacuum, Move;
```

Creates accumulator step neurons:

```text
Clamp
Vacuum
Move
```

and deterministic circuit-internal synapses derived from the sequence symbol and step index.

All step symbols MUST be otherwise undeclared.

### 6.10 `action`

Example:

```text
action MoveAxis
    from Move
    intent "MoveAxis"
    resource "Axis1"
    payload "Target=100"
    priority 0;
```

Creates an `ActionBinding`.

Default priority is `0`.

Action binding identity is derived from its stable symbolic name, not source location or declaration order.

---

## 7. Symbol model

Every declared source symbol has:

```text
ModuleName
LocalName
FullyQualifiedName
Kind
DeclarationSpan
```

Fully-qualified source symbol:

```text
<Module>::<LocalName>
```

Examples:

```text
TransferCell::Heartbeat
TransferCell::Move
TransferCell::MoveAxis
```

Namespaces are ordinal and case-sensitive.

A symbol cannot be redefined by another declaration in the same module.

Cross-kind name reuse is forbidden in v1. For example, a neuron and action cannot both be named `Move` inside one module.

---

## 8. Stable executable identities

Stable IDs MUST NOT depend on:

- file path;
- line/column;
- declaration order;
- hash/dictionary enumeration order;
- comments/whitespace;
- random GUIDs.

### 8.1 User-visible executable IDs

For source-visible neurons:

```text
NeuronId = "<Module>::<Symbol>"
```

For explicit low-level connections:

```text
SynapseId = "<Module>::<ConnectionSymbol>"
```

For action bindings:

```text
ActionBindingId = "<Module>::<ActionSymbol>"
```

For sensory bindings:

```text
SemanticInputBindingId = "<Module>::<InputSymbol>"
```

### 8.2 Compiler-generated IDs

Compiler-generated symbols use a reserved `$` segment.

Examples:

```text
TransferCell::$watchdog:CommLost:input
TransferCell::$watchdog:CommLost:timeout
TransferCell::$sequence:Transfer:edge:0000
```

Generated IDs MUST be functions only of:

- owning module;
- owning source symbol;
- lowering operator kind;
- stable local semantic position such as explicit sequence-step index.

They MUST NOT use source line numbers or declaration order across unrelated constructs.

Generated IDs are recorded in the source map.

---

## 9. Compiler pipeline

The compiler pipeline is:

```text
SourceText[]
  -> Lex
  -> Parse
  -> SyntaxTree[]
  -> Declare symbols
  -> Bind references
  -> Validate semantics
  -> Lower standard constructs
  -> Build canonical definition sets
  -> Validate runtime network
  -> Build manifests/source map
  -> Canonicalize
  -> Hash versions
  -> Emit CompiledGanglionArtifact
```

No later phase may silently repair an earlier invalid construct.

If any error diagnostic exists, no executable compiled artifact is returned.

Warnings may coexist with a valid artifact.

---

## 10. Compiler public contract

Conceptual API:

```text
GanglionCompilation
  LanguageVersion
  CompilerVersion
  Sources[]
  Options

GanglionCompiler.Compile(compilation)
  -> CompilationResult

CompilationResult
  Diagnostics[]
  Artifact?       // null when any Error exists
```

No compiler API reads the file system implicitly. Source units are supplied explicitly by the caller.

A future CLI may perform file discovery, but discovery is outside compiler semantics.

---

## 11. Compiled artifact

Conceptual immutable artifact:

```text
CompiledGanglionArtifact
  AuthoringLanguageVersion
  CompilerVersion
  StandardLibraryVersion
  ArtifactVersion
  NetworkVersion
  NetworkDefinition
  SensoryBindings[]
  ActionBindings[]
  SymbolMap[]
```

The artifact contains no mutable runtime state.

### 11.1 Canonical ordering

Before hashing/serialization:

- neurons sort by NeuronId ordinal;
- synapses sort by SynapseId ordinal;
- sensory bindings sort by binding ID ordinal;
- action bindings sort by binding ID ordinal;
- symbol map sorts by fully-qualified source symbol, then generated target ID;
- object properties serialize in schema-defined order;
- decimals serialize in invariant canonical decimal form;
- durations serialize as integer nanoseconds;
- dictionaries MUST NOT define serialized order.

Canonical serialization is UTF-8 without BOM and uses `\n` line endings if textual.

### 11.2 ArtifactVersion

`ArtifactVersion` identifies the complete compiler output relevant to deployment:

```text
sha256:<lowercase-hex>
```

It hashes canonical:

- language/compiler/standard-library versions;
- NetworkDefinition;
- sensory bindings;
- action bindings.

It excludes:

- file paths;
- comments;
- whitespace;
- source spans;
- diagnostics;
- symbol/source map display locations.

Thus a cosmetic source edit does not change ArtifactVersion.

### 11.3 NetworkVersion

The compiler-generated NetworkVersion is:

```text
sha256:<lowercase-hex>
```

over canonical executable neural network content only:

- neuron definitions;
- synapse definitions;
- semantic runtime compatibility version/reference.

Changing topology, threshold, refractory duration, weight, or delay changes NetworkVersion.

Changing only an action payload/binding or sensory adapter metadata does not change NetworkVersion, but does change ArtifactVersion.

---

## 12. Source map

Every source-visible or compiler-generated executable definition MUST be traceable to source intent.

Conceptual entry:

```text
SymbolMapEntry
  SourceSymbol
  SourceKind
  SourceSpan
  GeneratedKind
  GeneratedId
  Role
```

Examples:

```text
TransferCell::CommLost
  -> NeuronId TransferCell::CommLost
  -> SynapseId TransferCell::$watchdog:CommLost:input

TransferCell::Transfer
  -> SynapseId TransferCell::$sequence:Transfer:edge:0000
  -> SynapseId TransferCell::$sequence:Transfer:edge:0001
```

Source maps are diagnostic metadata and do not affect NetworkVersion or ArtifactVersion.

---

## 13. Diagnostics

Diagnostics are immutable and have:

```text
Code
Severity
Message
SourcePath
Span
RelatedSpans[]
```

Severity:

```text
Info
Warning
Error
```

Diagnostic ordering is deterministic:

```text
NormalizedSourcePath ordinal
StartOffset
EndOffset
Severity
Code
Message ordinal
```

Source path is used only for display/order of diagnostics. It does not affect semantic identity.

### Required v1 diagnostic families

```text
GNG1xxx  lexical/parser errors
GNG2xxx  declaration/symbol errors
GNG3xxx  semantic/lowering errors
GNG4xxx  artifact/network validation errors
```

Minimum stable codes:

```text
GNG1001 UnsupportedLanguageVersion
GNG1002 SyntaxError
GNG2001 DuplicateSymbol
GNG2002 UnknownSymbol
GNG2003 InvalidQualifiedReference
GNG3001 InvalidThreshold
GNG3002 InvalidDuration
GNG3003 InvalidWeight
GNG3004 SequenceHasNoSteps
GNG3005 InvalidActionDefinition
GNG3006 InvalidBooleanInputDefinition
GNG4001 NetworkValidationFailed
GNG4002 UnsupportedRuntimeSemanticVersion
GNG4003 UnsupportedStandardLibraryVersion
GNG5001 PotentialZeroDelayCycle
GNG5002 UnreachableNeuron
GNG5003 UnreachableActionSource
```

Messages may improve between compiler versions; code meaning MUST remain stable within a major authoring-language version.

---

## 14. Standard library boundary

M5 source-level circuit constructs lower through a versioned compiler standard library.

Conceptual version:

```text
StandardLibraryVersion = "1"
```

It defines lowering for:

- timeout;
- watchdog;
- debounce;
- latch;
- sequence.

A standard-library behavior change that alters emitted network content changes compiler output and therefore artifact/network hashes.

The standard library MUST use existing Ganglion circuit/runtime contracts; it does not bypass them.

---

## 15. Multi-module reference rules

A local reference:

```text
Heartbeat
```

binds only inside the current module.

A qualified reference:

```text
CommonIO::Heartbeat
```

binds to another module in the same compilation.

No wildcard lookup exists.

No implicit "nearest match" or case-insensitive lookup exists.

Cross-module cycles are permitted at the symbol-reference level if the resulting network passes normal network/runtime validation. Module ordering has no execution meaning.

---

## 16. Compilation and safety boundary

The M5 compiler may emit ActionBindings, but MUST NOT compile or bypass hard safety authorization.

Safety policy is a separate versioned artifact/domain.

The compiler may validate that an action has:

- non-empty intent type;
- non-empty target resource;
- valid priority;
- valid source neuron reference.

It MUST NOT infer that an action is safe.

---

## 17. Deterministic build requirements

The following compilations MUST produce identical canonical artifact bytes:

- same source units supplied in different input-array order;
- same source with different whitespace;
- same source with comments added/removed;
- same module moved to a different file path;
- repeated compilation in different processes/machines using the same supported compiler/runtime environment.

Culture, locale, timezone, machine name, thread scheduling, hash seed, and current date/time MUST NOT affect output.

Compiler code MUST use ordinal comparisons and invariant numeric parsing/formatting.

---

## 18. M5 implementation projects

M5 introduces two projects:

```text
src/Ganglion.Authoring/
src/Ganglion.Compiler/
```

### Ganglion.Authoring

Owns:

- source text abstraction;
- lexer/token model;
- parser;
- syntax tree/AST;
- source span;
- syntax diagnostics.

Dependencies:

- SHOULD have no dependency on Runtime, Adapters, Safety, Simulation, or Observability;
- MAY depend on Core only if a shared value type is genuinely required, but initial implementation should prefer authoring-local syntax types.

### Ganglion.Compiler

Owns:

- symbol table;
- binding;
- semantic validation;
- lowering;
- standard-library lowering;
- compiled artifact model;
- canonical serialization;
- version hashing;
- source map;
- compiler diagnostics orchestration.

Allowed dependencies:

```text
Ganglion.Authoring
Ganglion.Core
Ganglion.Circuits
Ganglion.Adapters
```

Forbidden dependencies:

```text
Ganglion.Runtime mutable state
Ganglion.Safety policy implementation
Ganglion.Simulation
UI
database
hardware
network transport
```

---

## 19. Compatibility

M5 does not change runtime `SemanticVersion`.

The compiled artifact MUST state which runtime semantic version it targets.

A compiler MUST refuse to emit an artifact if it cannot target the configured runtime semantic version exactly.

The M5 implementation supports runtime semantic version `0.3` and compiler standard-library version `1`. Unsupported configured targets produce stable error diagnostics and no artifact.

AuthoringLanguageVersion, CompilerVersion, StandardLibraryVersion, ArtifactVersion, and NetworkVersion are separate identities.

---

## 20. M5 acceptance scenarios

Detailed pass/fail criteria are in `docs/M5_ACCEPTANCE.md`.

Required categories:

- deterministic source parsing;
- stable IDs;
- deterministic source-order independence;
- exact lowering of each v1 construct;
- deterministic diagnostics;
- artifact/network version behavior;
- canonical serialization;
- source-map coverage;
- execution equivalence with hand-built M1-M4 definitions;
- compiler has no runtime/safety side effects.

---

## 21. Implementation order

M5 code SHOULD be generated in this order:

```text
1. Authoring source/span/token primitives
2. Lexer
3. Parser + syntax diagnostics
4. AST
5. Symbol declaration/binding
6. Semantic validation
7. Stable ID service
8. Lowering to Core/Circuits/Adapters
9. Symbol map
10. Canonical artifact model/serializer
11. SHA-256 version derivation
12. End-to-end compile API
13. Execution-equivalence tests
```

Do not start with a CLI, editor, syntax highlighting, or UI.


## 22. Post-M6 compatibility note

The M5 implementation originally targeted runtime semantic version `0.3` and compiled artifact schema `1`.

After M6, the current compiler baseline is:

```text
CompilerVersion = "1.1.0"
RuntimeSemanticVersion = "0.4"
CompiledArtifactSchema = 2
AuthoringLanguageVersion = "1"
StandardLibraryVersion = "1"
```

M6 adds the `leaky` neuron form without changing the authoring-language major version or standard-circuit library version. See `docs/SDD/13_ADVANCED_NEURAL_SEMANTICS.md` for its normative semantics.


## 23. M7 verification boundary

Post-M6 compiler topology verification is owned by `docs/SDD/14_STATIC_VERIFICATION.md`.

GNG5xxx findings are derived structural verification diagnostics. They do not change neural execution semantics, safety authorization, NetworkVersion, or the compiled artifact schema.

CompilerVersion 1.2.0 introduces this analysis layer.
