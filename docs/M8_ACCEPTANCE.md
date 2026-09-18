# M8 Acceptance Contract

**Status:** Design complete — implementation gate  
**Owner:** `docs/SDD/15_BUILD_AND_DEPLOYMENT_TOOLING.md`

## M8-A — Compile one file

Compile a valid `.ganglion` file.

Exit code MUST be 0 and the requested `.gngc` file MUST deserialize through CanonicalArtifactSerializer.

## M8-B — Deterministic directory discovery

Compile the same multi-file source tree when filesystem/input enumeration is presented in different orders.

Generated artifact bytes, NetworkVersion, and ArtifactVersion MUST be identical.

## M8-C — Strict verification blocks artifact

Compile a source with a GNG5xxx finding using `--strict`.

Exit code MUST be 1, requested artifact MUST not be created, and `--report` MUST contain the Strict verification report and Error diagnostic.

## M8-D — Advisory verification succeeds with warning

Verify the same source without `--strict`.

Exit code MUST be 0 and output/report MUST retain Warning severity.

## M8-E — Failed compile never overwrites existing artifact

Pre-create an output file with sentinel bytes, then compile invalid source to that path.

Exit code MUST be 1 and sentinel output bytes MUST remain unchanged.

## M8-F — Canonical artifact bytes

Run compile twice for identical source/options to different output paths.

The two `.gngc` files MUST be byte-identical.

## M8-G — Stable JSON report

Repeated `verify --format json` calls for identical normalized inputs MUST emit byte-identical UTF-8 output.

The report schema version MUST be 1.

## M8-H — UTF-8 validation

A source file containing invalid UTF-8 MUST return exit code 3.

The compiler MUST NOT receive replacement-character source text and no artifact may be written.

## M8-I — Usage/input failures

Unknown command, missing required output, and zero discovered `.ganglion` inputs MUST return exit code 2.

A missing input path or unwritable output/report path MUST return exit code 3.

## M8-J — Version matrix

`ganglion version` MUST return 0 and report:

- CLI 1.0.0;
- Compiler 1.2.0;
- Runtime SemanticVersion 0.4;
- Artifact schema 2;
- Authoring language 1;
- Standard library 1.

## M8-K — Console format does not affect artifact

Compile identical source once with text console format and once with JSON console format.

Artifact bytes MUST be identical.

## M8-L — CI smoke and regressions

Repository CI MUST execute compile/verify smoke commands after the full test suite.

M1-M7 tests remain green and no runtime/compiler semantic versions change.

## Exit criteria

M8 is complete only when M8-A through M8-L pass, full CI including CLI smoke is green, and README/ROADMAP/SDD/ADR reflect the implemented command-line contract.
