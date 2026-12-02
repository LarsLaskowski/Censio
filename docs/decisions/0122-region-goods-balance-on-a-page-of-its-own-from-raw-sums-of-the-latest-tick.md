# 0122: Region goods balance on a page of its own, from raw sums of the latest tick

- **Status:** Accepted
- **Date:** 2026-12-02
- **Area:** web-balance
- **Source:** Issue #47
- **Supersedes:** —

## Context

Issue #47 asks for a region view of the goods in deficit or surplus across islands, with the islands that could cover a
deficit. The pages show deficits per island only ([`web-pages.md`](../areas/web-pages.md)); the good's page sums one good
over a region from the raw island values, rounded once ([`web-charts.md`](../areas/web-charts.md)). A page keeps only a
view derived from the profile's state ([0074](0074-pages-keep-derived-views-and-read-unheld-profiles-one-at-a-time.md)),
and islands are grouped by the catalog region of their session ([0073](0073-islands-grouped-by-the-catalog-region-of-their-session.md)).
The trade-routes message names no goods, so which route moves a good is unknown.

## Options considered

1. **A section under the island list** — no new address; but the island list reads its trend column beside its load and
   the balance would grow the page and its view for every visit of the list.
2. **A page of its own per region, linked from the island list** — an address that can be kept and shared, a view built only
   when the page asks for it, as the trade routes are.
3. **Region sums of the rounded island deltas** — matches the shown island values; but disagrees with the region chart of
   the good's page, which sums the raw values, so the two pages could show different region deltas for one good.
4. **Raw sums rounded once, as the region chart** — one region delta on both pages; a row can be `Deficit` without an island
   whose own rounded delta is below 0.
5. **`Coverable` only when one surplus island alone covers each deficit island** — closer to one route per pair; but a route
   can collect from several islands, and the rule would hide surpluses that together cover a deficit.

## Decision

Option 2 with option 4: the page `/profiles/{profile}/sessions/{session}/balance` shows each listed good's region sums of
the raw values of the islands' first entries in the latest tick, rounded once, and a status that compares the region delta
with 0 (`Deficit`, else `Coverable` when an island is in deficit, else `Surplus`). The view builder builds the balance
only for a page that asks for it, capped at 500 rows and 10 islands per cell; the rules are in
[`web-balance.md`](../areas/web-balance.md).

## Consequences

- The balance and the region chart of the good's page agree; the island list's `Goods in deficit`, which counts entries per
  island, can differ from the rows of the page, and the documents say so.
- No new read, setting, stored data or contract change; the page follows the state like the other data pages.
- Whether a trade route already moves a good stays unknown until the trade-routes message carries goods.
