# Web trade routes

## Scope

The page of a profile's trade routes: its routes, heading, summary figures, filters, table with each route's goods, ordering, texts, the as-of exception and the
memory its view and tab need; and what the island list and the island page show of the routes: when a route stops at an
island and delivers a good or takes it away, their columns and section, the links, those to the islands included, with their highlight,
texts and memory. It is part of the data pages; their frame, addresses, number formats, the as-of line and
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
  `Keine Handelsrouten in den letzten Daten.` when the latest message holds no route, or the summary figures, 16 pixels (`mt-4`) below the as-of line, the filter row (*Filters*), 16 pixels below them, and the table, 16 pixels below the filter row.
- The summary figures are two figures side by side that wrap onto the next line when the window is too narrow: the number
  of routes, then the number of routes with problems, each a number larger than the body text followed by its label,
  `Trade routes` / `Handelsrouten` (`Trade route` / `Handelsroute` for one route) and `with problems or lost ships` /
  `mit Problemen oder verlorenen Schiffen`. A route has problems when its major problems, minor problems or lost ships are
  above 0; both numbers are grouped as *Number formats* of [`web-pages.md`](web-pages.md) says. Above 0 the problem figure
  and its label take the palette's `Error` colour; at 0 neither figure does. The figures draw no background of their own.
  They are hidden from assistive technology; a visually hidden sentence reads instead `<n> trade routes, <p> with problems or
  lost ships.` / `<n> Handelsrouten, <p> mit Problemen oder verlorenen Schiffen.` (`1 trade route, …` / `1 Handelsroute, …`
  for one route), built with the figures from the one set of routes.
  While a filter is set, the first figure reads `<listed> of <total>` / `<listed> von <total>`, the problem figure counts the
  listed routes only, and the sentence reads `<listed> of <total> trade routes, <p> with problems or lost ships.` /
  `<listed> von <total> Handelsrouten, <p> mit Problemen oder verlorenen Schiffen.`; label and sentence take the singular
  when the total is 1.
- The table has the columns `Route`, `Folder`, `Ships`, `Lost ships`, `Major problems`, `Minor problems`, `Stations`, `Goods` (German
  `Route`, `Ordner`, `Schiffe`, `Verlorene Schiffe`, `Große Probleme`, `Kleine Probleme`, `Stationen`, `Waren`), a dense table with a hover
  row. It lists every route of the set, or, while a filter is set, the routes that meet it (*Filters*). The four counts are right-aligned whole numbers, shown as received (also lost ships above ships and a negative
  count); lost ships, major problems and minor problems above 0 take the palette's `Error` colour, the number itself
  carrying the meaning without the colour (ships take none). The routes are ordered by major problems, minor problems and
  lost ships, each descending, then by shown name (ordinal, letter case ignored), folder (ordinal) and ID, so the routes with
  problems come first. Two routes of one name or ID are two rows; nothing is merged.
- A route with an empty name is `Unnamed route` / `Unbenannte Route`, an empty folder is `–`. The stations cell lists the
  route's stations in the order read, each by the name the profile's island list holds (the name of the latest tick for an
  island the list lacks, an empty name as `Unnamed island` / `Unbenannte Insel`), separated by ` → `; a station whose island
  neither names is `Island <session GUID>/<island ID>/<area index>` / `Insel …`; a route without stations shows `–`.
  A station that appears twice in a route is listed twice. Each station's name is a link to its island's page, at every
  occurrence; a station whose island neither names is plain text, and so are the route names of this page.
- The goods cell lists every good the route loads or unloads at any station, each once, separated by `, `; the product
  GUID 0 is no good and is never listed, and a route without a good shows `–`. The goods are ordered by shown name in the
  page's language (ordinal, letter case ignored), then by product GUID. A good the catalog does not name is `Good <GUID>` /
  `Ware <GUID>`, and two goods of one name are two entries. Every good of the route is listed, without a limit, also while a
  filter is set. The column is absent while no route of the profile's set has a good other than GUID 0 (a set stored by an
  earlier release has none); the whole set decides, not the routes a filter lists or those that stop at an island
  ([record 0143](../decisions/0143-goods-of-a-route-as-a-column-of-links-to-the-goods-search.md)).
- Every name is rendered as text of its own, never as markup, also a route, folder or good name that looks like markup.
- **As-of exception.** The time of the as-of line on this page is the receive time of the trade-routes message shown, not
  of the profile's latest tick (*As-of line and banner* of [`web-pages.md`](web-pages.md)); a profile without trade routes shows no line, only the banner.
- The page takes the route ID from the address's fragment only in the form `route-<id>` (an optional `-` and at most ten
  digits, within int32); any other fragment is ignored and never shown, logged or handed to the browser. All rows of that
  ID are highlighted (drawer background, a 4 pixel bar in the primary colour before the first cell, `aria-current`), and the
  first is brought into view ([`decisions/0137`](../decisions/0137-island-pages-name-the-routes-that-deliver-a-good-in-deficit.md)). An ID the set does not hold shows the page as usual, without a highlight or an error.
  A highlighted route that a filter hides is not listed, and is highlighted again when it is listed again, without scrolling.
- `/trade-routes` while no profile has a tick shows the `No data yet.` text; the page of a named profile that exists needs no tick.

### Filters

- The filter row holds the fields `Folder` / `Ordner`, `Stations` / `Stationen` and `Goods` / `Waren`, each at most 360 pixels
  wide and wrapping in a narrow window, then, while a filter is set, the button `Reset filters` / `Filter zurücksetzen`. The
  `Goods` field is absent when the set carries no good and none is chosen.
- A route is listed when its folder is exactly the chosen folder (ordinal, letter case included, so `Albion` does not list
  `Albion > Latium`), it stops at every chosen station, and it loads or unloads every chosen good at some station (the
  direction does not matter). The order of the routes is that of the table. One folder can be chosen, and a new choice
  replaces it; several stations and goods can be chosen, and a value chosen again stays once.
- The values of a field are those of the routes of the set, each with the number of routes it occurs in (a route counted
  once). Folders are ordered ordinally, the empty folder (`–`) first. Stations (islands) and goods are ordered by shown name
  (letter case ignored), then by island key or product GUID. Names that are equal in one language, letter case ignored, get
  their island key `(<session GUID>/<island ID>/<area index>)` or their product GUID appended in that language. A good has
  its icon when the catalog names one that the server has not listed as missing.
- A field is a list box of MudBlazor's autocomplete: it shows at most 100 options, with `Showing 100 of <n>.` / `100 von <n>
  angezeigt.` below them when more match, and `No matches.` / `Keine Treffer.` when none does. Further options are reached by
  typing. The typed text is trimmed and cut to 100 UTF-16 code units on the server (never through a surrogate pair), and
  matches when the name contains it, letter case ignored (ordinal); options equal to the text come first. Goods match their
  English and their German name, folders and stations the shown one. Typing is answered 300 milliseconds after the last key.
  An open list keeps the options it shows until the user types or opens it again.
- Below its field, each chosen value is an item with its name and a button named `Remove <name>` / `<name> entfernen`; a choice
  empties the field. Removing a value moves the focus to its field, and `Reset filters` empties every filter and typed text and
  moves the focus to the `Folder` field, each without scrolling and without opening the list, also when the Enter key that
  pressed the button is still down (`focusField` of `wwwroot/js/censio.js`).
- While a filter is set, a status message that only assistive technology reads gives `<listed> of <total> trade routes` /
  `<listed> von <total> Handelsrouten` (`trade route` / `Handelsroute` when the total is 1). When no route meets the filters, it gives, and a
  paragraph in place of the table shows, `No trade route matches the filters.` / `Keine Handelsroute passt zu den Filtern.`
- The filters belong to the open page. A new trade-routes message keeps them: a chosen value takes the names of the new set,
  and one the set lacks stays chosen with its last name, lists no route, and applies again when a later set holds it. A
  language switch keeps them and renames the chosen values. Showing another profile clears every filter and typed text, and
  reloading the page shows all routes. A change of a filter reads nothing and leaves the address unchanged; filters and typed
  texts are not written to the address, a cookie, a log or the database. A tab derives the
  options again only when it has read the profile again or the language changed.

### Stops and deliveries

- A route **stops at** an island when one of its stations is that island (the station's island key), in whatever region
  the other stations lie. A route **delivers** a good to an island when it unloads the good at a station on that island; a
  route that only loads it there does not. A route **takes** a good from an island when it loads it at a station on that
  island; a route that only unloads it there does not.
- A good is **in deficit** when its delta, rounded to two decimals, is below 0 (*Key figures* of [`web-pages.md`](web-pages.md#key-figures)).
  A covered deficit ([`web-coverage.md`](web-coverage.md)) stays a deficit for `Delivered by`.

### Island list and island page

- With trade routes (the profile has received a trade-routes message, an empty set included), the island list has a last,
  right-aligned column `Trade routes` / `Handelsrouten`: the number of distinct routes that stop at each island, a route
  with two stations there counted once. A number above 0 is a link to the island's page at its section below
  (`<island address>#trade-routes`); `0` is plain text. Without trade routes there is no column.
- With trade routes the island page shows below the goods table, or below the text that stands for it when the latest tick
  has no values for the island, a heading `Trade routes` / `Handelsrouten` and the table of the routes that stop at the
  island, with the columns, order, texts and problem colours of the trade routes page (the route names link to it;
  each station links to its island's page, the shown island's stations being plain text; a goods cell holds all goods of the
  route, also those loaded or unloaded only at other islands), or
  `No trade route stops at this island.` / `Keine Handelsroute hält auf dieser Insel.` There is no summary and no as-of time.
  Without trade routes neither heading nor table is shown. The island's overview chart follows the section, or without
  trade routes the goods table or the text in its place ([`web-pages.md`](web-pages.md), *Island detail*).
- The goods table gets a column `Delivered by` / `Geliefert von`, unless the set has routes and not one good at any
  station (a set stored by an earlier release): then it is absent until the next trade-routes message with goods. A set
  without a route shows the column.
- The cell of a good in deficit names each route that delivers the good, in the order of the trade routes page, each in a
  line of its own: the route's name as a link, then, when another island of the route loads the good, `from` / `von` and
  those islands, each a link to its island's page, separated by `, `, each island once, in station order; the shown
  island is never among them. A good a station repeats names a route and an island once. After three routes the line `and <n> more` / `und <n> weitere` follows.
  A good in deficit that no route delivers shows `No route` / `Keine Route` without an error or warning colour; the cell of
  any other good is empty. A good with several rows in deficit fills the cell, `No route` included, in the first of them
  only.
- A last column `Delivered to` / `Geliefert an` follows `Delivered by`, present and absent under the same condition. Its cell, whatever
  the good's balance, names each route that takes the good, in the lines, order, limit, names and links of `Delivered by`,
  with `to` / `nach` and the other islands of the route that unload the good; a route no other island of which unloads it shows its name alone. The
  cell of a good no route takes is empty. A good the latest tick lacks, or past the 500 shown rows, gets no row for it, and
  a good with several rows fills the cell in the first only.
- A station's island is named as on the trade routes page, and a route without a name is `Unnamed route` / `Unbenannte Route`.
  An island neither the list nor the latest tick names is plain text. Every name is rendered as text of its own, never
  joined into a sentence.

### Links and highlight

- A route name in the column and in the section links to `/profiles/{profile}/trade-routes#route-<id>`; the address holds
  nothing else of the route. The trade routes page highlights the rows of that ID and brings the first into view; the link
  of the island list brings the section into view.
- An island name among the stations or after `from` / `von` or `to` / `nach` links to
  `/profiles/{profile}/islands/{session}/{island}/{area}`, which holds the profile's identity and the island's three
  numbers, never a name ([`decisions/0142`](../decisions/0142-station-links-as-plain-anchors-sharing-one-address-per-island.md)).
  The link has the primary colour and the text size of its cell, is underlined on hover, focus and activation and has the
  frame's focus outline. No separator and no `from` / `von` or `to` / `nach` lies inside a link.
- A good in the goods column is a plain link to its result in the goods search, `/profiles/{profile}/goods/{good}`
  ([`web-goods.md`](web-goods.md)), which holds the profile's identity and the product GUID, never a name, and looks and
  behaves like an island link. It is a link also when no island carries the good in the latest tick or the profile has no
  tick; the good's page then says so. Its text is the good's shown name, at most 256 UTF-16 code units: a longer name keeps
  its first 255 (254 where the cut would split a surrogate pair) and ends in `…`. The order uses the whole name, and the
  good's page shows it.
- The page moves to its target once for an opened address, when the table or section first shows after the page became
  interactive, never on a later update; a failed scroll call is ignored. A target stays 80 pixels below the top of the window.
  A route the set does not hold at that time is not scrolled to later, and the trade routes page does not scroll again under
  the same address, also when routes show again after a set without any.

### Live updates

- An open island list or island page reads its profile again on a new trade-routes message of that profile, about every
  two minutes with a running game, and on a new tick, without reading trends or charts for the trade-routes message.
  The other pages that show coverage follow it too ([`web-coverage.md`](web-coverage.md), *Live updates*).
- A station, loading island or unloading island that a new tick makes known becomes a link without a reload, on the trade routes page and
  on the island page.
- On both pages the goods of a new trade-routes message, the names of a new catalog and, on a language switch, the names
  and the order of the goods follow without a reload.

## Limits and errors

- The view of the trade routes page holds one stop per station of the set (at most 52,428, [`contract.md`](contract.md),
  *Bounds*) with the island name of the name map as that map holds it, not a copy, the distinct goods of each route, and one
  item per distinct good of the set; the page also keeps the options of its filter fields. The island page's view holds the routes
  that stop at its island only, with the distinct goods of each and one item per distinct good of them, and references to stops of those routes, for `Delivered by` of each good in deficit and for
  `Delivered to` of each shown good, so no name is copied. The routes and the islands named in both come together to at most
  the goods the set loads and unloads (116,508, reached with two routes), because each stands for a different entry of the
  set. The shown cells of both columns stay within that number, as each column shows a good's routes once, however often
  the tick lists it. Every other page's view holds no route;
  every view holds one number per island. The page renders each name and separator as a text of its own, so its render
  tree grows with the stations, with the goods of each route, with the named islands and with the links. An open page holds one address per known island
  it has linked, shared by all its links, until it shows another profile or island: at most the islands its profile has had
  while the page was open, those from before a deletion of its history included. For the goods column an open page
  holds one name, address and place in the order per distinct good of the shown view, in the shown language, shared by all
  links of the good and released with the view; with the bound of a link's text, the names of a full column come to at most
  30 million UTF-16 code units.

### Memory

Measured at the bounds, .NET 11, Release, retained managed memory by `GC.GetTotalMemory(true)` after forced collections,
throwaway tests outside the repository, the pages rendered by a minimal `Renderer` that discards each batch over the real
services, one tab per process unless stated, three runs; a range where they differ by more than 0.4 MiB. Every station's
island is known, so every station, loading and unloading island is a link, the shown island's apart. The bound set: 1,024 routes,
52,428 stations over 256 islands, 2 or 3 goods a station (116,508), route, folder and island names of 765 ASCII characters. The
tick: 256 islands, the shown island 512 entries all in deficit, the others one each, no catalog.

The trade routes page is also measured with two further sets: *distinct* has 52,428 distinct islands, each with its own name
of 765 ASCII characters, and 116,508 distinct goods; *equal name* is *distinct* with every island stored under one name of
765 ASCII characters, so that each island option appends its key. The goods of the bound set are 512 distinct ones. The
trade routes page is measured without a catalog, its islands stored by ticks of at most 256 islands with one entry each. Its
live update is a new trade-routes message, that of the island page a new tick. The chosen station is the first station of
the first route, the chosen good the first good that station loads.

| Trade routes page, retained | Bound set | Distinct | Equal name |
| --------------------------- | --------- | -------- | ---------- |
| The derived view | 2.9 MiB | 25.3 MiB | 25.3 MiB |
| One open tab after its first render (view, options and render tree) | 124.2 MiB | 190.9 MiB | 269.7 MiB |
| The same tab with a station and a good chosen | 127.6 MiB | 191.2 MiB | 269.9 MiB |
| Then after two live updates, the filter kept | 132.0 to 132.1 MiB | 242.0 to 242.5 MiB | 400.1 to 400.2 MiB |
| One open tab without a filter after one live update | 210.4 MiB | 325.9 to 326.0 MiB | 483.5 MiB |
| The same after a second | 210.4 to 250.5 MiB | 366.5 MiB | 483.5 to 524.1 MiB |

From the second to the sixth update the tab without a filter retained 210.4 to 330.6 MiB with the bound set, 366.5 to
447.6 MiB with *distinct* and 483.5 to 605.2 MiB with *equal name*. Six open tabs on the bound set without a filter
retained 843.5 MiB after two live updates, 141 MiB a tab, and the same six tabs closed 801.6 MiB over the heap before they
opened.

| Trade routes page, time (median of 10 calls, three runs) | Bound set | Distinct | Equal name |
| -------------------------------------------------------- | --------- | -------- | ---------- |
| Deriving the options of the three fields | 22 to 26 ms | 186 to 239 ms | 695 to 974 ms |
| Matching one typed text against the goods (matching all, about half or none) | under 1 ms | 10 to 34 ms | 10 to 19 ms |
| One filter change, rendering included (the choice, or back to all routes) | 19 to 73 ms | 5 to 83 ms | 4 to 85 ms |

| Island list, the bound set | Retained |
| -------------------------- | -------- |
| The derived view, with or without trade routes | 22.4 KiB |
| One open tab after its first render and after live updates | 5.6 MiB, 6.1 to 6.5 MiB (3.6 MiB for the first render without trade routes) |

The island page has three cases. In *every route stops*, each of the 1,024 routes unloads 3 goods in deficit at the island
(500 distinct over all routes) and its other stations load two or three of them. In *two routes*, the set is two routes
that each unload 256 distinct goods at the island and 455 other stations load them until the set holds 116,508 goods. In
*distinct goods*, each of the 1,024 routes has its first station at the island and its others on the other 255 islands,
52,428 stations in all, which hold 116,508 distinct goods, 2 or 3 a station, the 512 goods in deficit among those
unloaded at the island, so the page holds 116,508 goods links.

The figures of this table were measured before the column `Delivered to`.

| Island page | Every route stops | Two routes | Distinct goods |
| ----------- | ----------------- | ---------- | -------------- |
| The derived view (the same without routes: 0.11 MiB) | 3.93 MiB | 1.29 MiB | 22.5 MiB |
| One open tab after its first render, its charts and trends included | 152.3 MiB | 93.2 MiB | 265.3 MiB |
| The same tab after a live update | 163.9 to 174.4 MiB | 95.1 to 96.3 MiB | 306.6 to 347.0 MiB |
| The same after a second | 164.0 to 174.7 MiB | 96.5 to 97.8 MiB | 346.5 to 347.2 MiB |

The column is measured apart, by another harness than the table above, so compare only within this table. In *both
directions*, two routes each have one station at the island that loads and unloads the same 128 goods, different per route
(256 goods, all in deficit and shown), and each route's other stations, each on another of the other 255 islands, load and
unload the same 128 goods until the set holds 116,508 (228 stations a route); `Delivered by` and `Delivered to` each name
57,998 islands. *Two routes*, here with 454 other stations, is run before and with the column, which is empty there.

| Island page | Two routes, before | Two routes, with the column | Both directions |
| ----------- | ------------------ | --------------------------- | --------------- |
| The derived view | 1.29 MiB | 1.29 MiB | 1.27 MiB |
| One open tab after its first render, its charts and trends included | 87.3 MiB | 87.8 MiB | 89.3 MiB |
| The same tab after a live update | 89.0 MiB | 89.6 MiB | 91.1 MiB |
| The same after a second | 89.2 to 90.6 MiB | 89.8 MiB | 91.3 MiB |

One full render batch of the island page's first read in *distinct goods*, serialized as the circuit sends it, is 72.8
MiB with a catalog that names 16,384 of the goods, the most entries a catalog holds
([`game-catalog-format.md`](game-catalog-format.md)), by 256 ASCII characters in each language (68.8 MiB without a
catalog). A batch repeats a name for each link: with 1,024 routes that all stop at the island and whose 116,508 goods
links all show one of 16,384 names of 256 characters, it is 95.6 MiB with ASCII names and 151.3 MiB with names of three
UTF-8 bytes a character.

Closed tabs give their memory back slowly: the runtime's array pool keeps the arrays of the render trees. Not measured:
the batches a circuit keeps until the browser acknowledges them, the render batch with `Delivered to`, and the
transport of the filtered page.

Accepted risk of the filters, as for the goods search: anyone who reaches the port can make the server search the options of
a set at the contract's bounds with each typed text, filter and render the routes again with each filter change, and derive
the options again in each tab after each read of the profile and each language switch. The number of chosen values and of open tabs is not limited;
restricting who reaches the port is the remedy ([`SECURITY.md`](../../SECURITY.md)). Like a page's island list (record 0074,
[`web-pages.md`](web-pages.md), *Reads and memory*), the number of open tabs is not bounded by the server; the risk is
accepted in [record 0097](../decisions/0097-latest-trade-routes-per-profile-stored-as-rows-on-a-page-of-their-own.md).

## Related decisions

- [`decisions/0130-trade-routes-summary-as-two-figures-with-a-hidden-sentence.md`](../decisions/0130-trade-routes-summary-as-two-figures-with-a-hidden-sentence.md) — the summary as two figures with a visually hidden sentence.
- [`decisions/0097-latest-trade-routes-per-profile-stored-as-rows-on-a-page-of-their-own.md`](../decisions/0097-latest-trade-routes-per-profile-stored-as-rows-on-a-page-of-their-own.md) — the latest trade routes of a profile on a page of their own.
- [`decisions/0137-island-pages-name-the-routes-that-deliver-a-good-in-deficit.md`](../decisions/0137-island-pages-name-the-routes-that-deliver-a-good-in-deficit.md) — the island list and page show the routes.
- [`decisions/0151-deficit-covered-when-every-best-split-of-the-suppliers-surplus-meets-it.md`](../decisions/0151-deficit-covered-when-every-best-split-of-the-suppliers-surplus-meets-it.md) — when a deficit counts as covered by the routes.
- [`decisions/0144-goods-table-names-taking-routes-in-a-second-column-whatever-the-balance.md`](../decisions/0144-goods-table-names-taking-routes-in-a-second-column-whatever-the-balance.md) — the routes that take a good away, in a column of their own.
- [`decisions/0138-goods-of-a-station-stored-as-two-packed-columns.md`](../decisions/0138-goods-of-a-station-stored-as-two-packed-columns.md) — a station's goods as two packed columns.
- [`decisions/0139-trade-routes-filtered-in-the-open-page-by-exact-folder-and-all-chosen-stations-and-goods.md`](../decisions/0139-trade-routes-filtered-in-the-open-page-by-exact-folder-and-all-chosen-stations-and-goods.md) — the filters in the open page, the exact folder and all chosen stations and goods.
- [`decisions/0140-filter-fields-on-mudblazors-autocomplete-with-100-options-and-own-chosen-values.md`](../decisions/0140-filter-fields-on-mudblazors-autocomplete-with-100-options-and-own-chosen-values.md) — the filter fields on MudBlazor's autocomplete.
- [`decisions/0142-station-links-as-plain-anchors-sharing-one-address-per-island.md`](../decisions/0142-station-links-as-plain-anchors-sharing-one-address-per-island.md) — the island links as plain anchors sharing one address per island.
- [`decisions/0143-goods-of-a-route-as-a-column-of-links-to-the-goods-search.md`](../decisions/0143-goods-of-a-route-as-a-column-of-links-to-the-goods-search.md) — the goods of a route as a column of links to the goods search.

## Not here

- The routes `/trade-routes` and `/profiles/{profile}/trade-routes` in the route table, the heading rule, addresses, live updates (the `TradeRoutes` notice) and the other pages: [`web-pages.md`](web-pages.md).
- What the Companion sends and how the routes are stored and held: [`contract.md`](contract.md), [`server-state.md`](server-state.md).
