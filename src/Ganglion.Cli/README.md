# Ganglion.Cli

Deterministic command-line build surface for Ganglion.

Commands:

    ganglion compile <input>... --output <file.gngc> [--strict] [--report <file.json>] [--format text|json]
    ganglion verify <input>... [--strict] [--report <file.json>] [--format text|json]
    ganglion seed --equipment <name> --output <file.seed.json>
    ganglion generate <file.seed.json> --output-dir <directory>
    ganglion inspect <artifact.gngc> [--format text|json]
    ganglion manifest <artifact.gngc> --output <file.gngm> [--format text|json]
    ganglion validate <artifact.gngc> [--manifest <file.gngm>] [--format text|json]
    ganglion version

The CLI owns filesystem discovery, strict UTF-8 I/O, presentation, exit codes, and output-file policy. Parsing, lowering, verification, hashing, and canonical artifact serialization remain owned by Ganglion.Authoring/Ganglion.Compiler.
