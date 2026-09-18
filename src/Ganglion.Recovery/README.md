# Ganglion.Recovery

Deterministic persistence-format support for Ganglion lifecycle recovery checkpoints.

The project serializes/deserializes ActionLifecycleRecoveryCheckpoint as compact UTF-8 JSON. It does not schedule persistence, access databases/files, query external executors, evaluate safety, dispatch commands, or advance runtime state.
