# ADR-028 — Execution Domain Placement Is Independent from Carrier Process

**Status:** Accepted  
**Date:** 2026-09-22  
**Related:** M20 LocalControl, M22 Equipment Usability Pilot, Process-Independent Owner / Client Architecture

## Context

M20 fixed one local process topology:

~~~text
Ganglion.LocalHost.exe = execution owner
ganglionctl             = client
~~~

That topology is useful but couples development and deployment placement.

During UI development, keeping a standalone execution owner alive allows the UI to be rebuilt/restarted without losing active software-pilot state. In compact equipment deployment, requiring a second host process is not always necessary; the Operator process may carry the same execution owner in-process.

Ganglion also needs one shared facade so UI, CLI, monitor, desktop agent, and test tooling do not recreate IPC request/serialization objects.

## Decision

Ganglion adopts the reusable architecture in:

~~~text
docs/PROCESS_INDEPENDENT_OWNER_CLIENT_ARCHITECTURE.md
~~~

for the local Ganglion Execution Domain.

The shared placement facade is:

~~~text
Ganglion.LocalCore
~~~

M22 supports explicit startup roles only:

~~~text
Owner
Client
~~~

Owner mode hosts the authoritative existing Production / Control / Safety / Runtime / Recovery path in the current process and exposes LocalControl v2.

Client mode exposes the same application-facing facade and reaches the current Owner through LocalControl v2.

The carrier process is not semantic authority. The Execution Domain is.

## Required topology

Development:

~~~text
Ganglion.LocalHost.exe   Owner
Ganglion.Operator.exe    Client
ganglionctl              Client
future Monitor           Client
~~~

Compact deployment may use:

~~~text
Ganglion.Operator.exe    Owner
ganglionctl              Client
future Monitor           Client
~~~

Both placements MUST preserve identical semantic authority and identity behavior.

## Boundaries

Ganglion.LocalCore is a placement facade, not a second execution engine.

It MUST NOT:

- redefine Runtime semantics;
- bypass Production checkpoint fencing;
- bypass Control/Safety;
- derive semantic identity from process/pipe/startup metadata;
- allow a Client to maintain writable authoritative copies;
- make UI state authoritative.

M22 does not implement Auto ownership, planned live transfer, crash takeover between carriers, OwnerGeneration fencing, remote transport, or distributed ownership.

## Consequences

- LocalHost becomes a thin standalone Owner carrier rather than the unique definition of execution ownership.
- Operator can run as Client for development and Owner for compact deployment.
- CLI and future Monitor consume the same LocalCore facade instead of duplicating IPC plumbing.
- LocalControl remains the local wire protocol behind Client mode.
- Process placement can change between launches without changing Ganglion semantic identities or Safety/recovery boundaries.
- Live ownership mobility remains a future separately specified capability.

## Rejected alternatives

### Keep LocalHost permanently mandatory

Rejected because it unnecessarily makes development topology equal deployment topology and prevents compact in-process ownership.

### Let each application call LocalControl directly

Rejected because UI/CLI/monitor would each own placement/transport plumbing rather than one reusable facade.

### Implement live ownership transfer in M22

Rejected because it requires fencing, transfer snapshots, crash takeover, external-effect reconciliation, and continuity evidence beyond the actual-use pilot scope.
