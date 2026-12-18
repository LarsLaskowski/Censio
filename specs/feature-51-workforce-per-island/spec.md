# Spec: Workforce per island

Source: Issue #51
Status: Draft

## Problem

A player who plans a region in Anno 117 wants to know how much workforce of each type its islands need. The game reports,
for every production entry of an island, a workforce map (workforce GUID to amount, [`docs/protocol.md`](../../docs/protocol.md)),
and the Companion sends it with every tick ([`contract.md`](../../docs/areas/contract.md)), but no page shows it today: the
web application's data pages leave workforce to this feature ([`web-pages.md`](../../docs/areas/web-pages.md), *Not here*).
The player can only add the amounts up in their head from the diagnostics window, one entry at a time.

## Scenarios

The page follows the region pages of the goods balance, the efficiency and the economics in its address, frame, as-of line,
banner, island rows, first-entry rule and texts of a page that shows no figures ([`web-economics.md`](../../docs/areas/web-economics.md),
*Route and link*, *What is listed*, *Texts*); only what differs is written here.

- S1: Given a profile whose latest tick has islands with entries in a region, when the player opens the island list of that
  region, then after `Economics` / `Wirtschaft` comes ` · ` and the link `Workforce` / `Arbeitskräfte`, which opens
  `/profiles/{profile}/sessions/{session}/workforce` for the region's smallest session. The address of any session of the
  region shows the same region.
- S2: Given that page, then it shows top to bottom the heading `Workforce` / `Arbeitskräfte` (tab title `Censio – Workforce` /
  `Censio – Arbeitskräfte`), the line `<region> · <profile>`, the Companion banner and the as-of line of the latest tick, and
  one table: the first column `Island` / `Insel`, then one column per workforce type headed by the type's name from the
  catalog (no icon: the catalog holds none for workforce), one row per island of the region with entries in the latest tick,
  and a last row `Region total` / `Summe der Region`.
- S3: Given an island row, then the cell of a workforce type is the sum of the amounts of that type over the workforce maps
  of the island's first entries of each good in the latest tick (a good the island carries twice counts with its first entry
  only), as a whole number with grouped thousands (`1,234` / `1.234`). The `Region total` cell is the sum of the column's
  island cells. The island's name links to the island detail.
- S4: Given an island that has entries but no amount of a shown workforce type, then its cell of that type shows `0`; an
  island none of whose entries has workforce shows `0` in every cell.
- S5: Given an island cell that is not `0`, when the player selects it, then below the table a section opens with the
  heading `<workforce> · <island>` and a table of the goods that cause the amount: an unlabelled icon column, `Good` /
  `Ware`, `Buildings` / `Gebäude` and `Amount` / `Menge`, one row per first entry of the island whose workforce map has a
  non-zero amount of that type, with the entry's building count and that amount. The amounts of the rows add up to the
  cell. The good's name, icon and link are those of the economics' table of goods.
- S6: Given an open drill-down, when the player selects the same cell again, then the section closes; when the player
  selects another non-zero island cell, then the section shows that cell instead. A cell that is `0` and a `Region total`
  cell cannot be selected.
- S7: Given the open page, when a new tick, catalog or icon of the profile is stored, then the table, the names and the open
  drill-down show the new figures without a reload; the drill-down stays open while its island and workforce type are still
  a non-zero cell, and closes otherwise. A tick of another profile and a trade-routes notice change nothing.
- S8: Given a workforce GUID the catalog does not name (or no catalog), then its column is headed `Workforce <GUID>` /
  `Arbeitskraft <GUID>`, as a good the catalog lacks shows `Good <GUID>` / `Ware <GUID>`.

## Errors and edge cases

- E1: A workforce type whose sum is 0 on every island of the region (no entry names it, or only with amount 0) has no
  column, so the table never shows a column of zeros only.
- E2: A region whose islands have entries in the latest tick but no non-zero workforce amount at all shows, instead of the
  table, `No workforce in this region in the latest tick.` / `Keine Arbeitskräfte in dieser Region im letzten Tick.`
  under the heading `Workforce` / `Arbeitskräfte`.
- E3: A region none of whose islands has entries in the latest tick shows `No values for this region in the latest tick.` /
  `Keine Werte für diese Region im letzten Tick.`, as the economics does.
- E4: A loading page, a failed read, a profile without data and an address that names nothing (malformed profile or
  session, unknown profile, session of no region of the profile) show the texts of [`web-pages.md`](../../docs/areas/web-pages.md),
  *Texts of a page that shows no figures*, and `Not found.` / `Nicht gefunden.`, with the heading `Regions` / `Regionen`;
  the address is not echoed. A failed read is not retried.
- E5: More workforce types than 50 with a non-zero sum in the region: the 50 with the largest `Region total` (ties by GUID)
  are shown, and the line `Showing 50 of <n> workforce types.` / `50 von <n> Arbeitskraftarten angezeigt.` follows the
  table, `<n>` all such types. The game reports far fewer; only a hostile or broken Companion reaches this.
- E6: A drill-down of more than 500 goods shows 500 (largest amount first, ties by product GUID) and the line
  `Showing 500 of <n> rows.` / `500 von <n> Zeilen angezeigt.`; its cell is still the sum over all of them.
- E7: The contract does not bound the sign of an amount (the game never sent a negative one): a negative amount is summed
  as it comes and a negative sum shows with a leading `-`; sums never overflow (summed in 64 bits).
- E8: Every name (workforce, island, good, region, profile) is shown as text, never as markup; an island with an empty
  name is `Unnamed island` / `Unbenannte Insel`.

## Non-functional requirements

- N1: The page reads only through the page reader, the held state or the one gated read, and uses the latest tick only:
  no history, no trend, no new read, stored data, setting or contract change
  ([record 0074](../../docs/decisions/0074-pages-keep-derived-views-and-read-unheld-profiles-one-at-a-time.md)).
- N2: The workforce view is built only for a page that asks for it, in one pass over the region's entries, and keeps no
  reference to the profile state or the tick; its cost on the largest tick the contract allows is measured and stated as
  for the other region pages ([`web-economics.md`](../../docs/areas/web-economics.md), *Limits and errors*).
- N3: The page and its builder log nothing; no name, figure or address is logged.
- N4: The route is reachable without login like every data page
  ([record 0006](../../docs/decisions/0006-server-plain-http-and-open-health.md)); a page shown for one region never shows
  another region's figures under its address.
- N5: All new texts exist in English and German in the web application's text table
  ([`web-ui.md`](../../docs/areas/web-ui.md), *Texts*).

## Acceptance criteria

- AC1: Replaying the fixture recordings into the server, every island cell of the workforce page equals the sum of that
  type's amounts over the island's first entries of the latest tick, every `Region total` cell the sum of its column, and
  the columns are exactly the types with a non-zero sum, ordered by `Region total`, the largest first, ties by GUID; the
  islands are ordered by name as shown (ordinal, letter case ignored), then island key (S2, S3, E1, E7).
- AC2: An island with entries but no amount of a shown type shows `0` in that cell, an island without any workforce is a
  row of `0`, and no column is all `0` (S4, E1).
- AC3: The drill-down of a selected non-zero island cell lists the island's first entries with a non-zero amount of the type,
  with building count and amount, largest amount first, and its amounts sum to the cell; selecting it again closes it, and
  `0` and `Region total` cells cannot be selected (S5, S6, E6).
- AC4: The island list links to the page as in S1, and the page shows the heading, tab title, region line, banner and as-of
  line of S2; a workforce type the catalog does not name is headed `Workforce <GUID>` / `Arbeitskraft <GUID>`
  (S1, S2, S8, E8).
- AC5: A stored tick, catalog or icon of the profile updates the open page and its drill-down as S7 states, without a
  reload; another profile's tick and a trade-routes notice leave it unchanged (S7).
- AC6: The texts of E2 to E5 show in their cases, in English and in German, with the headings stated there (E2, E3, E4,
  E5, N5).
- AC7: The page reads through the page reader only, the view is built only for the workforce page, and neither page nor
  builder logs (N1, N2, N3, N4).
- AC8: The user guide, in English and German, describes the page and states that the amounts are those the game reports
  per production entry, the workforce the buildings need, not the population that supplies it (S1–S5).

## Out of scope

- Supply, population, happiness and history of workforce, and a comparison of need against supply (issue #51).
- Workforce icons: the catalog builds icons for goods and regions only
  ([`game-catalog-icons.md`](../../docs/areas/game-catalog-icons.md)); extracting them is a Companion catalog change.
- A drill-down of a `Region total` cell, a total column per island, sorting by column, filters and the phone layout (#53).

## Open questions

- Q1 (`0` or `–` for an island without workforce; the issue's "decision below" is missing). Answered: by the Lead, `0`, the
  sum the cell states; the data pages use `–` for a value that is missing or cannot be computed
  ([`web-efficiency.md`](../../docs/areas/web-efficiency.md)), which a sum over no amount is not. "No empty column" is E1.
- Q2 (workforce icons from the catalog, as the issue asks). Answered: by the documentation, the catalog holds none
  ([`game-catalog-icons.md`](../../docs/areas/game-catalog-icons.md), *Entries*), so the columns show names only.
- Q3 (order of the columns). Answered: by the Lead, largest `Region total` first, ties by GUID: the workforce the region
  needs most comes first and the order is the same in both languages; the catalog holds no tier order.
- Q4 (a drill-down of a `Region total` cell). Answered: by the Lead, none; the issue asks for the drill-down of the
  island x type cells, and the region's goods per type are out of scope.

## Area documents

- `docs/areas/web-workforce.md` (new): route and link, heading, the table with its columns, rows, cells, order and limit,
  the `0` rule, the drill-down with its rows, order and limit, the texts, live updates, reads, memory, measured cost and
  logging, written like [`web-economics.md`](../../docs/areas/web-economics.md).
- `docs/areas/web-pages.md`: *Not here* points to `web-workforce.md` instead of naming workforce a later feature.
- `docs/areas/web-economics.md`: the island list's links gain `Workforce` / `Arbeitskräfte` after `Economics` (where the
  link sequence is stated).
- `docs/areas/README.md`: the new area document in its index.
