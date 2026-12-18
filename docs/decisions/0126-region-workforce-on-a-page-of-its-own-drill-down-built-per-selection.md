# 0126: Region workforce on a page of its own, the drill-down built per selection

- **Status:** Accepted
- **Date:** 2026-12-18
- **Area:** web-workforce
- **Source:** Issue #51
- **Supersedes:** —

## Context

Issue #51 asks how much workforce of each type a region's islands need: a table island x workforce type with the summed
amounts of the islands' first entries of the latest tick, a region row, and a drill-down per cell to the goods the amount
comes from. Every entry carries a workforce map ([`docs/protocol.md`](../protocol.md)); the catalog names workforce but
holds no icon for it ([`game-catalog-icons.md`](../areas/game-catalog-icons.md)). The other region pages each build one
view from the latest tick ([0122](0122-region-goods-balance-on-a-page-of-its-own-from-raw-sums-of-the-latest-tick.md),
[0124](0124-region-efficiency-on-a-page-of-its-own-from-the-latest-ticks-first-entries.md),
[0125](0125-region-economics-on-a-page-of-its-own-with-the-games-profit-summed.md)), and a page keeps only figures, names
and at most 500 rows, no profile state ([0074](0074-pages-keep-derived-views-and-read-unheld-profiles-one-at-a-time.md)).

## Options considered

1. **The drill-down rows of every cell kept in the view** — a selection needs no read; but 256 islands x 50 types x up to
   500 rows breaks the 500-row bound of 0074.
2. **The page keeps the profile's latest tick and builds a drill-down from it** — no read either; but the page would hold
   the tick, against 0074, and a held state would stay referenced.
3. **Each selection reads through the page reader and builds the table with that one cell's drill-down** — chosen: the view
   keeps the sums and at most 500 rows of one drill-down, and table and drill-down always come from the same tick.
4. **A column per type that occurs in a map, zeros included** — simplest; but the fixtures hold GUID 0 with amount 0 only,
   which would show a column of zeros, against the issue's "no empty column".
5. **A workforce column on the island list or the island detail** — no new address; but neither shows all types of all
   islands side by side, and the drill-down has no place there.

## Decision

Option 3: the page `/profiles/{profile}/sessions/{session}/workforce` shows one table of the region's islands and the
workforce types with a non-zero sum on an island (at most 50, largest region total first), and a selected cell's drill-down
is built by a read of the page reader that carries the cell in the region request; the rules are in
[`web-workforce.md`](../areas/web-workforce.md).

## Consequences

- No new read of other data, setting, stored data or contract change; one selection costs one build of the region, as a load.
- Workforce columns show names only until the Companion's catalog extracts workforce icons, a later issue.
- Supply and population need data the pipe does not send per island; a comparison of need and supply is a later issue.
