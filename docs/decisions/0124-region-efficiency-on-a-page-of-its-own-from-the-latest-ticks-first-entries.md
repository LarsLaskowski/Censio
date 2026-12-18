# 0124: Region efficiency on a page of its own, from the latest tick's first entries

- **Status:** Accepted
- **Date:** 2026-12-17
- **Area:** web-efficiency
- **Source:** Issue #49
- **Supersedes:** —

## Context

Issue #49 asks where buildings run below their potential: per island and good the actual and the perfect generation,
their ratio, the average productivity and the building count, and a building-weighted productivity per island and
region. The tick carries all of them per entry ([`docs/protocol.md`](../protocol.md)); perfect generation is no upper
bound, and the average productivity is 100 × summed productivity / building count. The catalog holds no recipes, so a
"chain" is one good with its buildings. The goods balance already builds a region view from the islands' first entries
of the latest tick on a page of its own ([0122](0122-region-goods-balance-on-a-page-of-its-own-from-raw-sums-of-the-latest-tick.md)),
and a page keeps only a view derived from the state ([0074](0074-pages-keep-derived-views-and-read-unheld-profiles-one-at-a-time.md)).

## Options considered

1. **A column on the island detail** — no new address; but it compares nothing across islands, which is the problem.
2. **A section per island on the new page** — mirrors the island list; but "lowest ratio first" would then only order
   within an island.
3. **One page per region with one table of goods over all its islands and a table of islands** — chosen: the weakest
   goods of the region come first, whatever their island.
4. **Island productivity as the plain mean of the goods' average productivity** — simple; but a good with one building
   weighs as much as one with fifty, against the issue's building weighting.
5. **The ratio from the shown, rounded values** — matches the cells; but rounding twice moves ratios near the rounding
   steps, against the issue's "computed from the raw values and rounded once".

## Decision

Option 3: the page `/profiles/{profile}/sessions/{session}/efficiency` lists each island's first entry of each good in
the region's latest tick with its ratio of the raw generation over the raw perfect generation rounded once, and
weights the island and region productivity by building count over all those entries; the rules are in
[`web-efficiency.md`](../areas/web-efficiency.md).

## Consequences

- No new read, setting, stored data or contract change; the view builder builds the efficiency only for a page that
  asks, as the balance, and a page names the region view it wants by one request type instead of one parameter per page.
- Ratios above 100 % show as they are; what the game's perfect generation means and its unit stay assumptions of
  [`docs/protocol.md`](../protocol.md), which the user guide states.
- Real production chains need recipes the catalog does not read; trends of the efficiency are a later issue.
