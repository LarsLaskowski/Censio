# Web trade routes

## Scope

The page of a profile's trade routes: its routes, heading, summary figures, table, ordering, texts, the as-of exception and the
memory its view and tab need; and what the island list and the island page show of the routes: when a route stops at an
island and delivers a good, their columns and section, the links with their highlight, texts and memory. It is part of the data pages; their frame, addresses, number formats, the as-of line and
banner, live updates and the texts of a page that shows no figures are in [`web-pages.md`](web-pages.md). Users of the web
application rely on it.

## Behavior

- The page `Trade routes` / `Handelsrouten` lists the routes of the profile's latest trade-routes message, the only set
  the server keeps ([`server-state.md`](server-state.md), [record 0097](../decisions/0097-latest-trade-routes-per-profile-stored-as-rows-on-a-page-of-their-own.md)).
  It has no history, chart or detail page and no `Delete history` button.
- Top to bottom: the heading `Trade routes` / `Handelsrouten` (tab title `Censio – Trade routes` / `Censio – Handelsrouten`);
  in the ready state the profile's shown name as on the region overview; the Companion banner and, when the profile has
  received trade routes (an empty set included), the as-of line; then the status text of the page (*Texts of a page that shows no figures* of [`web-pages.md`](web-pages.md#texts-of-a-page-that-shows-no-figures)),
  or `No trade routes received yet.` / `Noch keine Handelsrouten empfangen.` for a profile that never received trade
  routes (a protocol 2 game, or a profile of a release before trade routes), or `No trade routes in the latest data.` /
  `Keine Handelsrouten in den letzten Daten.` when the latest message holds no route, or the summary figures, 16 pixels (`mt-4`) below the as-of line, and the table, 16 pixels below them.
- The summary figures are two figures side by side that wrap onto the next line when the window is too narrow: the number
  of routes, then the number of routes with problems, each a number larger than the body text followed by its label,
  `Trade routes` / `Handelsrouten` (`Trade route` / `Handelsroute` for one route) and `with problems or lost ships` /
  `mit Problemen oder verlorenen Schiffen`. A route has problems when its major problems, minor problems or lost ships are
  above 0; both numbers are grouped as *Number formats* of [`web-pages.md`](web-pages.md) says. Above 0 the problem figure
  and its label take the palette's `Error` colour; at 0 neither figure does. The figures draw no background of their own.
  They are hidden from assistive technology; a visually hidden sentence reads instead `<n> trade routes, <p> with problems or
  lost ships.` / `<n> Handelsrouten, <p> mit Problemen oder verlorenen Schiffen.` (`1 trade route, …` / `1 Handelsroute, …`
  for one route), built with the figures from the one set of routes.
- The table has the columns `Route`, `Folder`, `Ships`, `Lost ships`, `Major problems`, `Minor problems`, `Stations` (German
  `Route`, `Ordner`, `Schiffe`, `Verlorene Schiffe`, `Große Probleme`, `Kleine Probleme`, `Stationen`), a dense table with a hover
  row. The four counts are right-aligned whole numbers, shown as received (also lost ships above ships and a negative
  count); lost ships, major problems and minor problems above 0 take the palette's `Error` colour, the number itself
  carrying the meaning without the colour (ships take none). The routes are ordered by major problems, minor problems and
  lost ships, each descending, then by shown name (ordinal, letter case ignored), folder (ordinal) and ID, so the routes with
  problems come first. Two routes of one name or ID are two rows; nothing is merged.
- A route with an empty name is `Unnamed route` / `Unbenannte Route`, an empty folder is `–`. The stations cell lists the
  route's stations in the order read, each by the name the profile's island list holds (the name of the latest tick for an
  island the list lacks, an empty name as `Unnamed island` / `Unbenannte Insel`), separated by ` → `; a station whose island
  neither names is `Island <session GUID>/<island ID>/<area index>` / `Insel …`; a route without stations shows `–`.
  A station that appears twice in a route is listed twice.
- Every name is rendered as text of its own, never as markup, also a route or folder name that looks like markup.
- **As-of exception.** The time of the as-of line on this page is the receive time of the trade-routes message shown, not
  of the profile's latest tick (*As-of line and banner* of [`web-pages.md`](web-pages.md)); a profile without trade routes shows no line, only the banner.
- The page takes the route ID from the address's fragment only in the form `route-<id>` (an optional `-` and at most ten
  digits, within int32); any other fragment is ignored and never shown, logged or handed to the browser. All rows of that
  ID are highlighted (drawer background, a 4 pixel bar in the primary colour before the first cell, `aria-current`), and the
  first is brought into view ([`decisions/0137`](../decisions/0137-island-pages-name-the-routes-that-deliver-a-good-in-deficit.md)). An ID the set does not hold shows the page as usual, without a highlight or an error.
- `/trade-routes` while no profile has a tick shows the `No data yet.` text; the page of a named profile that exists needs no tick.

### Stops and deliveries

- A route **stops at** an island when one of its stations is that island (the station's island key), in whatever region
  the other stations lie. A route **delivers** a good to an island when it unloads the good at a station on that island; a
  route that only loads it there does not.
- A good is **in deficit** when its delta, rounded to two decimals, is below 0 (*Key figures* of [`web-pages.md`](web-pages.md#key-figures)).

### Island list and island page

- With trade routes (the profile has received a trade-routes message, an empty set included), the island list has a last,
  right-aligned column `Trade routes` / `Handelsrouten`: the number of distinct routes that stop at each island, a route
  with two stations there counted once. A number above 0 is a link to the island's page at its section below
  (`<island address>#trade-routes`); `0` is plain text. Without trade routes there is no column.
- With trade routes the island page shows below the goods table, or below the text that stands for it when the latest tick
  has no values for the island, a heading `Trade routes` / `Handelsrouten` and the table of the routes that stop at the
  island, with the columns, order, texts and problem colours of the trade routes page (the route names link to it), or
  `No trade route stops at this island.` / `Keine Handelsroute hält auf dieser Insel.` There is no summary and no as-of time.
  Without trade routes neither heading nor table is shown.
- The goods table gets a last column `Delivered by` / `Geliefert von`, unless the set has routes and not one good at any
  station (a set stored by an earlier release): then it is absent until the next trade-routes message with goods. A set
  without a route shows the column.
- The cell of a good in deficit names each route that delivers the good, in the order of the trade routes page, each in a
  line of its own: the route's name as a link, then, when another island of the route loads the good, `from` / `von` and
  those islands, separated by `, `, each island once, in station order; the shown island is never among them. A good a
  station repeats names a route and an island once. After three routes the line `and <n> more` / `und <n> weitere` follows.
  A good in deficit that no route delivers shows `No route` / `Keine Route` without an error or warning colour; the cell of
  any other good is empty.
- A station's island is named as on the trade routes page, and a route without a name is `Unnamed route` / `Unbenannte Route`.
  Every name is rendered as text of its own, never joined into a sentence.

### Links and highlight

- A route name in the column and in the section links to `/profiles/{profile}/trade-routes#route-<id>`; the address holds
  nothing else of the route. The trade routes page highlights the rows of that ID and brings the first into view; the link
  of the island list brings the section into view.
- The page moves to its target once for an opened address, when the table or section first shows after the page became
  interactive, never on a later update; a failed scroll call is ignored. A target stays 80 pixels below the top of the window.
  A route the set does not hold at that time is not scrolled to later.

### Live updates

- An open island list or island page reads its profile again on a new trade-routes message of that profile, about every
  two minutes with a running game, and on a new tick, without reading trends or charts for the trade-routes message.

## Limits and errors

- The view of the trade routes page holds one stop per station of the set (at most 52,428, [`contract.md`](contract.md),
  *Bounds*) with the island name of the name map as that map holds it, not a copy. The island page's view holds the routes
  that stop at its island only, and for each good in deficit references to stops of those routes, so their number is at most
  the goods the set loads (116,508, reached with two routes) and no name is copied. Every other page's view holds no route;
  every view holds one number per island. The page renders each name and separator as a text of its own, so its render
  tree grows with the stations and with the named islands.

### Memory

Measured at the bounds, .NET 11, Release, retained managed memory by `GC.GetTotalMemory(true)` after forced collections,
throwaway tests outside the repository, the pages rendered by a minimal `Renderer` that discards each batch over the real
services, one tab per process, three runs that agreed within 0.4 MiB unless stated. The bound set: 1,024 routes, 52,428
stations over 256 islands, 2 or 3 goods a station (116,508), route, folder and island names of 765 ASCII characters. The
tick: 256 islands, the shown island 512 entries all in deficit, the others one each, no catalog.

| Trade routes page, the bound set | Retained |
| -------------------------------- | -------- |
| The derived view (the same view without routes: 0.02 MiB, the names shared with the state) | 2.25 MiB |
| One open tab after its first render (view and render tree) | 32.5 MiB |
| The same tab after a live update, and after a second (the previous tree stays until the next render) | 47.8 and 57.8 MiB |
| Six open tabs after live updates (one run read 210.6 after the second) | 200.6 MiB, 33.4 MiB a tab |
| The same six tabs closed | 170 MiB over the heap before they opened |

| Island list, the bound set | Retained |
| -------------------------- | -------- |
| The derived view, with or without trade routes | 22.4 KiB |
| One open tab after its first render and after live updates | 5.6 MiB, 6.1 to 6.5 MiB (3.6 MiB for the first render without trade routes) |

The island page has two cases. In *every route stops*, each of the 1,024 routes unloads 3 goods in deficit at the island
(500 distinct over all routes) and its other stations load two or three of them. In *two routes*, the set is two routes
that each unload 256 distinct goods at the island and 455 other stations load them until the set holds 116,508 goods.

| Island page | Every route stops | Two routes |
| ----------- | ----------------- | ---------- |
| The derived view (the same without routes: 0.11 MiB) | 3.75 MiB | 1.18 MiB |
| One open tab after its first render, its charts and trends included | 87.9 MiB | 49.9 MiB |
| The same tab after a live update, and after a second | 105.1 and 115.6 MiB | 52.6 and 54.0 MiB |

Closed tabs give their memory back slowly: the runtime's array pool keeps the arrays of the render trees. Not measured:
the batches a circuit keeps until the browser acknowledges them. Like a page's island list (record 0074,
[`web-pages.md`](web-pages.md), *Reads and memory*), the number of open tabs is not bounded by the server; the risk is
accepted in [record 0097](../decisions/0097-latest-trade-routes-per-profile-stored-as-rows-on-a-page-of-their-own.md).

## Related decisions

- [`decisions/0130-trade-routes-summary-as-two-figures-with-a-hidden-sentence.md`](../decisions/0130-trade-routes-summary-as-two-figures-with-a-hidden-sentence.md) — the summary as two figures with a visually hidden sentence.
- [`decisions/0097-latest-trade-routes-per-profile-stored-as-rows-on-a-page-of-their-own.md`](../decisions/0097-latest-trade-routes-per-profile-stored-as-rows-on-a-page-of-their-own.md) — the latest trade routes of a profile on a page of their own.
- [`decisions/0137-island-pages-name-the-routes-that-deliver-a-good-in-deficit.md`](../decisions/0137-island-pages-name-the-routes-that-deliver-a-good-in-deficit.md) — the island list and page show the routes.
- [`decisions/0138-goods-of-a-station-stored-as-two-packed-columns.md`](../decisions/0138-goods-of-a-station-stored-as-two-packed-columns.md) — a station's goods as two packed columns.

## Not here

- The routes `/trade-routes` and `/profiles/{profile}/trade-routes` in the route table, the heading rule, addresses, live updates (the `TradeRoutes` notice) and the other pages: [`web-pages.md`](web-pages.md).
- What the Companion sends and how the routes are stored and held: [`contract.md`](contract.md), [`server-state.md`](server-state.md).
