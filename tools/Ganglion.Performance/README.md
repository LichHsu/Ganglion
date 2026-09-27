# Ganglion.Performance

Operational performance characterization harness for the frozen Ganglion architecture.

This tool is deliberately outside `Ganglion.slnx` and outside the normal CI regression path. It measures implementation characteristics only; results do not participate in semantic decisions and do not define compatibility or real-time guarantees.

Current scenarios:

- `reference-runtime-events`: deterministic ReferenceRuntime external-spike processing.
- `virtual-vendor-hardware-ingress`: steady-state Virtual Vendor -> HardwareSensoryGateway incremental-frame processing.
- `execution-log-canonical-append`: canonical hash-chained execution-log record creation/serialization into a counting sink.
- `recovery-checkpoint-serialize`: serialization of a real production-host recovery checkpoint.
- `static-log-verifier-records`: independent offline verification throughput over a generated valid frozen log and self-contained pattern.
- `design-execution-evidence-reconciliation`: M27 read-only reconciliation throughput over a prebuilt Project capability profile, canonical pattern, and frozen immutable log; fixture generation is outside the timed region.

Each result reports operation count, elapsed milliseconds, operations/second, thread allocation bytes, allocation bytes/operation, and a scenario checksum. The JSON report also captures runtime/OS/architecture metadata and the Git SHA when run in GitHub Actions.

Use the dedicated `Performance Characterization` workflow for comparable CI-hosted runs. Pull requests touching the harness use a smaller smoke scale; the scheduled/manual runs use the larger characterization scale. There are intentionally no pass/fail performance thresholds yet.
