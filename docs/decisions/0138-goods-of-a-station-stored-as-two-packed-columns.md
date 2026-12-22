# 0138: The goods of a trade route station are stored as two packed columns of its row

- **Status:** Accepted
- **Date:** 2026-12-22
- **Area:** server-data
- **Source:** Issue #319
- **Supersedes:** 0097 — extends the station rows it introduced.

## Context

The goods of the stations (record [0135](0135-contract-version-4-adds-the-goods-of-a-trade-route-station.md)) belong to the
profile's latest set, which is replaced, moved and deleted whole (record
[0097](0097-latest-trade-routes-per-profile-stored-as-rows-on-a-page-of-their-own.md)). A set may hold up to 116,508 goods.
Sets stored by an earlier release have none.

## Options considered

1. **Two BLOB columns on the station row, the GUIDs as 32-bit integers** (chosen) — replacing, merging and deleting a set
   stay as they are, with no row more. Con: SQL cannot search by good, which nothing does.
2. **A table with one row per good** — searchable, but up to 116,508 rows more in the ingest's write transaction and a
   further level in each deletion.
3. **A flag on the set that says whether goods were received** — tells an old set from one without goods exactly, but goes
   through store, state and view for a state that ends with the next message.

## Decision

The columns `Loads` and `Unloads` of `TradeRouteStations` hold the goods; an old row has `NULL` in both, read as no goods.
A set that has routes but not one good counts as one whose goods are unknown
([web-trade-routes](../areas/web-trade-routes.md)).

## Consequences

- A player whose routes all lack goods sees no `Delivered by` column instead of `No route`: accepted, such routes do nothing.
