# Spec: Goods of each trade route in the trade route tables

Source: Issue #348
Status: Approved by Lead

## Problem

A player who looks at a trade route, on the trade routes page or in the *Trade routes* section of an island page, sees its
name, folder, ships, problems and stations, but not what it carries. The player has to guess from the route's name or try
goods in the `Goods` filter one by one, although the server already holds the goods of every station.

## Scenarios

- S1: Given trade routes with goods, when the player opens the trade routes page, then the table has a last column
  `Goods` / `Waren` after `Stations`, and each route's cell lists every good the route loads or unloads at any station,
  each once, separated by `, `.
- S2: Given the same routes, when the player opens the page of an island a route stops at, then the table of its
  *Trade routes* section has the same column with the same content: all goods of the route, not only those handled at the
  shown island.
- S3: Given a listed good, when the player follows its name on either page, then the good's result in the goods search of
  the same profile opens (`/profiles/{profile}/goods/{good}`), which names the islands that carry it.
- S4: Given an open page, when a new trade-routes message or catalog arrives or the player switches the language, then the
  goods, their names and their order follow without a reload.
- S5: Given a filter on the trade routes page, when it lists a route, then that route's cell still shows all its goods, not
  only the chosen ones.

## Errors and edge cases

- E1: A set that has routes but no good at any station (stored by an earlier release): neither page shows the column, until
  a trade-routes message with goods arrives. The whole set of the profile decides, not the routes listed by a filter or
  stopping at the island.
- E2: A route without goods in a set that has some shows `–`.
- E3: A good the catalog does not name, or any good without a catalog, is shown and linked as `Good <GUID>` /
  `Ware <GUID>`. Two goods of the same shown name are two links.
- E4: The product GUID 0 is no good (record 0131): it is never listed and does not make the column appear.
- E5: A good no island carries in the latest tick is linked all the same; its page says
  `No island carries this good in the latest tick.`, as today. For a profile that has trade routes but no tick yet, the
  good is linked too, and its page says `No data yet.`, as today.
- E6: A name that looks like markup is shown as text.

## Non-functional requirements

- N1: The goods of a cell are ordered by shown name in the page's language (ordinal, letter case ignored), then by
  product GUID, the comparison of the `Goods` filter (`StringComparer.OrdinalIgnoreCase`).
- N2: Every good of a route is shown, without a limit, as every station is. A set holds at most 116,508 goods
  ([contract](../../docs/areas/contract.md), *Bounds*); real routes were recorded with at most 4 stations and 5 goods a
  station. The memory of an open trade routes page and island page is measured again with the sets of *Memory* in
  [web-trade-routes](../../docs/areas/web-trade-routes.md), and the documented values are replaced. Neither island page
  case there fills the column, so a third joins them, *distinct goods*: 1,024 routes that all stop at the shown island
  and together carry 116,508 distinct goods, so the page holds 116,508 goods links.
- N3: A good's link looks and behaves like a station's link in the same table (colour, underline, focus outline), and no
  separator lies inside a link. It follows
  [record 0142](../../docs/decisions/0142-station-links-as-plain-anchors-sharing-one-address-per-island.md): a plain
  anchor per good, and one address text per good that all its links on the open page share. The area document states how
  many addresses an open page keeps.
- N5: A good's link shows at most 256 UTF-16 code units of the name. A longer name is cut and ends in `…`, never inside a
  surrogate pair; the order uses the whole name, and the good's page shows it. A catalog name may hold 65,536 bytes, and
  the column repeats it in every route that carries the good.
- N4: No change to the contract, the database or the configuration, and nothing new is logged.

## Acceptance criteria

- AC1: On the trade routes page the table's last column is `Goods` / `Waren`, and a route's cell lists each good that any
  of its stations loads or unloads exactly once, separated by `, ` (S1).
- AC2: The table on an island page has the same column, and a route's cell there holds all goods of the route, also those
  loaded or unloaded only at other islands (S2).
- AC3: On both pages each good is a link to `/profiles/{profile}/goods/{good}` of the shown profile with the good's shown
  name as its text, cut as N5 says, also when no island carries the good or the profile has no tick; the separators lie outside the
  links, the links are plain anchors in the style of the station links, and all links of a good on a page share one
  address text (S3, E5, N3, N5).
- AC4: The goods of a cell are ordered by shown name in the page's language, ordinal with letter case ignored, then by
  product GUID; a language switch renames and reorders them (S4, N1).
- AC5: An open trade routes page and an open island page show the goods of a new trade-routes message and the names of a
  new catalog without a reload (S4).
- AC6: With a filter set, a listed route's cell holds all its goods (S5).
- AC7: Neither page shows the column when the profile's set has routes but no good other than GUID 0; it appears
  with the next message that has a good. An island page whose own routes have no goods shows the column when another route
  of the set has one (E1, E4).
- AC8: A route without a good other than GUID 0 shows `–` in the column, and GUID 0 is never listed (E2, E4).
- AC9: A good without a catalog name is linked as `Good <GUID>` / `Ware <GUID>`, two goods of one name are two links, and a
  name that looks like markup is rendered as text (E3, E6).
- AC10: A route with 256 stations and more than 500 distinct goods shows every one of them, and
  `docs/areas/web-trade-routes.md` states the retained memory of both pages measured with the column: the trade routes
  page with its three sets, the island page with its two cases and the case *distinct goods* (N2).

## Out of scope

- The direction of a good (loaded or unloaded) and the station it is handled at (*Open questions*).
- The amounts: a separate issue, as #348 says.
- Icons in the cell; a good's page shows its icon.
- A change to the filters, the `Delivered by` column or the order of the routes.
- N4 needs no criterion: it states what the change leaves alone, and the review checks it on the diff.

## Open questions

- Goods per route, or per station with the direction? Answered: per route. The issue leaves it to the spec and asks for
  "the goods of each trade route". In the recorded data every unloaded good is loaded at another station of the same route
  ([protocol](../../docs/protocol.md), *TradeRoutes and ItemOffers*), so a list per station would name nearly every good
  twice and make the stations cell hard to read. For a good in deficit the island page already says which route delivers it
  and from where.
- Which page is "the good's page"? Answered: the good's result in the goods search. The other candidate, the good's charts
  on one island, needs an island, which a good listed per route does not have; the result links to those charts for each
  island. Both pages use the same target.
- What does a route of an earlier release show? Answered: no column (E1), as the `Goods` filter field is absent today; a
  `–` in every row would claim that the routes carry nothing. `Delivered by` is absent for such a set too, but by a rule of
  its own that counts GUID 0 as a good and shows the column for a set without a route
  (`ProfileViewBuilder.HasGoodsToTell`). It stays unchanged, and the new column does not reuse it. On the island page
  `TradeRoutesView.Goods` is built from the stopping routes only, so it cannot decide E1 there: the whole set does.

## Area documents

- `docs/areas/web-trade-routes.md`: the column `Goods` in the table of both pages (content, order, separator, `–`, when it
  is absent), the link of a good under *Links and highlight*, what the views of both pages hold of the goods, how many
  good addresses an open page keeps, and the new values and the case *distinct goods* under *Memory*.
- Besides the area document, `docs/USER_GUIDE.md` in English and German (*Regions and islands* and *Trade routes*,
  *Regionen und Inseln* and *Handelsrouten*): both tables list the goods of the whole route, also on an island page, and a
  good opens its result in the goods search.

## Challenge

- M1 (major), no measured island page case bounds the column: accepted. N2 and AC10 add the case *distinct goods* and keep
  the two existing ones.
- m1, E5 is wrong for a profile without a tick: accepted. E5 and AC3 name that case; the good is linked all the same.
- m2, E1 is not the rule of `Delivered by`: accepted. The third open question states both rules, that `Delivered by` stays
  as it is, and why neither `HasGoodsToTell` nor the island page's `TradeRoutesView.Goods` decides E1.
- m3, the comparison of names was open: accepted. N1 and AC4 say ordinal, letter case ignored.
- m4, record 0142 was not cited: accepted. N3 and AC3 require the plain anchor and the shared address text, and the area
  document states the number of addresses kept.
- m5, the user guide was missing: accepted. *Area documents* names its sections in both languages.

## Amendments

| Criterion | Change | Reason | Step | Decided by |
| --------- | ------ | ------ | ---- | ---------- |
| AC3 | The text of a good's link is cut to 256 UTF-16 code units (N5) | Security's plan review: a name of up to 65,536 bytes repeated in up to 1,024 routes | 3 | Lead |
