# Web workforce

## Scope

The workforce of a region: the page that shows, for each island of the region, the sum of the workforce amounts the game
reports per production entry, one column per workforce type, with the sum over the region and the drill-down of a cell into
the goods its amount comes from; its route and link, heading, the table, the order and the 50-type limit, the `0` cells and
the region row, the drill-down with its rows, order and 500-row limit, the read per selection, the texts, the live updates,
the memory, the measured build cost and the logging. The page is one of the data pages; their frame, addresses, number
formats, the as-of line and banner and the texts of a page that shows no figures are in [`web-pages.md`](web-pages.md).
Users of the web application rely on it.

## Behavior

### Route and link

- The page is `/profiles/{profile}/sessions/{session}/workforce`, reachable without login like every data page
  ([record 0006](../decisions/0006-server-plain-http-and-open-health.md)). A region is addressed by its smallest session
  GUID; the address of any session of the region shows the same region. The segments are parsed as the island list parses
  them ([`web-pages.md`](web-pages.md), *Addresses*).
- The island list of a region links to it: after the link `Economics` / `Wirtschaft` comes ` · ` and the link `Workforce` /
  `Arbeitskräfte` to the workforce of the region's smallest session. The region's group in the navigation has an entry of
  the page ([`web-ui.md`](web-ui.md), *Frame*); the page has no `Delete history` button.
- Top to bottom: the heading `Workforce` / `Arbeitskräfte` (tab title `Censio – Workforce` / `Censio – Arbeitskräfte`); the
  line `<region> · <profile>` with the region's name as a link to its island list, the profile as the island detail shows it;
  the Companion banner and the as-of line of the profile's latest tick; the table; for a cut table the line of *Order and
  columns*; and, while a cell is selected, the drill-down. One text of *Texts* replaces the table when there is nothing to show.
- The table stands 16 pixels (MudBlazor's `mt-4`) below the as-of line, the heading of the drill-down 16 pixels below what
  stands above it, and the table of the drill-down 16 pixels below that heading.
- While the page shows no figures (loading, no data, a failed read, not found) its heading and tab title are
  `Regions` / `Regionen`, as on the other data pages.

### What is listed

- The entry with product GUID 0 is left out of every row and sum ([`web-pages.md`](web-pages.md), *Key figures*); a region whose islands carry only such entries has no values.
- The amounts are those of the profile's latest tick; no older tick is used and the page reads no history and no trend. An
  island the tick lacks or that has no entries is in no row. An island that carries a good twice counts with its first entry
  only, as the goods balance, the efficiency and the economics do ([`web-balance.md`](web-balance.md),
  [`web-efficiency.md`](web-efficiency.md), [`web-economics.md`](web-economics.md)).
- The amounts are what the game reports per production entry in the workforce map of that entry. They are not a supply and
  the page does not call them a need.
- A workforce type is listed when its sum is not `0` on at least one island of the region. A type that only occurs with the
  amount `0` has no column, so the table never shows a column of zeros only; GUID 0 with amount 0, as the fixture recordings
  hold it, shows no `Workforce 0` column.

### Table

- The first column is `Island` / `Insel`, then one column per listed type, headed by the type's name, then a last row `Region
  total` / `Summe der Region`. A dense table with a hover row; the figures are right-aligned. The catalog holds no icons for
  workforce ([`game-catalog-icons.md`](game-catalog-icons.md)), so the columns show names only.
- There is one row per island of the region with entries in the latest tick; its name links to the island detail, and an
  island with an empty name is `Unnamed island` / `Unbenannte Insel`. A cell is the sum of the amounts of that type over the
  island's first entries; the `Region total` cell is the sum of the column's island cells, a type's total over the region,
  also when a negative amount on one island offsets a positive one on another.
- Sums are whole numbers with grouped thousands (`1,234` in English, `1.234` in German), summed in 64 bits so no sum
  overflows. The contract does not bound the sign of an amount ([`contract.md`](contract.md); the game never sent a negative
  one, [`protocol.md`](../protocol.md)): a negative amount is summed as it comes and a negative sum shows with a leading `-`.
- A cell without an amount, an island none of whose entries has workforce and a cell whose amounts add up to 0 show `0` as
  plain text, never `–`: the sum is 0, and `–` marks a missing value on the data pages ([`web-pages.md`](web-pages.md)).
  A non-zero island cell is a button; the `Region total` label and every cell of the region row are plain text.

### Order and columns

- The islands are ordered by their shown name (ordinal, letter case ignored), then by island key (session GUID, island ID,
  area index).
- The columns are ordered by the type's total over the region, the largest first, ties by workforce GUID, so the order is the
  same in both languages.
- At most 50 types show: the 50 with the largest total. More types than 50 add the line `Showing 50 of <n> workforce types.` /
  `50 von <n> Arbeitskraftarten angezeigt.` after the table, `<n>` all listed types. The game sends at most 3 pairs per entry
  ([`protocol.md`](../protocol.md)); only a hostile or broken Companion reaches the limit.

### Names

- A column is headed by the catalog's name of its GUID whatever the kind of the entry, as a good's name is found: a language
  the entry lacks takes the other language's name, and only an entry with neither name, a GUID the catalog lacks or no
  catalog gives `Workforce <GUID>` / `Arbeitskraft <GUID>`. Every name is shown as text, never as markup.

### Drill-down

- A non-zero island cell is a native button of type `button`: reachable with the Tab key, activated by a click, Enter or
  Space, with the focus ring of [`web-ui.md`](web-ui.md) (*Focus ring*), and marked pressed (`aria-pressed`) while its
  drill-down is open or being read.
- Selecting it shows, below the table, the heading `<workforce> · <island>` and a dense table: an unlabelled icon column,
  `Good` / `Ware`, `Buildings` / `Gebäude` and `Amount` / `Menge`, one row per first entry of the island whose workforce map has
  a non-zero amount of that type, with the entry's building count and that amount. The amounts of the rows add up to the
  cell. The good's name, icon and link are those of the economics' table of goods ([`web-economics.md`](web-economics.md)).
- The rows are ordered by amount, the largest first, ties by product GUID. At most 500 rows show, the largest; more add the
  line `Showing 500 of <n> rows.` / `500 von <n> Zeilen angezeigt.` after the table, `<n>` all rows; the cell stays the sum
  over all of them.
- Selecting the open drill-down's cell again closes it without a read. Selecting another non-zero cell reads once, and the
  earlier drill-down stays shown until the read of the new one shows. The drill-down is built only for a cell that is shown
  and not `0`; a cell of another region gives none.
- A tick that makes the open cell `0` or drops its column closes the drill-down, and so does a read that ends in no data, not
  found or a failure, so a later tick that restores the cell does not reopen it. A drill-down also closes with a change of the
  address to another region.

### Texts

| Case | English | German |
| ---- | ------- | ------ |
| a region none of whose islands has entries in the latest tick | `No values for this region in the latest tick.` | `Keine Werte für diese Region im letzten Tick.` |
| a region with entries but no type with a non-zero sum | `No workforce in this region in the latest tick.` | `Keine Arbeitskräfte in dieser Region im letzten Tick.` |
| a loading page, a failed read, a profile without data, an address that names nothing | the texts of [`web-pages.md`](web-pages.md), *Texts of a page that shows no figures*, and `Not found.` / `Nicht gefunden.` | as there |

- The first two replace the table and keep the heading `Workforce` / `Arbeitskräfte`; those of the last row keep `Regions` /
  `Regionen`. A malformed profile or session, an unknown profile and a session of no region of the profile are not found; the
  address is not echoed. A read for a selected cell is a read like any other: when it fails it shows the reload text in place
  of the table, and when the profile has no data any more or its region is gone it shows the texts of the last row.
- The other texts of the page: `Workforce` / `Arbeitskräfte`, `Workforce <GUID>` / `Arbeitskraft <GUID>`, `Amount` /
  `Menge`, `Region total` / `Summe der Region`, `Showing <k> of <n> workforce types.` / `<k> von <n> Arbeitskraftarten
  angezeigt.`; they live in `UiTexts` ([`web-ui.md`](web-ui.md), *Texts*).

### Live updates

- A stored tick of the profile updates the open page and its drill-down, and a stored catalog or icon shows the new names and
  icons, without a reload ([`web-pages.md`](web-pages.md), *Live updates*). A trade-routes notice and a tick of another
  profile leave it unchanged.

## Limits and errors

- The page reads only through the page reader: the held state or the one gated read ([`web-pages.md`](web-pages.md), *Reads
  and memory*). The reader and the view builder build the workforce only for a page that asks, naming a session, so every
  other page's view holds none.
- A selection is such a read: the selected cell travels in the page's region request, `PageReader` is unchanged, and the
  view built for it holds the table and that one cell's drill-down. The cell is part of the request, so a request for another
  cell is another read. The reads of a page run one at a time; a close during a selection read makes one more read that
  carries no cell.
- The view is built in one pass over the region's first entries of the latest tick and keeps at most 50 types, one sum per
  island and kept type and one total per kept type, plus at most 500 rows of the one selected cell; the dictionaries of sums
  by workforce GUID that the pass uses are dropped when the build returns, and the view holds no reference to the profile
  state or to the latest tick. Names and icons are resolved for the kept types and rows only. The drill-down of another cell
  is never kept.
- Cost of the build: on the largest tick the contract's bounds allow (256 islands in one region, 524,288 entries and pairs
  together, no catalog, one cell selected), building the workforce took a median of 97.2 ms and allocated 131,623,672 bytes
  (125.5 MiB) per run when all 511 entries carry 1,024 pairs of distinct workforce GUIDs (523,264 types, 50 shown), and 27.1
  ms and 27,940,248 bytes (26.6 MiB) in the game's shape of 262,144 entries of one pair each over 3 repeated GUIDs (Release,
  .NET 11, upper median of 10 runs after a warm-up, measured once in a throwaway test).
- The build runs once per read of the page: at every load and selection, and on every stored tick, catalog or icon of its
  profile while the page is open, one read at a time per page. Reads of a held profile are not gated, so open workforce pages
  build at the same time, and the number of pages, loads and selections is not limited. Accepted risk, as on the economics:
  anyone who reaches the server can make it pay the cost above once per load or selection while the profile's latest tick is
  that large; restricting who reaches the port is the remedy (`SECURITY.md`).
- A page shown for one region never shows another region's table under its address: the shown view is dropped before a read
  for another region's address, and a view that does not hold the address's session shows `Not found.`.
- A failed read shows the reload text of [`web-pages.md`](web-pages.md); nothing is retried.
- Logging: the page and its builder take no logger and log nothing; no name, figure or address is logged
  ([`web-pages.md`](web-pages.md), *Logging*).

## Related decisions

- [`decisions/0126-region-workforce-on-a-page-of-its-own-drill-down-built-per-selection.md`](../decisions/0126-region-workforce-on-a-page-of-its-own-drill-down-built-per-selection.md) — the workforce on a page of its own, the drill-down built by a read per selection with the cell in the request.
- [`decisions/0125-region-economics-on-a-page-of-its-own-with-the-games-profit-summed.md`](../decisions/0125-region-economics-on-a-page-of-its-own-with-the-games-profit-summed.md) — the region page the workforce follows.
- [`decisions/0074-pages-keep-derived-views-and-read-unheld-profiles-one-at-a-time.md`](../decisions/0074-pages-keep-derived-views-and-read-unheld-profiles-one-at-a-time.md) — pages keep only derived views and read unheld profiles one at a time.

## Not here

- The frame, the other data pages, number and time formats, addresses and the as-of line and banner: [`web-pages.md`](web-pages.md), [`web-ui.md`](web-ui.md).
- The economics of a region: [`web-economics.md`](web-economics.md); the good's charts: [`web-charts.md`](web-charts.md).
- Workforce icons (the catalog builds none), supply, population and happiness, a history of workforce, a comparison of need
  and supply, a drill-down of a region total, sorting by column and filters: not offered.
