# Spec: Show on the island page where trade routes deliver its goods to

Source: Issue #350
Status: Approved by Lead

## Problem

The goods table of the island page names, for a good in deficit, the routes that bring it (`Delivered by`). Nothing
there says that a good is taken away, or where to. An island that produces only for a route (barley: production 6.45,
consumption 0.00) looks as if it had an unused surplus; the player has to compare the routes below the table by hand.

## Scenarios

In all of them the profile has trade routes and the user opens an island's page. "Loads here" means that the route
loads the good at a station on the shown island.

- S1: Given a route that loads barley here and unloads it on another island, when the user reads the row of barley, then
  the last column `Delivered to` / `Geliefert an` shows the route's name as a link to the route on the trade routes page,
  then `to` / `nach` and the other island as a link to its page.
- S2: Given a good in deficit, balanced or in surplus that a route loads here, when the user reads its row, then
  `Delivered to` names the route in each case; for the good in deficit `Delivered by` is filled as before.
- S3: Given a good no route loads here, when the user reads its row, then its `Delivered to` cell is empty, with no text
  and no warning colour, also for a good in surplus or with a route that only unloads it here.
- S4: Given an open island page, when a new trade-routes message arrives or the user switches the language, then the
  column follows without a reload; when a new tick makes known an island that unloads the good, its name becomes a link.

## Errors and edge cases

- E1: More than three routes load the good here: the first three in the order of the trade routes page, each on a line of
  its own, then `and <n> more` / `und <n> weitere`.
- E2: A route unloads the good on several islands: each island once, in station order, separated by `, `; the shown
  island is never among them. A route that loads the good at several stations here is named once.
- E3: A route loads the good here and no other island of the route unloads it: the route's name alone, without `to` / `nach`.
- E4: A route without a name is `Unnamed route` / `Unbenannte Route`; an island is named as on the trade routes page, and
  one the server does not know is plain text.
- E5: The set has routes but not one good at any station (stored by an earlier release), or the profile has no trade
  routes: the column is absent, as `Delivered by` is. A set without a route shows both columns, `Delivered to` empty.
- E6: A route or island name contains markup: it is shown as text.
- E7: A good loaded here has no row in the goods table (the latest tick lacks it, or it is past the 500 shown rows): no
  row is added; the section `Trade routes` below still lists the route.
- E8: The tick lists a good more than once for the island, so it has several rows: `Delivered to` is filled in the first of
  them only and empty in the others, as the trend is. `Delivered by` stays as it is.

## Non-functional requirements

- N1: The view stays within today's bound: the routes named in both columns and the islands named with them come together
  to at most the goods the set loads and unloads (116,508), because each stands for a different entry of the set. Stops
  and names are shared, not copied. The shown `Delivered to` cells stay within the same number, because a good shows its
  routes once (E8). For the shown `Delivered by` cells it does not hold today, and this feature does not change that.
- N2: The memory of an open island page is measured with a set at the contract's bounds that fills `Delivered to`, and the
  area document states the case and its figures.
- N3: No change of the contract, the stored data or the configuration, and no additional read of the database.

## Acceptance criteria

- AC1: Whenever the goods table has the column `Delivered by` / `Geliefert von`, a column `Delivered to` /
  `Geliefert an` follows it as the last one; otherwise both are absent (S1, E5).
- AC2: The cell of a good covers every route that loads it here (named up to the limit of AC5), whether the good is in
  deficit, balanced or in surplus; `Delivered by` keeps its content for every good (S2).
- AC3: A route's line is its name, linked to the route on the trade routes page, then `to` / `nach` and each other island
  of the route that unloads the good, once, in station order, separated by `, `; the shown island is never named and a
  route appears once per good (S1, E2).
- AC4: The cell of a good no route loads here is empty, without `No route` / `Keine Route` (S3).
- AC5: After three routes, in the order of the trade routes page, the line `and <n> more` / `und <n> weitere` follows (E1).
- AC6: A route with no other island that unloads the good shows its name alone (E3).
- AC7: An island the server knows links to its page, an unknown one is plain text, a route without a name shows
  `Unnamed route` / `Unbenannte Route`, and names with markup are shown as text (S1, E4, E6).
- AC8: The column follows a new trade-routes message and a language switch without a reload, and an unloading island that
  a new tick makes known becomes a link without a reload (S4).
- AC9: The goods table keeps its rows: a good loaded here without a row gets none, and a good with several rows shows its
  routes in `Delivered to` in the first of them only (E7, E8).
- AC10: The view refers to the stops of the listed routes instead of copying them or their names, and the routes and
  islands of both columns together stay within the goods of the set (N1).
- AC11: [`web-trade-routes.md`](../../docs/areas/web-trade-routes.md) states the bound of N1, for which cells it
  holds, and, beside the existing
  cases, the island page's memory in at least one case at the contract's bounds in which routes load goods at the shown
  island and other islands unload them, so that `Delivered to` is filled (N2).

## Out of scope

- Amounts per route (#349), and any statement whether a route takes the whole surplus.
- A marker or warning for a surplus without a route.
- The other pages: island list, trade routes page, goods search and the good's page.
- Changing `Delivered by`: its restriction to goods in deficit, and that it repeats its routes in every row of a good the tick
  lists more than once (an issue of its own).
- N3: a constraint on the solution, checked in the review of the diff.

## Open questions

- One column for both directions, or a second one? Answered: a second one (Lead). A good can be brought and taken away on
  the same island, `Delivered by` says `No route` for an uncovered deficit while an empty `Delivered to` is no finding, and
  a shared cell would need a direction on each line. The cost is a wider table.
- Which German word stands before the islands? Answered: `nach` (Lead), the usual preposition for an island as a
  destination; the heading stays `Geliefert an`, as the issue gives it.
- Do island names link (#347)? Answered: yes, `Delivered by` already links them (record
  [0142](../../docs/decisions/0142-station-links-as-plain-anchors-sharing-one-address-per-island.md)).
- Is the data there? Answered: yes, the server holds the loaded and unloaded goods of each station (record
  [0135](../../docs/decisions/0135-contract-version-4-adds-the-goods-of-a-trade-route-station.md)).

## Area documents

- [`web-trade-routes.md`](../../docs/areas/web-trade-routes.md): *Stops and deliveries* defines when a route takes a good
  away; *Island list and island page* describes the column; *Links and highlight*, *Live updates*, *Limits and errors* and
  *Memory* include it.
- [`web-pages.md`](../../docs/areas/web-pages.md): the sentence on the goods table's trade route column names both.

## Challenge

No major objection, four minor ones; the claims of the spec were checked and confirmed.

1. The memory measurement could pass with an empty `Delivered to`: accepted. N2 and AC11 ask for a case at the bounds
   that fills the column.
2. AC2 ("names every route") contradicts AC5: accepted. AC2 covers every route, named up to the limit of AC5.
3. A new tick is missing from the live updates: accepted. S4 and AC8 cover an unloading island that a tick makes known.
4. The user guide is not mentioned: accepted. The plan changes both language parts of `docs/USER_GUIDE.md`, and the
   sentence of `README.md` that names the delivering routes.
