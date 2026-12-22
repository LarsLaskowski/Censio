# 0139: The trade routes are filtered in the open page, by the exact folder and by all chosen stations and goods

- **Status:** Proposed
- **Date:** 2026-12-22
- **Area:** web-trade-routes
- **Source:** Issue #320
- **Supersedes:** —

## Context

The trade routes page lists up to 1,024 routes and could not be narrowed. Issue #320 asks for filters by folder, station and
good and proposes that a folder also lists its sub-folders (`Albion` lists `Albion > Latium`). A folder is free text of the
player. `Albion` and `Latium` are regions, and in the last trade-routes frame of the recorded data (57 routes, 9 folders)
each folder holds routes within one session or between two, never both: a folder names a connection. The goods of the
stations reach the server since contract version 4
([0135](0135-contract-version-4-adds-the-goods-of-a-trade-route-station.md)). A folder has no identifier.

## Options considered

1. **The exact folder; every chosen station and every chosen good; the state in the open page** (chosen) — each folder can
   be listed alone, and "which routes connect these two islands" is answered directly.
2. **A folder with its sub-folders, matched by the prefix before ` > `** — the issue's proposal; it would mix the routes
   within Albion with those from Albion to Latium, and `Albion` alone could not be listed.
3. **Any of the chosen stations or goods** — a longer list with each choice, the opposite of narrowing.
4. **The filters in the address** — can be shared and survive a reload; but the index of a folder shifts with every
   message, so an address could silently show another folder, and its name is private text that would reach the browser's
   history and the logs of a reverse proxy.
5. **A filter through the page reader** — the page would hold only the listed routes; but every choice would wait behind the
   one gate of the reads and build the profile's view again.
6. **A filter by direction (loaded or unloaded)** — the island page already names the routes that deliver a good
   ([0137](0137-island-pages-name-the-routes-that-deliver-a-good-in-deficit.md)).

## Decision

Option 1: the view of the page also holds each route's distinct goods, and the page filters the routes it holds; a chosen
value that a new set lacks stays chosen, and another profile clears every filter. The rules are in
[web-trade-routes](../areas/web-trade-routes.md).

## Consequences

- A filter change reads nothing; a reload shows the full list, and a filtered list cannot be shared by its address.
- The page's view and its options grow with the distinct goods and stations of the set; the measured cost is in the area
  document, and the number of open tabs stays unbounded, the risk record
  [0097](0097-latest-trade-routes-per-profile-stored-as-rows-on-a-page-of-their-own.md) accepts.
- If the game turns out to nest folders, a parent folder needs a rule of its own.
