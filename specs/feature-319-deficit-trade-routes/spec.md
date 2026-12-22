# Spec: Link goods in deficit with the trade routes on the region and island views

Source: Issue #319
Status: Approved by Lead

## Problem

A player sees on a region's island list and on an island's page how many goods are in deficit, but not why. Most often the
good is not made on that island and a trade route is meant to bring it. Censio shows the routes on a page of their own,
without the goods they carry and without a connection to the deficits, so the player compares two pages by hand and cannot
tell a good that a route delivers from one that nothing delivers.

## Scenarios

"Route" is a route of the profile's latest trade-routes message. A route **stops at** an island when one of its stations is
that island, in whatever region the route's other stations lie. A route **delivers** a good to an island when it unloads the
good at a station on that island. "In deficit" is the existing rule: the delta, rounded to two decimals, is below 0.

- S1: Given a region whose islands have trade routes, when the player opens its island list, then a last column
  `Trade routes` / `Handelsrouten` shows per island the number of routes that stop at it (a route with two stations there
  counts once). A number above 0 links to the island's page at its list of routes (S3); `0` is plain text.
- S2: Given an island with goods in deficit, when the player opens its page, then the goods table has a last column
  `Delivered by` / `Geliefert von`. A good in deficit names there each route that delivers it and the islands where that
  route loads it: `Barley - Copper from Sepat` / `Barley - Copper von Sepat`, several islands separated by `, ` in
  station order, each once. A good in deficit that no route delivers shows `No route` / `Keine Route` in the text colour.
  The cell of every other good is empty.
- S3: Given an island where routes stop, when the player opens its page, then below the goods table a section
  `Trade routes` / `Handelsrouten` lists these routes with the columns, order, texts and problem colours of the trade routes
  page, so each route shows its folder, its problems and all its stations.
- S4: Given a route name in the column of S2 or the list of S3, when the player follows it as a link, then the trade routes
  page of the same profile opens with that route's row in view and highlighted. The page moves there once, when the routes
  first show; later updates keep the highlight and do not scroll. The link of S1 moves
  to the section the same way, once.
- S5: Given an open island list or island page, when a new trade-routes message or a new tick arrives, then the numbers,
  the column and the list follow without a reload.
- S6: Given a player who updates server and Companion to this release while the Companion still holds unsent messages of
  the release before, when the two connect, then the waiting ticks reach the history of the profile that new messages of
  that profile would reach, and live sending goes on.

## Errors and edge cases

- E1: The profile has no trade routes (protocol 2, or none received yet): neither the two columns nor the section appear,
  and no text or error replaces them.
- E2: The latest message holds no route, or none stops at the island: the island list shows `0`; the section shows
  `No trade route stops at this island.` / `Keine Handelsroute hält auf dieser Insel.`; every good in deficit shows `No route`.
- E3: No stored route carries a good, as in a set of the release before: S1 and S3 work, the column `Delivered by` is absent
  (never `No route`, which would be a false claim) until the next trade-routes message, about two minutes with a running game.
- E4: A station's island is unknown to the profile: it is named by the fallback of the trade routes page
  (`Island <GUID>/<id>/<area>` / `Insel …`). A route without a name is `Unnamed route` / `Unbenannte Route`.
- E5: More than three routes deliver one good: the cell names the first three in the order of the trade routes page, then
  `and <n> more` / `und <n> weitere`; the section below lists every route.
- E6: A route only takes a good in deficit away from the island: it does not count as delivering it.
- E7: The route of a followed link is not in the latest routes any more: the trade routes page shows as usual, without a
  highlight or an error. When several routes share the ID, all are highlighted and the first is in view.
- E8: The latest tick has no values for the island: the existing text stands instead of the goods table, and the section of
  S3 still lists the routes.
- E9: A route, folder or island name that looks like markup appears as text.
- E10: The game repeats a good within one station (one entry per ship slot): the route and each island are named once.
- E11: No other island of the route loads the good it delivers: the cell names the route alone, without `from` / `von`. The
  shown island is never named as its own source.

## Non-functional requirements

- N1: Compatibility: the contract version rises from 3, which is released, to 4, read exactly as today. A Companion and a
  server of which only one is updated refuse each other with the documented texts, both versions named.
- N2: Privacy: of a station's goods only the product and the direction (loaded or unloaded) reach the server. Amounts,
  station flags and owners still never do. The goods are deleted and merged with the profile's routes and, like them, have
  no history.
- N3: Limits: every trade-routes frame the pipe reader accepts still crosses the contract and is stored; the count of goods
  per station and per message has a bound derived from the pipe's caps, and a message above it is refused whole.
- N4: Memory and reads: the island list keeps only a number per island, the island page only the routes that stop at its
  island; a trade-routes message causes no read of trends or charts. The memory of a held set, of the message's store call
  and of both pages is measured at the bounds and documented.
- N5: An existing database keeps its data, the stored routes included, when the new server starts.
- N6: Both languages, both themes, text contrast at least 4.5:1, the highlight of S4 included. No external request, web
  font, new package, new setting or new page route.

## Acceptance criteria

- AC1: The island list shows per island the number of distinct routes that stop at it, as its last column, linked as S1 says
  above 0 and plain at 0 (S1, E2).
- AC2: The island page lists exactly the routes that stop at the island, routes from other regions included, with the
  columns, order, texts and colours of the trade routes page, or the text of E2; also when the tick has no values for the
  island (S3, E2, E4, E8).
- AC3: For each good in deficit the island page names the routes that deliver it, in the page's order, with the islands
  that load it, as S2 and E5 lay out; a route that only loads the good there is not named, and repeated goods name a route and
  an island once; without another loading island the route stands alone (S2, E4, E5, E6, E10, E11).
- AC4: A good in deficit that no route delivers shows `No route` / `Keine Route` without an error or warning colour; a good
  not in deficit has an empty cell (S2, E2).
- AC5: Without trade routes neither column nor section is shown; with stored routes that carry no goods only the column
  `Delivered by` is missing (E1, E3).
- AC6: A route name in the column and in the section links to the trade routes page of the shown profile, whose address
  carries nothing of the route but its ID; the page highlights the row or rows of that ID, brings the first into view, and
  shows as usual for an ID it does not hold. This move and the one of S1 happen once per opened address, never on an update
  (S1, S4, E7).
- AC7: An open island list and island page show a new trade-routes message of their profile without a reload and without
  reading trends or charts; the other pages still ignore that message (S5, N4).
- AC8: The figures, counts, order and colours of all existing pages, and the texts and columns of the trade routes page, are
  unchanged.
- AC9: A trade-routes message of contract version 4 carries per station its goods as product and direction, and
  nothing N2 excludes; a missing, extra or wrong property or a count above the bounds refuses the whole message; the largest frame the pipe
  reader accepts is converted, read and stored (N2, N3).
- AC10: A Companion of version 3 and a server of version 4, and the other way round, refuse each other at the hello with
  both versions named (N1).
- AC11: The goods survive a server restart, are replaced with their set, and are deleted and merged with the profile; a
  database of the release before opens with its routes kept, read as carrying no goods (N2, N5).
- AC12: Ticks and session events that a Companion of contract version 3 left in its buffer are delivered in order by the
  updated Companion and stored once each, under the same profile rules as messages of version 4: one of a deleted profile is
  dropped and counted, one of a merged profile is sent under the identity the merge gives, one of another profile is sent
  after the switch to it. A trade-routes message left there is not sent: it is dropped and counted like any dropped message
  (the `Buffer:` line and `Live messages dropped: <n>`). Nothing in the buffer blocks later messages (S6).
- AC13: `docs/protocol.md` states the direction flag as *confirmed* with the counts below, which a test over the fixture
  reproduces, and the amount as *assumed* (N2).
- AC14: Every new text exists in English and German, names are rendered as text, and the new texts and the highlighted row
  reach 4.5:1 in both themes (E9, N6).
- AC15: The memory figures of N4, measured at the bounds, are in the area documents (N4).
- AC16: `docs/USER_GUIDE.md` and `README.md`, English and German, name contract version 4 wherever they named 3, say under
  *What is sent* that the goods of the trade routes are sent, and describe the new columns, section and link (N1, N2).

## Out of scope

- The region overview, goods balance, goods search and good's page: a sum of routes over islands counts a route several
  times, and the issue asks for the island's view.
- Amounts, transport rates and any claim that a route delivers enough; a warning or a changed deficit figure.
- A problem mark on the number of routes in the island list (the issue's step 1): a coloured number would read as a count of
  problems; the section one click away shows each route's problems.
- A link from the island list to each single route (the issue's AC1): the cell holds a number, not names. It leads to the
  island's section, whose route names link to the trade routes page.
- What an island's routes take away, as a column of its own.
- Filters on the trade routes page, the goods filter included (#320, which can use the goods this feature brings).
- A history of routes or goods, and an as-of time of the routes on the two pages (the trade routes page shows it).
- Going back to an older Companion with messages of the new version in its buffer.

## Open questions

- Does the feature cover both steps of the issue? Answered: yes. The island level alone does not connect a good with a
  route, the direction is confirmed (next answer), and the filter of #320 in the same milestone needs the same goods.
- What does a station's good mean? Answered: from the anonymised `protocol-3-trade-routes.jsonl`, last trade-routes frame against each
  island's latest entries. Of the 76 distinct pairs of island and good that a route unloads, 70 have a negative delta there
  (2 positive, 2 zero, 2 without an entry). Of the 69 it loads, 55 are positive, 10 zero, 3 negative, 1 without an entry.
  Every unloaded good is loaded at another station of the same route. So the flag "loading" means taken aboard at the
  station: *confirmed*. What the amount means stays *assumed*; it is not used.
- An additive field or a new contract version? Answered: a new version. Records 0058 and 0096 raise it for every change of
  what a message holds, and version 3 shipped in v0.5.0 to v1.1.1.
- How are the goods stored? Answered: with the profile's latest set only, as record 0097 keeps the stations; the form is
  the plan's.
- Mark a deficit good that no route delivers? The issue says both yes (step 2) and no (AC4). Answered: yes, the plain text
  `No route`, the case the player looks for; it is 95 of 165 deficits in the fixture, so it takes no warning colour.
- Where does the link appear? Answered: island list and island page, see *Out of scope* for the others.
- Must the anonymiser or the fixtures change? Answered: no. The anonymiser keeps product GUIDs and the loading flag
  (`docs/areas/pipe-recording.md`, *What is kept*).
- What happens to messages the Companion buffered before the update? Answered: from the code, this is the first contract
  change since the buffer exists (v0.5.0). The server closes the connection on a message of another version without an
  acknowledgement, so the oldest would be resent and block live sending until its age limit. Hence S6 and AC12.

## Area documents

- `docs/areas/web-trade-routes.md`: when a route stops at an island and delivers a good, the two columns, the section, the
  link with its highlight, the texts and the memory of the views.
- `docs/areas/web-pages.md`: pointers to it from *Island list*, *Island detail*, *Live updates* and *Reads and memory* only
  (it is near its size limit).
- `docs/areas/contract.md`: version 4, a station's goods, their bounds, and what still never crosses.
- `docs/areas/server-data.md`, `docs/areas/server-state.md`: the stored goods, a set without goods, the measured memory.
- `docs/areas/live-buffer.md` (new): the *Buffer* section of `docs/areas/live-sending.md`, which has no room left, with the
  rule for messages of an earlier contract version (AC12); `live-sending.md` points to it.
- `docs/areas/ingest.md`, `docs/areas/replay-sending.md`, `docs/areas/live-sending.md`: their version.
- `docs/areas/web-ui.md`: the highlight's contrast.
- `docs/USER_GUIDE.md` and `README.md` (AC16).

## Challenge

- Major 1, buffered messages past the profile rules: accepted, confirmed in `LiveSender.ResolveBuffered`; S6 and AC12
  now require these rules.
- Minor 1, no loading station: accepted (E11, AC3).
- Minor 2, scrolling on updates: accepted. S4 and AC6 move the page once per opened address, the section of S1 included.
- Minor 3, undeclared departures from the issue: accepted. Both are in *Out of scope*.
- Minor 4, user documents missing: accepted. AC16 and *Area documents* name them; the plan lists the places.
- Minor 5, a waiting trade-routes message: accepted. It is dropped and counted (AC12); the rule goes to `live-buffer.md`.
