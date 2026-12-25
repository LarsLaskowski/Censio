# Plan: List the regions and their pages in the navigation

Source: Issue #355 | [spec.md](spec.md)
Tier: standard — new behavior of the web UI's navigation; no route, permission, guard or other security control is created, changed or removed.
Security areas touched: Logging and showing external data (catalog names shown in the navigation of every page)

## Problem / root cause

The navigation has no entry for a region or its pages; what it should offer is in [spec.md](spec.md).

## Verified facts

| # | Claim | Evidence | Status |
| - | ----- | -------- | ------ |
| 1 | Only the island list links to the four region pages | search for `BalanceLink`, `EfficiencyLink`, `EconomicsLink`, `WorkforceLink` in `src`: `RegionIslands.razor` only | confirmed |
| 2 | Every routed page derives from `DataPageBase`, whose reads all pass `ReadOnceAsync` and `ShowRead` | `@inherits` of the 11 files in `Components/Pages` | confirmed |
| 3 | Each page's read already gives all regions of the profile with names and session GUIDs, smallest session first in order | `ProfileViewBuilder.Build` sets `Regions` whatever the page asks for | confirmed |
| 4 | A malformed session, island or good makes `ResolveTarget` answer `NotFound` without a read, the parsed profile in its `profileId` | `RegionIslands`, `RegionPageBase`, `IslandDetail`, `GoodTrend`, `GoodsSearch` parse the profile first; `ReadOnceAsync` returns before the read | confirmed |
| 5 | `AddressKey` of `IslandDetail` and `GoodTrend` holds the chart range, so a change of it is not always a new page | their `AddressKey` | confirmed |
| 6 | A query or fragment change leaves `AddressKey` as it is | the keys hold route parameters (and the range) only | confirmed |
| 7 | `MainLayout` stays the same instance over a navigation, so it can own the open groups | `Routes.razor`: one `DefaultLayout`; its drawer state survives today | confirmed |
| 8 | The router and other subscribers of `LocationChanged` run in no order a component may rely on | both subscribe to `NavigationManager`; the design uses no address handler | confirmed |
| 9 | `MudNavGroup` 9.17.0 gives its button the fixed English name `Toggle` plus the title; `Class` on `MudNavLink` lands on the `div`, not the link; links of a closed group stay in the markup | bUnit render of both in a scratch project | confirmed |
| 10 | `.mud-nav-link` styles a `button` too and sets no `white-space`; `.mud-drawer` has `overflow-y: auto` and, clipped, the height below the app bar | `MudBlazor.min.css` 9.17.0; fact 9's markup | confirmed |
| 11 | Scrolling, wrapping and the focus ring in a browser | to verify: AC13's check, orchestrator, step 7 | unverified |
| 12 | `Regions` of the held view is `RegionView` with islands and figures, more than N1 lets the navigation keep | `RegionView.cs` | confirmed |

## Tests per criterion

Component tests render `Routes` in a `PageTestHost` and navigate with `BunitNavigationManager`, so real pages feed the groups.

| AC | Test(s) | Test file |
| -- | ------- | --------- |
| AC1 | `RegionNavigationListsRegionsOfOverviewInItsOrder` (with a catalog, without one, two equal names, a name with markup) | `RegionNavigationTests.cs` |
| AC2 | `RegionNavigationGroupHoldsFiveEntriesWithTextsAndLinks` (English, German) | `RegionNavigationTests.cs` |
| AC3 | `RegionNavigationMarksOneEntryOfShownPage` (seven pages; smallest and other session of the region) | `RegionNavigationTests.cs` |
| AC4 | `RegionNavigationFirstLoadOpensGroupOfAddressOnly`; `RegionGroupsOpenKeepsOpenGroupsOfSameProfile` | `RegionNavigationTests.cs`, `RegionGroupsTests.cs` |
| AC5 | `RegionNavigationNameTogglesGroupWithoutNavigation` (`button`, `aria-expanded`, the other group unchanged, history empty) | `RegionNavigationTests.cs` |
| AC6 | `RegionNavigationKeepsOpenAndClosedGroups` (tick, language, theme, fragment, chart range); `RegionNavigationNextPageOpensClosedGroupAgain` (another island of the region) | `RegionNavigationTests.cs` |
| AC7 | `RegionNavigationFollowsNewestProfileWithoutPickedOne`; `RegionNavigationKeepsPickedProfileOnTickOfAnother` | `RegionNavigationTests.cs` |
| AC8 | `RegionNavigationShowsNewRegionCatalogAndLanguageLive`; `RegionGroupsShowAfterRegroupingOpensGroupsHoldingOpenSession` | `RegionNavigationTests.cs`, `RegionGroupsTests.cs` |
| AC9 | `RegionNavigationListsNoGroupWithoutRegions` (no profile, no tick, a tick without islands, unknown and malformed profile, deleted profile; `/trade-routes` for a profile without a tick); `RegionNavigationUnknownSegmentKeepsGroups` (unknown and malformed session, island, good) | `RegionNavigationTests.cs` |
| AC10 | `RegionNavigationHidesGroupsWhileOtherProfileIsRead`; `RegionNavigationAfterFailureReadsOnNextPageOnly` (well-formed and malformed address; tick, catalog, fragment give no read) | `RegionNavigationTests.cs` |
| AC11 | `RegionNavigationKeepsGroupsWhileSameProfileIsReadAgain` (read held, read failed) | `RegionNavigationTests.cs` |
| AC12 | `RegionNavigationNeedsNoReadOfItsOwn` (one source read per well-formed address); `RegionNavigationReadForMalformedAddressNeverDelaysPage` (`Not found.` shown while the read is held; cancelled by another profile and by disposal, so the next read starts while the source still holds the first); `RegionNavigationPrerenderReadsNothingForMalformedAddress` | `RegionNavigationTests.cs` |
| AC13 | manual: the orchestrator, step 7, on a local build of the stamped head with the repository's Chromium: replayed fixture, window 400 px high, both themes, a long name put into a region's button by script; checks scrolling, wrapping, Tab focus ring | — |

## Approach

**Source of the groups.** The page's own read already holds the regions (fact 3), so the navigation makes no read beside it. `MainLayout` creates one `RegionGroups` and cascades it (`IsFixed`) around `@Body`; `DataPageBase` takes it as an optional cascading parameter, so a page rendered without the layout behaves as today. All calls run on the renderer's dispatcher; no lock.

- `OnParametersSetAsync`: when `PageKey` changed, resolve the target and call `Open(profileId, NavigationSession, NavigationPage)`. This is "opening a page". `PageKey` is `AddressKey`, without the range on `IslandDetail` and `GoodTrend` (fact 5).
- `ShowRead`: failed read → `Fail`, no view → `Clear`, otherwise `Show(view)`, before the page's own `HasData` and `IsKnown` decide, so an unknown session still lists the groups.
- A target without a profile (`NoData`) → `Clear(Guid.Empty)`.
- `NotFound` with a parsed profile (fact 4): the page shows `Not found.` first. Then, only when interactive and with a `RegionGroups`, a private method reads the profile through `PageReader` with the details token, which a new address and disposal cancel. This is the only read made for the navigation. `_readProfile` takes the parsed profile, so ticks and a deletion reach the groups. A failure sets a flag that `ReadAfterNoticeAsync` treats like `PageMode.Failed`; opening a page resets it. The cancellation is caught as the details' cancellation is. Replace the early-return block of `ReadOnceAsync` by one call, so the method does not grow (RH2008).

**`RegionGroups`.** Holds the profile, the regions as `NavigationRegion` (names, GUID, session GUIDs: N1), the address's session and page, and a set of open session GUIDs. A group is open when one of its sessions is in the set; opening adds all its sessions, closing removes all. That alone gives the regrouping rule and a group opened by an address before its region is known. `Open`, `Show`, `Clear` and `Fail` with another profile than the held one drop regions and open set first; `Open` then adds the address's session. With the same profile `Show` replaces the regions, `Clear` empties them, `Fail` keeps them. `Show` lists nothing for a view without `AsOf`, the overview's rule, whatever the page's `HasData` says. Each change raises `Changed`.

**`RegionNavigation`**, placed in `MainLayout.razor` between the Regions and Goods entries, follows `Changed` with `InvokeAsync(StateHasChanged)` and unsubscribes on disposal. Own markup, no `MudNavGroup` (fact 9):

- per region, in `PageNames.OrderRegions` order, a `div` `censio-nav-region` with a `button type="button"` of class `mud-nav-link`, `aria-expanded` `true`/`false`, the name from `PageNames.RegionText` in a `mud-nav-link-text`, and at its end the icon `ExpandMore` or `ExpandLess`, hidden from assistive technology;
- when open, below it five `a` of class `mud-nav-link` in `mud-nav-item` blocks, without icons: `ColumnIslands`, `GoodsBalance`, `Efficiency`, `Economics`, `Workforce` of `UiTexts` (all exist), linked by `PageAddress` to the smallest session. The marked one has the class `active` and `aria-current="page"`. A closed group renders no links.
- `censio.css`: names indented under `Regions`, entries one step further, `overflow-wrap: anywhere` on both; colours come from MudBlazor's navigation classes, so the checked contrast pairs hold.

`PageNames.OrderRegions` and `RegionText` take the new interface `INamedRegion`, which `RegionView` and `NavigationRegion` implement, so names and order have one home.

Image build check (`.squad/stack.md`): by the Dev, since a `.razor` file and a static asset change.

Early draft PR: no

## Options considered

1. **The navigation reads the profile itself after the page's read ended** — needs the same signal from the page, and doubles the database read of a profile not held (up to about 43 MiB, record 0074).
2. **The page hands its regions to the layout** (chosen) — one read, no order between two readers; a malformed address needs the one extra read above.
3. **The groups follow the address in the layout**, as the Regions entry does — needs parsing of five address forms and an order between the router and the layout (fact 8); the page knows its parameters.
4. **A scoped service instead of a cascaded object** — another registration in server and test host for a value with one owner, the layout.
5. **`MudNavGroup`** — an untranslated accessible name and no way to mark by page instead of by address (fact 9).

## Affected projects and types

| Project | Type / file | Change |
| ------- | ----------- | ------ |
| `Censio.Server` | `RegionGroups.cs`, `NavigationRegion.cs`, `INamedRegion.cs` | new |
| `Censio.Server` | `Components/Layout/RegionNavigation.razor`, `.razor.cs` | new |
| `Censio.Server` | `Components/Layout/MainLayout.razor`, `.razor.cs` | owns, cascades and renders the groups |
| `Censio.Server` | `Components/Pages/DataPageBase.cs` | hands over address, regions and failures |
| `Censio.Server` | `RegionPageBase.cs`, `RegionIslands.razor.cs`, `IslandDetail.razor.cs`, `GoodTrend.razor.cs` in `Components/Pages` | session and page of the address, `PageKey` |
| `Censio.Server` | `RegionView.cs`, `PageNames.cs` | `INamedRegion` |
| `Censio.Server` | `wwwroot/css/censio.css` | indentation and wrapping |

## Signatures (for the Dev's skeleton)

`INamedRegion`, `NavigationRegion` and the `PageNames` change are real in the skeleton. The virtual members of `DataPageBase` return their defaults there and the parameter is unused; the layout neither cascades nor renders anything new yet, so existing tests stay green. `RegionGroups` members throw.

- `public interface INamedRegion`: `RegionGuid { get; }` (int), `Name { get; }` (`ShownName`)
- `public sealed class NavigationRegion : INamedRegion`: `RegionGuid { get; init; }` (int), `SessionGuids { get; init; }` (read-only list of int), `Name { get; init; }` (`ShownName`), all three public and required
- `public sealed class RegionView : INamedRegion`: members unchanged
- `public sealed class RegionGroups`, with the public event `Changed` of type EventHandler (nullable), `ProfileId { get; }` (Guid), `Regions { get; }` (read-only list of `NavigationRegion`) and:
  - `public void Open(Guid profileId, int? sessionGuid, RegionPage? page)`; without a page it is the island list
  - `public void Show(ProfileView view)`
  - `public void Clear(Guid profileId)`
  - `public void Fail(Guid profileId)`
  - `public void Toggle(NavigationRegion region)`
  - `public bool IsOpen(NavigationRegion region)`
  - `public bool IsMarked(NavigationRegion region, RegionPage? page)`
- In `PageNames`, changed: `public static IReadOnlyList<T> OrderRegions<T>(IEnumerable<T> items, Func<T, INamedRegion> region, UiLanguage language)` and `public static string RegionText(INamedRegion region, IReadOnlyList<INamedRegion> regions, UiLanguage language)`
- `public sealed partial class RegionNavigation : IDisposable`, parameters `Groups { get; set; }` (`RegionGroups`), `Language { get; set; }` (UiLanguage), `Texts { get; set; }` (UiTexts); `public void Dispose()`
- In `DataPageBase`: the public cascading parameter `RegionGroups { get; set; }` (nullable), `PageKey` (protected virtual object, by default the `AddressKey`), `NavigationSession` (protected virtual, nullable int, none by default), `NavigationPage` (protected virtual, nullable RegionPage, none by default), `protected static int? SessionOf(string? text)`

## Test files

New: `tests/Censio.Server.Tests/RegionGroupsTests.cs`, `tests/Censio.Server.Tests/RegionNavigationTests.cs`. No new test double: `FakeProfileStateSource` holds, fails and counts reads.

Existing call sites: `PageNamesTests` calls `OrderRegions` and `RegionText` with `RegionView` lists, which still compile (covariance). `MainLayoutTests` renders bodies that are no data pages, so its link lists stay. `RegionBalanceTests.RegionBalanceRenderShowsNoDeleteButton` renders the page in `MainLayout` and expects four navigation entries and none of the balance: the Tester adapts it in step 5 to the open group of its region (ten elements, one leading to the balance). No other test counts elements of the navigation around a data page.

Files no unit test can cover: `censio.css` (style sheet, not counted by the *Coverage gate*); AC13 checks it.

## Areas

- `docs/areas/web-ui.md` (+330 words): *Frame*, *Texts*, *Related decisions*.
- `docs/areas/web-pages.md` (+90 words): *Regions*, *Reads and memory*; it stands at 4,827 words, so no more than that.
- `docs/areas/web-balance.md` (+10 words), `docs/areas/web-efficiency.md` (+10 words), `docs/areas/web-economics.md` (+10 words), `docs/areas/web-workforce.md` (+10 words).

## Documentation updates

By the Dev, against the code as built:

- `docs/areas/web-ui.md`: *Frame* — the region groups between Regions and Goods, entries, marking, opening and closing, the profile followed, nothing shown without data or after a failed read, what is kept; "in this order" and "Each is marked on every address that starts with its link" hold for the four entries only. *Texts* — rows of the five entries. *Related decisions* — record 0148.
- `docs/areas/web-pages.md`: *Regions* — names, order and listing rule also hold for the navigation, which gets the regions from the page's read. *Reads and memory* — the one extra read of an address with a malformed segment and its cancellation.
- `docs/areas/web-balance.md`, `web-efficiency.md`, `web-economics.md`, `web-workforce.md`, *Route and link*: "The navigation has no entry of the page" is replaced by the entry in the region's group.
- `docs/USER_GUIDE.md`, English and German: the sentence listing the navigation's entries under *Web interface* (also naming the region groups and that a click on the name opens one), and the bullets on goods balance, efficiency, economics and workforce, which name only the island list's link.
- `.squad/project.md` (+3 words), text reported by the Dev, written by the orchestrator: `RegionNavigation` and `RegionGroups` in the server's page list of *Logging and showing external data*; `RegionNavigation.razor` beside `MainLayout.razor` under *A new page or UI text*.

`README.md`, `docs/ARCHITECTURE.md`, `docs/areas/server.md` (the cards' addresses are those of the unchanged entries) and `docs/UNIT_TESTS.md`: no change. The repository has no changelog file.

## Architecture check

No guarantee is touched: no new route or login rule, reads of profiles not held stay behind the one gate (record 0074), the address still carries the profile (record 0077), and only regions with islands are listed (record 0073).

## Security considerations

- [x] Byte or length limits on parsed input: no limits added; segments are parsed by the existing `PageAddress` methods, and no new address form is read.
- [x] Exceptions that can reach the user: none; a failed read shows nothing in the navigation and the server state logs it as today.
- Region names come from the uploaded catalog: rendered as text by Razor (AC1's markup case), never as `MarkupString`. Links are built from a parsed GUID and integers only.
- The number of groups is the overview's, unbounded as there; the navigation keeps names and GUIDs only. A malformed address causes at most one gated, cancellable read per opened page and notice, no more than a well-formed one.

## Decision records

- `docs/decisions/0148-region-groups-of-the-navigation-fed-by-the-pages-read.md` (Proposed)

## Out of scope / follow-ups

As in the spec's *Out of scope*; no follow-up issue.
