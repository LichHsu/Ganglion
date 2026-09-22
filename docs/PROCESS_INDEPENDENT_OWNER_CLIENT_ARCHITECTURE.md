# Process-Independent Owner / Client Architecture

**Status:** Reusable technical architecture  
**Scope:** Local multi-process stateful applications  
**Baseline:** startup-time Owner/Client placement  
**Future extension:** live ownership transfer

## 1. Purpose

This architecture separates a logical stateful domain from the lifetime and identity of any one executable process.

Multiple applications statically reference the same shared facade. At startup each application chooses one role for a named domain:

~~~text
Owner
    host authoritative state locally
    + expose the facade over IPC

Client
    use the same facade
    + forward operations to the current Owner

Auto
    attach as Client if an Owner exists
    otherwise atomically acquire ownership
~~~

UI, CLI, monitor, agent, host, and test tools therefore do not each implement their own communication object model.

## 2. Core model

~~~text
logical domain != process

Process     = carrier
Domain      = authoritative state + contract
Owner       = current writable authority
Client      = proxy to the Owner
Facade      = stable application API
IPC         = location bridge
Checkpoint  = process-lifetime bridge
Generation  = ownership/fencing bridge
~~~

Ownership is per domain, not per executable.

A process may be Owner of one domain and Client of another.

## 3. Naming note

In this document, **Client** means a non-owning facade/proxy to the current Owner. It does not imply Internet/network remote access. The Owner and Client may run on the same machine and communicate through local IPC.

Some existing systems may call this pattern `remote/client`; the architectural meaning here is **placement transparency**, not remote management.

## 4. Shared facade

Application code should look the same whether the domain is local or remote:

~~~text
Application
    |
    v
Shared Facade
    |
    +-- local Owner implementation
    |
    +-- IPC Client proxy
~~~

Application code must not contain ordinary branches such as:

~~~text
if owner -> call local object
else      -> build IPC request
~~~

Transport framing, serialization, endpoint lookup, and reconnect behavior belong behind the facade.

## 5. Startup modes

### Owner

~~~text
Open(domain, Owner)
    -> acquire ownership
    -> restore/create authoritative state
    -> expose IPC endpoint
    -> return facade
~~~

Startup must fail if another writable Owner already exists.

### Client

~~~text
Open(domain, Client)
    -> locate Owner
    -> connect
    -> return proxy facade
~~~

If no Owner exists, Client mode must not silently create authoritative state.

### Auto

~~~text
Open(domain, Auto)
    -> Owner exists?
         yes -> Client
         no  -> atomically acquire Owner
~~~

Auto must use an atomic acquisition mechanism. A check-then-create race is invalid.

Short-lived tools such as CLI applications should not use Auto when accidentally becoming Owner would be harmful.

## 6. Development topology

A typical development setup is:

~~~text
CoreHost.exe        [Owner]
      ^
      | IPC
      +---- UI.exe          [Client]
      +---- CLI.exe         [Client]
      +---- Monitor.exe     [Client]
      +---- Desktop Agent   [Client]
~~~

The Owner keeps state alive while UI code is repeatedly rebuilt and restarted.

CLI or agent tools can change the same authoritative state observed by the UI and monitor.

## 7. Compact deployment topology

The same logical core may instead be hosted inside the product UI:

~~~text
Operator.exe
    UI
    +
    Domain Owner
~~~

Additional tools remain Clients:

~~~text
Operator.exe [Owner]
      ^
      | IPC
      +---- CLI.exe
      +---- Monitor.exe
~~~

Development and deployment differ in placement, not in the application-facing contract.

## 8. Multiple ownership domains

Different state domains may have different Owners.

Example:

~~~text
CoreHost.exe
    Execution Domain = Owner
    Vendor Domain    = Client
          |
          | IPC
          v
VirtualVendor.exe
    Vendor Domain    = Owner
~~~

The virtual-device world then survives CoreHost rebuild/restart.

Without an external Vendor Owner:

~~~text
CoreHost.exe
    Execution Domain = Owner
    Vendor Domain    = Owner
~~~

The vendor-facing contract remains the same.

## 9. Location transparency is not authority transparency

Process placement may be transparent; authorization boundaries must not be.

Running UI and Owner in the same process must not permit:

~~~text
UI -> direct actuator call
~~~

The call still follows the authoritative domain path:

~~~text
UI
 -> facade
 -> domain operation
 -> safety/authorization
 -> external effect
~~~

## 10. State continuity

Client processes may stop, rebuild, restart, and reconnect without changing authoritative state.

A logical domain can outlive one carrier process when at least one condition holds:

1. another Owner receives ownership through a defined transfer;
2. authoritative state can be restored from durable snapshot/checkpoint;
3. the state belongs to another domain whose Owner remains alive.

Therefore:

~~~text
state lifetime > one process lifetime
~~~

is possible, but only under an explicit continuity mechanism.

## 11. Owner generation and fencing

One domain must never have two writable Owners.

Conceptually an ownership record contains:

~~~text
DomainId
OwnerGeneration
OwnerInstance
Endpoint
StateVersion / checkpoint identity
~~~

A stale Owner from generation N must not resume writes after generation N+1 becomes authoritative.

Process ID, endpoint name, startup time, and wall clock must not become application semantic identity.

## 12. Future live ownership transfer

Live transfer is a separate extension to the startup-time baseline.

Conceptual transfer:

~~~text
Owner A
  -> freeze/prepare mutation boundary
  -> produce authoritative transfer snapshot

Candidate B
  -> validate + restore
  -> acquire next OwnerGeneration
  -> publish ownership

Owner A
  -> relinquish / become fenced

Owner B
  -> resume
~~~

The transaction is:

~~~text
Prepare
 -> Snapshot
 -> Restore
 -> Fence
 -> Commit
 -> Resume
~~~

Required properties:

- no split-brain writable Owners;
- monotonic OwnerGeneration;
- old-owner fencing;
- deterministic mutation boundary;
- pending external-effect reconciliation;
- continuity/evidence boundary.

Live transfer is not just object serialization.

## 13. Crash takeover

Crash takeover differs from planned transfer:

~~~text
old Owner unavailable
 -> restore durable state
 -> reconcile external effects
 -> establish newer generation
 -> fence stale Owner
 -> resume
~~~

A domain may support Owner/Client placement without supporting live transfer.

## 14. External side effects

Before ownership can move for a domain that controls external effects, the design must define:

- already-dispatched but incomplete operations;
- idempotency;
- reconciliation;
- durable commit boundaries;
- stale-owner effects.

Without those rules, live transfer must remain disabled.

## 15. Monitoring and automation

The shared facade lets these processes operate on one authoritative state:

~~~text
UI
CLI
Monitor
Desktop Agent
test harness
~~~

This enables:

~~~text
Owner keeps state alive
 -> Agent/CLI prepares test condition
 -> Monitor observes
 -> UI is rebuilt/restarted repeatedly
~~~

UI automation is not required merely to prepare core test state.

## 16. Adoption phases

### Phase A — Startup placement transparency

Implement:

- shared facade;
- Owner mode;
- Client mode;
- optional safe Auto mode;
- one active Owner per domain;
- reconnect;
- development/deployment placement profiles.

### Phase B — Independent long-lived domains

Move selected domains, such as a Virtual Vendor, into dedicated Owner processes when useful.

### Phase C — Live ownership mobility

Only after evidence justifies it, add:

- planned handoff;
- OwnerGeneration;
- fencing;
- transfer snapshots;
- crash takeover;
- external-effect reconciliation.

Phase C is an authority/state-continuity feature even on one machine.

## 17. Anti-patterns

Do not:

- equate process name with semantic authority;
- allow multiple writable Owners for one domain;
- let Clients keep an independent authoritative cache;
- bypass the facade because Owner is in-process;
- derive semantic identity from PID/pipe/startup order/wall clock;
- use transparent IPC to bypass safety boundaries;
- add live transfer without fencing and reconciliation;
- make every UI/CLI/monitor recreate protocol objects.

## 18. Summary

~~~text
Process = carrier
Domain = state + authority
Owner/Client = placement role
Facade = stable API
IPC = location bridge
Checkpoint = lifetime bridge
Generation/Fence = ownership-mobility bridge
~~~

The baseline benefit is startup-time placement transparency.

Live ownership transfer is a later extension that can make logical state independent of a single carrier lifetime, but it requires explicit fencing, recovery, reconciliation, and evidence rules.
