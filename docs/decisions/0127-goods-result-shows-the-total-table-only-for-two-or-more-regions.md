# 0127: The goods result shows the total table only for two or more regions

- **Status:** Accepted
- **Date:** 2026-12-20
- **Area:** web-goods
- **Source:** Issue #313
- **Supersedes:** —

## Context

The result of the goods search ([`web-goods.md`](../areas/web-goods.md), *Result*) shows one table per region that
carries the good, each ending with its `Sum` / `Summe` row, and after them one more table with the single row `Total` /
`Gesamt`. The total sums the rows of every listed island with the same function the region sums use
(`GoodsViewBuilder.CreateResult`, `GoodSums.Of`), so for a good carried in one region only it repeats the region's sum
figure for figure. The issue's reporter saw the same four figures twice on v1.1.0 ("Austern mit Kaviar", Latium only) and
asked for the total once; with several regions the total table is wanted, since it is the only place that sums them.
Record [0123](0123-goods-search-page-keeps-the-latest-ticks-goods-and-matches-both-shown-names.md) decided the page,
not this table; it stays unedited.

## Options considered

1. **Leave out the total table when the result has exactly one region** (chosen) — the region's `Sum` row is the total;
   the sums and the view builder stay as they are, the page decides at render time.
2. **Keep the total table and leave out the region's `Sum` row instead** — loses the sum directly under the region's
   islands, and the rows of a single-region table would differ from those of a multi-region one.
3. **Keep both** (today) — the reported duplicate stays.

## Decision

The page renders the total table only when the result has two or more regions; with one region its `Sum` row is the only
total, and a result without regions keeps its text and shows no table. The behavior is stated in
[`web-goods.md`](../areas/web-goods.md), *Result*.

## Consequences

- The view still builds `Total` for every result; only the page skips it, so the figures of a multi-region total are
  unchanged and nothing in the builder, the contract or the store changes.
- A reader who compares results of goods in one and in several regions sees the overall figures in different rows (`Sum`
  against `Total`); the region heading above the one table makes the scope clear.
- Revisiting this means changing the one condition in `GoodsSearch.ResultTables`.
