# Web goods

## Scope

The goods search of a profile: the page that lists the goods the latest tick carries, finds them by their English or German
name while the user types, and shows for a selected good the islands that carry it with their production, consumption and
delta, grouped by region, with sums. It covers the routes, the heading, the layout, the matching rules, the list and its cap,
the result's tables and sums, the texts, the live updates, the reads, the memory with its measured cost, and the logging. The
page is one of the data pages; their frame, addresses, number formats, the as-of line and banner and the texts of a page that
shows no figures are in [`web-pages.md`](web-pages.md). Users of the web application rely on it.

## Behavior

### Routes and heading

- `/goods` shows the profile whose latest tick is newest and follows it live: a tick that makes another profile the newest
  switches the page to that profile and the field keeps the text that has taken effect. `/profiles/{profile}/goods` shows the named profile and
  `/profiles/{profile}/goods/{good}` its result for the good, the product GUID parsed as the good of the good's page
  (*Addresses* of [`web-pages.md`](web-pages.md)). A good selected on `/goods` leads to the address of the shown profile.
- The heading (`h1`) is `Goods` / `Waren` on every address of the page while it shows figures, a result, `No island carries
  this good in the latest tick.` and the list included; the tab title is `Censio – Goods` / `Censio – Waren`. While the
  page shows no data, a loading text, an error text or `Not found.` the heading and the tab title are `Regions` /
  `Regionen`, as on every data page. The good's shown name is the heading (`h2`) of the result, below it.
- The page has no `Delete history` button, no chart, trend or history, and reads no trend.

### Layout

- Top to bottom: the heading; in the ready state the profile's shown name as on the region overview; the Companion banner
  and the as-of line of the latest tick; then the status text of the page ([`web-pages.md`](web-pages.md), *Texts of a page
  that shows no figures*) or the search block and, below it, the list or the result.
- The search block is a row of the search field `Search goods` / `Waren suchen` and, while tiles are shown, the number of
  goods (*List and matching*); the number moves below the field when it no longer fits beside it. The field is at most
  480 pixels wide, narrower where the content is, and has a search icon at its start. While it holds a text, white space
  included, a clear button lies over its end: it is reached with Tab, is named `Clear search` / `Suche leeren` for
  assistive technology, empties the field and puts the keyboard focus into it
  ([record 0134](../decisions/0134-goods-search-field-as-an-own-component-with-its-own-clear-button.md)).
- The list is a grid of tiles, one per good, without list markers, filled row by row in equal columns of at least 220
  pixels, or one column where less is available, 8 pixels apart. A tile holds the good's icon (24 pixels) and its shown
  name, has a 1 pixel border in the lines colour and is one link over its whole area. A good without an icon keeps the
  icon's place empty; a long name, also one without spaces, wraps inside its tile. A hovered tile takes a border in the
  primary colour and its name is underlined; its fill does not change. Keyboard focus is shown as
  [`web-ui.md`](web-ui.md), *Focus ring*, states.
- The result heading (`h2`) is the good's icon (24 pixels), when it has one, and its shown name, vertically centered with
  each other and 8 pixels apart: the shared style `.censio-icon-label` of `wwwroot/css/censio.css` for an icon in front of
  text outside a table and a tile.
- Only the field shows the typed text: the text is never put into an address or a link. Selecting a good, and any
  other change of the good in the address, empties the field; a reload or a copied address of a result shows the same
  profile and good with an empty field.
- The search block, the grid of tiles, the line of the cap, the no-match and no-goods texts, the result heading (`h2`),
  every region heading (`h3`), every result table and the text `No island carries this good in the latest tick.` stand 16
  pixels (MudBlazor's `mt-4`) below the element before them. The result tables
  share fixed column widths: each figure column is 7rem wide, the link column 6rem, the island column takes the rest, and
  a cell has 8 pixels of padding left and right. A table is at least 44rem wide; below that width each table scrolls
  sideways on its own. Figures, headers and the link stay on one line; an island name wraps inside its column.

### List and matching

- The list shows every good (the entry with product GUID 0 is none, [`web-pages.md`](web-pages.md), *Key figures*) the latest tick carries on any island, once per product, as a tile with its icon (when
  the good has one, as on the goods table) and its shown name, linking to the good's result address (*Layout*). Names, icons and the
  fallbacks `Good <GUID>` / `Ware <GUID>` without an icon are those of the goods table ([`web-pages.md`](web-pages.md),
  *Key figures*). The list is ordered by the shown name of the page's language (ordinal, letter case ignored), ties by
  product GUID.
- The list is shown while the field holds a text after trimming and when no good is addressed; a result is shown when a good is
  addressed and the field is empty. Typing over a result shows the matching list in its place, emptying the field shows the
  result again.
- A good matches when its English or its German name, the two the page would show with fallbacks, contains the text, letter
  case ignored by an ordinal comparison without culture rules: `ß` does not match `ss`, accents are not folded (`a` does not
  match `ä`), and `<`, `*`, `%` and every other character match only themselves. The empty text matches every good.
- The text is trimmed at both ends; white space only is empty. The server keeps at most the first 100 UTF-16 code units of the
  trimmed text, one fewer where the cut would split a surrogate pair, whatever the field sent; the field's `maxlength` is
  100 as well.
- The list shows at most 500 goods, then `Showing 500 of <n> goods.` / `500 von <n> Waren angezeigt.` (`<n>` the matches); a
  search reaches every good, not only the 500 shown.
- While tiles are shown, the search block gives the number of matching goods, all goods for an empty field, not only the
  500 shown: `<n> goods` / `<n> Waren`, `1 good` / `1 Ware`, with thousands grouped as the language writes them
  (`1,204 goods` / `1.204 Waren`; the line of the cap writes its numbers without grouping).
- A hidden status message (`role="status"`, polite) in the search block holds that number, or the no-match text, and
  nothing over a result or without goods, so a screen reader hears a change of it without the focus moving. The visible
  number and the visible no-match text are hidden from assistive technology; the goods are not part of the message.
- A typed text takes effect 300 ms after the last keystroke, or at once when the field loses the focus, as when Tab leaves
  it. A text that has not taken effect is dropped, and never takes effect afterwards, when the clear button is used, a tile
  is selected or the good of the address changes. A mouse press on the grid of tiles already sets the field back to the
  text that has taken effect, so the list does not change under the pointer; it stays so when no click follows.
- Find runs once per change of the normalized text, of the shown view or of the language while the list is shown, never once per render; the page keeps
  the match and renders from it, and drops the match whenever it shows no list. Typing, a language switch and a theme switch read nothing.
- A search text no good matches shows `No good matches the search.` / `Keine Ware passt zur Suche.`; a latest tick without
  entries shows `No goods in the latest tick.` / `Keine Waren im letzten Tick.` in place of the list.

### Result

- For the selected good the page shows, for each region with an island that carries it in the latest tick (regions ordered
  and named as on the region overview), the region's name as a link to its island list and a dense table with a hover row:
  the columns `Island`, `Production`, `Consumption`, `Delta`, `Buildings` (`Insel`, `Produktion`, `Verbrauch`, `Delta`,
  `Gebäude`) and an unlabelled last column. The islands are ordered and named as on the island list; the island's name is a
  link to its goods table and the last cell holds the link `Charts` / `Diagramme` to the good's page on that island
  ([`web-charts.md`](web-charts.md)). The figures are formatted and the delta coloured as on the goods table, a covered deficit or one
  sufficient at full production marked as there ([`web-coverage.md`](web-coverage.md)); the number
  columns are right-aligned.
- A request for GUID 0 gives no region and is shown as a good no island carries (below): the heading `Good 0` / `Ware 0` and `No island carries this good in the latest tick.` / `Keine Insel führt diese Ware im letzten Tick.`
- The last row of a region's table is `Sum` / `Summe`. With two or more regions one more table with the same header and the
  single row `Total` / `Gesamt` follows the regions; with one region the region's `Sum` row is the only total.
- An island that carries the good twice is listed and summed with its first entry only. A value an entry does not carry is `–`;
  a sum is that of the islands that carry the value and `–` when none does. The buildings are whole numbers summed in 64 bits.
- Sums are formed from the raw values widened to `double` and rounded once when shown, as the goods balance does
  ([`web-balance.md`](web-balance.md), *What is listed*); the total sums the raw values of all listed islands, not the rounded
  region sums. Three islands of `-0.004` each show `0.00` and sum to `-0.01`, coloured as negative.
- A well-formed good that no island carries in the latest tick (a stale link, a good the new tick dropped) keeps the heading of
  the result, with its icon and name as a carried good would have, and shows `No island carries this good in the latest tick.`
  / `Keine Insel führt diese Ware im letzten Tick.` in place of the tables.

### Live updates

- A stored tick of the page's profile updates the list, the result and the as-of line without a reload, the field keeps its
  text and its filter; a stored catalog or icon updates names, icons and order; a hello that renames the profile updates its
  shown name. On `/profiles/{profile}/goods[/{good}]` a tick of another profile leaves the page unchanged; a stored
  trade-routes message leaves the list unchanged and updates a good's result. A language switch changes every text, name and the order at
  once, without a read.
- A result never shows under another good's address: the shown view is dropped before the read for another good.

## Limits and errors

- A malformed profile or good segment and an unknown profile show `Not found.`; a profile without data, a loading read and a
  failed read show the texts of [`web-pages.md`](web-pages.md), with the heading `Regions` / `Regionen`.
- **Memory.** This page keeps a list of goods: its view holds one item per distinct good of the latest tick (at most 524,288,
  [`contract.md`](contract.md), *Bounds*), two shown names each, and the selected good's rows (at most 256, one per island). It
  holds no reference to the profile state or the tick, and the page references no view other than the one it shows. The reader and the view builder build the goods only when a page asks (a
  request), so no other page keeps this list; the balance, efficiency and economics pages keep the goods their filter
  fields offer ([`web-filters.md`](web-filters.md), *Memory*). The view is built once per read, so on each stored tick of the profile
  for each open page, and is kept for as long as the tab is open.
- **Measured cost.** .NET 11, Release, median of 10 runs after a warm-up, a throwaway test outside the repository, no catalog
  (every name is a fallback), the kept memory by `GC.GetTotalMemory(true)` with the view held minus without it:

  | Tick | Goods kept | Build | Allocated | View kept | `Find("")` | `Find("1")` |
  | ---- | ---------- | ----- | --------- | --------- | ---------- | ----------- |
  | 256 islands of 2,048 distinct goods each | 524,288 | 466.1 ms | 176.7 MiB | 87.8 MiB | 198.9 ms | 119.6 ms |
  | 256 islands carrying the same 2,048 goods | 2,048 | 16.7 ms | 30.8 MiB | 0.3 MiB | 0.3 ms | 0.2 ms |

  Every search, the empty field included, runs over all goods the page keeps and orders the matches in the page, outside the reader's gate; the number of searches a browser sends is not limited. Accepted risk: anyone who reaches the server can make it pay the search time above for each event of each open tab while the profile's latest tick is that large; restricting who reaches the port is the remedy (`SECURITY.md`).
  The view of 87.8 MiB is a second accepted risk, as [`web-balance.md`](web-balance.md) states its own for the balance: the
  size of the tick is set by the Companion with the token, the number of open tabs is not bounded by the server, and anyone
  who reaches the port can make each open tab hold and rebuild the view; restricting who reaches the port is the remedy. The
  render of the list is bounded by the cap of 500 goods, all of which are rendered as plain markup without virtualization
  ([record 0133](../decisions/0133-goods-list-as-plain-tiles-without-virtualization.md)), and the result by 256 islands.
- **Logging.** The page and its builder log nothing, take no logger, and the search text appears in no log line, address or
  link. Every name and the typed text are shown as text, never as markup ([`web-pages.md`](web-pages.md), *Logging*).

## Related decisions

- [`decisions/0133-goods-list-as-plain-tiles-without-virtualization.md`](../decisions/0133-goods-list-as-plain-tiles-without-virtualization.md) — the list is a grid of plain tiles, all listed goods rendered.
- [`decisions/0134-goods-search-field-as-an-own-component-with-its-own-clear-button.md`](../decisions/0134-goods-search-field-as-an-own-component-with-its-own-clear-button.md) — the search field is a component with its own clear button, which drops a text not yet applied.
- [`decisions/0127-goods-result-shows-the-total-table-only-for-two-or-more-regions.md`](../decisions/0127-goods-result-shows-the-total-table-only-for-two-or-more-regions.md) — the total table follows only with two or more regions.
- [`decisions/0128-goods-result-tables-share-fixed-column-widths.md`](../decisions/0128-goods-result-tables-share-fixed-column-widths.md) — the result tables share fixed column widths.
- [`decisions/0123-goods-search-page-keeps-the-latest-ticks-goods-and-matches-both-shown-names.md`](../decisions/0123-goods-search-page-keeps-the-latest-ticks-goods-and-matches-both-shown-names.md) — the page keeps the latest tick's goods in its view and matches the typed text against both shown names.
- [`decisions/0122-region-goods-balance-on-a-page-of-its-own-from-raw-sums-of-the-latest-tick.md`](../decisions/0122-region-goods-balance-on-a-page-of-its-own-from-raw-sums-of-the-latest-tick.md) — the sums of raw values rounded once, which the result's sums follow.

## Not here

- The frame, the other data pages, addresses, number and time formats, live-update mechanics, the as-of line and banner and
  the texts of a page that shows no figures: [`web-pages.md`](web-pages.md), [`web-ui.md`](web-ui.md).
- The goods balance of one region: [`web-balance.md`](web-balance.md); the good's page and its charts: [`web-charts.md`](web-charts.md).
- Fuzzy matching, folding of accents, sorting by column and goods the latest tick does not carry: not offered.
