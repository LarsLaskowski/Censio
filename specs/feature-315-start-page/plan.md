# Plan: Start page as a landing page

Source: Issue #315 | [spec.md](spec.md)
Tier: standard — the page's behavior changes and it touches two security areas, but no security control, route or access rule is created, changed or removed: `/` exists without login, and what it newly shows is already readable at `/regions`.
Security areas touched: Network exposure (`/` now shows the newest profile's name and figures, and links to another site); Logging and showing external data (a profile name from the Companion is shown on one more page)

## Problem / root cause

The start page shows only its heading and the version; see *Problem* in [spec.md](spec.md).

## Verified facts

| # | Claim | Evidence | Status |
| - | ----- | -------- | ------ |
| 1 | `Home.razor` has no code-behind and no data; nothing but the router uses it | `src/Censio.Server/Components/Pages/Home.razor`; no `Render<Home>` in `tests/` | confirmed |
| 2 | `DataPageBase` gives everything the page needs unchanged: following the newest profile, the modes, one read per notice, no reaction to `Companion` and `TradeRoutes` notices, no retry after `Failed` | `DataPageBase.cs`: `FollowsNewestProfile`, `StatusText`, `OnStateChanged`, `ReadAfterNoticeAsync` | confirmed |
| 3 | The view holds the four figures: regions, their islands, and `KeyFigures` per region, `null` when no island has values | `ProfileView.cs`, `RegionView.cs`, `ProfileViewBuilder.CreateRegion` | confirmed |
| 4 | The newest profile is always one of the held profiles, so its read is normally answered from memory, also while prerendering | `ServerState.NewestProfile`; `PageReader.ReadAsync` | confirmed |
| 5 | A deletion always sends a `Profile` notice after the removal, so the `NotFound` mode of E7 ends by itself | `ServerState.DeleteProfileAsync` | confirmed |
| 6 | On `/` the navigation entries lead to `/regions`, `/goods`, `/trade-routes`, given by `PageAddress.*EntryLink` | `MainLayout.razor.cs:199-203`, `PageAddress.cs` | confirmed |
| 7 | The release check reads lines with `<p>Version …</p>`; the resource test reads only `link[href]`, `script[src]`, `img[src]` | `ProgramTests.cs:480-505`, `:964-970`; `image-check.sh:221-224` | confirmed |
| 8 | MudBlazor 9.16.0: `.mud-container` is centred, its `lg` limit is 1280 px; `.mud-paper` sets text primary on surface; a plain `a` has the text primary colour and no underline | `MudBlazor.min.css` of the NuGet package, read | confirmed |
| 9 | The frame's `MudContainer` uses the `lg` limit by default, and the layout of N5 results | to verify: the browser check of AC12, by the Reviewer in step 8 | unverified |
| 10 | GitHub gives the two headings the anchors `companion` and `companion-1` | the rendered page of `docs/USER_GUIDE.md` on `main`, fetched: ids `user-content-companion`, `user-content-companion-1` | confirmed |
| 11 | `web-pages.md` speaks of "eleven routes", its table has 14; `server.md` line 46 leaves out `/goods` | both files, read | confirmed |

## Tests per criterion

| AC | Test(s) | Test file |
| -- | ------- | --------- |
| AC1 | `ProgramGetRootWithDataKeepsTitleHeadingAndVersion` (English and German; also pins the interactive marker), and the existing start page tests, unchanged | `tests/Censio.Server.Tests/ProgramTests.cs` |
| AC2 | `HomeShowsFixedTextsInLanguage`, `HomeLanguageSwitchChangesTextsWithoutRead` | `tests/Censio.Server.Tests/HomeTests.cs` |
| AC2 | `UiTextsStartPageTextsMatchSpec` (deferred, see *Signatures*) | `tests/Censio.Server.Tests/UiTextsTests.cs` |
| AC3 | `HomeWithoutProfileShowsNoDataTextAndGuideLink` (both languages), `HomeProfileWithoutTickShowsNoData`, `HomeTickWithoutIslandShowsNoData`, `HomeConnectedCompanionWithoutDataKeepsGuideLink` | `tests/Censio.Server.Tests/HomeTests.cs` |
| AC4 | `HomeShowsNewestProfileWithAsOfAndFigures` (two regions, two profiles), `HomeUnnamedProfileShowsNameOfProfileSwitch`, `HomeTickWithoutValuesShowsDashNotZero` | `tests/Censio.Server.Tests/HomeTests.cs` |
| AC5 | `HomeShowsCardsWithLinksOfNavigation` (no data, data, failed read) | `tests/Censio.Server.Tests/HomeTests.cs` |
| AC6 | `HomeTickOfNewestProfileUpdatesFigures`, `HomeFollowsNewestProfile`, `HomeFirstTickReplacesNoDataText`, `HomeDeletedProfileShowsNextProfileThenNoData` | `tests/Censio.Server.Tests/HomeTests.cs` |
| AC7 | `HomeCompanionNoticeChangesBannerWithoutRead` | `tests/Censio.Server.Tests/HomeTests.cs` |
| AC8 | `HomeReadFailureShowsReloadTextAndKeepsRestOfPage`, `HomeReadFailureIsNotRetriedOnTick` | `tests/Censio.Server.Tests/HomeTests.cs` |
| AC9 | `ProgramGetRootWithVersionLikeProfileNameShowsTextAndOneVersion` (two cases: `Version 9`, `<p>Version 9</p>`) | `tests/Censio.Server.Tests/ProgramTests.cs` |
| AC10 | `HomeGuideLinkSendsNoReferrer`; existing `ProgramGetRootLoadsResourcesOnlyFromOwnOrigin` | `tests/Censio.Server.Tests/HomeTests.cs` |
| AC11 | `HomeNewElementsUseCoveredColourClasses`; the pairs themselves: existing `CensioThemeTests` | `tests/Censio.Server.Tests/HomeTests.cs` |
| AC12 | manual: the Reviewer, in its round, on a Release build of the branch head in headless Chromium (cases below) | — |
| AC13 | `HomeWaitingReadShowsLoadingOnlyInLatestData`, `HomeVanishedProfileShowsLoadingNotNotFound` | `tests/Censio.Server.Tests/HomeTests.cs` |
| AC14 | `PageAddressUserGuideCompanionLinkNamesSectionOfLanguage` | `tests/Censio.Server.Tests/PageAddressTests.cs` |
| AC14 | `UserGuideHasOneCompanionHeadingPerLanguage`, `RepositoryDocumentNormalizeReplacesCrLf` | `tests/Censio.Server.Tests/RepositoryDocumentTests.cs` |

- Read states that the server state cannot produce (failed, held, unknown) use `FakeProfileStateSource`; the tick that makes
  the profile the newest is stored in the host's state.
- `HomeNewElementsUseCoveredColourClasses`: outside `.mud-alert`, the only palette text class on the page is
  `mud-primary-text` (icons and guide link), each card carries `mud-paper`, and no element has a `style` with a colour.
- The AC9 test finds the name, encoded, in the element `censio-start-profile` of the response of `GET /`, and exactly one
  match of the release check's expression in the whole response, whose version is the product's.
- AC12 cases: widths 1280 and 2000 px, light and dark, English and German, navigation open, without data and with data
  (a database file seeded by a scratch test through `PageTestHost` with `databaseFile`). For each: three cards in one row, equal
  height, content column centred, `scrollWidth` not above `clientWidth`, gaps of 16 px; the focus ring on each card by
  Tab. With data, one more profile name: 1,024 letters without a space, which wraps and widens nothing.
  Scratch files stay outside the repository.

## Approach

`Home` becomes a data page (`@inherits DataPageBase`, code-behind `Home.razor.cs`) that follows the newest profile;
`DataPageBase`, `DataStatus`, `PageReader` and `ProfileViewBuilder` stay unchanged. Its `AddressKey` is a constant,
`ResolveTarget` gives the newest profile or `NoData`, as `Regions` does without a picked profile, and `IsKnown` is true.

Layout, top to bottom:

1. `<h1>` as today, then the welcome sentence as `<p>`.
2. `<section class="mt-4">`: `<h2>` (`mud-typography-h5`) `Latest data`; with a ready view the profile name (`ProfileLabel`) as
   `<p class="censio-start-profile">`, never a bare `<p>` (rule below); `<DataStatus AsOf="View?.AsOf" />` in every mode,
   so name, banner and as-of line stand in the order of the region overview. Then either the status text as `<p>`, or the figures: a row `censio-start-figures mt-4` of four
   `censio-summary-figure` blocks, value (`mud-typography-h5`) before label (`mud-typography-body1`), in the order of S1.
   Status text: `StatusText`, but the loading text for `PageMode.NotFound` (E7).
   Only in `PageMode.NoData` a `<p>` with the guide link follows.
3. `<div class="censio-cards mt-4 mb-4">` with three `StartCard` components in the order of the navigation.
4. `<p>Version …</p>` exactly as today, alone on its source line, last.

- **No external text in a bare `<p>` on `/`.** The release check takes the first `<p>Version …</p>` of the page, and
  encoding does not change a name such as `Version 9.9.9`. So the element of every text that comes from outside carries a
  class; on this page that is the profile name alone. Bare paragraphs hold only fixed texts, the as-of line and the version.
- **Figures.** Regions: `Regions.Count`; islands: the sum of `Islands.Count`; buildings and goods in deficit: the sums over
  the regions with figures, `null` (shown `–` by `PageFormat.Count`) when none has. One private helper in `Home` sums a
  selected figure. Labels: `RegionsEntry`, `ColumnIslands`, `ColumnBuildings`, `ColumnGoodsInDeficit`; no new texts.
- **Card.** `StartCard` renders one `<a class="censio-card mud-paper mud-elevation-1 pa-4">` with a `MudIcon`
  (`Color.Primary`), the name as `<h2>` (`mud-typography-h6`) and the description as `<p>` (`mud-typography-body2`). Icons
  are those of the navigation (`Map`, `Search`, `DirectionsBoat`); addresses come from `PageAddress.RegionsEntryLink(null)`,
  `GoodsEntryLink(null)`, `TradeRoutesEntryLink(null)`, so they cannot drift from the navigation's.
- **Guide link.** A plain `<a class="censio-guide-link mud-primary-text" target="_blank" rel="noopener noreferrer">`, opened in a new tab so that Censio stays open.
- **CSS** (`censio.css`): `.censio-start-figures` joins the selector of `.censio-route-summary`; `.censio-cards` is a grid
  `repeat(auto-fit, minmax(16rem, 1fr))` with a 16 px gap, which needs no viewport breakpoint (992 px of content at a
  1280 px window hold three cards); `.censio-card` is a block that underlines its heading on hover;
  `.censio-guide-link` is underlined; `.censio-start-profile` has `overflow-wrap: anywhere`, since a name may have 1,024
  bytes without a space (N5). No new colour, no animation. The focus ring is the frame's.
- The page passes the read token of `DataPageBase`, keeps only the view and logs nothing (N2, N6).

The *Image build check* of `.squad/stack.md` runs before the review (new `.razor` files, changed style sheet), by the Dev.

Early draft PR: no

## Options considered

1. `Home` as a further `DataPageBase` page (chosen): live updates, cancellation, gate and failure behavior exist and are tested.
2. A static `Home` with a child component that reads by itself: a second implementation of what `DataPageBase` does.
3. Welcome text and cards only, without data: no new exposure, but the page would not say whether data arrives, the core of
   the issue.
4. `/` redirects to `/regions`: breaks the fixed HTTP surface (title, heading, version line).
5. Cards with the newest profile's identity in the address: differ from the navigation on `/`, and an open page would
   pin a profile that is no longer the newest.
6. `MudGrid` with `md`/`lg` items instead of a CSS grid: its breakpoints follow the window, not the column beside the
   navigation.
7. A virtual `StatusText` in `DataPageBase` for E7: changes the base of every data page for one mode of one page.

## Affected projects and types

| Project | Type / file | Change |
| ------- | ----------- | ------ |
| Censio.Server | `Components/Pages/Home.razor`, `Home.razor.cs` (new) | the page |
| Censio.Server | `Components/StartCard.razor`, `StartCard.razor.cs` (new) | one card |
| Censio.Server | `UiTexts.cs` | six texts in both languages |
| Censio.Server | `PageAddress.cs` | the guide address |
| Censio.Server | `wwwroot/css/censio.css` | the rules above |

## Signatures (for the Dev's skeleton)

In `UiTexts`, each a property with its English and German text of the spec's table:

- `StartWelcome { get; init; }`, public required string
- `StartLatestData { get; init; }`, public required string
- `StartCompanionSetup { get; init; }`, public required string
- `StartRegionsText { get; init; }`, public required string
- `StartGoodsText { get; init; }`, public required string
- `StartTradeRoutesText { get; init; }`, public required string

In `PageAddress`:

- `public static string UserGuideCompanionLink(UiLanguage language)`

In `StartCard`, each a required component parameter (attributes Parameter and EditorRequired, empty by default):

- `Icon { get; set; }`, public string
- `Href { get; set; }`, public string
- `Name { get; set; }`, public string
- `Description { get; set; }`, public string

The skeleton holds the six texts for real, so UiTextsStartPageTextsMatchSpec is deferred to step 6. StartCard.razor is
empty in the skeleton. Home stays as it is until step 6: an inherited page that throws would break the existing tests of
GET /, and the new tests compile against it and fail on its markup. UserGuideHasOneCompanionHeadingPerLanguage
and RepositoryDocumentNormalizeReplacesCrLf pass at once (a pin of the guide, a test helper) and are deferred too, as
are the AC1 and AC9 tests where they already pass.

## Test files

`HomeTests.cs` (new), `RepositoryDocumentTests.cs` (new) with its helper `RepositoryDocument.cs` (new: finds the
repository root from the test's base directory upwards by `Censio.slnx`, reads a document and normalizes `\r\n`), and
additions to `ProgramTests.cs`, `PageAddressTests.cs`, `UiTextsTests.cs`, all in `tests/Censio.Server.Tests/`, by the Tester.
`StartCard` is covered through `HomeTests`; it has no test class of its own.

Existing test call sites of changed signatures: none.

Files no unit test can cover: none that count for coverage (`censio.css` is checked in AC12).

## Areas

- `docs/areas/server.md (+350 words)`: *Start page* gets the content, the states and the figures; the fixed HTTP facts stay.
- `docs/areas/web-ui.md (+170 words)`: the texts, the guide link, the new exception in *Contrast*.
- `docs/areas/web-pages.md (+60 words)`: the start page as a further page that follows the newest profile.
- `docs/areas/server-state.md (+4 words)`: who shows the newest profile.

## Documentation updates

By the Dev, once the code is green, unless named otherwise:

- `docs/areas/server.md`: *Start page*: why the profile name's element is not a bare `<p>` (the release check reads the first
  bare version paragraph, and a profile can be named like one) and the rule for further external text;
  order of the blocks, states (data, no data, loading, failed until reload, vanished profile), figures as the totals of the region overview, card addresses, guide link on `main`, no read beyond
  the overview's, nothing logged; texts by link to `web-ui.md`, as-of line, banner and live updates by link to `web-pages.md`. Line 46: add
  `/goods`, missing today. *Limits and errors*: the as-of line of `/` asks for the browser's offset too. *Related decisions*: 0132.
- `docs/areas/web-ui.md`: the six texts in *Texts*, with the sentence on where page texts live; *Resources*: the guide link is the
  one link to another site, opened by a click, without a referrer; *Contrast*: the Companion banner keeps MudBlazor's warning colours,
  which no test covers (link the follow-up issue); *Not here*: the start page's content is in `server.md`.
- `docs/areas/web-pages.md`: under the route table one item: `/` shows and follows the newest profile too, by the rules of
  this document, except title, heading and `Not found.`, link to `server.md`; "Eleven routes show data" and "one of the
  eleven routes" lose the wrong number (fact 11); the tab-title sentence excepts the start page.
- `docs/areas/server-state.md`: the `NewestProfile` sentence names the start page beside the data pages.
- `docs/areas/README.md`: the scope cells of `server` (the start page with its content) and `web-ui` (the start page's texts).
- `docs/USER_GUIDE.md`, English and German: the start page sentence of *Run* / *Starten* (status and version); in *Web interface* /
  *Weboberfläche* a first bullet **Start page** / **Startseite** with the content, the no-data link and what `Goods in deficit` counts, as
  the spec says. No new heading `Companion`.
- `docs/ARCHITECTURE.md`: no change; its sentence on the start page and the data pages without login stays true. `README.md`: no
  change. `SECURITY.md`: no change, it lists the start page.
- `docs/UNIT_TESTS.md` (Tester): *Tests that read repository documents* names `RepositoryDocument`, the helper to use.
- `.squad/project.md (+2 words)` (Orchestrator, exact text): in *Logging and showing external data*, insert `` `Home`, `` before `` `Regions`, ``.

## Architecture check

Plain HTTP, the start page without login and `/health` revealing only its status (record 0006) stay. The page shows only what
`/regions` shows to the same reader. The deletion and its host rule (record 0085) are not on this page.

## Security considerations

- [x] Limits on parsed input: no limits; the page parses no input. The browser's offset is bounded in `BrowserOffset` as on every data page.
- [x] Exceptions reaching the user: none. A failed read shows the fixed reload text; the state logs the exception.
- The profile name is untrusted (it comes from the Companion) and is rendered as Razor text only, never as `MarkupString`, and in
  an element with a class, never a bare `<p>`: encoding alone does not stop a name `Version 9.9.9` from being read as the
  version. AC9 tests both forms against the release check's expression.
- A DNS-rebinding page can now read the newest profile's name and figures from `/`, as it can from `/regions` (records 0006, 0085).
- The guide link is a constant address with `noopener noreferrer`, so GitHub learns no server address and the new tab
  gets no handle on Censio.
- Each open start page costs one view build per tick, like an open `/regions`; no read of the database for a held profile.

## Decision records

- `docs/decisions/0132-start-page-shows-the-newest-profile-and-keeps-the-bare-version-line.md` (Proposed)

## Challenge

- M1 (major), a profile named like the version line: accepted. The name's element carries the class `censio-start-profile`;
  *Approach* states the rule for all external text on `/`; E4 and AC9 name both forms, and the AC9 test runs both;
  `server.md` states why the element is not bare.
- m1 (minor), a long name scrolls sideways: accepted. `overflow-wrap: anywhere` on that class (Dev), and a name of 1,024
  letters among the AC12 cases (Reviewer).

## Security review

- Finding 1 (blocking), a second bare version paragraph through the profile name: resolved as M1 of *Challenge*.
- Finding 2 (non-blocking), the header of record 0132: fixed now; *Supersedes* names 0006 and what is amended.

## Out of scope / follow-ups

- Contrast of the Companion banner in both themes: the linked issue the orchestrator creates (title and body in the spec
  revision's result).
