# Ganglion.Performance

Operational performance characterization harness for the frozen Ganglion architecture.

This tool is deliberately outside `Ganglion.slnx` and outside the normal CI regression path. It measures implementation characteristics only; results do not participate in semantic decisions and do not define compatibility or real-time guarantees.

Current scenarios:

- `reference-runtime-events`: deterministic ReferenceRuntime external-spike processing.
- `virtual-vendor-hardware-ingress`: steady-state Virtual Vendor -> HardwareSensoryGateway incremental-frame processing.
- `execution-log-canonical-append`: canonical hash-chained execution-log record creation/serialization into a counting sink.
- `recovery-checkpoint-serialize`: serialization of a real production-host recovery checkpoint.
- `static-log-verifier-records`: independent offline verification throughput over a generated valid frozen log and self-contained pattern.

Each result reports operation count, elapsed milliseconds, operations/second, thread allocation bytes, allocation bytes/operation, and a scenario checksum. The JSON report also captures runtime/OS/architecture metadata and the Git SHA when run in GitHub Actions.

Use the dedicated `Performance Characterization` workflow for comparable CI-hosted runs. Pull requests touching the harness use a smaller smoke scale; the scheduled/manual runs use the larger characterization scale. There are intentionally no pass/fail performance thresholds yet.

## Research scenarios

Pass `--research` to run the RN-001 sparse event-driven control experiments in addition to the frozen baseline scenarios.

The initial research matrix is deliberately observational and does not change Runtime semantics:

- `research-model-size-*` — holds one small active path constant while increasing disconnected model size, testing whether steady-state event-processing cost is largely independent of untouched model state.
- `research-density-*` — holds topology size constant and varies the number of active source/sink pairs in one logical timestamp.
- `research-fanin-same-*` / `research-fanin-distinct-*` — compares same-target same-time fan-in with equivalent deliveries spread across distinct timestamps, exposing the evaluation reduction from same-time batching.
- `research-retention-nonfiring` / `research-retention-firing` — a retention/evidence-path proxy comparing accumulation without output firing against firing/cause/spike-emission retention. It is not a pure trace-disable A/B test.
- `research-batch-crossover-*` — holds a 256-source topology and total delivery count constant while sweeping same-time batch size from 1 through 256, looking for the crossover between fewer neuron evaluations and greater burst/batch bookkeeping.

Research measurements include scenario-specific counters such as model size, active source count, neuron evaluations, generated spikes, causal records, and trace records.

The measurements intentionally exclude network construction and external-input admission from the timed region. They characterize queued Runtime execution/propagation cost. End-to-end input admission, Hosting, Safety, dispatch, and Job-level physical timing remain separate measurements.

Do not infer that SNN is inherently faster than PLC or scan execution from these experiments. The research question is whether sparse activation, dependency-local propagation, and same-time batching reduce work under representative equipment workloads.