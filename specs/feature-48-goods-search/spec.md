# Spec: Search for a good across all islands

Source: Issue #48
Status: Approved by Lead

## Problem

A player who wants to know where a good is made or used has to open the goods table of every island of every region;
the goods balance shows one region and only goods in deficit or surplus. Nothing answers "which islands produce or
consume this good, and how much" in one place.

## Scenarios

Texts in `code` are English / German. The page is one of the data pages: frame, banner, as-of line, number formats,
names and their fallbacks, ordering of regions and islands and the texts of a page without figures are those of
[`web-pages.md`](../../docs/areas/web-pages.md) unless stated here.

- S1: Given a profile with a latest tick, when the user opens `Goods` / `Waren` in the navigation, then the page
  `/profiles/{profile}/goods` shows the heading `Goods` / `Waren` (tab title `Censio – Goods` / `Censio – Waren`), the
  profile's shown name, the banner and the as-of line, an empty search field `Search goods` / `Waren suchen`, and the
  list of every good the latest tick carries on any island: per good its icon and shown name as on the goods table, the
  name a link to the good's result, ordered by shown name (ordinal, letter case ignored), ties by product GUID. The `h1`
  and tab title stay `Goods` / `Waren` on every address of the page while it shows figures, with a result, E2's text or
  S5's list included (the good's name is the result's own heading below it); the page has no `Delete history` button.
- S2: Given the page, when the user types into the field, then without a button and without a reload the list shows
  only the goods whose English or whose German name contains the typed text, letter case ignored. Typing reads nothing
  from the database.
- S3: Given the list, when the user selects a good, then the address becomes `/profiles/{profile}/goods/{good}` (the
  product GUID), the field is empty, and in place of the list the result shows: a heading with the good's icon and shown
  name, then for each region with an island that carries the good in the latest tick (regions ordered and named as on
  the region overview) the region's name as a link to its island list and a table with the columns `Island`,
  `Production`, `Consumption`, `Delta`, `Buildings` (`Insel`, `Produktion`, `Verbrauch`, `Delta`, `Gebäude`) and an
  unlabelled last column; one row per island that carries the good (islands ordered and named as on the island list),
  the figures formatted and the delta coloured as on the goods table; a last row `Sum` / `Summe` with the region's sums.
  After the regions one table row `Total` / `Gesamt` with the sums over all listed islands, in the same columns.
- S4: In a result row the island's name links to the island's goods table and the last cell's link `Charts` /
  `Diagramme` to the good's page of that good on that island ([`web-charts.md`](../../docs/areas/web-charts.md)).
- S5: Given a shown result, typing into the field shows the matching list in place of the result; emptying the field
  shows the result again.
- S6: A stored tick of the page's profile updates the list, the result and the as-of line without a reload; the field
  keeps its text and filter. A stored catalog or icon updates names, icons and order; a hello that renames the profile
  updates its shown name.
- S7: A language switch changes every text, name and the order at once, without a read.
- S8: The navigation entry `Goods` / `Waren`, between `Regions` / `Regionen` and `Trade routes` / `Handelsrouten`, leads
  to `/profiles/{profile}/goods` on a profile's address and to `/goods` elsewhere, which shows the profile whose latest
  tick is newest and follows it like `/regions`: a tick that makes another profile the newest switches the page to that
  profile, and the field keeps its text. A good selected there goes to the shown profile's address. The entry is marked
  on addresses starting with its link.
- S9: Given the address of a result, a reload or a copied address shows the same profile and good, with an empty field.

## Errors and edge cases

- E1: A search text no good matches shows `No good matches the search.` / `Keine Ware passt zur Suche.` instead of the
  list.
- E2: A well-formed good of the address that no island carries in the latest tick (a stale link, a good the new tick
  dropped) keeps the result heading and shows `No island carries this good in the latest tick.` / `Keine Insel führt
  diese Ware im letzten Tick.` instead of the tables, not `Not found.` (as on the good's page).
- E3: A latest tick without entries shows `No goods in the latest tick.` / `Keine Waren im letzten Tick.` instead of the
  list (E2's text for a good of the address).
- E4: An island that carries the good twice is listed and summed with its first entry only (its goods table still shows
  both rows), as the goods balance counts it.
- E5: A value an island's entry does not carry shows `–` in its cell. A sum is that of the islands that carry the
  value, and `–` when none does. The buildings are counted whole and summed in 64 bits.
- E6: Sums are raw values widened to `double`, rounded once after summing ([`web-balance.md`](../../docs/areas/web-balance.md),
  *What is listed*); the total sums the raw values of all listed islands, not the rounded region sums. Three islands at
  `-0.004` each show `0.00` and sum to `-0.01`, coloured as negative.
- E7: The names searched are the two the page would show, one per language, fallbacks included: a good the catalog
  does not name (`Good 1234` / `Ware 1234`, no icon) is found by `good 12` and by `ware 12`.
- E8: The search text is trimmed at both ends; a text of white space only counts as an empty field. The field
  accepts at most 100 characters (`maxlength`), and the server, not trusting the field, keeps at most the first 100 UTF-16
  code units of the trimmed text, one fewer where the cut would split a surrogate pair. Characters with a meaning in markup or patterns (`<`, `*`, `%`) match only themselves. Letter
  case is ignored without culture rules: `ß` does not match `ss`, and accents are not folded (`a` does not match `ä`).
- E9: More than 500 goods to list (all goods, or the matches) shows the first 500 in the order of S1, then
  `Showing 500 of <n> goods.` / `500 von <n> Waren angezeigt.`; a search reaches every good.
- E10: A malformed profile or good segment (the good parsed as on the good's page) and an unknown profile show
  `Not found.`; a profile without data, a loading read and a failed read show the texts of *Texts of a page that shows
  no figures*; in these cases the heading and tab title are `Regions` / `Regionen` as on every data page.
- E11: On `/profiles/{profile}/goods[/{good}]` a tick of another profile leaves the page unchanged; a trade-routes
  notice leaves every address of the page unchanged.

## Non-functional requirements

- N1: The page reads only through the page reader (the held state or the one gated read, record 0074); the goods list
  and the selected good's rows are built only for this page, so no other page's view grows. Typing, a language switch
  and a theme switch read nothing. The page reads no trend and no history.
- N2: The page's view holds one item per distinct good of the latest tick (at most 524,288, two shown names each) and
  the selected good's rows (at most 256 islands), no reference to the profile state, for as long as the tab is open; it is
  rebuilt on each stored tick for each open page. On the largest tick the contract allows the time and allocation of a
  build, the memory the view keeps and the time of one search are measured and stated in the area document, with the
  accepted risk as `web-balance.md` states it: anyone who reaches the port can make each open tab hold and rebuild it;
  restricting who reaches the port is the remedy.
- N3: The search text is untrusted input: it is compared only, shown only in its field, never logged, never put into the
  address or a link, never rendered as markup. Every name is shown as text. The page needs no login like every data page
  and logs nothing of its own (*Logging* of [`web-pages.md`](../../docs/areas/web-pages.md)).

## Acceptance criteria

- AC1: The fixture `long-session.jsonl` replayed up to its last tick with data (its final tick has none), with a test
  catalog naming one good that islands of at least two of its regions carry in that tick, in English and German so that
  neither searched part is contained in the other language's name: a search for a part of the English name and one for
  a part of the German name, each in another letter case, both list that good and no good whose names lack the text; its
  result lists exactly the islands carrying the good in that tick, grouped by their regions, with that tick's production,
  consumption, delta and buildings (S1, S2, S3).
- AC2: A good of the address that no island carries shows E2's text and no table; a search without a match shows E1's
  text; a tick without entries shows E3's text (E1, E2, E3).
- AC3: Each region's `Sum` row equals the sums of its listed islands' first entries and the `Total` row the sums over all
  listed islands, each formed from raw values and rounded once after summing; a value no listed island carries sums to
  `–` (E4, E5, E6).
- AC4: A stored tick of the page's profile updates an open list and an open result without reload, the as-of line shows
  the new tick's time and the field keeps its text; a stored catalog updates names and a renaming hello the profile's
  name; on `/profiles/{profile}/goods[/{good}]` a tick of another profile changes nothing, and a trade-routes notice
  changes no address of the page (S6, E11).
- AC5: The page, its texts and the navigation entry exist in English and German (`UiTexts`); the entry stands between
  `Regions` and `Trade routes`, leads to `/profiles/{profile}/goods` on a profile's address and to `/goods` elsewhere;
  `/goods` shows the profile with the newest latest tick and switches when a tick makes another the newest, keeping the
  field's text; the `h1` is `Goods` / `Waren` on every address of the page that shows figures (S1, S7, S8).
- AC6: The search follows E7 and every rule of E8, and E9's cap shows 500 goods and the line (S2, E7, E8, E9).
- AC7: The two routes parse their segments as *Addresses* of `web-pages.md` says; E10's cases show their texts with
  the heading `Regions` / `Regionen`; a result row's links lead to the island's goods table and to the good's page of
  that island, the region name to its island list; the address of a result shows the same good after a reload (S4, S5, S9,
  E10).
- AC8: Typing into the field causes no read of the page reader; the page and its builder log nothing, and the search
  text appears in no log line, address or link (N1, N3).

## Out of scope

- The goods balance of a region (exists), history, trends or charts beyond the `Charts` link, productivity, sorting by
  column, goods the latest tick does not carry (catalog goods without an entry are not listed), fuzzy matching, folding
  of accents or `ß`, keeping the search text in the address.
- N2's measurement is a plan step, not a criterion. No new setting, no change to the contract or the database.

## Open questions

- Regions, ticks, rounding? Answered: all regions of the profile; the latest tick only; as the goods balance sums them
  (Product Manager).
- The route? Answered: `/profiles/{profile}/goods` as proposed, the selected good in `/profiles/{profile}/goods/{good}`
  so a reload keeps it, as record 0077 keeps the profile (Lead, on the Product Manager's leave).
- The entry's target without a profile in the address? Answered: `/goods`, following the newest profile as `/regions`
  does (Lead, from `web-ui.md`, *Frame*).
- Which goods are searched? Answered: those the latest tick carries, the issue's empty-field list narrowed by the text
  (Lead, from the issue's scope).

## Area documents

- `docs/areas/web-goods.md` (new; `web-pages.md` has 4,212 words, near `AREA_MAX_WORDS`): route, layout, matching
  rules, the list and its cap, the result's tables and sums, texts, live updates, reads, memory and cost, logging.
- `docs/areas/web-pages.md`: the route table (eleven routes), the tab-title list,
  *Reads and memory* (which pages keep rows), *Not here*, and the "later features" line without #48.
- `docs/areas/web-ui.md`: the navigation's entries and their order, the *Texts* row of the new entry and the pointer
  to `web-goods.md` for the page's texts.
- `docs/areas/web-balance.md`: *Not here* points to `web-goods.md` for goods across regions.
- `docs/areas/README.md`: the index row of `web-goods.md`.
- `README.md` (the page lists at lines 22 and 255, English and German) and `docs/USER_GUIDE.md` (*Web interface* /
  *Weboberfläche*: the navigation line and a `Goods` paragraph, English then German), as the issue's *Documentation* asks.

## Challenge

- 1 (major, AC1 cannot pass on the replayed latest tick): accepted. The fixture's final tick has no data; AC1 now replays
  up to the last tick with data, requires a good carried in at least two of its regions and the exact set of islands.
- 2 (AC1 passes without filtering): accepted. AC1 requires that no good whose names lack the text is listed, and name
  parts not contained in the other language's name.
- 3 (README and user guide missing): accepted; both are listed under *Area documents*, English and German.
- 4 (S8 against E11 on `/goods`): accepted. E11 and AC4 are limited to the profile addresses; S8 and AC5 state that
  `/goods` switches to a newly newest profile and the field keeps its text.
- 5 (`h1`, tab title, `Delete history`): accepted. S1 states `Goods` / `Waren` as `h1` on every address of the page that
  shows figures, the good's name as the result's own heading, and no `Delete history` button.
- 6 (renaming hello, entry order): accepted; S6 and AC4 add the hello, S8 and AC5 place the entry between `Regions` and
  `Trade routes`.
- 7 (memory not measured, 100-character limit): accepted. N2 measures the kept memory and the allocation too and states
  the accepted risk as `web-balance.md` does; E8 has the field's `maxlength` and a server-side cut after trimming that
  never splits a surrogate pair.
