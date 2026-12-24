# 0143: The goods of a trade route are a column of links to the goods search

- **Status:** Accepted
- **Date:** 2026-12-24
- **Area:** web-trade-routes
- **Source:** Issue #348
- **Supersedes:** —

## Context

The trade route tables named a route's stations but not its goods, which every station carries since contract version 4
(record [0135](0135-contract-version-4-adds-the-goods-of-a-trade-route-station.md)). A set may hold 116,508 goods, all
distinct. In the recorded data every unloaded good is loaded at another station of the same route.

## Options considered

1. **One column with each distinct good of the route once, linked to the good's result in the goods search** (chosen) —
   answers what a route carries in one short cell, the same on both pages. Con: the direction and the station are not shown.
2. **The goods per station with the direction, in the stations cell** — says more, but names nearly every good twice and
   makes the station list hard to read.
3. **Links to the good's charts on an island** — such a page belongs to one island, and a route names several.
4. **At most some goods, then `and <n> more`** — bounds the page, but hides what the column is for; the stations have no
   limit either.
5. **Names, order and addresses in the derived view** — no lookup when rendering, but the view would know the language and
   addresses, which record [0142](0142-station-links-as-plain-anchors-sharing-one-address-per-island.md) rejected.

## Decision

Both tables get the column. The open page builds one name, address and place in the order per distinct good of its view and
language, and all links of a good share them as plain anchors, the pattern of record 0142. The view says for the whole set
whether it has a good, which decides whether the column shows. The rules are in
[web-trade-routes](../areas/web-trade-routes.md).

## Consequences

- An open page grows with the goods of its routes, without a limit; the measured values are in the area document. The
  number of open tabs stays unbounded, the risk record
  [0097](0097-latest-trade-routes-per-profile-stored-as-rows-on-a-page-of-their-own.md) accepts. With the column a trade
  routes page at the bounds retains, depending on the set, about 1.7 to 3.7 times as much as before it after its first
  render and up to about 4.7 times after live updates, more than the figures of that record. The risk stays
  accepted for its reasons: such a set needs a message the ingest token admits (anyone's while the token is switched off),
  and a real game sends a small fraction of the bounds.
- A link's text is cut to 256 UTF-16 code units, because the column repeats a catalog name of up to 65,536 bytes in every
  route that carries the good; the good's page shows the whole name.
- The view of the island page now holds the distinct goods of the routes that stop there.
- `Delivered by` keeps its own rule for a set without goods, which counts the GUID 0 as a good; the column does not.
