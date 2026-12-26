# Web economics

## Scope

The economics of a region: the page that shows, for each good on each island of the region, the game's maintenance, income
and profit with the building count, the sums of the three over each island and over the region, with its route and link,
heading, the region total line, the two tables, the number formats and the deficit marking, the `–` of a missing income, the
order, the limits, the texts, the live updates, the memory and the logging. The page is one of the data pages; their frame,
addresses, number formats, the as-of line and banner and the texts of a page that shows no figures are in
[`web-pages.md`](web-pages.md). Users of the web application rely on it.

## Behavior

### Route and link

- The page is `/profiles/{profile}/sessions/{session}/economics`, reachable without login like every data page
  ([record 0006](../decisions/0006-server-plain-http-and-open-health.md)). A region is addressed by its smallest session
  GUID; the address of any session of the region shows the same region. The segments are parsed as the island list parses
  them ([`web-pages.md`](web-pages.md), *Addresses*).
- The island list of a region links to it: after `All regions` / `Alle Regionen`, ` · ` and the links `Goods balance` /
  `Warenbilanz` and `Efficiency` / `Effizienz`, comes ` · ` and the link `Economics` / `Wirtschaft` to the economics of the
  region's smallest session. The region's group in the navigation
  has an entry of the page ([`web-ui.md`](web-ui.md), *Frame*); the page has no `Delete history` button.
- Top to bottom: the heading `Economics` / `Wirtschaft` (tab title `Censio – Economics` / `Censio – Wirtschaft`); the line
  `<region> · <profile>` with the region's name as a link to its island list, the profile as the island detail shows it; the
  Companion banner and the as-of line of the profile's latest tick; the region total line; the filter fields
  ([`web-filters.md`](web-filters.md)); the table of islands; the table of goods; then, for a cut table, the line of *Order
  and rows*, or one text of *Texts* instead of the line, fields and tables.
- The table of islands stands 16 pixels below the filter fields, the table of goods 16 pixels (`mt-4`) below that table.
- While the page shows no figures (loading, no data, a failed read, not found) its heading and tab title are
  `Regions` / `Regionen`, as on the other data pages.

### What is listed

- The entry with product GUID 0 is left out of every row and sum ([`web-pages.md`](web-pages.md), *Key figures*); a region whose islands carry only such entries has no values.
- The figures are those of the profile's latest tick; no older tick is used and the page reads no history and no trend. An
  island the tick lacks or that has no entries is in no row of either table. An island that carries a good twice counts with
  its first entry only, in the table of goods and in every sum, as the goods balance and the efficiency do
  ([`web-balance.md`](web-balance.md), [`web-efficiency.md`](web-efficiency.md)).
- Every first entry of a good is a row, an entry with building count 0 included; it shows `0` as `Buildings` and the maintenance,
  income and profit the game reports for it, and is no special case in sums or order.

### Table of goods

- The columns are an unlabelled icon column, then `Good`, `Island`, `Maintenance`, `Income`, `Profit`, `Buildings` (German
  `Ware`, `Insel`, `Unterhalt`, `Einkommen`, `Gewinn`, `Gebäude`), a dense table with a hover row. The figures are
  right-aligned.
- `Maintenance` and `Profit` are the entry's whole numbers with grouped thousands (`1,234` in English, `1.234` in German; a
  negative number with a leading `-`). `Income` is the entry's income with two decimals and grouped thousands, rounded once
  (`1,234.50` / `1.234,50`), as the production of the goods table. `Buildings` is the entry's building count, ungrouped as on the
  goods table ([`web-pages.md`](web-pages.md), *Number formats*).
- `Profit` is the value the game reports for the entry; it is never calculated from income and maintenance (the game keeps it
  within 1 of the difference, [`protocol.md`](../protocol.md)).
- An income that is no value (the Companion sends a non-finite income as no value, [`contract.md`](contract.md)) shows `–`; the
  entry's maintenance and profit still show and count. Maintenance, profit and building count are integers of the contract and
  always carry a value.
- The good's name and icon are those of the goods table and the name links to the good's page on that island
  ([`web-charts.md`](web-charts.md)); a good the catalog lacks is `Good <GUID>` / `Ware <GUID>` without an icon. The island's
  name links to the island detail; an island with an empty name is `Unnamed island` / `Unbenannte Insel`.

### Deficit marking

- A profit below 0 shows with its minus sign inside an element with the class `mud-error-text`, the palette's `Error` colour,
  in a row, in an island's sum and in the region total; the sign carries the meaning without the colour, as the delta of the
  goods table. A profit of 0 or above shows without a sign in the text colour. The palette's `Error` meets the text contrast
  of 4.5 : 1 in both themes ([`web-ui.md`](web-ui.md), *Contrast*).
- A maintenance, a negative one included (the contract does not bound its sign, though the game never sent one), and an income
  show in the text colour, never in the error colour.

### Table of islands and region total

- The columns of the table of islands are `Island`, `Maintenance`, `Income`, `Profit` (German `Insel`, `Unterhalt`,
  `Einkommen`, `Gewinn`), one row per island of the region with entries in the latest tick that the island filter lets through
  ([`web-filters.md`](web-filters.md)); the good filter changes no sum. The island's name links to the
  island detail.
- Each figure is the sum of that column over all rows of the island's goods, the rows beyond the 500 shown included.
  Maintenance and profit are summed in 64 bits, so no sum overflows; the profit sum is the sum of the game's profits. The
  income is summed from the raw values as `double`, without narrowing, and rounded once, after summing, to two decimals; an
  entry whose income is no value adds nothing to it. An island none of whose rows has an income shows `–` as its income sum.
  Adding up the shown, individually rounded cells can therefore differ from a sum.
- The region total line above the tables is `Region total: maintenance <m> · income <i> · profit <p>` / `Summe der Region:
  Unterhalt <m> · Einkommen <i> · Gewinn <p>`, the same sums over all rows of all islands of the region, formatted as the
  rows; a region none of whose rows has an income shows `income –` / `Einkommen –`.

### Order and rows

- The rows are ordered by profit, the lowest (the largest loss) first. Ties are ordered by the island's name, then the good's
  name (both as shown, ordinal, letter case ignored), then the island key (session GUID, island ID, area index), then the
  product GUID.
- At most 500 rows show, of those that pass the filters ([`web-filters.md`](web-filters.md)). The 500 are chosen by profit, island key and product GUID, without the names, so both languages show
  the same rows; they are then shown in the order above. More than 500 rows add the line `Showing 500 of <n> rows.` /
  `500 von <n> Zeilen angezeigt.` after the table of goods, `<n>` the rows that pass the filters.
- The islands are ordered by their profit sum, the lowest first, then by the island's name as shown (ordinal, letter case
  ignored), then by island key.

### Texts

| Case | English | German |
| ---- | ------- | ------ |
| a region none of whose islands has entries in the latest tick | `No values for this region in the latest tick.` | `Keine Werte für diese Region im letzten Tick.` |
| a loading page, a failed read, a profile without data, an address that names nothing | the texts of [`web-pages.md`](web-pages.md), *Texts of a page that shows no figures*, and `Not found.` / `Nicht gefunden.` | as there |

- The filter texts are in [`web-filters.md`](web-filters.md), *Texts*.
- The first text replaces the total line, fields and tables and keeps the heading `Economics` / `Wirtschaft`; those of the last row
  keep `Regions` / `Regionen`. A malformed profile or session, an unknown profile and a session of no region of the profile
  are not found; the address is not echoed. Every name is shown as text, never as markup.
- The other texts of the page: `Economics` / `Wirtschaft`, `Maintenance` / `Unterhalt`, `Income` / `Einkommen`, `Profit` /
  `Gewinn`, `Region total:` / `Summe der Region:` with `maintenance` / `Unterhalt`, `income` / `Einkommen` and `profit` /
  `Gewinn`, `Showing <k> of <n> rows.` / `<k> von <n> Zeilen angezeigt.`; they live in `UiTexts` ([`web-ui.md`](web-ui.md),
  *Texts*).

### Live updates

- A stored tick of the profile updates the open page, and a stored catalog or icon shows the new figures, names, icons and
  order, without a reload ([`web-pages.md`](web-pages.md), *Live updates*). A trade-routes notice and a tick of another
  profile leave it unchanged.

## Limits and errors

- The page reads only through the page reader: the held state or the one gated read ([`web-pages.md`](web-pages.md), *Reads
  and memory*). The reader and the view builder build the economics only for a page that asks, naming a session, so every
  other page's view holds none.
- The view is built in one pass over the region's first entries of the latest tick and keeps at most 500 rows plus one set of
  sums per island of the region and one for the region, and the values its filter fields offer
  ([`web-filters.md`](web-filters.md), *Memory*); the entries not kept are dropped when the build returns, and the view holds
  no reference to the profile state or to the latest tick. Names and icons are resolved for the kept rows and for the offered
  goods and islands.
- The cost of the build and of an open tab at the contract's bounds is in [`web-filters.md`](web-filters.md), *Measured
  cost*.
- The build runs once per read of the page: at every load and filter change, and on every stored tick, catalog or icon of
  its profile while the page is open, one read at a time per page. Reads of a held profile are not gated, so open economics pages build at
  the same time, and the number of pages and loads is not limited ([`web-pages.md`](web-pages.md), *Reads and memory*).
  Accepted risk, as on the efficiency: anyone who reaches the server can make it pay that cost once per load while the
  profile's latest tick is that large; restricting who reaches the port is the remedy (`SECURITY.md`).
- A page shown for one region never shows another region's tables under its address: the shown view is dropped before a read
  for another region's address, and a view that does not hold the address's session shows `Not found.`.
- A failed read shows the reload text of [`web-pages.md`](web-pages.md); nothing is retried.
- Logging: the page and its builder take no logger and log nothing; no name, figure or address is logged
  ([`web-pages.md`](web-pages.md), *Logging*).

## Related decisions

- [`decisions/0125-region-economics-on-a-page-of-its-own-with-the-games-profit-summed.md`](../decisions/0125-region-economics-on-a-page-of-its-own-with-the-games-profit-summed.md) — the economics on a page of its own, one table of goods over the region, the game's profit summed and never recomputed, the sums over all rows.
- [`decisions/0124-region-efficiency-on-a-page-of-its-own-from-the-latest-ticks-first-entries.md`](../decisions/0124-region-efficiency-on-a-page-of-its-own-from-the-latest-ticks-first-entries.md) — the region page the economics follows.
- [`decisions/0149-region-pages-filtered-by-a-read-before-the-row-limit.md`](../decisions/0149-region-pages-filtered-by-a-read-before-the-row-limit.md) — the filters travel in the page's read, before the 500 limit.
- [`decisions/0074-pages-keep-derived-views-and-read-unheld-profiles-one-at-a-time.md`](../decisions/0074-pages-keep-derived-views-and-read-unheld-profiles-one-at-a-time.md) — pages keep only derived views and read unheld profiles one at a time.

## Not here

- The frame, the other data pages, number and time formats, addresses and the as-of line and banner: [`web-pages.md`](web-pages.md), [`web-ui.md`](web-ui.md).
- The efficiency of a region: [`web-efficiency.md`](web-efficiency.md); the workforce of a region: [`web-workforce.md`](web-workforce.md); the good's charts: [`web-charts.md`](web-charts.md).
- Profit over time, currency conversion, recipes and production chains (the catalog holds none), sorting by column, alerts and
  a building sum per island: not offered.
