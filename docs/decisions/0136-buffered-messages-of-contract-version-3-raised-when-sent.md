# 0136: Buffered messages of contract version 3 are raised to version 4 when they are sent

- **Status:** Accepted
- **Date:** 2026-12-22
- **Area:** live-sending
- **Source:** Issue #319
- **Supersedes:** —

## Context

The live buffer keeps each message as the JSON to be sent (record
[0105](0105-unsent-live-messages-kept-one-file-each-in-a-fixed-buffer-folder.md)). Version 4 (record
[0135](0135-contract-version-4-adds-the-goods-of-a-trade-route-station.md)) is the first contract change since. The server
closes the connection on a message of another version without an acknowledgement, so the Companion would resend its oldest
message until the age limit. The profile rules of a buffered message also need a readable message.

## Options considered

1. **Raise the message when it is taken for sending** (chosen) — only the version number of a tick or session event
   differs, so replacing it gives a version 4 message; the files stay untouched and one message is held at a time.
2. **Drop every message of version 3** — simple, but an update would lose up to a day of history that waits because the
   server was off.
3. **Rewrite the buffer's files at start** — reads and writes up to 100 MB before the first send, and a crash halfway
   leaves both versions.
4. **A server that takes version 3 after a version 4 hello** — two rule sets on the server's trust boundary.

## Decision

A waiting tick or session event of version 3 is raised to version 4 when it is taken for sending and then follows every rule
of a new one. Every other message of version 3, a trade-routes message even without stations among them, and every message
the contract reader refuses is dropped and counted. The rule is
in [live-buffer](../areas/live-buffer.md).

## Consequences

- No unreadable message can block live sending any more, whatever its version.
- The next contract version must decide again which messages can be raised.
- A waiting trade-routes message is lost; the game sends the whole set again about every two minutes.
