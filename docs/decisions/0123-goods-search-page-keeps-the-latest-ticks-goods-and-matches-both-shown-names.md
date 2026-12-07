# 0123: Goods search on a page of its own that keeps the latest tick's goods and matches both shown names

- **Status:** Proposed
- **Date:** 2026-12-07
- **Area:** web-pages
- **Source:** Issue #48
- **Supersedes:** —

## Context

Issue #48 asks where a good is made or used across all regions of a profile, found by its English or German name. The
pages keep only a view derived from the profile's state and read a profile that is not held one at a time through one
gate ([0074](0074-pages-keep-derived-views-and-read-unheld-profiles-one-at-a-time.md)); the address carries the shown
profile ([0077](0077-page-address-carries-the-shown-profile.md)); the goods balance sums the raw island values of the
latest tick and rounds once ([0122](0122-region-goods-balance-on-a-page-of-its-own-from-raw-sums-of-the-latest-tick.md)).
A tick may carry up to 524,288 entries, all distinct goods ([`contract.md`](../areas/contract.md), *Bounds*), so a
list of all goods is unbounded by any page limit of today.

## Options considered

1. **The view keeps one item per distinct good of the latest tick; the page filters it while the user types** — no read
   per keystroke and the search reaches every good; the view grows with the tick's distinct goods for as long as a tab
   is open.
2. **A read through the page reader for each search text** — the view stays small; but every keystroke of every open tab
   waits behind the one gate of the unheld profiles and rebuilds the profile's view.
3. **The view keeps only the first 500 goods** — bounded like the other pages; but a good past the 500 can never be found.
4. **The search text in the address (`?q=`)** — a search can be shared; but untrusted text then reaches the address,
   the history of the browser and the logs of a reverse proxy, for no need the issue names.
5. **The selected good in the path (`/profiles/{profile}/goods/{good}`)** — a reload and a copied address keep the
   result, parsed like the good of the good's page.
6. **A builder of its own beside the profile view** — independent of the other pages; but it would repeat the grouping
   of islands into regions and their names.

## Decision

Options 1 and 5: the page `/profiles/{profile}/goods[/{good}]` (and `/goods`, which follows the newest profile) gets from
the profile view builder, only when it asks, the distinct goods of the latest tick with their two shown names and the
selected good's islands grouped by region with sums rounded once as record 0122 does; it filters the goods in the page,
matching the typed text against both shown names. The rules are in [`web-goods.md`](../areas/web-goods.md).

## Consequences

- Typing reads nothing; the search finds every good the latest tick carries in either language.
- Accepted risk: a tab keeps one item per distinct good and rebuilds them on each stored tick of its profile; the measured
  cost on the largest tick is stated in `web-goods.md`, and restricting who reaches the port is the remedy.
- A good that only the catalog names, and older ticks, are not searched.
