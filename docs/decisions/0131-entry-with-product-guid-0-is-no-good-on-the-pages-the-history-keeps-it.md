# 0131: An entry with product GUID 0 is no good on the pages, and the history keeps it

- **Status:** Proposed
- **Date:** 2026-12-21
- **Area:** web-pages
- **Source:** Issue #318
- **Supersedes:** 0122, 0123, 0124, 0125, 0126 — amends them only: the goods they list, sum and search no longer include an entry with product GUID 0, which they showed as the good `Good 0` / `Ware 0`

## Context

The island's goods table on v1.1.0 shows a row `Good 0` / `Ware 0` with production, consumption and delta 0, one building
and 100 % productivity. The pipe sends, per island, an entry with product GUID 0; the catalog has no good with that GUID,
so the pages show the fallback name without an icon. In all three recorded fixtures the entry is on 10 or 11 of the 24 or
25 islands in every tick with data, exactly once per island, with every amount of a good, maintenance, income and profit
at 0, a building count of 1 to 6 with a non-zero productivity, a building map of real building GUIDs that sums to the
building count and a workforce map of one pair GUID 0 with amount 0 ([`protocol.md`](../protocol.md),
*AreaProductionStatistics*). What the game means by it no source states; the evidence points to buildings that produce
no good. It is no good: it has no name, no icon, no production and no consumption.

The entry feeds the goods table, the key figures (it counts as a produced good and adds its buildings), the goods search,
the four region pages and the history's overview chart and island sparklines, whose figures
[`history.md`](../areas/history.md) states equal to the page's key figures. The history is a guarantee
(`.squad/project.md`, record [0021](0021-sqlite-history-with-retention.md)) and must lose nothing.

## Options considered

1. **Leave the entry out wherever the pages read entries, and in the history's figure and building reads; store and send
   it unchanged** (chosen) — one predicate in the server's view building and one condition in the history's figure and
   island statements; the figures stay equal to the shown rows and to the charts; nothing stored changes.
2. **As 1, but keep the entry's buildings in the buildings figure and the island sparkline** — the buildings may be real,
   but the figure would exceed the sum of the shown rows with no row to explain it, and the three history figure reads
   would need the product per row to count buildings but not goods.
3. **Leave it out of the view builders only, not the history reads** — the overview chart's `Produced goods` and
   `Buildings` and the island sparkline would sit one good and some buildings above the table's figures.
4. **Drop it at ingest or in the Companion** — changes what is stored and sent, and older stored ticks would still carry
   it; the history and the contract would change for a display problem.
5. **Hide only the table row** — the key figures, the region pages and the search would still count or list it.

## Decision

An entry with product GUID 0 is no good on the server's pages: the view builders leave it out of every row, list, result
and figure, buildings included, and the history's figure and island-buildings reads leave it out, while the ingest, the
stored ticks, the fold and the Companion keep it. The rules are in [`web-pages.md`](../areas/web-pages.md), *Key figures*.

## Consequences

- An island's buildings figure is the sum of the shown rows' building counts; buildings the game reports under GUID 0
  are not counted. An island whose only entries have GUID 0 shows no figures, as one without entries.
- Stored data keeps the entry, so revisiting this (counting the buildings, say, once the game's meaning is known) changes
  reads only and applies to the whole history.
- The Companion's diagnostics window still shows the entry with the GUID `0`: it shows the raw pipe data.
- A good page typed by hand for GUID 0 (`/profiles/{profile}/islands/…/goods/0`) still reads the stored values; no page
  links there.
