# Plan: Goods of each trade route in the trade route tables

Source: Issue #348 | [spec.md](spec.md)
Tier: standard — a new column on two pages changes what users see, and no security control is created, changed or removed.
Security areas touched: Logging and showing external data (`ProfileViewBuilder`, `TradeRoutes`, `TradeRoutesTable`)

## Problem / root cause

See *Problem* of [spec.md](spec.md).

## Verified facts

| # | Claim | Evidence | Status |
| - | ----- | -------- | ------ |
| 1 | Every station carries its loaded and unloaded goods; no contract or database change is needed | `ContractTradeRouteStation.Loads`, `Unloads`; record 0138 | confirmed |
| 2 | `TradeRouteView.Goods` holds a route's distinct goods without GUID 0, but is empty in the island page's view, and `TradeRoutesView.Goods` with it | `ProfileViewBuilder.CreateTradeRoutes` passes `island is null` as `withGoods` to `CreateRoute`; `CarriedGoods` | confirmed |
| 3 | `HasGoodsToTell` counts GUID 0 as a good and is true for a set without routes | `ProfileViewBuilder.HasGoodsToTell` | confirmed |
| 4 | Both pages render the routes with `TradeRoutesTable` | `TradeRoutes.razor`, `IslandDetail.razor` | confirmed |
| 5 | The address `/profiles/{profile}/goods/{good}` exists and its page accepts every int32 GUID | `PageAddress.GoodsResultLink`, `TryParseGood` | confirmed |
| 6 | The texts `Goods` / `Waren` exist as the label of the filter field | `UiTexts.GoodsEntry`, used in `TradeRoutes.razor` | confirmed |
| 7 | The files this plan changes carry no diagnostic today | `python3 .squad/tools/analyzer-check.py` in a scratch worktree, a comment or blank line of each of the 12 existing source and test files edited: `Diagnostics in changed files: 0` | confirmed |
| 8 | The style of the station links is a rule on the cell's class `censio-island-links` | `wwwroot/css/censio.css` | confirmed |
| 9 | A good's name may hold 65,536 bytes, so 1,024 routes could repeat it to gigabytes in one render | `CatalogDocumentReader.MaxStringBytes`; `ContractReader.MaxTradeRoutes` | confirmed |
| 10 | Every new view and every loss of the view goes through `DataPageBase.Show` | `ReadOnceAsync` sets `View` to `null` itself only right before `Show(PageMode.Loading, null)`; `ShowRead` | confirmed |
| 11 | The retained memory of both pages with the column | to verify: the measurement of *Documentation updates*, Dev, step 6 | unverified |

## Tests per criterion

| AC | Test(s) | Test file |
| -- | ------- | --------- |
| AC1 | `TradeRoutesTableGoodsColumnIsLastAndListsEachGoodOnce`; `TradeRoutesFixtureReplayListsLastFrameRoutes` (adapted) | `tests/Censio.Server.Tests/TradeRoutesTableTests.cs`, `tests/Censio.Server.Tests/TradeRoutesTests.cs` |
| AC2 | `ProfileViewBuilderIslandTradeRoutesHoldAllGoodsOfStoppingRoutes`; `IslandDetailSectionListsAllGoodsOfRoute` (one good handled only at other islands) | `tests/Censio.Server.Tests/ProfileViewBuilderTests.cs`, `tests/Censio.Server.Tests/IslandDetailTests.cs` |
| AC3 | `TradeRoutesTableGoodLinksHoldNoSeparatorAndCarryStyleClass`; `TradeRoutesTableSharesOneAddressPerGood` (`FrameRenderer`, two routes with one good); `RouteGoodLinksCutLongNames` (rows: 256 units kept, 257 cut, a surrogate pair across the cut); `TradeRoutesGoodsLinkToGoodsResult` (rows: with a tick that lacks the good, without a tick); `IslandDetailSectionGoodsLinkToGoodsResult` | `tests/Censio.Server.Tests/TradeRoutesTableTests.cs`, `tests/Censio.Server.Tests/RouteGoodLinksTests.cs`, `tests/Censio.Server.Tests/TradeRoutesTests.cs`, `tests/Censio.Server.Tests/IslandDetailTests.cs` |
| AC4 | `RouteGoodLinksOrderByShownNameThenGuid` (rows English, German); `TradeRoutesLanguageSwitchRenamesAndReordersGoods` | `tests/Censio.Server.Tests/RouteGoodLinksTests.cs`, `tests/Censio.Server.Tests/TradeRoutesTests.cs` |
| AC5 | `TradeRoutesMessageAndCatalogUpdateGoods`; `IslandDetailMessageAndCatalogUpdateGoods`; `TradeRoutesReleasesGoodLinksWithTheirView` (rows: the address of an unknown profile, a new message under a filter no route meets; through `TradeRoutesProbe`) | `tests/Censio.Server.Tests/TradeRoutesTests.cs`, `tests/Censio.Server.Tests/TradeRoutesFilterTests.cs`, `tests/Censio.Server.Tests/IslandDetailTests.cs` |
| AC6 | `TradeRoutesChosenGoodKeepsAllGoodsOfRoute` | `tests/Censio.Server.Tests/TradeRoutesFilterTests.cs` |
| AC7 | `ProfileViewBuilderHasGoodsDecidesOnWholeSet` (rows: no good, only GUID 0, a good only elsewhere, a good only among the unloads, no route); `TradeRoutesGoodsColumnAppearsWithFirstGood`; `IslandDetailGoodsColumnFollowsWholeSet` (rows: only GUID 0, a good only on a route elsewhere) | `tests/Censio.Server.Tests/ProfileViewBuilderTests.cs`, `tests/Censio.Server.Tests/TradeRoutesTests.cs`, `tests/Censio.Server.Tests/IslandDetailTests.cs` |
| AC8 | `TradeRoutesTableRouteWithoutGoodsShowsDash`; `TradeRoutesZeroGoodIsNotListed` | `tests/Censio.Server.Tests/TradeRoutesTableTests.cs`, `tests/Censio.Server.Tests/TradeRoutesTests.cs` |
| AC9 | `TradeRoutesTableGoodNamesAreTextAndEqualNamesTwoLinks`; `TradeRoutesGoodWithoutCatalogShowsFallbackName` (rows English, German) | `tests/Censio.Server.Tests/TradeRoutesTableTests.cs`, `tests/Censio.Server.Tests/TradeRoutesTests.cs` |
| AC10 | `TradeRoutesTableShowsEveryGoodOfLargeRoute` (256 stations, 512 distinct goods); the documented values: the Reviewer reads *Memory* against the Dev's report | `tests/Censio.Server.Tests/TradeRoutesTableTests.cs` |

Inputs only one guard rejects:

- AC4: names `apple`, `Bread`, `Zebra`, `Ähre` (a culture-aware or case-sensitive comparison orders them otherwise), and two
  goods of one name with the higher GUID first in the station list (a sort without the GUID keeps that order); two names that
  differ only after 256 units, the later one with the lower GUID (a sort by the cut name orders them by GUID).
- AC7: the set with only GUID 0 fails if `HasGoodsToTell` is reused; the good on a route elsewhere fails if the view's own
  `Goods` decide.

## Approach

**View.** `CreateRoute` loses its parameter `withGoods` and always fills `Goods`, so the island page's view also holds the
goods of the routes that stop there, and `TradeRoutesView.Goods` their items. `CreateTradeRoutes` sets the new `HasGoods`
from the whole set: some station of some route loads or unloads a product other than 0. `HasGoodsToTell` and `Deliveries`
stay as they are. The summaries of `CreateTradeRoutes` and of `TradeRoutesView.Goods` are brought in line.

**Links.** The new `RouteGoodLinks` is built from a profile, a `TradeRoutesView` and a language. It orders `routes.Goods` once
by shown name (`StringComparer.OrdinalIgnoreCase`), then GUID, and keeps one `RouteGoodLink` per good: name, address
(`PageAddress.GoodsResultLink`) and rank. The name is cut after the ordering: one of more than `MaxNameLength` (256) UTF-16
code units keeps its first 255, or 254 where the cut would split a surrogate pair, and ends in `…`. `LinksOf` gives a route's links ordered by rank, so a render compares numbers, not
names, and every link of a good shares one address and one name text.

**Shared home.** `DataPageBase.GoodLinksFor`, beside `AddressesFor`, returns `null` when the view has no trade routes or
`HasGoods` is false. Otherwise it returns `HeldGoodLinks`, built when there is none or its `Language` is not the shown one.
`Show` sets `HeldGoodLinks` to `null` in every mode, not in the virtual `OnShown`, which `TradeRoutes` overrides without a
base call. So the links go with their view, also when no table is rendered afterwards, and they hold no reference to it.

**Table.** `TradeRoutesTable` gets `GoodLinks`; both pages pass `GoodLinksFor(view)`, the trade routes page the one of the
whole view, not of the filtered routes. With `null` the table has no goods column.

Layout: the last column, after `Stations`, header `Texts.GoodsEntry`, left-aligned, the cell with the class
`censio-island-links` (no new style). Links are plain `<a href>` without further attributes, separated by `, ` outside the
links; the cell wraps like the stations cell. A route without goods shows `–`.

The column has no bound beyond the contract's (116,508 goods, 256 a station), as the spec's N2 decides.

Early draft PR: no

## Options considered

- **A column per route, linked to the goods search** (chosen).
- **Goods per station with the direction** — names nearly every good twice (spec, *Open questions*).
- **Links to the good's charts on an island** — a route names several islands.
- **A limit with `and <n> more`** — hides what the column is for.
- **Order and addresses in the view** — the view would know language and addresses; record 0142 rejected that.
- **`MudLink`** — a component per link; record 0142 measured 250.3 MiB against 30.1 MiB for 52,428 links.

The reasons are in record 0143.

## Affected projects and types

| Project | Type / file | Change |
| ------- | ----------- | ------ |
| `Censio.Server` | `RouteGoodLink.cs`, `RouteGoodLinks.cs` | new |
| `Censio.Server` | `TradeRoutesView.cs` | `HasGoods` |
| `Censio.Server` | `ProfileViewBuilder.cs` | goods for the island page, `HasGoods` |
| `Censio.Server` | `Components/Pages/DataPageBase.cs` | `HeldGoodLinks`, `GoodLinksFor`, the release in `Show` |
| `Censio.Server` | `Components/TradeRoutesTable.razor`, `.razor.cs` | the column |
| `Censio.Server` | `Components/Pages/TradeRoutes.razor`, `IslandDetail.razor` | pass `GoodLinks` |

## Signatures (for the Dev's skeleton)

`RouteGoodLink` (new, `public sealed class RouteGoodLink`):

- `public required string Name { get; init; }`
- `public required string Address { get; init; }`
- `public required int Rank { get; init; }`

`RouteGoodLinks` (new, `public sealed class RouteGoodLinks`):

- `public RouteGoodLinks(Guid profileId, TradeRoutesView routes, UiLanguage language)`
- `public IReadOnlyList<RouteGoodLink> LinksOf(TradeRouteView route)`
- `public const int MaxNameLength = 256`
- `public UiLanguage Language { get; }`

`TradeRoutesView`:

- `public bool HasGoods { get; init; }`

`TradeRoutesTable`, a component parameter:

- `public RouteGoodLinks? GoodLinks { get; set; }`

`DataPageBase`:

- `protected RouteGoodLinks? HeldGoodLinks { get; private set; }`
- `protected RouteGoodLinks? GoodLinksFor(ProfileView view)`

The skeleton adds these members only; the pages and the table's markup stay as they are, so the project's existing tests pass
on it. No member is deleted that a test or another type calls.

## Test files

New: `tests/Censio.Server.Tests/RouteGoodLinksTests.cs`. Extended: `TradeRoutesTableTests.cs`, `TradeRoutesTests.cs`,
`TradeRoutesFilterTests.cs`, `IslandDetailTests.cs` and `ProfileViewBuilderTests.cs` in the same directory.

No existing call site breaks: `HasGoods` and `GoodLinks` are optional. Existing tests whose routes carry goods see the new
column; the Tester adapts them in step 5:

- `TradeRoutesTests`: `TradeRoutesFixtureReplayListsLastFrameRoutes` and its helper `ExpectedFixtureRows` (header and cell).
- `IslandDetailTests`: `IslandDetailTradeRoutesMessageUpdatesWithoutTrendRead`, `IslandDetailUnknownStationIsPlainText`,
  `IslandDetailUnknownStationBecomesLinkWithTick` and the helper `SectionStationLinks`, which take the stations cell as the
  last one: they select the seventh cell.

- `TradeRoutesFilterTests`: `TradeRoutesWithoutFilterRendersSummaryAndTableUnchanged` renders the table alone; it passes
  `GoodLinks` built from the same profile, the read's whole `TradeRoutesView` and the language. The comparison of the
  markup stays as strict as it is.

`StationLinkSelector` of `TradeRoutesTests` also means the last cell; its sets carry no goods, so it stays, and the new tests
do not use it. `TradeRoutesProbe` also gives the page's `HeldGoodLinks`. No test double is added. Files no unit test can cover: none.

## Areas

- `docs/areas/web-trade-routes.md (+370 words)`
- `docs/areas/web-pages.md (+4 words)`

## Documentation updates

All by the Dev, once the code is green:

- `docs/areas/web-trade-routes.md`:
  - *Scope*: the goods of a route among what the tables show.
  - *Behavior*: the column in the list of the table's columns, English and German; content, order, separator, `–`, GUID 0,
    fallback names; absent while the whole set has no good, on both pages; a filter does not shorten a cell.
  - *Island list and island page*: the table there lists all goods of the route.
  - *Links and highlight*: a good's link, its address and its style.
  - *Live updates*: names and order follow a catalog and the language.
  - *Limits and errors*: the island page's view holds the distinct goods of its routes; an open page holds one name, address
    and rank per distinct good of the shown view, released with it. The bound of a link's text (spec, N5).
  - *Memory*: all values of the trade routes page (its three sets) and of the island page (its two cases) measured again with
    the column, the row *One filter change, rendering included* too, and the new island page case *distinct goods* (spec, N2).
    The method is the one described there; the harness stays outside the repository. The Dev reports the raw values, and
    states beside them the size of one full render batch, or of the prerendered HTML, for *distinct goods* with names of 256
    units.
  - *Related decisions*: record 0143.
- `docs/areas/web-pages.md`, *Reads and memory*: the island page holds the routes that stop at its island `with their goods`.
- `docs/USER_GUIDE.md`, English and German: *Regions and islands* / *Regionen und Inseln* (the section lists each route's
  goods, all of the route) and *Trade routes* / *Handelsrouten* (the goods are listed; a good opens its result in the goods
  search).
- `docs/UNIT_TESTS.md (Test doubles +7 words)`, by the Tester: the entry of `TradeRoutesProbe` names the held good links.

Swept without a change: `docs/ARCHITECTURE.md`, `README.md`, `docs/areas/web-ui.md` (the contrast pairs cover the links; the
start page's card text stays), `docs/areas/server-state.md`, `.squad/project.md`.

## Architecture check

No guarantee is touched: no route, contract, storage or configuration changes. The pages still hold a view and no profile
state (`docs/areas/web-pages.md`): `RouteGoodLinks` references neither, only the good names.

## Security considerations

- [x] Every byte or length limit on parsed input: no limits; no input is parsed.
- [x] Every exception that can reach a user-visible failure reason or message: none.
- Good names come from the uploaded catalog and are rendered as Razor text, never as markup (AC9). An address holds the
  profile's identity and an int32 only, never a name. Nothing is logged.
- A link's text is bounded to 256 UTF-16 code units, so the good names of a full column come to at most 30 million units
  (116,508 goods times 256) instead of gigabytes.
- Anyone who reaches the port can open tabs that hold up to 116,508 more links each: the risk record 0097 accepts, with the
  new values measured.

## Decision records

- `docs/decisions/0143-goods-of-a-route-as-a-column-of-links-to-the-goods-search.md` (Proposed)

## Challenge

- m1, the comparison of the standalone table breaks: accepted. *Test files* names the test and how it is adapted.
- m2, the held links outlive their view: accepted, with Security finding 2 below.
- m3, no `HasGoods` input with a good only among the unloads: accepted, a row in AC7.

## Security review

- Finding 1, no bound on a good's name: accepted. Links show at most 256 units (*Approach*, *Links*; spec N5 and AC3); the
  order uses the whole name, and `RouteGoodLinksCutLongNames` pins the bound.
- Finding 2, the held links keep a superseded view: accepted. `Show` drops them in every mode and they no longer reference the
  view (*Approach*, *Shared home*); `TradeRoutesReleasesGoodLinksWithTheirView` pins both cases.
- Finding 3, the size of a render batch is not measured: accepted now, in *Documentation updates*, *Memory*.

## Out of scope / follow-ups

As *Out of scope* of the spec. The amounts are a separate issue the Product Manager named; none is created here.
