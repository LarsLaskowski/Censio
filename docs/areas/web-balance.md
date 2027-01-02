# Web balance

## Scope

The goods balance of a region: the page that shows, for each good the region lacks or has in surplus, the region's
production, consumption and delta and the islands in deficit and in surplus, with its route and link, heading, columns,
the listing rule, the sums and their rounding, the statuses, the island cells, the order, the limits, the texts, the
difference to the `Goods in deficit` count, the live updates, the memory and the logging. The page is one of the data pages;
their frame, addresses, number formats, the as-of line and banner and the texts of a page that shows no figures are in
[`web-pages.md`](web-pages.md). Users of the web application rely on it.

## Behavior

### Route and link

- The page is `/profiles/{profile}/sessions/{session}/balance`, reachable without login like every data page
  ([record 0006](../decisions/0006-server-plain-http-and-open-health.md)). A region is addressed by its smallest session
  GUID; the address of any session of the region shows the same region. The segments are parsed as the island list parses
  them ([`web-pages.md`](web-pages.md), *Addresses*).
- The island list of a region links to it: after `All regions` / `Alle Regionen` the link `Goods balance` / `Warenbilanz`
  to the balance of the region's smallest session. The region's group in the navigation has an entry of the page
  ([`web-ui.md`](web-ui.md), *Frame*); the page has no `Delete history` button.
- Top to bottom: the heading `Goods balance` / `Warenbilanz` (tab title `Censio – Goods balance` / `Censio – Warenbilanz`);
  the line `<region> · <profile>` with the region's name as a link to its island list, the profile as the island detail
  shows it; the Companion banner and the as-of line of the profile's latest tick; then the filter fields
  ([`web-filters.md`](web-filters.md)) and the table, or one text of *Texts* instead of both.
- While the page shows no figures (loading, no data, a failed read, not found) its heading and tab title are
  `Regions` / `Regionen`, as on the other data pages.

### What is listed

- The entry with product GUID 0 is left out of every row and sum ([`web-pages.md`](web-pages.md), *Key figures*); a region whose islands carry only such entries has no values.
- The figures are those of the profile's latest tick; no older tick is used. An island the tick lacks or that has no
  entries adds nothing and is in no row. An island that carries a good twice counts with its first entry only (its goods
  table still shows both rows).
- An island is *in deficit* for a good when its delta, rounded as *Number formats* of [`web-pages.md`](web-pages.md) says, is
  below 0, and *in surplus* when it is above 0; an island delta of `-0.004` is neither.
- A good is listed when an island is in deficit or in surplus for it or its rounded region delta is not `0.00`.
- The region's production, consumption and delta of a good are each the sum of the raw values of the islands' first entries
  that carry that value, widened to `double`, rounded once after summing, as the region chart of the good's page sums them
  ([`web-charts.md`](web-charts.md)). A value no island carries is `–`; a value only some islands carry is the sum of those.
  Rounding after summing means a row can have no island in either cell: three islands at `-0.004` sum to `-0.012`, shown
  `-0.01`, and the good is a listed `Deficit` with `–` in both cells; islands at `-1.004` and `+0.996` sum to `-0.008`,
  shown `-0.01`, so the status is `Deficit`, not `Coverable`.

### Columns and statuses

- The columns are an unlabelled icon column, then `Good`, `Production`, `Consumption`, `Delta`, `Status`,
  `Islands in deficit`, `Islands in surplus` (German `Ware`, `Produktion`, `Verbrauch`, `Delta`, `Status`,
  `Inseln im Defizit`, `Inseln im Überschuss`), a dense table with a hover row. The three figures are right-aligned and
  shown as on the goods table (*Number formats*, *Island detail* of [`web-pages.md`](web-pages.md)); the delta takes the
  colour of its rounded sign.
- The status is `Deficit` / `Defizit` when the rounded region delta is below 0, else `Coverable` / `Ausgleichbar` when an
  island is in deficit, else `Surplus` / `Überschuss`. It reads by its word: `Deficit` in the error colour, `Surplus` in
  the success colour, `Coverable` in the text colour. `Coverable` means the region's surplus of the good is not below its
  deficit; it does not say that a trade route moves the good (the status ignores the routes).
- The good's name and icon are those of the goods table; a good the catalog lacks is `Good <GUID>` / `Ware <GUID>` without
  an icon, and the region is named as on the island list.

### Island cells

- A cell lists its islands as `<name> (<delta>)`, the name a link to the good's page of that good on that island
  ([`web-charts.md`](web-charts.md)), the delta as on the goods table without a colour, separated by `, `. An island with
  an empty name is `Unnamed island` / `Unbenannte Insel`. A cell without an island shows `–`.
- The islands of a cell are ordered by their rounded delta, the most negative first under deficit and the largest first
  under surplus, then by island key (session GUID, island ID, area index). At most 10 show; then ` +<n> more` /
  ` +<n> weitere` names the others.

### Order and rows

- The rows are ordered by status (`Deficit`, `Coverable`, `Surplus`), within a status by rounded region delta (the most
  negative first for `Deficit`, otherwise the largest first), then by shown name (ordinal, letter case ignored), then by
  product GUID.
- At most 500 rows show, of the goods that pass the filters ([`web-filters.md`](web-filters.md)). The 500 are chosen by status, rounded region delta and product GUID, without the name, so the
  same goods show in both languages; they are then shown in the order above. More than 500 such goods add the line
  `Showing 500 of <n> goods.` / `500 von <n> Waren angezeigt.` after the table, `<n>` the goods that pass the filters.

### Texts

| Case | English | German |
| ---- | ------- | ------ |
| a region none of whose islands has entries in the latest tick | `No values for this region in the latest tick.` | `Keine Werte für diese Region im letzten Tick.` |
| a region with values but no listed good | `No deficits or surpluses in this region.` | `Keine Defizite oder Überschüsse in dieser Region.` |
| a loading page, a failed read, a profile without data, an address that names nothing | the texts of [`web-pages.md`](web-pages.md), *Texts of a page that shows no figures*, and `Not found.` / `Nicht gefunden.` | as there |

- The texts replace the table and keep the heading `Goods balance` / `Warenbilanz`, except those of the last row, which
  keep `Regions` / `Regionen`. A malformed profile or session, an unknown profile and a session of no region of the profile
  are not found; the address is not echoed. Every name is shown as text, never as markup.
- The filter texts are in [`web-filters.md`](web-filters.md), *Texts*.
- The other texts of the page: `Goods balance` / `Warenbilanz`, `Status`, `Islands in deficit` / `Inseln im Defizit`,
  `Islands in surplus` / `Inseln im Überschuss`, `Deficit` / `Defizit`, `Coverable` / `Ausgleichbar`, `Surplus` /
  `Überschuss`, `+<n> more` / `+<n> weitere`; they live in `UiTexts` ([`web-ui.md`](web-ui.md), *Texts*).

### The count of `Goods in deficit`

- The island list and the region overview count `Goods in deficit` per island entry, a good carried twice by one island
  included, leave covered deficits out ([`web-coverage.md`](web-coverage.md)) and add the counts over the islands. This page
  counts each good once per region and ignores coverage, so the numbers differ and neither is wrong; the figures themselves are unchanged.

### Live updates

- A stored tick of the profile updates the open page, and a stored catalog or icon shows the new names, icons and order,
  without a reload ([`web-pages.md`](web-pages.md), *Live updates*). A trade-routes notice and a tick of another profile
  leave it unchanged. The page reads no trend and no history.

## Limits and errors

- The page reads only through the page reader: the held state or the one gated read ([`web-pages.md`](web-pages.md), *Reads
  and memory*). The reader and the view builder build the balance only for a page that asks, naming a session, so every
  other page's view holds none.
- The view is built in one pass over the region's entries of the latest tick and keeps at most 500 rows with at most 10
  islands in each of their two cells and the counts before those limits, plus the values its filter fields offer
  ([`web-filters.md`](web-filters.md), *Memory*); the sums of the goods not kept are dropped when the build returns, and the
  view holds no reference to the profile state or to the latest tick. The view's memory is bounded by these limits plus the
  region's islands it names.
- The cost of the build and of an open tab at the contract's bounds is in [`web-filters.md`](web-filters.md), *Measured
  cost*.
- The build runs once per read of the page: at every load and filter change, and on every stored tick, catalog or icon of
  its profile while the page is open, one read at a time per page. Reads of a held profile are not gated, so open balance pages build at the
  same time, and the number of pages and loads is not limited, like the icon requests of [`web-pages.md`](web-pages.md)
  (*Reads and memory*). Accepted risk: anyone who reaches the server can make it pay that cost once per load while
  the profile's latest tick is that large; the tick's size is set by the Companion with the token, and restricting who
  reaches the port is the remedy (`SECURITY.md`).
- A page shown for one region never shows another region's table under its address: the shown view is dropped before a read
  for another region's address, and a view that does not hold the address's session shows `Not found.`.
- A failed read shows the reload text of [`web-pages.md`](web-pages.md); nothing is retried.
- Logging: the page and its builder take no logger and log nothing; no name, figure or address is logged
  ([`web-pages.md`](web-pages.md), *Logging*).

## Related decisions

- [`decisions/0122-region-goods-balance-on-a-page-of-its-own-from-raw-sums-of-the-latest-tick.md`](../decisions/0122-region-goods-balance-on-a-page-of-its-own-from-raw-sums-of-the-latest-tick.md) — the balance on a page of its own, from raw sums of the latest tick rounded once.
- [`decisions/0073-islands-grouped-by-the-catalog-region-of-their-session.md`](../decisions/0073-islands-grouped-by-the-catalog-region-of-their-session.md) — islands are grouped by the catalog region of their session.
- [`decisions/0149-region-pages-filtered-by-a-read-before-the-row-limit.md`](../decisions/0149-region-pages-filtered-by-a-read-before-the-row-limit.md) — the filters travel in the page's read, before the 500 limit.
- [`decisions/0074-pages-keep-derived-views-and-read-unheld-profiles-one-at-a-time.md`](../decisions/0074-pages-keep-derived-views-and-read-unheld-profiles-one-at-a-time.md) — pages keep only derived views and read unheld profiles one at a time.

## Not here

- The frame, the other data pages, number and time formats, addresses and the as-of line and banner: [`web-pages.md`](web-pages.md), [`web-ui.md`](web-ui.md).
- The charts of a good over the region and the good's page: [`web-charts.md`](web-charts.md).
- The goods of a profile across regions and the islands that carry one good: [`web-goods.md`](web-goods.md).
- Whether a trade route moves a good, balances over time, alerts and sorting by column: not offered.
