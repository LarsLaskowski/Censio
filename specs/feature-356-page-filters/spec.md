# Spec: Filters on the goods balance, efficiency and economics pages

Source: Issue #356
Status: Draft

## Problem

The goods balance, efficiency and economics pages of a region list up to 500 rows in a fixed order. A player who looks
for one good or one island has to scan the whole table, and a row past the 500 shown cannot be found at all. The trade
routes page already has filters; these three pages have none.

## Scenarios

*Trade routes filters* below means the behavior in `docs/areas/web-trade-routes.md`, *Filters*: a field that takes typed
text and offers matching values, the chosen values below it with a `Remove <name>` button each, and `Reset filters`.

- S1: Given the goods balance of a region, when the player chooses `Deficit` in the field `Status` / `Status`, then only
  the goods with that status are listed. The field always offers `Deficit`, `Coverable` and `Surplus` (German `Defizit`,
  `Ausgleichbar`, `Überschuss`), in this order.
- S2: Given the goods balance, when the player types into `Goods` / `Waren` and chooses a good, then only that good is
  listed. The field offers every good the balance lists, also those past the 500 shown.
- S3: Given the efficiency or economics page, when the player chooses a good in `Goods` / `Waren`, then the table of goods
  lists that good on every island that has it. The table of islands and the line above the tables do not change.
- S4: Given the efficiency or economics page, when the player chooses an island in `Islands` / `Inseln`, then the table of
  goods lists the goods of that island only, and the table of islands shows that island only, with its figures unchanged.
  The line above the tables stays that of the whole region.
- S5: Given a chosen value, when the player chooses a second value in the same field, then the rows of either value are
  listed. Values in different fields narrow together: a row must match both fields.
- S6: Given a region with more than 500 rows, when a filter is set, then it searches all rows of the region and the
  500-row limit applies to the matching ones. A row that was cut before is now found.
- S7: Given a set filter, when the player removes a chosen value or presses `Reset filters` / `Filter zurücksetzen`, then
  the list widens accordingly; after the reset the page is as it was without a filter.
- S8: Given a set filter, when a new tick, catalog or icon arrives or the language is switched, then the filter stays, the
  new figures are filtered by it and the chosen values take their new names.

## Errors and edge cases

- E1: No row matches: in place of the table of goods the page shows `No good matches the filters.` / `Keine Ware passt zu
  den Filtern.` on the balance and `No row matches the filters.` / `Keine Zeile passt zu den Filtern.` on the other two.
  The filter fields and, on the other two, the line above the tables stay.
- E2: More than 500 rows match: the existing line `Showing 500 of <n> goods.` or `Showing 500 of <n> rows.` counts the
  matching rows as `<n>`.
- E3: A new tick lacks a chosen good or island: the value stays chosen under its last name, matches nothing and applies
  again when a later tick has it. When no chosen island has entries, the table of islands is left out.
- E4: The page shows a text instead of its tables (no values in the latest tick, no deficits or surpluses, loading, a
  failed read, not found): the filter fields are absent. The chosen values are kept and apply again when the tables
  return on the same address, as after a loaded savegame whose first tick has no values.
- E5: Two values of a field have equal names, unnamed islands included: both carry the key that the trade routes filters
  append, so they can be told apart.
- E6: The player changes a filter while an earlier change is still being answered: the page ends on the last choice and
  never shows the rows of one choice as those of another. Until the answer is there, the earlier rows stay.
- E7: The player opens the page of another region or profile: every filter and typed text is cleared.

## Non-functional requirements

- N1: The fields behave as the trade routes filters do in typing (300 ms, text cut to 100 UTF-16 code units, at most 100
  options with the same line below), matching (goods by both languages, islands by the shown name), choosing a value twice,
  keyboard and focus. `Reset filters` moves the focus to the first field: `Status` on the balance, `Goods` elsewhere.
- N2: Each option shows the number of rows it would list alone, whatever else is chosen; a good on the balance shows none,
  because it is always one row. Goods and islands are ordered as on the trade routes page.
- N3: While a filter is set, a status message for assistive technology gives `<listed> of <total> goods` / `<listed> von
  <total> Waren` on the balance and `<listed> of <total> rows` / `<listed> von <total> Zeilen` elsewhere (`good` / `Ware`,
  `row` / `Zeile` when the total is 1), `<listed>` counting the matching rows before the 500 limit; with no match, it gives
  the text of E1.
- N4: An open page still keeps and renders at most 500 rows and no reference to the profile state (record 0074). Beyond
  that it keeps only the values its fields offer, at most one per distinct good and per island of the region, and the
  chosen ones. The area documents state the new bounds, and the cost measured on the largest tick the contract allows.
- N5: Filters and typed texts are not written to the address, a cookie, a log or the database. A reload shows the
  unfiltered page. There is no new setting, stored data or contract change.
- N6: Names and typed text are untrusted and shown as text, never as markup. A filter change costs the server at most one
  build of the region's page, the cost a page load has today; the number of changes and open tabs is not limited, the risk
  already accepted for these pages.

## Acceptance criteria

- AC1: On the balance, chosen statuses list exactly the goods with one of them, and the field offers the three statuses in
  the order of S1 in both languages, each with its number of goods, 0 included (S1, S5, N2).
- AC2: On the balance, chosen goods list exactly those goods, together with a status only those that also have it; the
  options are all listed goods, also past the 500 shown, without a number (S2, S5, N2).
- AC3: On efficiency and on economics, chosen goods list exactly the rows of those goods, and the table of islands and the
  line above the tables stay unchanged (S3, S5).
- AC4: On efficiency and on economics, chosen islands list exactly their rows and leave exactly them in the table of
  islands, with the same figures as without a filter; the line above the tables stays that of the region (S4, S5).
- AC5: On efficiency and on economics, the options are all goods and all islands with entries of the region, each with its
  number of rows, independent of the chosen values and of the 500 limit (N2).
- AC6: On each of the three pages, a row that the 500 limit cuts without a filter is listed when a filter matches it; more
  than 500 matching rows show 500, chosen and ordered as today, with the line of E2 (S6, E2).
- AC7: Removing a chosen value or resetting restores the wider list; the reset button shows only while a filter is set,
  empties typed texts too and moves the focus to the first field (S7, N1).
- AC8: After a new tick, a new catalog or a language switch the filter still applies to the new figures and the chosen
  values carry their new names (S8).
- AC9: A chosen value the new tick lacks stays chosen and applies again once a tick has it, also after a tick without
  values for the region; without any chosen island in the tick the table of islands is absent (E3, E4).
- AC10: Without a matching row the page shows the text of E1 in place of the table of goods and keeps its filter fields; a
  page that shows a text instead of its tables has no filter fields (E1, E4).
- AC11: Options with equal names carry their key, and goods are found by their English and their German name (E5, N1).
- AC12: When a filter changes during a running read, the page ends on the rows of the last choice, and no rows of an
  earlier choice are shown as its result (E6).
- AC13: Opening the page of another region or profile clears every filter; choosing a filter leaves the address unchanged
  (E7, N5).
- AC14: The status message for assistive technology gives the texts of N3 in both languages and is empty without a filter
  (N3).
- AC15: With a filter set, the page's view holds at most 500 rows and at most one option per distinct good and island of
  the region, and a name with markup shows as text in a field and in a chosen value (N4, N6).
- AC16: The area documents state the filters, the view and memory bounds and the measured cost of a filtered build and of
  the options on the contract's largest tick (N4, N6); checked by review against the measurement.

## Out of scope

- A filter by island on the goods balance: the issue does not ask for it.
- Filters on the workforce page, the island list and the island detail.
- Sorting by column, and filters that can be shared by address or survive a reload.
- Sums over the filtered rows: every sum stays that of the whole island or region.
- Any change to what the trade routes page does.

## Open questions

- Does a filter apply before the 500-row cut? Answered: yes, on all three pages (the balance has the same limit in
  `RegionBalanceBuilder`). Filtering only the shown rows would report no match for a good that exists, which is the problem
  the issue describes.
- Does the island filter apply to the table of islands? Answered: yes, it shows the chosen islands. The good filter does
  not: an island's figures are sums over all its goods and would be misleading beside a single good.
- Do several values of one field mean all or any? Answered: any. The trade routes page asks for all, because a route has
  many stations and goods; a row here has one good, one island and one status, so "all" would always list nothing.
- Do the documented bounds hold? Answered: the 500-row bound of record 0074 stays. The offered values are new in the view;
  the goods search already keeps one item per distinct good of the tick (`docs/areas/web-goods.md`, *Memory*). N4 has the
  bounds restated and measured.

## Area documents

- `docs/areas/web-filters.md` (new): what the filters of the three pages share: fields, options and their numbers,
  matching, any and all, lifetime, texts, bounds and cost. A new document, because `web-trade-routes.md` and
  `web-pages.md` are close to their word limit.
- `docs/areas/web-balance.md`, `docs/areas/web-efficiency.md`, `docs/areas/web-economics.md`: the fields of the page, their
  place, what they act on, the texts without a match, the changed view and cost; efficiency and economics no longer list filters as not
  offered.
- `docs/areas/web-pages.md`: the sentence on what each page's view keeps.
- `docs/areas/web-ui.md`: the focus-ring exception names the new fields.
