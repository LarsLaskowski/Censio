# Plan: Search for a good across all islands

Source: Issue #48 | [spec.md](spec.md)
Tier: security — the change adds three routes reachable without login (`/goods`, `/profiles/{profile}/goods`, `/profiles/{profile}/goods/{good}`), which *Tiers* counts as network exposure.
Security areas touched: Network exposure (the three routes, `CensioServer`'s router via `Components/Pages/GoodsSearch.razor`); Parsing of external input (`PageAddress` for the good segment, `GoodsMatcher.Normalize` for the typed search text); Logging and showing external data (`GoodsSearch`, `GoodsViewBuilder`, `GoodsMatcher`: names and the search text shown as text, nothing logged)

## Problem / root cause

The feature of [spec.md](spec.md), criteria AC1 to AC8.

## Verified facts

| # | Claim | Evidence | Status |
| - | ----- | -------- | ------ |
| 1 | No route `/goods` or `/profiles/{profile}/goods` exists; the eight data routes are those of `web-pages.md` | `grep '@page' src/Censio.Server/Components/Pages/*.razor`; `web-pages.md` *Pages and routes* | confirmed |
| 2 | The view builder groups islands into regions once and builds the balance only when a page asks (`balanceSession`) | `ProfileViewBuilder.Build` (6 parameters), `RegionBalanceBuilder.Build` | confirmed |
| 3 | The balance sums raw values widened to `double`, first entry per island only, rounded at display | `BalanceAccumulator.Add`/`Sum`, `RegionBalanceBuilder.Build` (`seen` set) | confirmed |
| 4 | A good is named by `PageNames.Good`: catalog name in each language, a one-language name in both, else `Good <GUID>` / `Ware <GUID>` | `PageNames.Pick` | confirmed |
| 5 | The icon rule `icon is not null && missingIcons?.Contains(icon) != true` is written twice today (`ProfileViewBuilder.CreateRow`, `RegionBalanceBuilder.CreateRow`); the new builder would be the third copy | the two files | confirmed |
| 6 | Island ordering (shown name, ordinal ignoring case, then key) lives privately in `RegionIslands.OrderedIslands`; region ordering in `PageNames.OrderRegions(IReadOnlyList<RegionView>, UiLanguage)` | the two files | confirmed |
| 7 | The navigation's entries come from `PageAddress.RegionsEntryLink` / `TradeRoutesEntryLink` in `MainLayout.razor.cs` (line 196) | `MainLayout.razor`, `PageAddress.cs` | confirmed |
| 8 | `/trade-routes` follows the newest profile through `FollowsNewestProfile` and `State.NewestProfile`; a notice re-reads when the newest profile changes | `TradeRoutes.razor.cs`, `DataPageBase.ReadAfterNoticeAsync` | confirmed |
| 9 | Blazor reuses the page instance when the address moves between routes of the same component, so component fields (the search text) survive a navigation unless cleared | ASP.NET Core `RouteView` renders the same component type with new parameters | confirmed |
| 10 | The good segment parses with `PageAddress.TryParseGood` (session-style, ten digits, optional minus) | `PageAddress.cs` | confirmed |
| 11 | `long-session.jsonl` ends with a tick without data; the tests replay it `UpToLastTickWithData`, which holds three regions (3245, 6627, 149679) of 13, 9 and 2 islands | `PageReaderTests.cs` lines 284–350; `PipeTickAssemblerTests` `noData=2` | confirmed |
| 12 | A good is carried by islands of at least two of these regions in the last tick with data | to verify: the Tester's AC1 test asserts it as a precondition in step 5; if it fails, the Tester reports and the Lead amends AC1 (mode `decide`) | unverified |
| 13 | The server tests run with `InvariantGlobalization`, as the image does (record 0072) | `tests/Censio.Server.Tests/Censio.Server.Tests.csproj` | confirmed |
| 14 | `StringComparison.OrdinalIgnoreCase` maps the letter case of non-ASCII letters (`Ä`/`ä`) in invariant mode (.NET 8 and later), folds no accents and does not match `ß` to `ss` | to verify: `GoodsMatcherTests` (AC6) run in the invariant test project, Tester, step 5 | unverified |
| 15 | No page component logs; the pages take no logger | `grep -n ILogger src/Censio.Server/Components/Pages/*.cs` (none) | confirmed |
| 16 | `MainLayoutTests.MainLayoutListsTradeRoutesEntryAfterRegions` asserts the entries `Home|Regions|Trade routes` | `MainLayoutTests.cs` lines 552–556 | confirmed |
| 17 | The cost of the build and the memory the view keeps on the largest tick the contract allows | to verify: the measurement of *Approach* (Dev, task 6, after the code is green); numbers go into `web-goods.md` | unverified |

## Tests per criterion

| AC | Test(s) | Test file |
| -- | ------- | --------- |
| AC1 | `PageReaderFixtureGoodsSearchFindsGoodByEitherName` | `tests/Censio.Server.Tests/PageReaderTests.cs` |
| AC2 | `GoodsViewBuilderUncarriedGoodGivesResultWithoutRegions`; `GoodsSearchUncarriedGoodShowsNoIslandText`, `GoodsSearchNoMatchShowsNoMatchText`, `GoodsSearchTickWithoutEntriesShowsNoGoodsText` (each `DataRow` English and German) | `GoodsViewBuilderTests.cs`, `GoodsSearchTests.cs` |
| AC3 | `GoodsViewBuilderRegionSumsRawValuesOfFirstEntries`, `GoodsViewBuilderTotalSumsRawValuesNotRegionSums`, `GoodsViewBuilderValueNoIslandCarriesSumsToNull`, `GoodsViewBuilderBuildingsSumInSixtyFourBits`; `GoodsSearchRenderShowsSumAndTotalRows` (the `-0.004` example of E6: rows `0.00`, sum `-0.01` in the error colour) | `GoodsViewBuilderTests.cs`, `GoodsSearchTests.cs` |
| AC4 | `GoodsSearchTickOfProfileUpdatesListResultAndAsOf` (field text kept), `GoodsSearchCatalogNoticeShowsNewNames`, `GoodsSearchHelloRenameUpdatesProfileLine`, `GoodsSearchOtherProfileOrTradeRoutesNoticeLeavesPage` | `GoodsSearchTests.cs` |
| AC5 | `UiTextsGoodsTextsMatchSpec`; `MainLayoutListsGoodsEntryBetweenRegionsAndTradeRoutes` (and the adapted `MainLayoutListsTradeRoutesEntryAfterRegions`); `PageAddressGoodsEntryLinkFollowsProfileOfAddress`; `GoodsSearchWithoutProfileFollowsNewestProfile` (switch, text kept), `GoodsSearchRenderShowsHeadingAndTitle` (list, result, E2, list over a result; English and German), `GoodsSearchRenderShowsNoDeleteButton` | `UiTextsTests.cs`, `MainLayoutTests.cs`, `PageAddressTests.cs`, `GoodsSearchTests.cs` |
| AC6 | `GoodsMatcherNormalizeTrimsAndEmptiesWhiteSpace`, `GoodsMatcherNormalizeKeepsHundredUnitsWithoutSplittingPair`, `GoodsMatcherFindMatchesEitherNameIgnoringCase` (`Ä`/`ä` included), `GoodsMatcherFindMatchesFallbackNames`, `GoodsMatcherFindTakesPatternCharactersLiterally`, `GoodsMatcherFindFoldsNoAccentsOrSharpS`, `GoodsMatcherFindOrdersByShownNameAndCapsAt500`; `GoodsSearchTypingFiltersList`, `GoodsSearchRenderShowsCapLine`, `GoodsSearchFieldHasMaxLength` | `GoodsMatcherTests.cs`, `GoodsSearchTests.cs` |
| AC7 | `PageAddressGoodsLinksCarryProfileAndGood`; `GoodsSearchAddressNamingNothingShowsNotFound` (malformed profile, malformed good, unknown profile), `GoodsSearchStatusTextShowsRegionsHeading`, `GoodsSearchResultLinksIslandGoodPageAndRegion`, `GoodsSearchResultAddressShowsGoodWithEmptyField`, `GoodsSearchSelectingGoodClearsField`, `GoodsSearchTypingOverResultShowsListThenResult`, `GoodsSearchRenderOrdersRegionsAndIslandsByName` (unnamed island, equal region names); `PageNamesOrderIslandsOrdersByNameThenKey` | `PageAddressTests.cs`, `GoodsSearchTests.cs`, `PageNamesTests.cs` |
| AC8 | `ProfileViewBuilderGoodsViewHoldsNoState` (7-parameter `Build` with a `GoodsRequest` naming a carried good, `view.Goods?.Result` not null, weak references to state and tick collected, the `BuildAndForget` pattern; in `ProfileViewBuilderTests.cs`); `GoodsSearchTypingReadsNothing` (an unheld profile of `FakeProfileStateSource`: `Reads` unchanged after typing), `GoodsSearchSearchTextInNoLinkOrLog` (a recording logger provider through `configureServices`: no line; no `href` contains the text) | `GoodsSearchTests.cs` |

## Approach

**View.** `ProfileViewBuilder.Build` gets a seventh parameter `GoodsRequest? goods`; when it is set it calls
`GoodsViewBuilder.Build(regions, tickIslands, catalog, missingIcons, goods)` with the regions it built and stores the
result in `ProfileView.Goods`; every other page passes `null`, so no other view grows (N1). `GoodsViewBuilder` walks the
regions' islands once; for each island the latest tick carries with entries it takes the first entry per product (a
`seen` set, as the balance), adds a `GoodsItem` per new product (name from `PageNames.Good`, icon from the new shared
`PageNames.GoodIcon`, which `ProfileViewBuilder.CreateRow` and `RegionBalanceBuilder.CreateRow` also call), and when the
product is the requested one adds a `GoodIslandRow` (raw `float?` values, the island's name and key) to its region. The
result keeps only regions with rows; `GoodSums.Of` sums each region's rows and, separately, all rows for the total, from
raw values through the shared `FigureSum.Add` (the body of today's `BalanceAccumulator.Sum`, which then calls it), so
the balance and the search sum identically. A requested good no island carries gives a result with no regions and its
item named and iconed as a carried one would be. The view holds no reference to the tick or the state.

**Search.** `GoodsMatcher.Normalize` trims, keeps at most `MaxTextLength` (100) UTF-16 units and drops the last kept unit
when it is a high surrogate; it is applied to the field's value before every match, so the `maxlength` of the field is
not trusted. `GoodsMatcher.Find(goods, text, language)` keeps the items whose `Name.English` or `Name.German` contains the
text (`StringComparison.OrdinalIgnoreCase`; the empty text keeps all), orders them by `Name.For(language)`
(`StringComparer.OrdinalIgnoreCase`), then product GUID, and returns the first `MaxShown` (500) with the count. The page computes the `GoodsMatch` only when the normalized text,
the shown `View` or the `Language` changes, keeps it in a field and renders from that field, never calling `Find` per render.
After every render that showed no list (`OnAfterRender`), the page drops the match and its goods, so it never references a
view other than `View` (N2). A click on a list link empties the field itself, since a link to the address already shown
changes no parameter.

**Page.** `Components/Pages/GoodsSearch.razor(.cs)`, routes `/goods`, `/profiles/{Profile}/goods`,
`/profiles/{Profile}/goods/{Good}`, inherits `DataPageBase` like `TradeRoutes` (`FollowsNewestProfile => Profile is null`,
`ResolveTarget` as there, plus `NotFound` for a `Good` that fails `TryParseGood`; `IsKnown` is `view.Goods is not null`;
`AddressKey` is `(Profile, Good)`). `DataPageBase` gets `protected virtual GoodsRequest? GoodsRequest => null`, passed to
`PageReader.ReadAsync` and compared, like `BalanceSession`, in the re-check after the read and in `IsShownViewStale` (stale
when a request is set and `view.Goods?.Request` differs: a result never shows under another good's address).
`ReadOnceAsync` gains no line beyond the one local and the two comparisons. `OnParametersSet` clears the search text when
`Good` differs from the last one shown (fact 9); a profile switch of `/goods` is no parameter change, so the text stays.
The field is a `MudTextField` with `Immediate`, `DebounceInterval="300"` and `MaxLength="100"`; its text lives only in the
component, never in a link or the address.

Layout, top to bottom (texts as the spec's): `h1` (`mud-typography-h4`) `Goods` / `Waren` while `Mode == Ready`, else
`Regions` / `Regionen`, the tab title `Censio – <h1>`; the profile line (`ProfileLabel`); `DataStatus`; the field; then
one of: a status text; while the field (normalized) is not empty or no good is addressed — E3's text, E1's text or the
goods as a `<ul>` of `<li>` with the 24-pixel icon (as the goods table) and a `MudLink` to the result address, then the
cap line `ShowingGoodsFormat`; else the result: `h2` (`mud-typography-h5`) with icon and the good's shown name, E2's text
or for each region (ordered by `PageNames.OrderRegions`, named by `PageNames.RegionText` against `view.Regions`) an `h3`
(`mud-typography-h6`) with the region's name as a link to its island list and a `MudSimpleTable` (`Dense`, `Hover`) with
the spec's columns, number columns right-aligned (`censio-number`), the islands ordered by `PageNames.OrderIslands`, the
delta coloured with `IslandDetail.DeltaClass`, and last the `Sum` / `Summe` row; after the regions one more
`MudSimpleTable` with the same header and the single row `Total` / `Gesamt`. The sums are formatted with the `double?`
overloads of `PageFormat.Rate`/`Delta`, buildings with `PageFormat.Count`. No `Delete history` button.

**Shared ordering.** `PageNames.OrderIslands<T>` takes the island ordering out of `RegionIslands.OrderedIslands`, which then
calls it; `PageNames.OrderRegions<T>` is a generic overload that the existing `OrderRegions` forwards to.

**Navigation.** `PageAddress.GoodsEntryLink(path)` gives `/profiles/{profile}/goods` or `/goods`, as the two existing entry
links; `MainLayout` gets `_goodsLink` and a `MudNavLink` (`Match="NavLinkMatch.Prefix"`, icon `Icons.Material.Filled.Search`)
between the regions and the trade-routes entries.

**Resource bound and its measurement (N2).** The view keeps one `GoodsItem` per distinct good (at most 524,288) and at
most 256 rows; the build runs once per read, as the balance's. The Dev measures once in a throwaway test, not committed,
Release, median of 10 runs after a warm-up, on two ticks: 256 islands of 2,048 distinct goods each (524,288 distinct
goods, no catalog, so every name is a fallback) and 256 islands carrying the same 2,048 goods: the build's time and
allocation (`GC.GetAllocatedBytesForCurrentThread`), the bytes the kept `GoodsView` holds (`GC.GetTotalMemory(true)` with
and without the view held), and the time of `GoodsMatcher.Find` with the empty text and with `1`. The numbers go into
`web-goods.md` with the accepted risk, that `Find` runs once per change of text, view or language (not per render), and,
after the numbers, verbatim: "Every search, the empty field included, runs over all goods the page keeps and orders the
matches in the page, outside the reader's gate; the number of searches a browser sends is not limited. Accepted risk: anyone
who reaches the server can make it pay the search time above for each event of each open tab while the profile's latest tick
is that large; restricting who reaches the port is the remedy (`SECURITY.md`)." A kept view over 256 MiB is reported to the Lead before the documentation is
written (mode `decide`).

Early draft PR: no

## Options considered

The options of record 0123: the view keeps all goods (chosen) against a read per search text (every keystroke behind the
reader's gate, N1 broken) and a view capped at 500 goods (a good past the cap is never found, E9 broken); the selected good
in the path (chosen) against the search text in the address (`?q=`: untrusted text in browser history and proxy logs);
the goods built inside `ProfileViewBuilder` (chosen) against a builder of its own (repeats the region grouping). The
issue's route name was a proposal; `/goods` is added because the navigation entry needs a target on addresses without a
profile (spec, *Open questions*). Matching with culture rules (folding accents, `ß`) lost: the image has no culture data
(record 0072).

## Affected projects and types

| Project | Type / file | Change |
| ------- | ----------- | ------ |
| Censio.Server | `GoodsRequest`, `GoodsView`, `GoodsItem`, `GoodResultView`, `GoodRegionView`, `GoodIslandRow`, `GoodSums`, `GoodsMatch` | new view types, one file each |
| Censio.Server | `GoodsViewBuilder`, `GoodsMatcher`, `FigureSum` | new |
| Censio.Server | `ProfileViewBuilder`, `ProfileView`, `PageReader`, `BalanceAccumulator`, `RegionBalanceBuilder`, `PageNames`, `PageAddress`, `UiTexts` | changed |
| Censio.Server | `Components/Pages/GoodsSearch.razor`, `.razor.cs` | new page |
| Censio.Server | `Components/Pages/DataPageBase.cs`, `RegionIslands.razor.cs`, `Components/Layout/MainLayout.razor`, `.razor.cs` | changed |
| Censio.Server.Tests | see *Test files* | new and adapted |

## Signatures (for the Dev's skeleton)

Classes are public sealed unless stated, properties public required with get and init, the type after the dash.

- `GoodsRequest` (public sealed record, value equality); `GoodsRequest.ProductGuid` — int? (null: the list only)
- `GoodsView`; `GoodsView.Request` — GoodsRequest; `GoodsView.Goods` — IReadOnlyList of GoodsItem; `GoodsView.Result` — GoodResultView?
- `GoodsItem`; `GoodsItem.ProductGuid` — int; `GoodsItem.Name` — ShownName; `GoodsItem.IconReference` — string?
- `GoodResultView`; `GoodResultView.Good` — GoodsItem; `GoodResultView.Regions` — IReadOnlyList of GoodRegionView; `GoodResultView.Total` — GoodSums
- `GoodRegionView`; `GoodRegionView.Region` — RegionView; `GoodRegionView.Islands` — IReadOnlyList of GoodIslandRow; `GoodRegionView.Sum` — GoodSums
- `GoodIslandRow`; `GoodIslandRow.Key` — IslandKey; `GoodIslandRow.Name` — string; `GoodIslandRow.Production`, `GoodIslandRow.Consumption`, `GoodIslandRow.Delta` — float?; `GoodIslandRow.Buildings` — int
- `GoodSums`; `GoodSums.Production`, `GoodSums.Consumption`, `GoodSums.Delta` — double?; `GoodSums.Buildings` — long; `public static GoodSums Of(IEnumerable<GoodIslandRow> rows)`
- `GoodsMatch`; `GoodsMatch.Shown` — IReadOnlyList of GoodsItem; `GoodsMatch.Count` — int
- `public static GoodsView GoodsViewBuilder.Build(IReadOnlyList<RegionView> regions, IReadOnlyDictionary<IslandKey, ContractTickIsland> tickIslands, PageCatalog? catalog, IReadOnlySet<string>? missingIcons, GoodsRequest request)` (public static class)
- `GoodsMatcher.MaxTextLength` (public const int, 100); `GoodsMatcher.MaxShown` (public const int, 500); `public static string Normalize(string? text)`; `public static GoodsMatch Find(IReadOnlyList<GoodsItem> goods, string text, UiLanguage language)` (public static class `GoodsMatcher`)
- `public static double? FigureSum.Add(double? sum, float? value)` (internal static class `FigureSum`)
- `public static ProfileView ProfileViewBuilder.Build(StoredProfileState state, PageCatalog? catalog, IReadOnlySet<string>? missingIcons, IslandKey? island, bool tradeRoutes, int? balanceSession, GoodsRequest? goods)`; the 6-parameter overload forwards null
- `ProfileView.Goods` — GoodsView?, public with get and init, not required
- `public async Task<PageRead> PageReader.ReadAsync(Guid profileId, IslandKey? island, bool tradeRoutes, int? balanceSession, GoodsRequest? goods, CancellationToken cancellationToken)`; the 5-parameter overload forwards null
- `public static string? GoodIcon(int productGuid, PageCatalog? catalog, IReadOnlySet<string>? missingIcons)`, `PageNames.OrderRegions` (public static IReadOnlyList<T> OrderRegions<T>(IEnumerable<T> items, Func<T, RegionView> region, UiLanguage language)), `PageNames.OrderIslands` (public static IReadOnlyList<T> OrderIslands<T>(IEnumerable<T> items, Func<T, IslandKey> key, Func<T, string> name, UiLanguage language)), in `PageNames`
- `public static string GoodsLink(Guid profileId)`, `public static string GoodsResultLink(Guid profileId, int productGuid)`, `public static string GoodsEntryLink(string? relativePath)` (in `PageAddress`)
- `DataPageBase.GoodsRequest` — protected virtual GoodsRequest?, null by default
- `UiTexts.GoodsEntry`, `UiTexts.SearchGoods`, `UiTexts.NoGoodMatches`, `UiTexts.NoIslandCarriesGood`, `UiTexts.NoGoodsInTick`, `UiTexts.RowSum`, `UiTexts.RowTotal`, `UiTexts.ChartsLink` — string, required

No name ends in Flags or Enum, no nested type, at most seven parameters, no parameter named after a keyword of another
.NET language. The skeleton holds for real the three `@page` routes, the navigation entry and the `UiTexts` values.

## Test files

`tests/Censio.Server.Tests/GoodsViewBuilderTests.cs`, `GoodsMatcherTests.cs`, `GoodsSearchTests.cs` (new);
`PageReaderTests.cs`, `PageAddressTests.cs`, `PageNamesTests.cs`, `UiTextsTests.cs`, `MainLayoutTests.cs`, `ProfileViewBuilderTests.cs` (extended).

Typing tests (`GoodsSearchTypingFiltersList`, `GoodsSearchTypingReadsNothing`, `GoodsSearchTypingOverResultShowsListThenResult`, the
field-text checks of AC4 and AC5) drive the 300 ms debounce through a `FakeTimeProvider` registered as `TimeProvider` via
`PageTestHost.CreateAsync(configureServices: …)` and advanced past the interval; if MudBlazor does not take it from DI, the
Tester reports to the Lead instead of waiting on the real clock.

Existing test code that calls a changed signature: none — the `Build` and `ReadAsync` overloads stay. Adapted:
`MainLayoutTests.MainLayoutListsTradeRoutesEntryAfterRegions` (its `entries` rows gain `Goods` / `Waren`) and
`RegionBalanceTests.RegionBalanceRenderShowsNoDeleteButton` (four navigation entries, still none ending in `/balance`), Tester, task 5. The tests
of `RegionIslands` and `RegionBalanceBuilder` stay unchanged: their ordering and sums keep their inputs and results.

Files no unit test can cover: none.

## Areas

- `docs/areas/web-goods.md` (new, about +1,300 words): scope "the goods search page: routes, layout, matching rules,
  list and cap, result tables, sums and rounding, texts, live updates, reads, memory and measured cost, logging"; index row
  in `docs/areas/README.md`.
- `docs/areas/web-pages.md` (4,212 words, +90 words): route table eleven routes, tab-title list, *Reads and memory*,
  *Addresses* (eleven routes, the good of the goods search parsed as the good's page), *Not here* and the later-features line
  without #48.
- `docs/areas/web-ui.md` (2,234 words, +45 words): *Frame* navigation entries and order, *Texts* row, pointer to `web-goods.md`.
- `docs/areas/web-balance.md` (1,777 words, +5 words): *Not here* points to `web-goods.md`.

## Documentation updates

All by the Dev once the code is green, except `.squad/project.md`:
- `docs/areas/web-goods.md`, `web-pages.md`, `web-ui.md`, `web-balance.md`, `docs/areas/README.md`: as *Areas*.
- `docs/ARCHITECTURE.md`: the data-pages sentence (line 63) adds the goods search with record 0123 and `areas/web-goods.md`.
- `README.md`: *Web pages* bullet (line 22) and *Webseiten* (line 255) name the goods search.
- `docs/USER_GUIDE.md`: *Web interface* line 637 and 646 (navigation lists `Goods`) and a `Goods` paragraph; the same in
  *Weboberfläche*.
- `.squad/project.md (+20 words)`, text reported by the Dev, written by the orchestrator: *Network exposure* adds `/goods`,
  `/profiles/{profile}/goods` and `/profiles/{profile}/goods/{good}` and `[web-goods](../docs/areas/web-goods.md)`;
  *Parsing of external input* adds `GoodsMatcher`; *Logging and showing external data* adds `GoodsSearch`,
  `GoodsViewBuilder`, `GoodsMatcher` and the `web-goods` link.
- `SECURITY.md` line 51 becomes, verbatim: "- The server's HTTP endpoints (the start page, the data pages under `/regions`,
  `/goods`, `/trade-routes` and `/profiles/`, `/icons/{reference}`, `/health`, the Blazor hub, the static assets), the deletion of a
  profile's history from a data page and its host rule (`AllowedHosts`), and through `/ingest` with the token, and the merge of a
  profile's history into another through `/ingest` with the token" (one line).
- `docs/decisions/0123-…`: written (Proposed); the index row is in.

## Architecture check

No guarantee of `.squad/project.md` changes: the routes need no login like every data page (record 0006), nothing is stored
or sent, the pages still read through the one gate (record 0074) and keep a derived view only. The view of this page grows
with the latest tick's distinct goods, an accepted risk of record 0123 stated in `web-goods.md`.

## Security considerations

- [x] The search text: at most 100 UTF-16 units after trimming, cut on the server whatever the field sent, never splitting a
  surrogate pair; the good segment: at most ten ASCII digits and an optional minus after ASP.NET Core's percent-decoding.
- [x] No exception reaches the user: a failed read shows the reload text of `web-pages.md`; `Normalize` and `Find` throw
  for no input (a `null` text is empty).
- The search text is compared only, rendered by Razor (encoded), never in an address, link, log or the view; every name is
  text. The page and its builder take no logger (AC8).

## Decision records

- `docs/decisions/0123-goods-search-page-keeps-the-latest-ticks-goods-and-matches-both-shown-names.md` (Proposed)

## Out of scope / follow-ups

The spec's *Out of scope*. No follow-up issue.

## Challenge

- 1 (minor, `RegionBalanceRenderShowsNoDeleteButton` breaks on four entries): accepted; *Test files* names it, Tester, task 5.
- 2 (minor, debounce without the real clock): accepted; *Test files* prescribes a `FakeTimeProvider` through
  `configureServices`, with a report to the Lead if MudBlazor does not take it from DI.
- 3 (minor, `Find` per render): accepted; *Approach* (*Search*) computes the match only on a change of text, view or
  language, and *Resource bound* has `web-goods.md` state it.

## Security review

- 1 (`SECURITY.md` line 51 lacks `/goods`): fix now; *Documentation updates* carries the verbatim line, Dev, task 7.
- 2 (the cost of each search unstated as a risk): fix now; *Resource bound and its measurement* requires the verbatim
  sentence in `web-goods.md` after the numbers.
- 3 (no test that the goods view holds no state): fix now; `ProfileViewBuilderGoodsViewHoldsNoState` is in *Tests per
  criterion* (AC8) and `ProfileViewBuilderTests.cs` in *Test files*.
