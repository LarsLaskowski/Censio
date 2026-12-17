# Plan: Efficiency view

Source: Issue #49 | [spec.md](spec.md)
Tier: security — a new data page adds a route reachable without login (*network exposure* in *Tiers*).
Security areas touched: Network exposure (the new route `/profiles/{profile}/sessions/{session}/efficiency`); Logging and
showing external data (the new page and its builder show island and good names from the tick and the catalog)

## Problem / root cause

See [spec.md](spec.md), *Problem*.

## Verified facts

| # | Claim | Evidence | Status |
| - | ----- | -------- | ------ |
| 1 | The server holds every entry's generation, perfect generation, building count, summed and average productivity; the floats are `float?` (non-finite crosses as `null`), the building count a plain `int` | `src/Censio.Contracts/ContractTickEntry.cs`; `src/Censio.Companion.Core/ContractMessageConverter.cs:195-219` | confirmed |
| 2 | Nothing on the server shows perfect generation or summed productivity today | `grep PerfectGeneration src/Censio.Server` finds nothing; the goods table shows `AverageProductivity` (`ProfileViewBuilder.cs:250`) | confirmed |
| 3 | Perfect generation is no upper bound; building count 0 gives perfect generation and summed productivity 0; average = 100 × summed / count | `docs/protocol.md` lines 75-88 | confirmed |
| 4 | The contract refuses no negative building count and no negative float | `ContractRules.CheckEntry` (`src/Censio.Contracts/ContractRules.cs:529-543`) checks only that floats are allowed | confirmed |
| 5 | The catalog holds no recipes | `docs/areas/game-catalog.md` reads regions, goods, workforce, buildings only | confirmed |
| 6 | The balance builds a region view from the islands' first entries of the latest tick, only for a page that asks, by `int? balanceSession` through `DataPageBase.BalanceSession`, `PageReader.ReadAsync` and `ProfileViewBuilder.Build` | `RegionBalanceBuilder.cs:34-79`, `DataPageBase.cs:133,238-244,295,320,327`, `PageReader.cs:98-147`, `ProfileViewBuilder.cs:69-131` | confirmed |
| 7 | `ProfileViewBuilder.Build` has seven parameters already, so one more parameter fails S107 | `ProfileViewBuilder.cs:69`; `.squad/stack.md`, *Writing code* | confirmed |
| 8 | `PageFormat.Percent` takes `float?` and prints a rounded negative zero as `-0%`; `PageFormat.Rate` already has a `float?` and a `double?` overload | `PageFormat.cs:37-111` (`Math.Round(...).ToString("0")`, no zero guard; `Round` at 182-188 has one) | confirmed |
| 9 | The island list renders `All regions · Goods balance` and a test pins the whole line | `RegionIslands.razor:11-14`; `RegionIslandsTests.cs:162-187` | confirmed |
| 10 | The tick has at most 256 islands and 524,288 entries and pairs | `ContractReader.cs` `MaxIslands`, `MaxEntriesAndPairs` | confirmed |
| 11 | The last tick with data of `long-session.jsonl` holds rows with a ratio and rows with `–` (building count 0) | to verify: the Tester, step 5, in the AC1 test's guard asserts; if not, the test uses `protocol-3-session.jsonl` and says so in its report | unverified |
| 12 | Calls that pass `null` for the balance session and a goods request still compile after the change | `ProfileViewBuilderTests.cs:481` and `PageReaderTests.cs:411` pass a literal `null`, which converts to `RegionPageRequest?`; the `int?` overloads with fewer parameters stay | confirmed |

## Tests per criterion

| AC | Test(s) | Test file |
| -- | ------- | --------- |
| AC1 | `PageReaderFixtureEfficiencyGivesReplayedValues`; `RegionEfficiencyBuilderBuildRatioFromRawValuesRoundedOnce`; `RegionEfficiencyBuilderBuildNegativeZeroRatioSortsAsZero`; `PageFormatFormatsDoublePercentRoundedOnce`; `PageFormatPercentNegativeZeroShowsZero` | `tests/Censio.Server.Tests/PageReaderTests.cs`; `RegionEfficiencyBuilderTests.cs`; `PageFormatTests.cs` |
| AC2 | `RegionEfficiencyBuilderBuildRatioWithoutPositivePerfectGenerationIsNull` (data rows: perfect 0, -1, `null`, generation `null`); `RegionEfficiencyRenderRowWithoutRatioShowsDashLast` | `RegionEfficiencyBuilderTests.cs`; `RegionEfficiencyTests.cs` |
| AC3 | `RegionEfficiencyBuilderBuildRatioAboveHundredIsNotCapped`; `RegionEfficiencyBuilderBuildTinyPerfectGenerationGivesFiniteRatioSortedLastOfValues` (`float.Epsilon` perfect, `float.MaxValue` generation) | `RegionEfficiencyBuilderTests.cs` |
| AC4 | `RegionEfficiencyBuilderBuildIslandProductivityWeightsByBuildings`; `RegionEfficiencyBuilderBuildRegionProductivityOverAllIslands`; `RegionEfficiencyBuilderBuildProductivitySkipsEntryWithoutSummed`; `RegionEfficiencyBuilderBuildProductivityWithoutBuildingsIsNull` (sums 0 and below); `RegionEfficiencyBuilderBuildCountsFirstEntryOnly`; `RegionEfficiencyBuilderBuildProductivityCountsRowsBeyondCap`; `RegionEfficiencyBuilderBuildBuildingSumDoesNotOverflow` | `RegionEfficiencyBuilderTests.cs` |
| AC5 | `RegionEfficiencyBuilderBuildKeepsFiveHundredRowsByRatioKeyAndGuid`; `RegionEfficiencyRenderOrdersRowsByRatioIslandAndGood`; `RegionEfficiencyRenderOrdersIslandsByProductivityAndName`; `RegionEfficiencyRenderShowsCapLine` (both languages) | `RegionEfficiencyBuilderTests.cs`; `RegionEfficiencyTests.cs` |
| AC6 | `RegionEfficiencyRenderShowsHeadingRegionLineTablesAndAsOf` (both languages: headers, a row, percent forms, region line, links); `RegionEfficiencyRegionWithoutValuesShowsNoValuesText`; `RegionEfficiencyStatusTextShowsRegionsHeading`; `RegionEfficiencyAddressNamingNothingShowsNotFound`; `RegionEfficiencyOtherSessionOfRegionShowsSameRegion`; `RegionEfficiencyAddressChangeToOtherRegionShowsOtherRegion`; `RegionEfficiencyRenderShowsFallbackNamesWithoutIcon`; `RegionEfficiencyRenderShowsMarkupNamesAsText`; `RegionIslandsRenderShowsGoodsBalanceLink` (adapted: the line `All regions · Goods balance · Efficiency`, the third link to `/sessions/3245/efficiency`); `PageAddressEfficiencyLinkReturnsEfficiencyAddress` | `RegionEfficiencyTests.cs`; `RegionIslandsTests.cs`; `PageAddressTests.cs` |
| AC7 | `RegionEfficiencyTickOfProfileUpdatesRows`; `RegionEfficiencyCatalogNoticeShowsNewNamesAndOrder`; `RegionEfficiencyStoredIconAppearsLive`; `RegionEfficiencyTradeRoutesNoticeOrOtherProfileLeavesPage` | `RegionEfficiencyTests.cs` |
| AC8 | check: the Reviewer reads `docs/USER_GUIDE.md` (English and German bullets) against AC8 in step 8 | — |
| AC9 | `ProfileViewBuilderBuildWithEfficiencyRequestHoldsEfficiencyOnly`; `ProfileViewBuilderBuildWithBalanceSessionHoldsNoEfficiency`; `PageReaderReadAsyncWithEfficiencyRequestBuildsEfficiency` (held and stored); `RegionEfficiencyBuilderBuildKeepsFiveHundredRowsByRatioKeyAndGuid` (row count); the build cost: `manual: Dev, after green, a throwaway Release test on the largest tick (256 islands, 524,288 distinct goods; and all islands with the same 2,048 goods), median of 10 runs after a warm-up, written into web-efficiency.md`; no logging: the Reviewer checks that page and builder take no logger | `ProfileViewBuilderTests.cs`; `PageReaderTests.cs`; `RegionEfficiencyBuilderTests.cs` |

## Approach

**Request.** `int? balanceSession` in the widest overloads of `PageReader.ReadAsync` and `ProfileViewBuilder.Build`
becomes `RegionPageRequest? region` (session GUID and `RegionPage` `Balance` or `Efficiency`); the narrower overloads
that take `int? balanceSession` stay and map a value to `new RegionPageRequest(session, RegionPage.Balance)`. In
`DataPageBase` the virtual `BalanceSession` becomes `RegionRequest`; `IsShownViewStale` drops the view when
`view.RegionOf(region.Page)` does not hold the session; the re-check after the read compares `RegionRequest`.
`ProfileView.RegionOf(page)` gives `Balance?.Region` or `Efficiency?.Region`, the one home of that switch.

**View builder.** In `ProfileViewBuilder.Build` the three lines of `var balance = …` give way to a private
`FindRegion(regions, region, page)` (the region holding the session when the request's page matches, else `null`);
the initializer sets `Balance` and `Efficiency` from it, so `Build` grows by at most two lines.

**Shared iteration.** The loop over the region's islands with entries and their first entry per good moves out of
`RegionBalanceBuilder` into `RegionEntries` (`HasValues`, `FirstEntries`), which both builders use; the balance's
behavior does not change (its tests stay as they are).

**Efficiency builder.** One pass over `RegionEntries.FirstEntries`: per entry a candidate row with
`Efficiency = 100.0 * generation / perfectGeneration` in `double` when both are values and perfect generation is above
0, else `null`; per island and for the region a `double` sum of summed productivity and a `long` sum of building counts
over the entries whose summed productivity is a value (all entries, not only the rows kept). An island's and the
region's productivity is `100.0 * summed / buildings` when `buildings > 0`, else `null`. The raw `double` is kept;
`PageFormat.RoundPercent` (whole number, midpoint away from zero, negative zero → 0) rounds it for sorting and showing,
so it is rounded once and never cast to an integer. The rows kept: the first 500 by `Efficiency is null`, rounded
efficiency, session GUID, island ID, area index, product GUID; `RowCount` is all candidates. `Islands` holds one entry per
island with entries (at most 256). The view holds names, GUIDs and figures, no tick or state reference.

**Page.** `RegionPageBase : DataPageBase` holds what balance and efficiency share — the parameters `Profile` and
`Session`, `AddressKey`, `RegionRequest`, `ResolveTarget`, `IsKnown` (by `view.RegionOf(Page)`) — and `RegionBalance`
inherits it, keeping only its own members. `RegionEfficiency.razor` (route `/profiles/{Profile}/sessions/{Session}/efficiency`):
heading and tab title as the balance (`Efficiency` when ready, `Regions` otherwise); the region line; `DataStatus`; then
the status text, or `NoRegionValues` when `HasValues` is false, or: `<p>` with `RegionProductivityFormat`; a dense hover
`MudSimpleTable` of islands (`Island` link to `PageAddress.IslandLink`, `Productivity` right-aligned); a second dense
hover table of goods (icon 24 px as the balance, `Good` link to `PageAddress.GoodLink`, `Island` link, then
`Production`, `Perfect production`, `Efficiency`, `Productivity`, `Buildings` right-aligned with `PageFormat.Rate`,
`Percent`, `Count`); the cap line `ShowingRowsFormat` when `RowCount > Rows.Count`. No headings above the tables. The
code-behind orders the rows (rounded efficiency, `null` last, island shown name via `PageNames.Island`, good shown name,
both `OrdinalIgnoreCase`, then key and GUID) and the islands (rounded productivity, `null` last, shown name, key).
The island list adds `<text> · <MudLink Href="@PageAddress.EfficiencyLink(…, linked.SessionGuids[0])">@Texts.Efficiency</MudLink></text>`
after the balance link.

**Texts** (`UiTexts`, both instances): `Efficiency` `Efficiency`/`Effizienz` (heading, link, column);
`ColumnPerfectProduction` `Perfect production`/`Optimale Produktion`; `RegionProductivityFormat`
`Productivity of the region: {0}`/`Produktivität der Region: {0}`; `ShowingRowsFormat` `Showing {0} of {1} rows.`/
`{0} von {1} Zeilen angezeigt.`. Existing texts serve the rest.

**Resource bounds.** The page reads through `PageReader` only (held state or the one gated read), observed by
`FakeProfileStateSource` in `PageReaderTests` as for the balance; the view's bound is observed through `Rows.Count`,
`Islands.Count` and the absence of `Efficiency` on views of other requests.

Early draft PR: no

## Options considered

- **A parameter `int? efficiencySession` beside `balanceSession`** — fewest changed lines; but `ProfileViewBuilder.Build`
  reaches eight parameters (S107) and each later region page would add another. Lost to `RegionPageRequest`.
- **One request bundling trade routes, region and goods** — removes the overload chain; but rewrites every page's
  read and the readers' tests for no behavior. Out of scope.
- **Duplicating the balance's page members and first-entry loop** — no change to balance files; but the new-code
  duplication condition of the quality gate fails. Lost to `RegionPageBase` and `RegionEntries`.
- Page layout and productivity weighting: [record 0124](../../docs/decisions/0124-region-efficiency-on-a-page-of-its-own-from-the-latest-ticks-first-entries.md)
  (a column on the island detail, a section per island, the plain mean, the ratio of rounded values).

## Affected projects and types

| Project | Type / file | Change |
| ------- | ----------- | ------ |
| Censio.Server | `RegionPage.cs`, `RegionPageRequest.cs`, `RegionEntries.cs`, `RegionEntry.cs`, `RegionEfficiencyBuilder.cs`, `RegionEfficiencyView.cs`, `EfficiencyRow.cs`, `EfficiencyIsland.cs` | new |
| Censio.Server | `Components/Pages/RegionPageBase.cs`, `RegionEfficiency.razor`, `RegionEfficiency.razor.cs` | new |
| Censio.Server | `RegionBalanceBuilder.cs`, `ProfileViewBuilder.cs`, `ProfileView.cs`, `PageReader.cs`, `PageFormat.cs`, `PageAddress.cs`, `UiTexts.cs`, `Components/Pages/DataPageBase.cs`, `RegionBalance.razor`, `RegionBalance.razor.cs`, `RegionIslands.razor` | changed |

## Signatures (for the Dev's skeleton)

Types in `Censio.Server` (namespace of their folder), properties public required with get and init unless stated:

- `public enum RegionPage { Balance, Efficiency }`
- `public sealed record RegionPageRequest(int SessionGuid, RegionPage Page);`
- `internal readonly record struct RegionEntry(IslandView Island, ContractTickEntry Entry);`
- `RegionEntries` (internal static class): `public static bool HasValues(RegionView region, IReadOnlyDictionary<IslandKey, ContractTickIsland> tickIslands)`, `public static IEnumerable<RegionEntry> FirstEntries(RegionView region, IReadOnlyDictionary<IslandKey, ContractTickIsland> tickIslands)`
- `RegionEfficiencyBuilder` (public static class): constant `RegionEfficiencyBuilder.MaxRows` (int, 500); `public static RegionEfficiencyView Build(RegionView region, IReadOnlyDictionary<IslandKey, ContractTickIsland> tickIslands, PageCatalog? catalog, IReadOnlySet<string>? missingIcons)`
- `RegionEfficiencyView` (public sealed class): `RegionEfficiencyView.Region` (RegionView), `RegionEfficiencyView.HasValues` (bool), `RegionEfficiencyView.Rows` (IReadOnlyList of EfficiencyRow), `RegionEfficiencyView.RowCount` (int), `RegionEfficiencyView.Islands` (IReadOnlyList of EfficiencyIsland), `RegionEfficiencyView.Productivity` (double?)
- `EfficiencyRow` (public sealed class): `EfficiencyRow.Island` (IslandKey), `EfficiencyRow.IslandName` (string), `EfficiencyRow.ProductGuid` (int), `EfficiencyRow.Name` (ShownName), `EfficiencyRow.IconReference` (string?), `EfficiencyRow.Production` (float?), `EfficiencyRow.PerfectProduction` (float?), `EfficiencyRow.Efficiency` (double?, raw), `EfficiencyRow.Productivity` (float?), `EfficiencyRow.Buildings` (int)
- `EfficiencyIsland` (public sealed class): `EfficiencyIsland.Key` (IslandKey), `EfficiencyIsland.Name` (string), `EfficiencyIsland.Productivity` (double?, raw)
- `ProfileView.Efficiency` (RegionEfficiencyView?, optional init) and `public RegionView? RegionOf(RegionPage page)`
- `public static ProfileView Build(StoredProfileState state, PageCatalog? catalog, IReadOnlySet<string>? missingIcons, IslandKey? island, bool tradeRoutes, RegionPageRequest? region, GoodsRequest? goods)` on `ProfileViewBuilder`, replacing the overload with int? balanceSession and GoodsRequest? goods
- `public async Task<PageRead> ReadAsync(Guid profileId, IslandKey? island, bool tradeRoutes, RegionPageRequest? region, GoodsRequest? goods, CancellationToken cancellationToken)` on `PageReader`, replacing the overload with int? balanceSession and GoodsRequest? goods
- `public static string Percent(double? value, UiLanguage language)` and `internal static double RoundPercent(double value)` on `PageFormat` (the float? overload delegates)
- `public static string EfficiencyLink(Guid profileId, int sessionGuid)` on `PageAddress`
- `UiTexts.Efficiency`, `UiTexts.ColumnPerfectProduction`, `UiTexts.RegionProductivityFormat`, `UiTexts.ShowingRowsFormat` (string)
- `DataPageBase.RegionRequest` (protected virtual RegionPageRequest?, default null)
- Deleted: `DataPageBase.BalanceSession`
- `RegionPageBase` (public abstract class in Components/Pages, deriving from DataPageBase): parameters `RegionPageBase.Profile` and `RegionPageBase.Session` (string?, get/set, with the Parameter attribute), the protected abstract property `RegionPageBase.Page` (RegionPage), and the overrides of AddressKey, RegionRequest, ResolveTarget and IsKnown
- `RegionEfficiency` (partial page, inheriting RegionPageBase): its override of Page returns RegionPage.Efficiency

The skeleton holds for real: the route of the RegionEfficiency page, the UiTexts values, EfficiencyLink, the
`RegionRequest` plumbing and `RegionPageBase` with the balance moved onto it (the balance tests must stay green);
the island-list link and the new page's markup may stay as stubs.

## Test files

New: `tests/Censio.Server.Tests/RegionEfficiencyBuilderTests.cs`, `tests/Censio.Server.Tests/RegionEfficiencyTests.cs`.
Extended: `PageReaderTests.cs`, `ProfileViewBuilderTests.cs`, `PageFormatTests.cs`, `PageAddressTests.cs`. Adapted by the
Tester: `RegionIslandsTests.RegionIslandsRenderShowsGoodsBalanceLink` (expected line and links, AC6).

Existing test call sites of the changed signatures: none to adapt (fact 12); `RegionBalanceTests` and
`RegionBalanceBuilderTests` stay unchanged and guard the moved balance code.

Files no unit test can cover: none.

## Areas

- New area `web-efficiency` (`docs/areas/web-efficiency.md`, about +900 words), scope: the efficiency page of a region —
  route and link, layout, the two tables, ratio and weighted productivity with their rounding, the `–` cases, order and
  the 500 rows, texts, live updates, memory and the measured cost, logging. Not here: frame, formats, addresses (web-pages).
- `docs/areas/web-pages.md (+70 words)`: scope line, route table, headings, island list link, an *Efficiency* pointer
  section, *Reads and memory* (line 281), *Not here* (line 318 drops #49).
- `docs/areas/web-ui.md (+6 words)`: the lists of data-page documents (lines 160, 198).
- `docs/areas/README.md`: the index row of `web-efficiency`; `web-pages`' *Not here* cell names it.

## Documentation updates

All by the Dev, once green, against the code:

- `docs/areas/web-efficiency.md` (new, from `_template.md`) and its index row; `web-pages.md`, `web-ui.md` as *Areas*.
- `docs/ARCHITECTURE.md` (line 63): the efficiency page of a region with record 0124 and `areas/web-efficiency.md`.
- `README.md` lines 22 and 255: the efficiency page in the web-pages bullet, English and German.
- `docs/USER_GUIDE.md` after lines 647 and 1415: an `Efficiency` / `Effizienz` bullet (AC8): the link, the columns, a
  ratio above 100 % is possible because perfect generation is no upper bound, `–` cases, the weighted productivity, and
  that the unit of generation is assumed per minute, not known.
- `.squad/project.md (+20 words)`: *Network exposure* adds `/profiles/{profile}/sessions/{session}/efficiency` and
  [web-efficiency]; *Logging and showing external data* adds `RegionEfficiency`, `RegionEfficiencyBuilder` and
  [web-efficiency] — the Dev reports the exact text, the orchestrator writes it.
- Record 0124 goes `Accepted` with the PR (Lead).

## Architecture check

No guarantee of `.squad/project.md` is touched: the page is read-only, reachable without login like every data page
(record 0006), reads through the page reader (record 0074), and stores nothing.

## Security considerations

- [ ] No limits on parsed input: the address segments are parsed by `PageAddress.TryParseProfile`/`TryParseSession`
  as on the balance; the view's bounds (500 rows, ≤256 islands) apply to the tick as stored.
- [ ] None: a malformed or unknown address shows `Not found.`, a failed read the reload text; no exception text
  reaches the page, and names render as text (Razor encodes).
- Accepted risk as the balance: a load costs one build on the profile's latest tick, unbounded in count; measured (AC9)
  and stated in the area document.

## Decision records

- `docs/decisions/0124-region-efficiency-on-a-page-of-its-own-from-the-latest-ticks-first-entries.md` (Proposed)

## Out of scope / follow-ups

Recipes and production chains, trends of efficiency, sorting by column (spec, *Out of scope*).

## Challenge notes

Plan challenge, feature #49 (Efficiency view), mode `plan`. Work folder: /home/user/Censio/specs/feature-49-efficiency-view/

The plan holds up against the code. These claims are confirmed:
- Fact 6/7: `ProfileViewBuilder.Build` already takes 7 parameters (/home/user/Censio/src/Censio.Server/ProfileViewBuilder.cs:66). The balance is built at lines 111-113. `DataPageBase.BalanceSession` and `IsShownViewStale` are at /home/user/Censio/src/Censio.Server/Components/Pages/DataPageBase.cs:133, 238-242, 295 and 327. The re-check at line 327 compares with `!=`, which stays correct for a `record` request.
- Fact 12: every existing call to the widest overloads passes a literal `null` in that position (ProfileViewBuilderTests.cs:481, PageReaderTests.cs:411). The 6-argument call `Build(..., false, null)` at ProfileViewBuilder.cs:23 still resolves to the `int?` overload, which is the only overload with 6 parameters. The calls that need rewriting are internal: ProfileViewBuilder.cs:52 and PageReader.cs:85 and 139-145. The plan's overload mapping covers them.
- Fact 8: `PageFormat.Percent(float?)` has no negative-zero guard (/home/user/Censio/src/Censio.Server/PageFormat.cs:99-111), unlike `Round` at lines 182-188.
- `linked.SessionGuids[0]` is the smallest session GUID, because regions are ordered by it (ProfileViewBuilder.cs:110). `PageAddress.IslandLink` and `GoodLink` exist, and so do `PageNames.Island`, `UnnamedIsland`, `GoodFallbackFormat` and `NoRegionValues` in UiTexts. The new cap line can follow the existing `string.Format(CultureInfo.InvariantCulture, …)` pattern (RegionBalance.razor:67).
- The largest ratio, `float.MaxValue / float.Epsilon × 100` ≈ 2.4e85, is finite as a `double`, so AC3's test is sound.
- `long-session.jsonl` is the 21,091-entry recording that docs/protocol.md lines 75-88 draws its perfect-generation and building-count-0 facts from. Fact 11 is therefore very likely true; the Tester's guard assert stays as planned.
- The anchor lines named in *Documentation updates* are correct: USER_GUIDE.md 647/1415, README.md 22/255, ARCHITECTURE.md 63, web-pages.md 281/318.

Objections:

1. minor: Making `Percent(float?)` delegate to `RoundPercent` changes the island detail's productivity cell (IslandDetail.razor:69): a value such as -0.4 now shows `0%` instead of `-0%`. Neither *Areas* nor the tests record this. Why it matters: it is an unlisted behavior change on an existing page, even if a harmless one. Instruction: the Tester adds a row with a negative value that rounds to zero (e.g. `-0.4f`, expected `0%`) to `PageFormatTests.PageFormatFormatsPercentAsStored`. The Dev adds "a rounded negative zero shows `0%`" to the productivity bullet of *Number formats* in /home/user/Censio/docs/areas/web-pages.md (lines 119-120).

2. minor: The *Efficiency builder* paragraph says "per entry a candidate row" without saying when names and icons are resolved. A tick at the contract's limit has up to 524,288 entries. Why it matters: resolving `PageNames.Good` and `GoodIcon` for every candidate adds catalog lookups and allocations to the build cost AC9 measures. Instruction: the Dev sorts and caps the candidates on raw keys and figures only, and resolves the good's name and icon (and the island's name) only for the 500 rows kept. This matches `RegionBalanceBuilder`, which calls `CreateRow` after `Take(MaxRows)` (/home/user/Censio/src/Censio.Server/RegionBalanceBuilder.cs:68-73).

## Security notes

Security plan review: feature #49, efficiency view (specs/feature-49-efficiency-view/spec.md and plan.md)

Inputs read: /home/user/Censio/specs/feature-49-efficiency-view/spec.md, plan.md, tasks.md, log.md; `.squad/project.md` (*Security areas*); `src/Censio.Server/RegionBalanceBuilder.cs`; `src/Censio.Server/PageFormat.cs`; `src/Censio.Contracts/ContractRules.cs` (CheckEntry, IsAllowed); `docs/areas/web-balance.md` (*Limits and errors*); `RegionBalance.razor.cs` (how addresses are parsed); and the server sources, searched for loggers.

**Tier and areas.** The `security` tier is correct: the plan adds a new route reachable without login, and it lists both areas that route touches (*Network exposure*, *Logging and showing external data*). Nothing changes a security control below that tier.

**What I checked and found sound**
- **Untrusted address input.** Profile and session are parsed only by the existing `PageAddress.TryParseProfile` and `TryParseSession`, the same way as on the balance page. A malformed or unknown address shows `Not found.` and is not echoed back (spec E7). Links are built from GUIDs and integers only.
- **Names rendered as text.** Island and good names are shown as text and Razor encodes them (spec E8, with a test for names containing markup: `RegionEfficiencyRenderShowsMarkupNamesAsText`). Icons go through the existing icon reference and `missingIcons` path, as on the balance page.
- **Numbers stay finite.**
  - `ContractFloatJsonConverter` and `ContractRules.IsAllowed` reject non-finite floats (`float.IsFinite`, ContractRules.cs:97), so every float the builder sees is finite.
  - The largest possible ratio is `float.MaxValue / float.Epsilon × 100`, about 2.4e85, which is finite in `double`.
  - Summed productivity is added up in `double`: at most 524,288 × 3.4e38, about 1.8e44.
  - Building counts are added up in `long`: 524,288 × `int.MaxValue` fits.
  - Productivity is divided only when the building count is above 0, and efficiency only when perfect generation is above 0. So no NaN or Infinity can reach sorting or formatting.
  - Formatting uses `CultureInfo.InvariantCulture` (PageFormat.cs, `Percent`).
- **Logging.** `PageReader` and `DataPageBase` take no logger. The plan adds none to the page or the builder (N3), and the Reviewer checks this (AC9).
- **Memory held by the view.** The view keeps at most 500 rows of plain values plus one figure per island (at most 256), and holds no tick or state reference. The only thing holding a `ContractTickEntry` is `RegionEntry`, which is internal and used only during the build. The plan carries over the risk the balance page already accepts (one build per page load, measured) and records it under *Security considerations*.
- No measurement is needed before approval: no security property here rests on measured or library behavior beyond the float checks above, which I read in the code.

**Findings**

[NON-BLOCKING] 1. Plan, *Efficiency builder* and AC9 row of *Tests per criterion*: the plan states the bound on what the view keeps, but not what the build itself allocates.
- Every entry (up to 524,288) becomes a "candidate row" before the 500 are kept. The plan does not say whether names and icons are looked up for all candidates or only for the kept rows.
- The balance page looks them up only after `Take(MaxRows)` (`RegionBalanceBuilder.cs`, `CreateRow` after `.Take(MaxRows)`). `PageNames.Good` builds a `Good <GUID>` string for every good the catalog lacks, so doing it for every candidate adds one string per entry to each build.
- The measurement only asks for the median time, but `web-balance.md` (*Limits and errors*) states time and allocated bytes, and spec N2 says "as for the balance".

Smallest fix, plan text:
- In *Efficiency builder*, after "`RowCount` is all candidates.", add: "Candidates hold only the island key, product GUID and raw figures; names and icons are resolved for the 500 rows kept only, as the balance's `CreateRow`."
- In the AC9 measurement, change "median of 10 runs after a warm-up" to "median time and allocated bytes of 10 runs after a warm-up".

Recommendation: fix now

[NON-BLOCKING] 2. Plan, *Affected projects and types* and *Documentation updates*: two gaps in how the plan maps the change to the security areas.
- `PageAddress.cs` is changed (new `EfficiencyLink`), and `PageAddress` is listed under *Parsing of external input* in `.squad/project.md`. The plan's *Security areas touched* line does not mention it. The change only builds a link and adds no parse path, so the risk is nil, but the plan should say so.
- The new `RegionEntries` reads external data (island entries) for both builders but is not among the types to add to *Logging and showing external data*.

Smallest fix, plan text:
- Append to the *Security areas touched* line: "; Parsing of external input only by name: `PageAddress` gains the link builder `EfficiencyLink`, no new parse path (the address is parsed by the existing `TryParseProfile`/`TryParseSession`)".
- In *Documentation updates*, change "adds `RegionEfficiency`, `RegionEfficiencyBuilder` and [web-efficiency]" to "adds `RegionEfficiency`, `RegionEfficiencyBuilder`, `RegionEntries` and [web-efficiency]".

Recommendation: fix now
