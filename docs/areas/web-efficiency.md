# Web efficiency

## Scope

The efficiency of a region: the page that shows, for each good on each island of the region, the generation against the
perfect generation as a ratio, with the average productivity and the building count, and the productivity of each island and
of the region, with its route and link, heading, the two tables, the ratio and the weighted productivity with their rounding, the
`–` cases, the order, the limits, the texts, the live updates, the memory and the logging. The page is one of the data pages;
their frame, addresses, number formats, the as-of line and banner and the texts of a page that shows no figures are in
[`web-pages.md`](web-pages.md). Users of the web application rely on it.

## Behavior

### Route and link

- The page is `/profiles/{profile}/sessions/{session}/efficiency`, reachable without login like every data page
  ([record 0006](../decisions/0006-server-plain-http-and-open-health.md)). A region is addressed by its smallest session
  GUID; the address of any session of the region shows the same region. The segments are parsed as the island list parses
  them ([`web-pages.md`](web-pages.md), *Addresses*).
- The island list of a region links to it: after `All regions` / `Alle Regionen`, ` · ` and the link `Goods balance` /
  `Warenbilanz`, comes ` · ` and the link `Efficiency` / `Effizienz` to the efficiency of the region's smallest session. The
  region's group in the navigation has an entry of the page ([`web-ui.md`](web-ui.md), *Frame*); the page has no
  `Delete history` button.
- Top to bottom: the heading `Efficiency` / `Effizienz` (tab title `Censio – Efficiency` / `Censio – Effizienz`); the line
  `<region> · <profile>` with the region's name as a link to its island list, the profile as the island detail shows it; the
  Companion banner and the as-of line of the profile's latest tick; the line `Productivity of the region: <p>` /
  `Produktivität der Region: <p>`; the filter fields ([`web-filters.md`](web-filters.md)); the table of islands; the table of
  goods; then, for a cut table, the line of *Order and rows*, or one text of *Texts* instead of the line, fields and tables.
- The table of islands stands 16 pixels below the filter fields, the table of goods 16 pixels (`mt-4`) below that table.
- While the page shows no figures (loading, no data, a failed read, not found) its heading and tab title are
  `Regions` / `Regionen`, as on the other data pages.

### What is listed

- The entry with product GUID 0 is left out of every row and sum ([`web-pages.md`](web-pages.md), *Key figures*); a region whose islands carry only such entries has no values.
- The figures are those of the profile's latest tick; no older tick is used and the page reads no history and no trend. An
  island the tick lacks or that has no entries is in no row of either table. An island that carries a good twice counts with
  its first entry only, in the table of goods and in the productivity (the island detail's goods table still shows both rows), as the
  goods balance does ([`web-balance.md`](web-balance.md)).
- Every first entry of a good is a row, an entry with building count 0 included; the game reports a perfect generation of 0 for it, so its `Efficiency` is `–`.

### Table of goods

- The columns are an unlabelled icon column, then `Good`, `Island`, `Production`, `Perfect production`, `Efficiency`,
  `Productivity`, `Buildings` (German `Ware`, `Insel`, `Produktion`, `Optimale Produktion`, `Effizienz`, `Produktivität`,
  `Gebäude`), a dense table with a hover row. The figures are right-aligned.
- `Production` is the entry's generation and `Perfect production` its perfect generation, both formatted as the production
  of the goods table (two decimals, [`web-pages.md`](web-pages.md), *Number formats*); `Productivity` is the entry's average
  productivity and `Buildings` its building count, both as on the goods table.
- `Efficiency` is 100 × generation / perfect generation, computed in `double` from the raw values and rounded once to a
  whole percent, midpoint away from zero, shown `87%` in English and `87 %` in German. A ratio that rounds to negative zero
  shows and sorts as `0%`. A ratio is not capped: a generation above the perfect generation shows a value above 100 %
  (`112%`), because the game's perfect generation is no upper bound, and a very large ratio (a tiny perfect generation) is
  shown in full.
- An entry with a perfect generation of 0, below 0 or no value, or with a generation that is no value, shows `–` as its
  `Efficiency`; nothing is divided by 0. Any other shown value that is no value shows `–` in its cell.
- The good's name and icon are those of the goods table and the name links to the good's page on that island
  ([`web-charts.md`](web-charts.md)); a good the catalog lacks is `Good <GUID>` / `Ware <GUID>` without an icon. The island's
  name links to the island detail; an island with an empty name is `Unnamed island` / `Unbenannte Insel`.

### Table of islands

- The columns are `Island` and `Productivity` (German `Insel`, `Produktivität`), one row per island of the region with
  entries in the latest tick that the island filter lets through ([`web-filters.md`](web-filters.md)); the good filter
  changes no figure. The island's name links to the island detail.
- An island's productivity is 100 × the sum of the summed productivity over the sum of the building counts of the rows of
  its goods, all of them, the rows beyond the 500 shown included. The summed productivity is summed as `double`, the building
  counts in 64 bits, so no sum overflows or narrows, and the result is rounded once, after summing, to a whole percent,
  midpoint away from zero. An entry whose summed productivity is no value adds neither it nor its building count; its row
  still shows. A sum of building counts of 0 or below gives `–`.
- The productivity of the region, in the line above the tables, is the same over all rows of all islands of the region; it
  is `–` when the sum of building counts over the region is 0 or below.

### Order and rows

- The rows are ordered by the rounded `Efficiency`, the lowest first; rows whose `Efficiency` is `–` come last. Ties are
  ordered by the island's name, then the good's name (both as shown, ordinal, letter case ignored), then the island key
  (session GUID, island ID, area index), then the product GUID.
- At most 500 rows show, of those that pass the filters ([`web-filters.md`](web-filters.md)). The 500 are chosen by rounded `Efficiency` (`–` last), island key and product GUID, without the
  names, so both languages show the same rows; they are then shown in the order above. More than 500 rows add the line
  `Showing 500 of <n> rows.` / `500 von <n> Zeilen angezeigt.` after the table, `<n>` the rows that pass the filters.
- The islands are ordered by their rounded productivity, the lowest first, `–` last, then by the island's name as shown
  (ordinal, letter case ignored), then by island key.

### Texts

| Case | English | German |
| ---- | ------- | ------ |
| a region none of whose islands has entries in the latest tick | `No values for this region in the latest tick.` | `Keine Werte für diese Region im letzten Tick.` |
| a loading page, a failed read, a profile without data, an address that names nothing | the texts of [`web-pages.md`](web-pages.md), *Texts of a page that shows no figures*, and `Not found.` / `Nicht gefunden.` | as there |

- The filter texts are in [`web-filters.md`](web-filters.md), *Texts*.
- The first text replaces the line, fields and tables and keeps the heading `Efficiency` / `Effizienz`; those of the last row
  keep `Regions` / `Regionen`. A malformed profile or session, an unknown profile and a session of no region of the profile
  are not found; the address is not echoed. Every name is shown as text, never as markup.
- The other texts of the page: `Efficiency` / `Effizienz`, `Perfect production` / `Optimale Produktion`,
  `Productivity of the region: <p>` / `Produktivität der Region: <p>`, `Showing <k> of <n> rows.` /
  `<k> von <n> Zeilen angezeigt.`; they live in `UiTexts` ([`web-ui.md`](web-ui.md), *Texts*).

### Live updates

- A stored tick of the profile updates the open page, and a stored catalog or icon shows the new figures, names, icons and
  order, without a reload ([`web-pages.md`](web-pages.md), *Live updates*). A trade-routes notice and a tick of another
  profile leave it unchanged.

## Limits and errors

- The page reads only through the page reader: the held state or the one gated read ([`web-pages.md`](web-pages.md), *Reads
  and memory*). The reader and the view builder build the efficiency only for a page that asks, naming a session, so every
  other page's view holds none.
- The view is built in one pass over the region's entries of the latest tick and keeps at most 500 rows plus one figure per
  island of the region and the values its filter fields offer ([`web-filters.md`](web-filters.md), *Memory*); the entries
  not kept are dropped when the build returns, and the view holds no reference to the profile state or to the latest tick.
  Names and icons are resolved for the kept rows and for the offered goods and islands.
- The cost of the build and of an open tab at the contract's bounds is in [`web-filters.md`](web-filters.md), *Measured
  cost*.
- The build runs once per read of the page: at every load and filter change, and on every stored tick, catalog or icon of
  its profile while the page is open, one read at a time per page. Reads of a held profile are not gated, so open efficiency pages build at
  the same time, and the number of pages and loads is not limited ([`web-pages.md`](web-pages.md), *Reads and memory*).
  Accepted risk, as on the balance: anyone who reaches the server can make it pay that cost once per load while the
  profile's latest tick is that large; restricting who reaches the port is the remedy (`SECURITY.md`).
- A page shown for one region never shows another region's tables under its address: the shown view is dropped before a read
  for another region's address, and a view that does not hold the address's session shows `Not found.`.
- A failed read shows the reload text of [`web-pages.md`](web-pages.md); nothing is retried.
- Logging: the page and its builder take no logger and log nothing; no name, figure or address is logged
  ([`web-pages.md`](web-pages.md), *Logging*).

## Related decisions

- [`decisions/0124-region-efficiency-on-a-page-of-its-own-from-the-latest-ticks-first-entries.md`](../decisions/0124-region-efficiency-on-a-page-of-its-own-from-the-latest-ticks-first-entries.md) — the efficiency on a page of its own, one table of goods over the region, productivity weighted by buildings, the ratio from the raw values rounded once.
- [`decisions/0122-region-goods-balance-on-a-page-of-its-own-from-raw-sums-of-the-latest-tick.md`](../decisions/0122-region-goods-balance-on-a-page-of-its-own-from-raw-sums-of-the-latest-tick.md) — the region page the efficiency follows.
- [`decisions/0149-region-pages-filtered-by-a-read-before-the-row-limit.md`](../decisions/0149-region-pages-filtered-by-a-read-before-the-row-limit.md) — the filters travel in the page's read, before the 500 limit.
- [`decisions/0074-pages-keep-derived-views-and-read-unheld-profiles-one-at-a-time.md`](../decisions/0074-pages-keep-derived-views-and-read-unheld-profiles-one-at-a-time.md) — pages keep only derived views and read unheld profiles one at a time.

## Not here

- The frame, the other data pages, number and time formats, addresses and the as-of line and banner: [`web-pages.md`](web-pages.md), [`web-ui.md`](web-ui.md).
- The goods balance of a region: [`web-balance.md`](web-balance.md); the good's charts: [`web-charts.md`](web-charts.md).
- Recipes and production chains (the catalog holds none), trends of efficiency over time, sorting by column and alerts: not offered.
