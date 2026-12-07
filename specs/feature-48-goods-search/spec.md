# Spec: Search for a good across all islands

Source: Issue #48
Status: Draft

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
  name a link to the good's result, ordered by shown name (ordinal, letter case ignored), ties by product GUID.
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
  keeps its text and filter. A stored catalog or icon updates names, icons and order.
- S7: A language switch changes every text, name and the order at once, without a read.
- S8: The navigation entry `Goods` / `Waren`, after `Regions` / `Regionen`, leads to `/profiles/{profile}/goods` on a
  profile's address and to `/goods` elsewhere, which shows the profile whose latest tick is newest and follows it like
  `/regions`; a good selected there goes to the shown profile's address. The entry is marked on addresses starting with
  its link.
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
- E8: The search text is trimmed at both ends; a text of white space only counts as an empty field. At most 100
  characters are taken. Characters with a meaning in markup or patterns (`<`, `*`, `%`) match only themselves. Letter
  case is ignored without culture rules: `ß` does not match `ss`, and accents are not folded (`a` does not match `ä`).
- E9: More than 500 goods to list (all goods, or the matches) shows the first 500 in the order of S1, then
  `Showing 500 of <n> goods.` / `500 von <n> Waren angezeigt.`; a search reaches every good.
- E10: A malformed profile or good segment (the good parsed as on the good's page) and an unknown profile show
  `Not found.`; a profile without data, a loading read and a failed read show the texts of *Texts of a page that shows
  no figures*; in these cases the heading and tab title are `Regions` / `Regionen` as on every data page.
- E11: A tick of another profile and a trade-routes notice leave the page unchanged.

## Non-functional requirements

- N1: The page reads only through the page reader (the held state or the one gated read, record 0074); the goods list
  and the selected good's rows are built only for this page, so no other page's view grows. Typing, a language switch
  and a theme switch read nothing. The page reads no trend and no history.
- N2: The page's view holds one item per distinct good of the latest tick (at most 524,288) and the selected good's rows
  (at most 256 islands), no reference to the profile state. The cost of a build and of one search on the largest tick the
  contract allows is measured and stated in the area document, as for the balance.
- N3: The search text is untrusted input: it is compared only, shown only in its field, never logged, never put into the
  address or a link, never rendered as markup. Every name is shown as text. The page needs no login like every data page
  and logs nothing of its own (*Logging* of [`web-pages.md`](../../docs/areas/web-pages.md)).

## Acceptance criteria

- AC1: Replaying the fixture `long-session.jsonl` into the server state with a catalog that names one of its goods in
  English and German, a search for a part of the English name and one for a part of the German name, each in another
  letter case, both list that good; its result lists the same islands, grouped by region, with the production,
  consumption, delta and buildings of the replayed latest tick (S1, S2, S3).
- AC2: A good of the address that no island carries shows E2's text and no table; a search without a match shows E1's
  text; a tick without entries shows E3's text (E1, E2, E3).
- AC3: Each region's `Sum` row equals the sums of its listed islands' first entries and the `Total` row the sums over all
  listed islands, each formed from raw values and rounded once after summing; a value no listed island carries sums to
  `–` (E4, E5, E6).
- AC4: A stored tick of the page's profile updates an open list and an open result without reload, the as-of line shows
  the new tick's time and the field keeps its text; a stored catalog updates names; a tick of another profile and a
  trade-routes notice change nothing (S6, E11).
- AC5: The page, its texts and the navigation entry exist in English and German (`UiTexts`); the entry follows
  `Regions` / `Regionen`, leads to `/profiles/{profile}/goods` on a profile's address and to `/goods` elsewhere, and
  `/goods` shows and follows the profile with the newest latest tick (S7, S8).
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
- `docs/areas/README.md`: the index row of `web-goods.md`.
