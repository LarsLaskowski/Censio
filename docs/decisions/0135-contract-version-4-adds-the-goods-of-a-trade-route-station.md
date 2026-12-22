# 0135: Contract version 4 adds the goods a trade route loads and unloads at a station

- **Status:** Proposed
- **Date:** 2026-12-22
- **Area:** contract
- **Source:** Issue #319
- **Supersedes:** —

## Context

The server cannot say which route delivers a good, because the `tradeRoutes` message carries island keys only (record
[0096](0096-contract-version-2-adds-trade-routes-read-exactly.md)). Version 3 is released (v0.5.0 to v1.1.1), and every
change of what a message may hold raises the version (record
[0058](0058-contract-read-strictly-by-exact-version-with-a-frozen-hello.md)). The recorded data confirms the direction of a
station's good, not the meaning of its amount ([protocol](../protocol.md), *TradeRoutes and ItemOffers*).

## Options considered

1. **Version 4, each station with the product GUIDs it loads and those it unloads as two lists** (chosen) — the smallest
   form that answers the question; a slot the game repeats crosses once.
2. **An optional property under version 3** — contradicts record 0058: a released server refuses the unknown property as
   malformed instead of naming a version.
3. **One list of goods, each an object with GUID and direction** — the pipe's shape, but one object per good in the message
   and in the memory of the held set, for no reader that needs it.
4. **Amounts, flags and owner as well** — no page shows them, and the meaning of the amount is assumed.
5. **A server that reads versions 3 and 4** — two rule sets for a pair of programs that are released together.

## Decision

The contract becomes version 4: a station of the `tradeRoutes` message also carries the lists `loads` and `unloads`. Form
and bounds are in [contract](../areas/contract.md).

## Consequences

- A Companion and a server of which only one is updated refuse each other at the hello.
- Messages a Companion buffered under version 3 need a rule of their own (record
  [0136](0136-buffered-messages-of-contract-version-3-raised-when-sent.md)).
- The goods filter of the trade routes page (#320) needs no further contract change; a page that shows amounts does.
