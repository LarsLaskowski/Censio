# Web filters

## Scope

The filters of the goods balance, efficiency and economics pages of a region: their fields, the values they offer with their
numbers, how they combine and cut the rows, their texts, how long they last, the read per change, and the memory and
measured cost. What each page shows is in [`web-balance.md`](web-balance.md), [`web-efficiency.md`](web-efficiency.md) and
[`web-economics.md`](web-economics.md). Users of the web application rely on it.

## Behavior

### Fields

- The balance offers `Status` / `Status` and `Goods` / `Waren`; efficiency and economics offer `Goods` / `Waren` and
  `Islands` / `Inseln`, in this order. Then, while a value is chosen, the button `Reset filters` / `Filter zurücksetzen`.
  A field without a value to offer is absent. The fields stand above the tables ([`web-balance.md`](web-balance.md),
  [`web-efficiency.md`](web-efficiency.md), [`web-economics.md`](web-economics.md), *Route and link*).
- A field behaves like those of the trade routes page ([`web-trade-routes.md`](web-trade-routes.md), *Filters*): typing,
  the 100 options and their lines, the cut of the typed text, the chosen values with a `Remove <name>` button each, and focus.
  Differences: several values of one field, statuses included, list the rows of **any** of them; a good on the balance shows
  no number, because it is always one row; and `Reset filters` moves the focus to the first field, `Status` on the balance
  and `Goods` elsewhere. It also empties every typed text.
- Goods are found by their English and their German name; statuses and islands by the shown name. Values chosen in
  different fields narrow together: a row must match each field that has a chosen value.

### Offered values

- The balance offers the three statuses `Deficit` / `Defizit`, `Coverable` / `Ausgleichbar` and `Surplus` / `Überschuss`,
  always in this order, each with its number of goods, `0` included, and every good the balance lists, also those beyond the
  500 shown.
- Efficiency and economics offer every good and every island that has an entry in the region, each with its number of
  rows.
- A number is the rows the value would list alone, whatever else is chosen and whatever the 500 limit cuts.
- Goods and islands are ordered by shown name (ordinal, letter case ignored), then by product GUID or island key; equal
  names in one language get the key `(<session GUID>/<island ID>/<area index>)` or the product GUID appended, as on the trade
  routes page. A good has its icon when the catalog names one that the server has not listed as missing.

### Effect on the page

- The filter is applied to all rows of the region, before the limit of 500: a row that is cut without a filter is listed
  when a filter matches it. The 500 rows are chosen and ordered as each page says, among the matching ones, and the line
  `Showing 500 of <n> goods.` / `Showing 500 of <n> rows.` counts the matching rows as `<n>`.
- On efficiency and economics the island filter also narrows the table of islands to the chosen islands, with unchanged
  figures. The good filter does not. No filter changes a sum, a productivity or the line above the tables: they stay those of
  the whole region or island. The table of islands is left out when no chosen island has entries.
- The tables, the line of the cut, the text without a match and the status message always belong to the same read. While a
  change waits for its answer, the chosen values show the new choice and the rest the earlier one; they change together, and
  end on the last choice.

### Lifetime

- The filters belong to the open page. A new tick, catalog or icon and a language switch keep them, filter the new figures
  and give the chosen values their new names.
- A chosen value that the new figures lack, or a good the balance no longer lists because it is even everywhere, stays
  chosen under its last name, matches nothing and applies again once the page has rows of it. A page that shows a text
  instead of its tables (no values in the latest tick, no deficits or surpluses, loading, no data) has no fields; the choices
  return with the tables on the same address.
- Every new address clears every filter and typed text, another profile, region or session of the same region included.
  A reload shows the unfiltered page. Filters and typed texts are not written to the address, a cookie, a log or the database,
  and there is no setting for them.

### Texts

| Case | English | German |
| ---- | ------- | ------ |
| no good passes the filters (balance), in place of the table of goods | `No good matches the filters.` | `Keine Ware passt zu den Filtern.` |
| no row passes the filters (efficiency, economics), in place of the table of goods | `No row matches the filters.` | `Keine Zeile passt zu den Filtern.` |

- While a filter is set, a status message that only assistive technology reads gives `<listed> of <total> goods` /
  `<listed> von <total> Waren` on the balance and `<listed> of <total> rows` / `<listed> von <total> Zeilen` elsewhere
  (`good` / `Ware` and `row` / `Zeile` when the total is 1). `<listed>` counts the matching rows before the limit, `<total>`
  all rows of the region (goods on the balance). With no match it gives the text above; without a filter it is empty.
- Every name and the typed text are shown as text, never as markup. The texts live in `UiTexts`
  ([`web-ui.md`](web-ui.md), *Texts*).

## Limits and errors

### Reads

- Each change of a filter costs one read of the page, like a load: a build of the region's page, and for a profile the server
  does not hold also one database read behind the gate of the reads ([`web-pages.md`](web-pages.md), *Reads and memory*). The
  read of a change runs off the thread that serves the page, so the choice shows while the read waits; loads and live updates
  read as before. Typing reads nothing.
- A read that fails shows the reload text of [`web-pages.md`](web-pages.md) in place of tables and fields; the reloaded page
  is unfiltered.

### Memory

- A page keeps at most 500 rows and no reference to the profile state or the tick. It also keeps the values its fields offer,
  also while no filter is set: at most one per distinct good (524,288 at the contract's bound, [`contract.md`](contract.md),
  *Bounds*) and one per island of the region (256), plus the three statuses of the balance and the chosen values.

### Accepted risks

- Near the contract's bound a load and a live update cost more than without filters, because every offered good is named,
  counted and ordered; each open tab keeps the offered values; and each typed text searches all of them. The numbers of tabs,
  filter changes and searches are not limited. Anyone who reaches the server can make it pay these costs while the profile's
  latest tick is that large; restricting who reaches the port is the remedy (`SECURITY.md`).

### Measured cost

- Machine: 4 CPUs (Intel Xeon, 2.10 GHz), 15 GiB, Linux, .NET 11, Release. Fixture: one region of 256 islands with 2,048
  entries each (524,288 entries), no catalog, islands named `Isle N`, every delta 1. Case *distinct* offers 524,288 goods,
  case *same* 2,048; efficiency and economics offer 256 islands. *Build* is an unfiltered build of the region's page plus the
  ordering of the offered values in English: the median of 10 runs after a warm-up, the range over three processes.
  *Search* is one search for `1` in the offered goods (279,193 matches *distinct*, 1,285 *same*). *View* is the view with
  its ordered values, the managed heap with it minus without it. These builds are not comparable with the figures the page
  documents held before (another harness, no offered values).

| Page, case | Build | of which ordering | Allocated | Search | View |
| ---------- | ----- | ----------------- | --------- | ------ | ---- |
| Balance, distinct | 1,158 to 1,484 ms | 343 to 376 ms | 407.1 MiB | 81 to 145 ms | 92.0 to 92.1 MiB |
| Balance, same | 147 to 165 ms | under 1 ms | 64.0 MiB | 0.4 to 0.5 ms | 0.8 MiB |
| Efficiency, distinct | 992 to 1,159 ms | 372 to 425 ms | 362.2 MiB | 106 to 130 ms | 92.0 MiB |
| Efficiency, same | 174 to 187 ms | under 1 ms | 154.9 MiB | 0.4 ms | 0.5 MiB |
| Economics, distinct | 976 to 1,298 ms | 360 to 400 ms | 279.7 MiB | 81 to 95 ms | 92.0 MiB |
| Economics, same | 98 to 115 ms | under 1 ms | 72.4 MiB | 0.4 to 0.7 ms | 0.5 MiB |

- Retained memory of one open tab without a chosen filter and with 500 rows, by the method of
  [`web-trade-routes.md`](web-trade-routes.md), *Memory*, one tab per process, three processes, over a baseline of the heap
  whose state holds the tick:

| Page, case | After the first render | After one live update | After two |
| ---------- | ---------------------- | --------------------- | --------- |
| Balance, distinct | 118.2 MiB | 227.7 MiB | 227.7 to 245.0 MiB |
| Balance, same | 47.7 MiB | 50.7 MiB | 52.9 MiB |
| Efficiency, distinct | 159.0 MiB | 308.4 MiB | 308.4 to 365.9 MiB |
| Efficiency, same | 67.4 MiB | 125.4 MiB | 182.8 to 182.9 MiB |
| Economics, distinct | 118.7 MiB | 210.7 to 227.5 MiB | 227.5 to 244.4 MiB |
| Economics, same | 27.1 MiB | 44.5 MiB | 44.5 to 61.3 MiB |

- The efficiency and economics figures include memory the process keeps from the builds themselves: in case *same*, repeated
  builds without a tab retained steps of up to 168 MiB (efficiency) and 48 MiB (economics), which stop growing; the cause is
  not verified and was not compared with a build without filters.
- Over six live updates the tab stayed bounded and no earlier tick stayed alive: efficiency *distinct* 308 to 366 MiB,
  efficiency *same* 126 to 240 MiB, economics *same* 45 to 77 MiB, balance *same* 42 to 53 MiB.
- Closing the tab leaves the heap over the baseline: 130 to 148 MiB (balance, *distinct*), 211 to 269 MiB (efficiency,
  *distinct*), 177 MiB (efficiency, *same*) and 130 to 147 MiB (economics, *distinct*). A control run without a tab showed no
  growth.
- Single runs vary widely.

## Related decisions

- [`decisions/0149-region-pages-filtered-by-a-read-before-the-row-limit.md`](../decisions/0149-region-pages-filtered-by-a-read-before-the-row-limit.md) — the filter travels in the page's read and applies before the row limit.
- [`decisions/0140-filter-fields-on-mudblazors-autocomplete-with-100-options-and-own-chosen-values.md`](../decisions/0140-filter-fields-on-mudblazors-autocomplete-with-100-options-and-own-chosen-values.md) — the filter fields on MudBlazor's autocomplete.
- [`decisions/0074-pages-keep-derived-views-and-read-unheld-profiles-one-at-a-time.md`](../decisions/0074-pages-keep-derived-views-and-read-unheld-profiles-one-at-a-time.md) — pages keep only derived views.

## Not here

- The filters of the trade routes page: [`web-trade-routes.md`](web-trade-routes.md). The goods search: [`web-goods.md`](web-goods.md).
- A filter by island on the balance, filters on the other pages, sorting by column and filters shared by address or kept
  over a reload: not offered.
