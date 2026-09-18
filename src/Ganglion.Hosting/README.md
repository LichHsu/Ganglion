# Ganglion.Hosting

Validated in-process activation and deterministic runtime-session orchestration.

Ganglion.Hosting loads only M9-valid deployment artifacts, accepts external input only as SemanticInput, delegates execution to the existing ReferenceRuntime, projects generated spikes to ActionIntent exactly once, and provides in-memory session checkpoint/restore.

The project deliberately stops at ActionIntent. It does not host Safety Kernel logic, arbitration, executors, hardware, background scheduling, remote transport, or automatic ActionOutcome feedback.
