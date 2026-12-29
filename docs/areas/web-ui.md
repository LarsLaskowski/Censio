# Web UI

## Scope

The frame of the server's web pages: the app bar, the navigation, the profile switch, the light and the
dark theme with their palette, typography and contrast levels, the language choice and its default, the cookies
that keep the choices (theme, language, chart range and time axis), the treatment of unknown stored values, the frame's and the start page's texts in English and German, and that every
resource comes from the server itself. Desktop browsers only. Users of the web application rely on it; the pages'
data is in [`web-pages.md`](web-pages.md).

## Behavior

### Frame

- Every page is shown inside one frame: an app bar on top, a navigation on the left and the page content in the
  remaining width.
- The frame provides the places in which the popovers of its menus and the dialogs of the pages open; the one dialog of
  the pages is the deletion dialog of [`web-pages.md`](web-pages.md).
- The app bar shows, from left to right, the navigation button, the name `Censio`, the profile switch, the language
  switch and the theme switch.
- The navigation is open when a page opens and has four entries of its own: the start page (`Home` / `Startseite`, link `/`), the region
  overview (`Regions` / `Regionen`), the goods search (`Goods` / `Waren`) and the trade routes (`Trade routes` / `Handelsrouten`), in this order, with the
  region groups (below) between `Regions` and `Goods`. The Regions entry
  leads to the region overview of the profile whose page is shown (`/profiles/{profile}/regions`, followed as the address
  changes) and to `/regions` on every other address; the Goods entry likewise to `/profiles/{profile}/goods` and to `/goods`, the Trade routes entry to `/profiles/{profile}/trade-routes`
  and to `/trade-routes`. Each of the four is marked on every address that starts with its link. The navigation button
  closes and opens it; while it is closed the content takes the freed width.
- A region group stands for each region the shown profile's overview lists, with the same names (as text) and order
  ([`web-pages.md`](web-pages.md), *Regions*). The shown profile is the address's, else (`/`, `/regions`, `/goods`,
  `/trade-routes`) the one with the newest data. An open group holds `Islands`, `Goods balance`, `Efficiency`,
  `Economics` and `Workforce`, leading to the pages of the region's smallest session.
- A region page marks its entry (`aria-current="page"`), an island's page and a good's page on an island mark `Islands`,
  whichever session of the region the address names.
- A region's name is a button (`aria-expanded`) that opens and closes its group without leaving the page. Opening a page
  opens the group of the address's session and closes none. A change of only the query or fragment opens no page; a tick,
  a language, theme or chart choice leave the groups. After a catalog regroups the regions, the groups holding a session
  of an open group are open. A reload forgets the open groups.
- No group shows without a profile or data, for an unknown or malformed profile, or once the profile is deleted. An
  unknown or malformed session opens and marks none; an unknown or malformed island or good of a known region opens the
  group and marks `Islands`, although the page shows `Not found.`
- Another shown profile removes the groups at once; while its regions are read, and after that read failed, none show.
  A repeated read of the same profile keeps them. After a failed read a newly opened page or a chart range choice reads
  again, a notice does not.
- The navigation keeps only each region's name, GUID and session GUIDs. A long name wraps.
- The profile switch is a menu in the app bar with the text `Profile` / `Profil`. It is disabled while no profile
  exists. Otherwise it lists at most 100 profiles by shown name, each a link to that profile's region overview, then the
  disabled line `<n> more profiles` / `<n> weitere Profile` when there are more; a profile without a name is `Unnamed
  profile` / `Unbenanntes Profil`, and equal shown names are told apart as [`web-pages.md`](web-pages.md) says. The list
  follows the server's profiles without a reload. The switch only chooses what the data pages show; every name is shown
  as text.
- A page receives the language, the texts and the theme that are shown at the moment as cascaded values, so a page follows
  a language or theme switch without a reload; the charts take their colours from the cascaded theme
  ([`web-charts.md`](web-charts.md)).

### Theme

- The default theme is light. The server never asks the browser for its system preference.
- The theme switch turns the page dark and back at once, without a reload; its accessible name names the theme it
  switches to.
- The theme is applied while the page is rendered on the server, so a stored dark theme appears from the first paint,
  without a light flash.

### Language

- The default language follows the browser's `Accept-Language` list: the entries are ranked by weight, highest first,
  an absent weight counts as 1, equal weights keep their order of appearance, weight 0 is excluded; the first entry
  whose primary language (before the first `-`, any letter case) is `de` or `en` decides. A list that names neither,
  is empty, absent or cannot be read, gives English.
- The language switch offers `English` and `Deutsch` (each in its own language). Choosing one changes every text of
  the frame and the page at once, without a reload, and sets the document language (`lang`) of the open page.
- A stored language overrides the browser's list from then on.

### Stored choices

- Each choice is kept in one cookie of the browser, written by a script of the page, not by the server:

  | Cookie | Values | Meaning |
  | ------ | ------ | ------- |
  | `censio-theme` | `light`, `dark` | the theme |
  | `censio-language` | `en`, `de` | the language |
  | `censio-chart-range` | `hour`, `day`, `week`, `all` | the range of the charts ([`web-charts.md`](web-charts.md), *Range*) |
  | `censio-chart-axis` | `real`, `game` | the time axis of the charts |

- A choice of the range or the axis writes both chart cookies, so a range choice also stores the axis shown.
- A cookie lives 365 days (`Max-Age=31536000`), has `Path=/` and `SameSite=Lax`. It is neither `HttpOnly` (a script
  writes it) nor `Secure` (the server speaks plain HTTP, [record 0006](../decisions/0006-server-plain-http-and-open-health.md)); it carries no identity. Only the
  constants above are ever written.
- The server reads the cookies and `Accept-Language` on the request for a page and keeps nothing: no value is stored,
  logged or echoed in the page.
- The values are compared whole and in ordinal letter case, after ASP.NET Core has percent-decoded the cookie
  (`%64ark` reads as `dark`). Any other value (another letter case, another code, markup, control characters, an
  overlong value) counts as no stored choice: the default applies and the page answers `200` as usual.
- A browser that keeps no cookies opens every page with the defaults; a switch still changes the open page.

### Palette

Colours are fixed by the theme; values not listed keep MudBlazor's defaults.

| Palette value | Light | Dark |
| ------------- | ----- | ---- |
| Primary | `#8B1E1E` | `#E8907A` |
| Primary contrast text | `#FFFFFF` | `#1C1310` |
| Secondary | `#7A5A12` | `#D9AE4A` |
| Secondary contrast text | `#FFFFFF` | `#1C1310` |
| App bar background | `#6E1616` | `#2E1515` |
| App bar text | `#FFFFFF` | `#F5EDE3` |
| Background | `#FAF6EF` | `#1A1614` |
| Surface | `#FFFFFF` | `#251F1C` |
| Drawer background | `#F2EADD` | `#211B18` |
| Drawer text | `#2B2420` | `#EDE4D8` |
| Drawer icon | `#5A4F45` | `#C2B5A6` |
| Text primary | `#2B2420` | `#EDE4D8` |
| Text secondary | `#5A4F45` | `#C2B5A6` |
| Action default | `#5A4F45` | `#C2B5A6` |
| Lines and inputs | `#8A7D70` | `#8F8274` |
| Error (a negative delta, a chart line) | `#A4161A` | `#FF8A80` |
| Warning (the Companion banner) | `#8A4B00` | `#FFB74D` |
| Success (a positive delta, a chart line) | `#1B6B2F` | `#7FD08E` |

### Contrast

Both palettes meet WCAG 2.1 level AA, checked by a unit test for every pair:

- Text, 4.5:1: text primary and text secondary on background and surface; app bar text on app bar background; drawer
  text on drawer background; text primary and error on drawer background (the highlighted route row, [`web-trade-routes.md`](web-trade-routes.md)); primary on background, surface and drawer background (the marked navigation entry);
  primary contrast text on primary; secondary contrast text on secondary; secondary on background and surface.
- Lines, icons and focus, 3:1: drawer icon on drawer background; action default and lines and inputs on background and
  surface; focus ring: app bar text on app bar background, primary on drawer background, background and surface.
- Error and success on surface and background, 4.5:1 (the colours of the delta in the goods table and of the trade routes' problem figure).
- The lines of the charts take error, success and secondary colours ([`web-charts.md`](web-charts.md), *Colours*), so they
  reuse the pairs above on surface (4.5:1) and meet the 3:1 of the *Lines* level; a unit test checks each line colour at 3:1
  in both themes.
- The Companion banner of the data pages and the start page: its text (the darkened warning colour) 4.5:1 and its icon
  3:1 on the banner's tinted background over the page background.
- The profile switch takes the app bar text colour while it is disabled too (`wwwroot/css/censio.css`), instead of MudBlazor's disabled colour, so its label meets the text level.

### Focus ring

- A control that takes the keyboard focus shows a 2 px outline with a 2 px offset in the primary colour, in the app
  bar in the app bar text colour. It replaces MudBlazor's own focus tint, which reaches only 1.05:1 on the app bar.
  It is defined in `wwwroot/css/censio.css` for everything inside the frame.
- The entries and region groups of the navigation draw the same outline just inside their own edge (offset -2 px), because
  the drawer cuts off what lies beyond its left and right edge.
- The search field of the goods search ([`web-goods.md`](web-goods.md), *Layout*) and the filter fields of the trade routes
  page ([`web-trade-routes.md`](web-trade-routes.md), *Filters*) and of the balance, efficiency and economics pages
  ([`web-filters.md`](web-filters.md)) are the exception: MudBlazor removes the outline from their inputs, and the field's own frame turns 2 px wide in the primary colour instead.

### Motion

- The one animation of our own is the reveal of the chart lines (`wwwroot/css/censio.css`, [`web-charts.md`](web-charts.md),
  *Animation*). The same file switches it off inside `@media (prefers-reduced-motion: reduce)`, so a browser that asks for
  reduced motion draws the lines at once. MudBlazor's own transitions are not changed.

### Typography

- Body text and controls use `"Segoe UI", Roboto, "Helvetica Neue", Arial, sans-serif`; headings `h1` to `h6` use
  `Georgia, "Times New Roman", serif`. Only system fonts are named; no font file is served or fetched.

### Texts

| Element | English | German |
| ------- | ------- | ------ |
| Navigation button (accessible name) | `Open or close the navigation` | `Navigation öffnen oder schließen` |
| Navigation entry of `/` | `Home` | `Startseite` |
| Navigation entry of the region overview | `Regions` | `Regionen` |
| Navigation entry of the goods search | `Goods` | `Waren` |
| Navigation entry of the trade routes | `Trade routes` | `Handelsrouten` |
| Region group, entry of the island list | `Islands` | `Inseln` |
| Region group, entry of the goods balance | `Goods balance` | `Warenbilanz` |
| Region group, entry of the efficiency | `Efficiency` | `Effizienz` |
| Region group, entry of the economics | `Economics` | `Wirtschaft` |
| Region group, entry of the workforce | `Workforce` | `Arbeitskräfte` |
| Start page, welcome sentence | `Censio shows the live state and the history of your Anno 117 game, sent by the Companion.` | `Censio zeigt den aktuellen Stand und den Verlauf Ihres Anno-117-Spiels, gesendet vom Companion.` |
| Start page, section heading | `Latest data` | `Neueste Daten` |
| Start page, link without data | `How to set up the Companion` | `So richten Sie den Companion ein` |
| Start page, card `Regions` / `Regionen` | `Islands, buildings and goods of every region.` | `Inseln, Gebäude und Waren jeder Region.` |
| Start page, card `Goods` / `Waren` | `Find a good and see which islands produce or consume it.` | `Eine Ware finden und sehen, welche Inseln sie produzieren oder verbrauchen.` |
| Start page, card `Trade routes` / `Handelsrouten` | `Routes with their ships, stations and problems.` | `Routen mit ihren Schiffen, Stationen und Problemen.` |
| Island without a name | `Unnamed island` | `Unbenannte Insel` |
| Profile without a name | `Unnamed profile` | `Unbenanntes Profil` |
| Good the catalog does not name | `Good <GUID>` | `Ware <GUID>` |
| Profile switch | `Profile` | `Profil` |
| Profile switch, line for the profiles it does not list | `<n> more profiles` | `<n> weitere Profile` |
| Theme switch in the light theme (accessible name) | `Switch to the dark theme` | `Zum dunklen Design wechseln` |
| Theme switch in the dark theme (accessible name) | `Switch to the light theme` | `Zum hellen Design wechseln` |
| Language switch (accessible name) | `Language` | `Sprache` |
| Language options | `English`, `Deutsch` | `English`, `Deutsch` |
| Button that opens the deletion dialog | `Delete history` | `Verlauf löschen` |
| Deletion dialog, title | `Delete history?` | `Verlauf löschen?` |
| Deletion dialog, text (`<name>` the profile's shown name) | `All data of the profile <name> is removed from the server: its regions, islands, goods, trade routes and history. This cannot be undone.` | `Alle Daten des Profils <name> werden vom Server entfernt: seine Regionen, Inseln, Waren, Handelsrouten und sein Verlauf. Das lässt sich nicht rückgängig machen.` |
| Deletion dialog, buttons | `Cancel`, `Delete` | `Abbrechen`, `Löschen` |
| Deletion dialog, text after a failure | `The history could not be deleted.` | `Der Verlauf konnte nicht gelöscht werden.` |
| Text beside the disabled button | `Deleting needs this page opened by IP address or as localhost, or by a host name the setting AllowedHosts lists.` | `Löschen setzt voraus, dass diese Seite über die IP-Adresse oder localhost geöffnet wurde, oder über einen Hostnamen, den die Einstellung AllowedHosts nennt.` |

The texts come from a table of the application itself (`UiTexts`); the web UI creates no culture and uses no resource
files or request localization, so both languages render in the Docker image, which runs without culture data
([record 0072](../decisions/0072-web-ui-texts-from-an-own-table-without-culture-data.md)). A new page or UI text adds
its English and German text there and to this table, the start page's included; the texts of the data pages are in [`web-pages.md`](web-pages.md), [`web-balance.md`](web-balance.md), [`web-efficiency.md`](web-efficiency.md), [`web-economics.md`](web-economics.md), [`web-filters.md`](web-filters.md), [`web-workforce.md`](web-workforce.md), [`web-goods.md`](web-goods.md) and [`web-trade-routes.md`](web-trade-routes.md), and
those of the charts in [`web-charts.md`](web-charts.md).

### Resources

- A page loads its style sheets, scripts and images only from the server itself, by paths relative to the document base `/` (`<base href="/">` in `App.razor`, so a page at any URL depth loads them): MudBlazor's style
  sheet and script, `css/censio.css`, `js/censio.js` and the Blazor script. No web font, no CDN, no external request.
- The one link to another site is the start page's link to the user guide on GitHub ([`server.md`](server.md)). Nothing
  is requested before a click; it opens in a new tab with `rel="noopener noreferrer"`, so GitHub learns no address of
  the server and the new tab gets no handle on Censio.
- `js/censio.js` offers five functions: `storePreference` writes a preference cookie, `setDocumentLanguage` sets the
  document language, and `utcOffsetMinutes(isoInstant)` gives the browser's UTC offset in minutes at that instant
  (`-new Date(isoInstant).getTimezoneOffset()`, daylight saving included), which the as-of line of the data pages and their
  charts ask for ([`web-pages.md`](web-pages.md), [`web-charts.md`](web-charts.md)); `scrollToElement(id)` brings an element
  into view, and `focusField(id)` focuses an element without scrolling and keeps the keyup of the Enter press that caused the
  focus from reaching it ([`web-trade-routes.md`](web-trade-routes.md)). `utcOffsetMinutes` reads the browser's clock
  settings and catches nothing.
- The charts are MudBlazor's own and add no chart package, script or style beyond MudBlazor's; the rules of our own for them
  are the reveal, the loading height and the legend in `css/censio.css` ([`web-charts.md`](web-charts.md)). A page that
  shows a chart loads nothing from another site either.

## Limits and errors

- A stored value the server does not know, a damaged or overlong value and a value with markup or control characters
  are treated as no choice; the value is neither shown on the page nor logged.
- When the browser does not store a choice made on an open page (the connection to the page was lost or the script
  failed), the page keeps the new theme, language, range or axis and the server writes one `Debug` line,
  `The browser did not store the theme choice.`, `... language choice.`, `... chart range choice.` or `... time axis choice.`; the line names the kind of the choice,
  never its value or the exception text. Nothing is shown to the user.
- The server serves the files of the packages and of the project as static assets in every environment (it loads the
  static web assets manifest itself), so a run from the build output finds MudBlazor's files.

## Related decisions

- [`decisions/0025-mudblazor-and-blazor-apexcharts-light-theme.md`](../decisions/0025-mudblazor-and-blazor-apexcharts-light-theme.md) — MudBlazor is the component library, with a light and a dark theme (its chart part is amended by record 0086).
- [`decisions/0086-charts-drawn-with-mudblazors-own-time-series-chart.md`](../decisions/0086-charts-drawn-with-mudblazors-own-time-series-chart.md) — the charts are MudBlazor's own, not Blazor-ApexCharts.
- [`decisions/0071-web-ui-choices-kept-in-browser-cookies-written-by-a-script.md`](../decisions/0071-web-ui-choices-kept-in-browser-cookies-written-by-a-script.md) — the choices live in cookies, one per choice, written by a script and read at render time; the chart range and axis are two more ([record 0089](../decisions/0089-chart-ranges-wide-ones-as-hourly-means-read-at-request.md)).
- [`decisions/0072-web-ui-texts-from-an-own-table-without-culture-data.md`](../decisions/0072-web-ui-texts-from-an-own-table-without-culture-data.md) — the texts come from an own table, without culture data.
- [`decisions/0081-pages-resolve-resources-against-a-fixed-document-base.md`](../decisions/0081-pages-resolve-resources-against-a-fixed-document-base.md) — pages resolve their resources against the fixed document base `/`.
- [`decisions/0148-region-groups-of-the-navigation-fed-by-the-pages-read.md`](../decisions/0148-region-groups-of-the-navigation-fed-by-the-pages-read.md) — the region groups take their regions from the page's read.

## Not here

- The HTTP surface and the start page's content, states, title, heading and version line: [`server.md`](server.md).
- The data pages, their texts, formats, live updates and the as-of line and banner: [`web-pages.md`](web-pages.md), [`web-balance.md`](web-balance.md), [`web-efficiency.md`](web-efficiency.md), [`web-economics.md`](web-economics.md), [`web-workforce.md`](web-workforce.md), [`web-goods.md`](web-goods.md), [`web-trade-routes.md`](web-trade-routes.md).
- The phone layout: a later feature (#53).
