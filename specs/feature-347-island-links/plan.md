# Plan: Island names in the trade route views link to the island page

Source: Issue #347, [spec.md](spec.md)
Tier: standard — the pages show new links; no security control, route, dependency or stored data changes.
Security areas touched: Logging and showing external data (`TradeRoutesTable`, `DeliveryCell`, `TradeRoutes`: names from the game beside a link address)

## Problem / root cause

See *Problem* of [spec.md](spec.md).

## Verified facts

| # | Claim | Evidence | Status |
| - | ----- | -------- | ------ |
| 1 | Station and source names are plain text; the page and the section share one table | `TradeRoutesTable.razor` (`PageNames.Station`), `DeliveryCell.razor`; used by `TradeRoutes.razor` and `IslandDetail.razor` | confirmed |
| 2 | `TradeRouteStop.Name` is null exactly when the island has no page | `ProfileViewBuilder.Build`: `names` feeds `CreateRegions` and `CreateStop`; `IslandDetail.IsKnown` asks the regions | confirmed |
| 3 | An island with an empty name has a stop name that is empty, not null | `CreateStop` (`GetValueOrDefault`), `PageNames.Station` | confirmed |
| 4 | `Delivered by` never names the shown island | `ProfileViewBuilder.FindSources` skips it | confirmed |
| 5 | `ProfileView.Island` is null on the trade routes page and the shown island on the island page | `ReadOnceAsync` passes the island of `ResolveTarget`; `Build` stores it | confirmed |
| 6 | Route names are links only with `LinkProfile`, which the trade routes page leaves unset | `TradeRoutesTable.razor`, `TradeRoutes.razor` | confirmed |
| 7 | Both pages read again on a new tick | `DataPageBase`: the notice handler skips only Companion notices, and trade-route ones on pages that do not follow them | confirmed |
| 8 | Table alone, 52,428 stations: text 30.1 MiB, `MudLink` 250.3, anchor with classes and own address 67.5, bare anchor with shared address 30.1; showing all routes again 7 to 14, 241 to 341, 43 to 60, 22 to 32 ms | the Devil's Advocate's throwaway measurement, spec challenge, two runs | confirmed |
| 9 | Both whole pages meet N4 with the bare anchor, `Delivered by` included | to verify: the measurement of task 6, every cell and the filter time, by the Dev, step 6; a prototype met N4 on the island page (*two routes* 89.6 to 93.5 MiB of 99.8 to 108.0) and with the bound set | unverified |
| 10 | `MudLink` looks: primary colour, no underline, underlined on hover, focus and active | `MudBlazor.min.css` 9.17.0 (`.mud-link-underline-hover`, `.mud-primary-text`) | confirmed |
| 11 | Without a rule an anchor has the text colour and no underline; the focus outline comes from `.censio-frame :focus-visible` | `MudBlazor.min.css` (`a`), `censio.css` | confirmed |
| 12 | The primary colour has text contrast on the surface, the background and the highlighted row's drawer background | `CensioThemeTests.CensioThemeCreatePalettesMeetContrastLevels` | confirmed |

## Tests per criterion

| AC | Test(s) | Test file |
| -- | ------- | --------- |
| AC1 | `DeliveryCellKnownSourceLinksToIsland` (named, unnamed and markup-like name; exact `href`), `DeliveryCellSharesOneAddressPerIsland` (two routes, one island: the same string instance), `IslandDetailDeliverySourceLinksToIsland` | `DeliveryCellTests.cs`, `IslandDetailTests.cs` |
| AC2 | `TradeRoutesStationsLinkToIslands` (data rows: profile in the address, `/trade-routes`; an island twice in a route, an unnamed one, one only an earlier tick holds; the route cell has no link), `TradeRoutesMarkupStationNameLinksAsText`, `CensioStyleSheetStationLinksLookLikeRouteLinks` (the rules of `censio.css`, and both cells carry the class) | `TradeRoutesTests.cs`, `TradeRoutesTableTests.cs` |
| AC3 | `IslandDetailSectionLinksOtherStationsOnly` (the shown island is named and stands twice in a route: only the shown-island rule keeps it plain), `IslandDetailAddressOfOtherIslandMovesPlainStation` (after a change of the address the earlier island is a link, the new one plain) | `IslandDetailTests.cs` |
| AC4 | `IslandAddressesFindGivesAddressOfKnownIslandOnly` (null, empty and set name; shown island), `DeliveryCellUnknownSourceIsPlainText`, `TradeRoutesUnknownStationBecomesLinkWithTick`, `IslandDetailUnknownStationIsPlainText`, `IslandDetailUnknownStationBecomesLinkWithTick` (section and `Delivered by`) | `IslandAddressesTests.cs`, `DeliveryCellTests.cs`, `TradeRoutesTests.cs`, `IslandDetailTests.cs` |
| AC5 | `TradeRoutesTableStationsTextUnchangedAndSeparatorsOutsideLinks`, `DeliveryCellTextUnchangedAndSeparatorsOutsideLinks` (both languages; the text with addresses equals the text without; no link text holds ` → `, `, ` or the prefix) | `TradeRoutesTableTests.cs`, `DeliveryCellTests.cs` |
| AC6 | check: the Dev's measurement (*Measurement*) against each cell of today's *Memory* tables and the 100 ms limit, its values in `docs/areas/web-trade-routes.md`; the Reviewer compares the new tables with N4 | — |

`TradeRoutesTableSharesOneAddressPerIsland` (`TradeRoutesTableTests.cs`, with `FrameRenderer`: two stations of an island
hold the same `href` instance, and a second island's differs) guards AC6's design and carries `AC6`.

## Approach

- **Address rule in one place.** `IslandAddresses` belongs to a profile and, on the island page, the shown island. `Find`
  gives null for a stop without a name (null, not empty) and for the shown island, otherwise the text of
  `PageAddress.IslandLink`, built once per island and kept in a dictionary. It never sees a name's content beyond null.
- **Lifetime.** `DataPageBase.AddressesFor` returns the page's instance and replaces it when the view's profile or island
  differs. It holds at most the islands the profile has had while the page was open, those from before a deletion of its history
  included (a deletion shows no view, so the instance stays), and lives in the page, not in the view (N4). Both cells of the
  island page get the same instance.
- **Markup.** `TradeRoutesTable` and `DeliveryCell` get a parameter `Addresses`; null shows plain text. In the loop: local
  variables for the stop's name and its address, then either the name alone or `<a href="@address">@name</a>`. No
  `MudLink`, class or other attribute, component or `RenderFragment` per station: each adds to the render tree 52,428
  times, and in `DeliveryCell` per source, where the margin to N4 is smallest. Separators stay texts of their own outside the anchor. `LinkProfile` keeps its meaning (route names).
- **Look.** Class `censio-island-links` on the stations `<td>` and on the `<div>` of each route in `DeliveryCell`. In
  `censio.css`: `.censio-frame .censio-island-links a` with the colour `var(--mud-palette-primary)`, and the same selector
  with `:hover`, `:focus-visible` and `:active` with `text-decoration: underline`. The text size is the cell's.
- **Pages.** `TradeRoutes.razor` passes `Addresses` only, never `LinkProfile`; `IslandDetail.razor` passes it to the table and
  to each `DeliveryCell`.
- **Measurement** (task 6, Dev, after the code is green). Throwaway tests outside the repository, set up as *Memory* of the
  area document describes: its sets, a minimal discarding `Renderer`, Release, one tab per process, three runs. All islands
  are known. The island page's *two routes* set comes first: it is the closest to N4. Measure `main` and the branch in the same session and report both beside the documented values, so a changed
  runtime is not taken for the links. Every row of the trade routes page's retained table and filter-change row, and of
  the island page's table; the derived views too. A cell over N4 goes to the Lead (mode `decide`) before the document is
  written.

Early draft PR: no

## Options considered

Weighed in [record 0142](../../docs/decisions/0142-station-links-as-plain-anchors-sharing-one-address-per-island.md):

1. Bare anchor, look from the cell, address shared per island (chosen).
2. `MudLink` as elsewhere: about 220 MiB more at the bounds, over N4.
3. Anchor with MudLink's classes and its own address: about 37 MiB more, a tab of about 71 MiB against a limit of 68.
4. A limit on linked stations: contradicts N3.
5. Address on `TradeRouteStop`: the derived view grows, against N4.

Also: passing `LinkProfile` on the trade routes page would turn its route names into links to the page itself (AC2). A
dictionary per component instead of per page would repeat it in up to 500 `DeliveryCell`s.

## Affected projects and types

| Project | Type / file | Change |
| ------- | ----------- | ------ |
| `Censio.Server` | `IslandAddresses.cs` | new |
| `Censio.Server` | `Components/Pages/DataPageBase.cs` | the page's instance and `AddressesFor` |
| `Censio.Server` | `Components/TradeRoutesTable.razor`, `.razor.cs` | parameter, links, cell class |
| `Censio.Server` | `Components/DeliveryCell.razor`, `.razor.cs` | parameter, links, class |
| `Censio.Server` | `Components/Pages/TradeRoutes.razor`, `Components/Pages/IslandDetail.razor` | pass the addresses |
| `Censio.Server` | `wwwroot/css/censio.css` | the two rules |

## Signatures (for the Dev's skeleton)

In `src/Censio.Server/IslandAddresses.cs`, namespace `Censio.Server`:

- `public sealed class IslandAddresses`
- `public IslandAddresses(Guid profileId, IslandKey? shownIsland)`
- `public string? Find(TradeRouteStop stop)`
- `public bool IsFor(Guid profileId, IslandKey? shownIsland)`

In `DataPageBase`:

- `protected IslandAddresses AddressesFor(ProfileView view)`

In `TradeRoutesTable` and in `DeliveryCell`, each a component parameter:

- `public IslandAddresses? Addresses { get; set; }`

The skeleton's `Find` returns null and `IsFor` false; markup, pages and style sheet stay as they are until step 6. The
skeleton rewrites `DataPageBase.cs`, `TradeRoutesTable.razor.cs` and `DeliveryCell.razor.cs`.

## Test files

New: `tests/Censio.Server.Tests/IslandAddressesTests.cs`, `tests/Censio.Server.Tests/TradeRoutesTableTests.cs`. Extended:
`DeliveryCellTests.cs`, `TradeRoutesTests.cs`, `IslandDetailTests.cs`, `TradeRoutesFilterTests.cs`.

No signature changes for existing callers. The Tester adapts two existing tests:

- `IslandDetailTests.IslandDetailSectionListsRoutesThatStop`: its `tbody a` becomes the links of the first column
  (`tbody td:first-child a`), with the same expected addresses.
- `TradeRoutesFilterTests.TradeRoutesWithoutFilterRendersSummaryAndTableUnchanged`: the table rendered alone gets
  `Addresses` for the profile, since it is compared with the page's markup.

`DeliveryCellTests.Blocks` returns the block of every link, so a route with linked sources comes back once per link: the new
tests that pass `Addresses` select the route `div`s instead. The existing tests pass none and stay as they are.

Files no unit test can cover: `censio.css` is read as text by its test; no coverage exclusion.

## Areas

- `docs/areas/web-trade-routes.md (+230 words)`: 3,342 words today, so no split.

## Documentation updates

All by the Dev, once the code is green:

- `docs/areas/web-trade-routes.md (+230 words)`:
  - *Scope*: the links include those to the islands.
  - *Behavior*, stations cell: each station links to its island's page; plain text for a station neither the island list
    nor the latest tick names; route names of this page are plain text.
  - *Island list and island page*: the section's sentence on route name links adds the stations, the shown island plain;
    the `Delivered by` bullet adds the links; the naming bullet the unknown island.
  - *Links and highlight*: the address `/profiles/{profile}/islands/{session}/{island}/{area}` and the look.
  - *Limits and errors*: the page holds one address per known island it has shown, shared by its links, with the bound of
    *Lifetime* above, not "the islands of the profile"; the render tree also grows
    with the links.
  - *Memory*: the tables with the new values and the stated runtime; the prose figures that repeat a tab's size (the later
    updates, six open tabs) measured again or marked as measured before the links.
  - *Related decisions*: record 0142.
- `docs/USER_GUIDE.md`: *Regions and islands* and *Trade routes*, and *Regionen und Inseln* and *Handelsrouten*: an island name
  in `Delivered by` / `Geliefert von` and in the stations opens the island's page.

Swept without a hit to change: `README.md` (names the views, no links), `docs/ARCHITECTURE.md`,
`docs/areas/web-pages.md` (the island detail points to the trade routes document), `docs/areas/README.md`. For
`.squad/project.md` nothing: the touched components are listed there already. No changelog file exists.

## Architecture check

No guarantee of `.squad/project.md` is touched: no route, message, stored data or outbound call changes.

## Security considerations

- [x] Limits on parsed input: no limits; nothing new is parsed.
- [x] Exceptions that reach a user-visible message: none.
- Names stay Razor text, encoded, also inside the anchor (markup tests of AC1 and AC2). The `href` is built from a `Guid`, an
  `int` and two `byte` values by `PageAddress.IslandLink`, so no name or other text from the game can reach it.
- Resource use: more markup per station with the same number of stations; N4 bounds it. Open tabs stay unlimited, the
  accepted risk of record 0097.

## Decision records

- `docs/decisions/0142-station-links-as-plain-anchors-sharing-one-address-per-island.md` (Proposed):
  written by the Lead, complete now. The Dev does not edit it. If task 6 finds values that contradict its *Consequences*
  (an island page far from 90 MiB in *two routes*), the Dev reports them and the Lead corrects the record in mode `decide`.

## Out of scope / follow-ups

As in [spec.md](spec.md). No follow-up issue.

## Challenge

Devil's Advocate, mode `plan`: 0 major, 2 minor. The prototype confirmed that no third existing test needs adapting.

1. **Record 0142 shows the chosen option as free, but the island page pays for it.** Accepted: the Lead has written the bullet
   under *Consequences* of the record now, with the prototype's values and a pointer to the area document for the final
   ones. It is not a task of the Dev, who cannot edit records; *Decision records* says what happens when task 6 finds
   other values. *Approach* rules out anything extra per source, and task 6 measures *two routes* first.
2. **`Blocks` in `DeliveryCellTests` miscounts once sources are links.** Accepted: *Test files* tells the Tester to select the
   route `div`s in the new tests.

The Dev may start task 6 from the prototype's test
(`/tmp/claude-0/s/070267699368/scratchpad/proto/tests/Censio.Server.Tests/ProtoMeasure.cs`), but copies no production file
from that clone: its links depend on an environment variable.

## Security review

Security, round 1: approved, one non-blocking finding.

1. **The stated bound of the retained addresses is false after a history deletion.** Accepted and fixed now: record 0142 has
   Security's wording, *Lifetime* in *Approach* states the same bound, and the planned sentence of `web-trade-routes.md`
   follows it. No code change: clearing the instance on a deletion would guard a case that needs the ingest token and is
   within the accepted risk of unbounded island lists (`docs/areas/server-state.md`).
