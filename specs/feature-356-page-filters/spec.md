# Spec: Filters on the goods balance, efficiency and economics pages

Source: Issue #356
Status: Approved by Lead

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
  The filter fields stay, and on the other two also the line above the tables and the table of islands as S4 leaves it: a
  good that the chosen island lacks still shows that island with its figures.
- E2: More than 500 rows match: the existing line `Showing 500 of <n> goods.` or `Showing 500 of <n> rows.` counts the
  matching rows as `<n>`.
- E3: A new tick lacks a chosen good or island, or the balance no longer lists a chosen good because it is even
  everywhere: the value stays chosen under its last name, matches nothing and applies again once the page has rows of it.
  When no chosen island has entries, the table of islands is left out.
- E4: The page shows a text instead of its tables (no values in the latest tick, no deficits or surpluses, loading, no
  data): the filter fields are absent. The chosen values are kept and apply again when the tables return on the same
  address, as after a loaded savegame whose first tick has no values.
- E5: Two values of a field have equal names, unnamed islands included: both carry the key that the trade routes filters
  append, so they can be told apart.
- E6: A filter change is not answered at once, or the player changes a filter again meanwhile: the chosen values show the
  new choice, while the tables, the `Showing 500 of <n> …` line, the text of E1 and the status message of N3 all still
  belong to one earlier choice. They change together when an answer arrives, and end on the last choice.
- E7: The player opens the page of another region or profile: every filter and typed text is cleared.
- E8: The data cannot be read when a filter changes: the page shows `The data cannot be read right now. Reload the page to
  try again.` / `Die Daten können gerade nicht gelesen werden. Laden Sie die Seite neu, um es erneut zu versuchen.`
  The reloaded page is unfiltered (N5).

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
  that it keeps the values its fields offer, also while no filter is set: at most one per distinct good (524,288 at the
  contract's bound) and per island of the region (256), and the chosen ones.
- N5: Filters and typed texts are not written to the address, a cookie, a log or the database. A reload shows the
  unfiltered page. There is no new setting, stored data or contract change.
- N6: Names and typed text are untrusted and shown as text, never as markup.
- N7: A filter change costs one read of the page, like a page load. For a profile the server holds, that is one build of
  the region's page without a database read. For any other profile it is also one read of the profile from the database,
  behind the one gate of the server, so it can wait for other pages' reads and delay them. Typing reads nothing.
- N8: New accepted risks of these three pages, all reached only by a tick near the contract's bound: a load and each live
  update cost more than today, because every offered good is named, counted and ordered; each open tab keeps the offered
  values; each typed text searches all of them. The numbers of tabs, filter changes and searches are not limited;
  restricting who reaches the port is the remedy (`SECURITY.md`), as for the goods search.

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
- AC9: A chosen value that the new tick lacks, or a chosen good that the balance no longer lists, stays chosen and applies
  again once the page has rows of it, also after a tick without values for the region; without any chosen island in the
  tick the table of islands is absent (E3, E4).
- AC10: Without a matching row the page shows the text of E1 in place of the table of goods and keeps its filter fields and,
  on efficiency and economics, the line above the tables and the rows of the chosen islands in the table of islands; a page
  that shows a text instead of its tables has no filter fields (E1, E4).
- AC11: Options with equal names carry their key, and goods are found by their English and their German name (E5, N1).
- AC12: While a filter change waits for its answer, the tables, the cut line, the text of E1 and the status message all show
  the result of the same earlier choice; after the answers they all show that of the last choice (E6).
- AC13: Opening the page of another region or profile clears every filter; choosing a filter leaves the address unchanged
  (E7, N5).
- AC14: The status message for assistive technology gives the texts of N3 in both languages and is empty without a filter
  (N3).
- AC15: With a filter set, the page's view holds at most 500 rows and at most one option per distinct good and island of
  the region, and a name with markup shows as text in a field and in a chosen value (N4, N6).
- AC16: The area documents state the filters, the bounds of N4, the read of N7 and the risks of N8 with three figures
  measured at the contract's bound for each page: the build of an unfiltered load with its offered values, the memory an
  open tab keeps, and one search of a typed text (N4, N7, N8); checked by review against the measurement.
- AC17: A filter change whose read fails shows the text of E8 in place of tables and fields (E8).
- AC18: A filter change causes at most one read of the profile, without the database for a held one; typing causes none
  (N7).

## Out of scope

- A filter by island on the goods balance.
- Filters on the workforce page, the island list and the island detail.
- Sorting by column, and filters that can be shared by address or survive a reload.
- Sums over the filtered rows: every sum stays that of the whole island or region.
- Any change to what the trade routes page does.

## Open questions

- Does a filter apply before the 500-row cut? Answered: yes, on all three pages (the balance has the same limit in
  `RegionBalanceBuilder`). Filtering only the shown rows would miss a good that exists.
- Does the island filter apply to the table of islands? Answered: yes, it shows the chosen islands. The good filter does
  not: an island's figures are sums over all its goods and would be misleading beside a single good.
- Do several values of one field mean all or any? Answered: any. The trade routes page asks for all, because a route has
  many stations and goods; a row here has one good, one island and one status, so "all" would always list nothing.
- Do the documented bounds hold? Answered: the 500-row bound of record 0074 stays, the rest changes. The offered values are
  new memory per tab, the load costs more, and a search of the offered values is new. The goods search accepts such costs
  for its own page only (`docs/areas/web-goods.md`, *Memory*), so they are new accepted risks here (N8), measured by AC16.
- Record 0139 rejected filtering by a read for the trade routes page; why accept it here? Answered: that page already holds
  all its routes, so a read would only add waiting. These pages may hold 500 rows of up to 524,288 (record 0074), so
  filtering without a read would miss rows (S6). The workforce page reads per selection for the same reason (record 0126),
  and the profile being played is normally held, so the wait of N7 is the exception.
- Are the offered values prepared only once a field is used? Answered: no. The first use would need a read of its own
  before the list could open, and a used field would still cost the full amount on every tick. At the 2,048 goods of the goods search's smaller measured case, the kept values are 0.3 MiB.

## Area documents

- `docs/areas/web-filters.md` (new): what the filters of the three pages share: fields, options, matching,
  lifetime, texts, bounds and cost. It is new because `web-trade-routes.md` and
  `web-pages.md` are close to their word limit.
- `docs/areas/web-balance.md`, `docs/areas/web-efficiency.md`, `docs/areas/web-economics.md`: the fields of the page, their
  place, what they act on, the texts without a match, the changed view and cost; efficiency and economics no
  longer list filters as not offered.
- `docs/areas/web-pages.md`: the sentence on what each page's view keeps.
- `docs/areas/web-ui.md`: the focus-ring exception names the new fields.
- `docs/areas/web-goods.md`: *Memory* no longer says that only the goods search keeps the goods.

Beside the area documents, `docs/USER_GUIDE.md` describes the filters of the three pages in its English and its German
part, and says that several values of one field list the rows of any of them, unlike on the trade routes page.

## Challenge

- M1 (cost for a profile that is not held): accepted. N7 states the gated database read, E8 and AC17 the failed read, AC18
  the number of reads; *Open questions* says why the reason of record 0139 does not decide it here. E4 no longer promises
  that filters survive a failed read.
- M2 (memory, load and search cost): accepted. N4 and N8 name the costs as new accepted risks of these pages, and AC16 asks
  for the three figures. Preparing the values only when a field is used is rejected, with the reason in *Open questions*.
- m1 (rows of an earlier choice): accepted. E6 and AC12 now say which parts belong together and change together.
- m2 (table of islands without a match): accepted. E1 and AC10 keep it as S4 leaves it.
- m3 (a good the balance no longer lists): accepted. E3 and AC9 cover it.
- m4 (`web-goods.md`): accepted, added to *Area documents*.
- m5 (user guide): accepted, both language parts named under *Area documents* with the any/all difference.
