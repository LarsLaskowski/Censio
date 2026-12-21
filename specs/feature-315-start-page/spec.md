# Spec: Start page as a landing page

Source: Issue #315
Status: Approved by Lead

## Problem

A user who opens Censio at `/` sees only the heading `Censio` and `Version <version>`. The page does not say what the
application shows, whether data has arrived and how old it is, or where to go next. A new user without a connected
Companion finds no hint what to do.

## Scenarios

The page shows, from top to bottom: the heading `Censio`, the welcome sentence, the section *Latest data*, the three
cards, the version line. Its fixed texts:

| Element | English | German |
| ------- | ------- | ------ |
| Welcome sentence | `Censio shows the live state and the history of your Anno 117 game, sent by the Companion.` | `Censio zeigt den aktuellen Stand und den Verlauf Ihres Anno-117-Spiels, gesendet vom Companion.` |
| Section heading | `Latest data` | `Neueste Daten` |
| Link without data | `How to set up the Companion` | `So richten Sie den Companion ein` |
| Card `Regions` / `Regionen` | `Islands, buildings and goods of every region.` | `Inseln, Gebäude und Waren jeder Region.` |
| Card `Goods` / `Waren` | `Find a good and see which islands produce or consume it.` | `Eine Ware finden und sehen, welche Inseln sie produzieren oder verbrauchen.` |
| Card `Trade routes` / `Handelsrouten` | `Routes with their ships, stations and problems.` | `Routen mit ihren Schiffen, Stationen und Problemen.` |

- S1: Given a profile with data, when the user opens `/`, then *Latest data* shows the Companion banner (if its state
  has one), the shown name and the as-of line of the profile whose latest tick is newest, and four labelled figures of
  that tick: `Regions` / `Regionen`, `Islands` / `Inseln`, `Buildings` / `Gebäude`, `Goods in deficit` / `Waren im
  Defizit`. Each is the total of the rows `/regions` shows for that profile (the number of rows, and the sums of the
  columns).
- S2: Given no data, when the user opens `/`, then *Latest data* shows the banner, the no-data text of the data pages
  (`No data yet. The pages fill once the Companion sends data.` / `Noch keine Daten. Die Seiten füllen sich, sobald der
  Companion Daten sendet.`) and the user guide link (N7), whatever the Companion's state; no profile name, as-of line
  or figure.
- S3: Given either state, when the user selects a card (icon, name and description, the whole card one link), then the
  page of the navigation entry of the same name opens: `/regions`, `/goods` or `/trade-routes`.
- S4: Given the open page, when a tick of the newest profile is stored, or a tick makes another profile the newest, or
  the first data arrives, then *Latest data* shows it without a reload.
- S5: Given the open page, when the user switches the language or the theme, then every text of the page except the
  heading and the version line, or its colours, changes at once.

## Errors and edge cases

- E1: The newest profile's data cannot be read: *Latest data* shows the banner and the reload text of the data pages
  (`The data cannot be read right now. Reload the page to try again.` / its German text), no figure and no user guide
  link; the rest of the page stays and `/` answers `200`. As on the data pages it stays so until the page is loaded
  again: a later tick or deletion does not change it (exempt from S4 and E5); the banner still follows.
- E2: A profile without a tick, or none of whose ticks carried an island, counts as no data (S2), as on `/regions`.
- E3: The latest tick has values for no island (after a savegame is loaded): `Buildings` and `Goods in deficit` show
  `–`, never zero; the counts of regions and islands stay.
- E4: A profile without a name, or with the name of another, is shown as the profile switch shows it. A name
  that reads like the version line, plain (`Version 9`) or with markup (`<p>Version 9</p>`), is shown as text and adds
  no second version paragraph.
- E5: The shown profile is deleted: the page shows the next newest profile, or the no-data state.
- E6: The profile's data is still being read, with nothing shown yet: *Latest data* shows the banner and `Loading…` /
  `Wird geladen…`, no name, figure or user guide link; the rest of the page is there already.
- E7: The profile vanishes between the choice of the newest profile and its read: the page shows E6's text, never
  `Not found.`, until the notice of the deletion brings the state of E5.

## Non-functional requirements

- N1: The HTTP surface stays: `GET /` answers `200` without a login, title `Censio`, one `h1` `Censio`, the version
  line a bare `<p>Version <version></p>` on one line of its own and only once, interactive server render mode. The
  existing start page tests and `.github/scripts/image-check.sh` pass unchanged.
- N2: The page uses the profile view the region overview reads and adds no read path; it reads no history, trend or
  trade routes, and a language, theme or banner change reads nothing. It keeps only the view.
- N3: No new setting, endpoint, package, contract field or stored data. The page requests nothing from another host;
  the user guide link is only followed on a click and sends no referrer, so the server's address stays private.
- N4: The page's new elements (every text, icon, card and link outside the banner) use only colour pairs that the
  contrast test of the palettes covers (text 4.5:1, icons and focus 3:1), in both themes; the cards are reachable by
  keyboard and show the focus ring. The banner is the data pages' own, unchanged, and a named exception: its warning
  colours are MudBlazor's defaults, which no contrast test covers.
- N5: Desktop windows: at 1280 px and 2000 px width, with the navigation open, the three cards stand side by side, the
  content stays in the frame's width-limited, centred column, blocks are spaced as on the other pages (`mt-4`), and
  nothing scrolls sideways.
- N6: The page logs nothing. It shows the newest profile's name and figures to anyone who reaches the server, as
  `/regions` already does.
- N7: The user guide link leads to `https://github.com/LarsLaskowski/Censio/blob/main/docs/USER_GUIDE.md`, in English
  with `#companion`, in German with `#companion-1` (the second heading `Companion` of the file). It names `main`, so an
  older server links to the newest guide.

## Acceptance criteria

- AC1: `GET /` keeps title, heading, version paragraph and render mode, with and without data and in both languages,
  and the existing start page tests pass unchanged (N1).
- AC2: The page shows the welcome sentence, the section heading and the card texts of the table in the frame's
  language, and a language switch changes them without a read of the profile (S5, N2).
- AC3: Without data the page shows the no-data text and the user guide link of the language, and no profile name,
  as-of line or figure, also while a Companion is connected (S2, E2).
- AC4: With data the page shows the newest profile's shown name, the as-of line of its latest tick and the four
  figures, equal to the totals of `/regions`, with `–` where no island has values (S1, E3).
- AC5: In every state the page shows three cards, each a single link with the icon, name and address of its
  navigation entry on `/` (S3).
- AC6: An open page shows a new tick of the newest profile, a change of the newest profile, the first data and the
  deletion of the shown profile without a reload, unless its read failed before (S4, E5).
- AC7: The Companion banner shows on the page as on the data pages and follows the Companion's state without a read
  (S1, S2, N2).
- AC8: After a failed read the page shows the reload text without figures or the user guide link, and the heading,
  welcome sentence, cards and version line stay; a later tick does not change that (E1).
- AC9: A profile named `Version 9` and one named `<p>Version 9</p>` are each shown as text, and the release check's
  expression still finds exactly one version, the product's (E4).
- AC10: The page loads no resource from another host, and the user guide link is marked to send no referrer (N3).
- AC11: The page's new elements use only colour pairs the palettes' contrast test covers, in both themes; the banner is
  exempt (S5, N4).
- AC12: At 1280 px and 2000 px width, in both themes and languages, the layout is as N5 says and each card shows the
  focus ring when reached by keyboard (N4, N5).
- AC13: While the first read runs, and when the profile vanishes before its read, *Latest data* shows the loading text
  without name, figures or the user guide link, never `Not found.` (E6, E7).
- AC14: The link has the address of N7 for each language, and `docs/USER_GUIDE.md` has exactly two headings
  `Companion`, the first in its English and the second in its German part (N7).

## Out of scope

- The phone and tablet layout (#53).
- Charts, trends, trade route figures and a list of profiles on the start page.
- A change of the frame, the navigation or the data pages, the banner's colours included (a linked issue).
- N6: it is the existing exposure of the data pages and adds no behavior to test.

## Open questions

- Which suggested content is in? Answered: all five items of the issue. The figure summary is in because the view of the
  region overview already holds its four figures.
- Do the cards carry the newest profile's identity? Answered: no. On `/` the navigation entries lead to `/regions`,
  `/goods` and `/trade-routes`, which follow the newest profile themselves (`docs/areas/web-ui.md`, *Frame*); equal
  addresses are what the issue asks for.
- Link or plain text to the user guide? Answered: a link. The repository is public, the server ships no guide of its
  own, and a followed link is no resource of the page (`docs/areas/web-ui.md`, *Resources*). It is the first link of the
  web UI to another site.
- May the start page show game data without a login? Answered: yes. Record 0006 leaves access to the network for every
  page, and record 0085 kept reading open when it guarded the deletion.

## Area documents

- `docs/areas/server.md`, *Start page*: the page's content and states beside the unchanged HTTP facts and version line.
- `docs/areas/web-ui.md`: the new texts in *Texts*, the user guide link in *Resources*, the pointer in *Not here*.
- `docs/areas/web-pages.md`: `/` as a page that shows and follows the newest profile, with a link to `server.md`; its
  tab title, heading and missing `Not found.` as the exceptions.

Other documents:

- `docs/USER_GUIDE.md`, English and German: the start page sentence of *Run* / *Starten*, and in *Web interface* /
  *Weboberfläche* an entry on the start page, which also says that `Goods in deficit` counts a good once per island that
  lacks it, summed over the islands and regions, so one good can count several times. No further heading `Companion`.
- `README.md` stays true (it names the start page only) and does not change.
- A new decision record: what the start page shows, why the version line stays bare, and that the page now shows game
  data under records 0006 and 0085, where 0006 still says it shows only the version.

## Challenge

- M1, the banner contradicts N4 and AC11: accepted, option (a). N4 and AC11 cover the page's new elements and name the
  banner as an exception. A palette change would alter every data page, so the banner's contrast is measured and, if too
  low, fixed in a linked issue.
- m1, loading and a vanished profile: accepted. E6, E7 and AC13 are new. E7 shows the loading text instead of
  `Not found.`, because the address `/` names nothing that could be missing.
- m2, a failed page stays failed: accepted. E1, AC6 and AC8 say so.
- m3, the user guide targets: accepted. N7 fixes both addresses, AC14 tests them and the headings. The link names `main`,
  because a build without a version (`0.0.0`) has no tag; a guide newer than the server is accepted.
- m4, the link while a Companion is connected: accepted explicitly. It shows in every no-data state, because the same
  section also covers `/pipe` and the game, the usual gap once the Companion is connected. Its text now says
  "set up" instead of "connect", so it is right in both cases.
- m5, missing documents: accepted, see *Other documents*.
- m6, the meaning of `Goods in deficit`: accepted, explained in the user guide.
- m7, record 0085: accepted, cited in *Open questions* and for the new record.

## Amendments

| Criterion | Change | Reason | Step | Decided by |
| --------- | ------ | ------ | ---- | ---------- |
| AC9 | names both forms, `Version 9` and `<p>Version 9</p>`, instead of only a name with markup (E4 likewise) | a plain name in a bare paragraph reads like the version line, which the markup case does not show | 3 | Lead |
