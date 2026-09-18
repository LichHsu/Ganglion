# Ganglion.Control

Deterministic, safety-gated local control composition above Ganglion.Hosting.

The project owns the orchestration order:

```text
RuntimeSession -> ActionIntent batch -> arbitration -> Safety Kernel -> executor -> validated outcome -> feedback -> RuntimeSession
```

It does not implement vendor/hardware drivers, remote transport, background scheduling, retry policy, executor reconciliation, persistent control checkpoints, or UI.
