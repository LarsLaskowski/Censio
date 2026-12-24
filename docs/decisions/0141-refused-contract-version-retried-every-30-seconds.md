# 0141: A refused contract version is retried every 30 seconds, a refused token stays final

- **Status:** Proposed
- **Date:** 2026-12-24
- **Area:** live-sending
- **Source:** Issue #345
- **Supersedes:** 0104 — amends only its rule that a version refusal is final: live sending goes on trying after it. Its other decisions, the final token refusal among them, stand.

## Context

Record [0104](0104-live-sending-reconnects-holds-messages-in-memory-and-pings.md) ends live sending at a refused token
and at a refused contract version, because only a changed setting or an update cures them, and both restart the
Companion. That misses an update of the server: a player who updates the Companion first and the server later keeps a
Companion that sends nothing until it is restarted by hand (#345). The server counts a version refusal as a failed
hello and blocks a host after 10 of them within 60 seconds ([`ingest.md`](../areas/ingest.md), *Limits per host*).

## Options considered

1. **Retry a version refusal at a fixed pace of 30 seconds** (chosen) — an updated server is found within about 30
   seconds, with two or three failed hellos a minute, also when the refusals go on for days. Against: the hello, with
   the token, goes to a server that refuses it, as it does at every other retry, and each refusal writes one warning to
   the server's log, about two a minute until the server is updated.
2. **Retry it with the growing delays of 0104** — needs no rule of its own; about six failed hellos fall into the first
   minute, so two Companions behind one address, or one started again, reach the block. The short first delays gain
   nothing: an update takes longer.
3. **Retry it more slowly, every minute or longer** — still fewer refused hellos; the block is far away at 30 seconds
   already, and the player waits longer after the update.
4. **Keep it final and tell the player to restart the Companion** — no attempt that is known to fail; the player has to
   notice the line, and the buffer drops its oldest messages meanwhile.
5. **Retry a refused token as well** — also cures a token changed back on the server; the usual cure is a changed
   setting, which restarts the Companion, so retrying would mostly add failed hellos and log lines without curing
   anything.

## Decision

Option 1. A refused token stays final. The pace, the line and the log are in
[`live-sending.md`](../areas/live-sending.md) (*Reconnect*, *Log*).

## Consequences

- After an update of the server the Companion resumes by itself and sends what the buffer kept.
- A Companion newer than its server keeps asking for as long as it runs; the menu line says that it retries, and the
  server logs a refusal every 30 seconds, within the log volume [`ingest.md`](../areas/ingest.md) accepts (*Accepted
  risks*).
- A token changed back on the server still needs a restart of the Companion.
