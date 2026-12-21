# Web trade routes

## Scope

The page of a profile's trade routes: its routes, heading, summary figures, table, ordering, texts, the as-of exception and the
memory its view and tab need. It is part of the data pages; their frame, addresses, number formats, the as-of line and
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
- `/trade-routes` while no profile has a tick shows the `No data yet.` text; the page of a named profile that exists needs no tick.

## Limits and errors

- Only this page keeps the profile's routes: its view holds one stop per station of the set (at most 52,428,
  [`contract.md`](contract.md), *Bounds*) with the island name of the name map as that map holds it, not a copy; the reader
  and the view builder build routes only when the page asks (a flag), so the view of every other page keeps none. The page
  renders each station's name and each separator as a text of its own, so its render tree grows with the stations. Measured
  at the bounds (1,024 routes, 52,428 stations over 256 islands, route, folder and island names of 765 ASCII characters),
  .NET 11, Release, retained managed memory by `GC.GetTotalMemory(true)` after forced collections, a throwaway test outside
  the repository:

  | Case | Retained |
  | ---- | -------- |
  | The derived view of the page, built from the held state (the same view without routes: 0.02 MiB, the names shared with the state) | 2.27 MiB |
  | One open tab after its first render (view and render tree), in a process that had rendered no such page | 30.0 MiB |
  | The same tab right after a live update that rendered it again (the previous tree stays until the next render) | 56.1 MiB |
  | Six open tabs after live updates, the figure the second and third update left unchanged, in each of three runs | 184.2 MiB, 30.7 MiB a tab |
  | The same six tabs closed | 154 MiB over the heap before they opened |

  The page was rendered by a minimal `Renderer` that discards each batch, over the real services (bUnit's renderer keeps the
  markup too). Closed tabs give their memory back slowly: the runtime's array pool keeps the arrays of the render trees. The
  plan's estimate was 5 MB for the view and 9 MB a tab; a tab needs 3 to 6 times that. Not measured: the batches a circuit
  keeps until the browser acknowledges them. Like a page's island list (record 0074, [`web-pages.md`](web-pages.md), *Reads and memory*), the number of open tabs is not bounded
  by the server; the risk is accepted in [record 0097](../decisions/0097-latest-trade-routes-per-profile-stored-as-rows-on-a-page-of-their-own.md).

## Related decisions

- [`decisions/0130-trade-routes-summary-as-two-figures-with-a-hidden-sentence.md`](../decisions/0130-trade-routes-summary-as-two-figures-with-a-hidden-sentence.md) — the summary as two figures with a visually hidden sentence.
- [`decisions/0097-latest-trade-routes-per-profile-stored-as-rows-on-a-page-of-their-own.md`](../decisions/0097-latest-trade-routes-per-profile-stored-as-rows-on-a-page-of-their-own.md) — the latest trade routes of a profile on a page of their own, ignored by the other pages.

## Not here

- The routes `/trade-routes` and `/profiles/{profile}/trade-routes` in the route table, the heading rule, addresses, live updates (the `TradeRoutes` notice) and the other pages: [`web-pages.md`](web-pages.md).
- What the Companion sends and how the routes are stored and held: [`contract.md`](contract.md), [`server-state.md`](server-state.md).
