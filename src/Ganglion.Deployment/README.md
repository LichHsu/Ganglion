# Ganglion.Deployment

Offline deployment-integrity boundary for canonical Ganglion artifacts.

The project validates exact `.gngc` bytes, embedded artifact/network hashes, compatibility metadata, exact-byte SHA-256 identity, deterministic `.gngm` manifests, and artifact/manifest matching.

It does not perform remote deployment, runtime hosting, signing, key management, hardware activation, or safety authorization.
