# 0125: Region economics on a page of its own, with the game's profit summed

- **Status:** Proposed
- **Date:** 2026-12-18
- **Area:** web-economics
- **Source:** Issue #50
- **Supersedes:** —

## Context

Issue #50 asks what buildings cost and earn: per island and good the maintenance, income, profit and building count,
sums per island and region with a region total on top, the largest loss first, and a deficit marked not by colour
alone. Every tick entry carries the game's maintenance and profit as integers and its income as a float that can be no
value; the protocol confirms profit within 1 of income minus maintenance and assumes the unit per minute
([`docs/protocol.md`](../protocol.md)). The efficiency of a region already shows the islands' first entries of the
latest tick on a page of its own with one table of goods and a table of islands
([0124](0124-region-efficiency-on-a-page-of-its-own-from-the-latest-ticks-first-entries.md)), and the goods table marks
a negative delta by its sign beside the error colour ([`web-pages.md`](../areas/web-pages.md), *Number formats*).

## Options considered

1. **Columns on the efficiency page** — no new address; but it mixes two questions in one wide table and cannot order
   by both the lowest ratio and the largest loss.
2. **A section per island** — mirrors the island list; but "largest loss first" would then only order within an island.
3. **One page per region with a total line, a table of islands and one table of goods over the region** — chosen: the
   largest losses of the region come first, whatever their island, as on the efficiency page.
4. **Profit recomputed as income minus maintenance** — consistent with the shown cells; but it replaces the game's own
   integer by a derived float and disagrees with the game by up to 1 per entry, against the issue.
5. **Sums over the listed rows only** — a reader can add up the cells; but the sums would change with the 500-row cap
   and with cell rounding, unlike the efficiency and the goods balance.
6. **A deficit word or icon beside a negative profit** — a second non-colour mark; but the minus sign already carries
   the meaning, as for the delta, and a column or icon adds width to a dense table.

## Decision

Option 3: the page `/profiles/{profile}/sessions/{session}/economics` lists each island's first entry of each good in the
region's latest tick, ordered by the game's profit, and sums the game's maintenance, income and profit over all those
entries per island and region, a negative profit shown by its sign in the error colour; the rules are in
[`web-economics.md`](../areas/web-economics.md).

## Consequences

- No new read, setting, stored data or contract change; the view builder builds the economics only for a page that asks,
  through the region page request of 0124.
- The sums can differ from adding up the listed, rounded cells; the user guide says so. Units stay the assumptions of
  [`docs/protocol.md`](../protocol.md).
- Profit over time, currency conversion and recipes are not offered; a trend would be a later issue.
