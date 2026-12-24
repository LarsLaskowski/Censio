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
| 9 | Both whole pages meet N4 with the bare anchor, `Delivered by` included | to verify: the measurement of task 6, by the Dev, step 6 | unverified |
| 10 | `MudLink` looks: primary colour, no underline, underlined on hover, focus and active | `MudBlazor.min.css` 9.17.0 (`.mud-link-underline-hover`, `.mud-primary-text`) | confirmed |
| 11 | Without a rule an anchor has the text colour and no underline; the focus outline comes from `.censio-frame :focus-visible` | `MudBlazor.min.css` (`a`), `censio.css` | confirmed |
| 12 | The primary colour has text contrast on the surface, the background and the highlighted row's drawer background | `CensioThemeTests.CensioThemeCreatePalettesMeetContrastLevels` | confirmed |

## Tests per criterion

| AC | Test(s) | Test file |
| -- | ------- | --------- |
| AC1 | `DeliveryCellKnownSourceLinksToIsland` (named, unnamed and markup-like name; exact `href`), `DeliveryCellSharesOneAddressPerIsland` (two routes, one island: the same string instance), `IslandDetailDeliverySourceLinksToIsland` | `DeliveryCellTests.cs`, `IslandDetailTests.cs` |
| AC2 | `TradeRoutesStationsLinkToIslands` (data rows: profile in the address, `/trade-routes`; an island twice in a route, an unnamed one, one only an earlier tick holds; the route cell has no link), `TradeRoutesMarkupStationNameLinksAsText`, `CensioStyleSheetStationLinksLookLikeRouteLinks` (the rules of `censio.css`, and both cells carry the class) | `TradeRoutesTests.cs`, `TradeRoutesTableTests.cs` |
| AC3 | `IslandDetailSectionLinksOtherStationsOnly` (the shown island is named and stands twice in a route: only the shown-island rule keeps it plain), `IslandDetailAddressOfOtherIslandMovesPlainStation` (after a change of the address the earlier island is a link, the new one plain) | `IslandDetailTests.cs` |
| AC4 | `IslandAddressesFindGivesAddressOfKnownIslandOnly` (null, empty and set name; shown island), `DeliveryCellUnknownSourceIsPlainText`, `TradeRoutesUnknownStationBecomesLinkWithTick`, `IslandDetailUnknownStationIsPlainText` | `IslandAddressesTests.cs`, `DeliveryCellTests.cs`, `TradeRoutesTests.cs`, `IslandDetailTests.cs` |
| AC5 | `TradeRoutesTableStationsTextUnchangedAndSeparatorsOutsideLinks`, `DeliveryCellTextUnchangedAndSeparatorsOutsideLinks` (both languages; the text with addresses equals the text without; no link text holds ` → `, `, ` or the prefix) | `TradeRoutesTableTests.cs`, `DeliveryCellTests.cs` |
| AC6 | check: the Dev's measurement (*Measurement*) against each cell of today's *Memory* tables and the 100 ms limit, its values in `docs/areas/web-trade-routes.md`; the Reviewer compares the new tables with N4 | — |

`TradeRoutesTableSharesOneAddressPerIsland` (`TradeRoutesTableTests.cs`, with `FrameRenderer`: two stations of an island
hold the same `href` instance, and a second island's differs) guards AC6's design and carries `AC6`.

## Approach

- **Address rule in one place.** `IslandAddresses` belongs to a profile and, on the island page, the shown island. `Find`
  gives null for a stop without a name (null, not empty) and for the shown island, otherwise the text of
  `PageAddress.IslandLink`, built once per island and kept in a dictionary. It never sees a name's content beyond null.
- **Lifetime.** `DataPageBase.AddressesFor` returns the page's instance and replaces it when the view's profile or island
  differs. It holds at most the known islands of the profile, and lives in the page, not in the view (N4). Both cells of the
  island page get the same instance.
- **Markup.** `TradeRoutesTable` and `DeliveryCell` get a parameter `Addresses`; null shows plain text. In the loop: local
  variables for the stop's name and its address, then either the name alone or `<a href="@address">@name</a>`. No
  `MudLink`, class or other attribute, component or `RenderFragment` per station: each adds to the render tree 52,428
  times. Separators stay texts of their own outside the anchor. `LinkProfile` keeps its meaning (route names).
- **Look.** Class `censio-island-links` on the stations `<td>` and on the `<div>` of each route in `DeliveryCell`. In
  `censio.css`: `.censio-frame .censio-island-links a` with the colour `var(--mud-palette-primary)`, and the same selector
  with `:hover`, `:focus-visible` and `:active` with `text-decoration: underline`. The text size is the cell's.
- **Pages.** `TradeRoutes.razor` passes `Addresses` only, never `LinkProfile`; `IslandDetail.razor` passes it to the table and
  to each `DeliveryCell`.
- **Measurement** (task 6, Dev, after the code is green). Throwaway tests outside the repository, set up as *Memory* of the
  area document describes: its sets, a minimal discarding `Renderer`, Release, one tab per process, three runs. All islands
  are known. Measure `main` and the branch in the same session and report both beside the documented values, so a changed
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
  - *Limits and errors*: the page holds one address per known island, shared by its links; the render tree also grows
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

- `docs/decisions/0142-station-links-as-plain-anchors-sharing-one-address-per-island.md` (Proposed)

## Out of scope / follow-ups

As in [spec.md](spec.md). No follow-up issue.

## Challenge notes

Challenge of plan.md, issue #347 (branch head 99940b1). The plan holds up: 0 major, 2 minor.

I built the plan's design as a throwaway prototype in a scratch clone and ran it. The repository is untouched. The prototype has no `censio.css` rule and did not go through the format or analyzer gates.

**What I checked**
- **Facts 1 to 7, 10 and 11** hold in the code and in `MudBlazor.min.css` 9.17.0. I did not re-check fact 12 (contrast test).
- **Existing tests.** With the links in place, `Censio.Server.Tests` gave 4 failures and 2,072 passes. They match the two tests the plan adapts, in both languages: `IslandDetailSectionListsRoutesThatStop` and `TradeRoutesWithoutFilterRendersSummaryAndTableUnchanged`. I found no third test that needs adapting.
- **Fact 9 (unverified in the plan)** looks achievable. I rendered the whole real pages in a discarding renderer over `PageTestHost` services, one process per run. The island page ran twice, the trade routes page once.

| Page and set, retained MiB (first render / update 1 / update 2) | Without links | With links | N4 limit |
| - | - | - | - |
| Island page, two routes | 49.9 / 52.6 / 54.0 | 89.6 / 92.2 / 93.5 | 99.8 / 105.2 / 108.0 |
| Island page, every route stops | 85.2 / 102.9 / 102.9 to 113.4 | 95.1 / 112.7 / 123.2 | 175.8 / 210.2 / 231.2 |
| Trade routes page, bound set, no filter | 33.5 / 49.1 / 59.2 | 33.6 / 49.2 / 59.2 | 68.0 / 96.8 / 104.0 |

- The two-routes baseline reproduces the documented values, so that comparison is sound.
- On an approximate *distinct* set (52,428 islands, but far fewer goods than the documented set), the links added about 10 MiB: 42.9 to 52.4 at first render.
- Not measured: the *equal name* set, the rows with a filter chosen, and the time of a filter change. Task 6 still has to cover these.

**Minor objections**

1. **minor: record 0142 shows the chosen option as free, but it is not on the island page.** Option 1 says "30.1 MiB for the same table", which holds for the trade routes table only. In the *two routes* case the links add about 40 MiB per tab (49.9 to 89.6), which leaves about 10 MiB under N4. The likely cause is the `DeliveryCell`s, which name up to 227 sources each.
   - Instruction (Dev, with task 6): add this bullet under *Consequences* of `docs/decisions/0142-station-links-as-plain-anchors-sharing-one-address-per-island.md`, using the final measured values: "The links are not free everywhere: at the bounds, an island page whose goods each name hundreds of loading islands retains about 90 MiB instead of 50; the values are in the area document."
   - Instruction (Dev, task 4): add no further attribute, wrapper element or component per source in `DeliveryCell`. Measure the *two routes* set first in task 6, because it is the cell closest to the limit.
   - Why minor: the design meets N4 and no code in the plan changes.

2. **minor: a helper in `DeliveryCellTests` miscounts once sources are links.** `Blocks` (`tests/Censio.Server.Tests/DeliveryCellTests.cs:266`) returns the enclosing block of every `a` in the cell. With `Addresses` set, a route with two known sources is therefore returned three times.
   - Instruction (Tester): in the new `DeliveryCell` tests that pass `Addresses`, select the route's `div`s, or only the first link of each. Do not reuse `Blocks` as it stands. The existing tests pass no `Addresses` and stay valid.
   - Why minor: it affects only how the new tests are written.

The prototype and measurement test are in `/tmp/claude-0/s/070267699368/scratchpad/proto` (test: `/tmp/claude-0/s/070267699368/scratchpad/proto/tests/Censio.Server.Tests/ProtoMeasure.cs`). The Dev can use the test as a starting point for task 6. In that clone `IslandAddresses.Find` returns links only when the environment variable `PL=1` is set, so do not copy that file.

## Security notes

Security plan review, round 1: `spec.md` and `plan.md` of `/home/user/Censio/specs/feature-347-island-links/`, head 99940b1408c4bbd66460163e781d6cce8bfd5223. No blocking findings, 1 non-blocking.

### Checks

- **Tier `standard`: correct.** The change relies on output escaping but does not alter it. It adds no route, listener, header, redirect, stored data or dependency. `AllowedHosts`, deletion and the ingest token are untouched.
- **Security areas touched: complete.** *Logging and showing external data* is the only one. `PageAddress` is called, not changed, and nothing new is logged.
- **Link target.** `PageAddress.IslandLink` formats a `Guid`, an `int` and two `byte` with the invariant culture behind a fixed `/profiles/` prefix (`PageAddress.cs:226-229`). No game text, scheme or host can enter it. The links are plain GET navigation to an existing page.
- **Null versus empty name.** `CreateStop` uses `names.GetValueOrDefault(key)` (`ProfileViewBuilder.cs:382-391`), so null means exactly "unknown island". This confirms facts 2 and 3.
- **Address lifetime.** Bound to profile and shown island, so no link to an earlier profile survives a switch.

### Measurements

I built the design in an export of the head outside the repository: the bare anchor in both components and a dictionary per page. I ran it with `dotnet bin/Release/net11.0/probe.dll <args>`.

**1. Encoding (`markup`).** Both components were rendered through `HtmlRenderer`. The names were a script tag, a quote breakout with `<img onerror>`, `javascript:alert(1)`, `</a><a href=//evil.example>x`, an empty name and null. Output of `TradeRoutesTable`, profile GUID shortened:

```
<a href="/profiles/…/islands/-5/0/255">&lt;script&gt;alert(1)&lt;/script&gt;</a> &#x2192; <a href="/profiles/…/islands/-5/1/255">&quot;&gt;&lt;img src=x onerror=alert(1)&gt;</a> &#x2192; <a href="/profiles/…/islands/-5/2/255">javascript:alert(1)</a> &#x2192; <a href="/profiles/…/islands/-5/3/255">&lt;/a&gt;&lt;a href=//evil.example&gt;x</a> &#x2192; <a href="/profiles/…/islands/-5/4/255">Unnamed island</a> &#x2192; Island 1/2/3
```

`DeliveryCell` encoded the same names the same way. On the interactive path, the three `alert` names in `TradeRoutesTable` are `Text` frames, not `Markup` (`frame Text: <script>alert(1)</script>`).

**2. Resource bound (`plain|links bound|distinct`).** This covers `TradeRoutesTable` alone: 1,024 routes, 52,428 stations, names of 765 characters, one process per run, three runs. Memory was identical in all three.

| Set | Variant | Table and data | After 2 updates | Show all routes, median |
| --- | ------- | -------------- | --------------- | ----------------------- |
| bound | plain | 34.0 MiB | 42.0 MiB | 8 to 10 ms |
| bound | links | 34.0 MiB | 42.0 MiB | 20 to 23 ms |
| distinct | plain | 111.2 MiB | 273.6 MiB | 13 to 15 ms |
| distinct | links | 120.8 MiB | 283.2 MiB | 20 to 39 ms |

- This supports fact 8 for the chosen variant. With 52,428 distinct islands the addresses cost about 10 MiB once and did not grow with updates.
- **Not run:** the whole pages, the *equal name* set and the island page. Fact 9 therefore stays unverified. Task 6 with its escalation to the Lead covers it, which is acceptable because no security property depends on it.
- `TradeRoutesTableSharesOneAddressPerIsland` pins the sharing that the bound rests on.

### Findings

**[NON-BLOCKING, verbatim] The stated upper bound of the retained addresses is false after a history deletion.**

- **Where:** `/home/user/Censio/docs/decisions/0142-station-links-as-plain-anchors-sharing-one-address-per-island.md`, *Consequences*, second item. The same claim is in `plan.md`, *Approach*, *Lifetime* ("at most the known islands of the profile").
- **Defect:** by reading, `AddressesFor` replaces its instance only when a view of another profile or island arrives. After a deletion the open page gets no view (`ShowRead` calls `Show(PageMode.NotFound, null)`), so the instance stays. If the same profile identity is sent again with other islands, `IsFor` is true and the new addresses join the old ones. The page then holds more than the profile's islands.
- **Impact:** low. Filling it needs the ingest token (or the token switched off), and island lists without a bound are already an accepted risk (`docs/areas/server-state.md`, *Memory*). Only the claim is wrong, so no code change is needed.
- **Fix:** replace the second *Consequences* item of record 0142 with:

```
- A page keeps an address for each known island it has shown until it shows another profile or island: at most the
  islands its profile has had while the page was open, those from before a deletion of its history included.
```

The planned sentence in *Limits and errors* of `web-trade-routes.md` should not claim the tighter bound either.

Recommendation: fix now
