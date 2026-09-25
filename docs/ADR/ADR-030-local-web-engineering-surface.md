# ADR-030 — Local Web Engineering Surface

**Status:** Accepted  
**Date:** 2026-09-25  
**Related:** M22 LocalCore, M23 Equipment Project Document, M24 Local Web Engineering Surface

## Context

Ganglion now has a single user-facing `.ganglion` Equipment Project Document and a process-independent LocalCore execution facade.

The next engineering surface needs to support Project editing and local live operation without coupling the product to a desktop UI framework or introducing a second client-side semantic implementation.

## Decision

Use a local ASP.NET Core application:

```text
Ganglion.WebApi.exe
    + static multi-page HTML/CSS/vanilla JavaScript
```

The process owns one ProjectSession. Project parsing/serialization/building stays in existing C# authorities. Live access goes only through Ganglion.LocalCore Client mode.

The server listens only on loopback. It is a local engineering surface, not a remote management/service/deployment API.

The browser receives typed JSON and never parses `.ganglion` source.

M24 uses ordinary page navigation rather than a SPA framework. Live state initially uses bounded HTTP polling rather than adding WebSocket infrastructure.

## Consequences

- UI iteration is independent of WPF/XAML and requires no Node/npm toolchain.
- The same WebApi application can later be hosted behind a desktop WebView shell without changing Project or Live contracts.
- Browser refresh does not lose Project working state because state is owned by the WebApi process.
- Project editing and running Equipment remain explicitly separate authorities.
- Remote access, authentication, TLS, remote deployment, and multi-user collaboration require separate future specifications.
