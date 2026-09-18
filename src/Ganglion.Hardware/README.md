# Ganglion.Hardware

Vendor-neutral hardware integration boundary.

HardwareSensoryGateway implements explicit connection generations, authoritative level snapshots, globally sequenced incremental frames, stale/duplicate/gap handling, and conversion through the existing BooleanSensoryAdapter.

ReferenceRecoverableHardwareDispatcher is an in-memory executable contract example for M13 idempotent dispatch/reconciliation. It performs no physical I/O and is not a vendor driver.
