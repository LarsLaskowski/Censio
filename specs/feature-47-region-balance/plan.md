# Plan: Deficits and surpluses per region

Source: Issue #47 | [spec.md](spec.md)
Tier: security — the change adds a route reachable without login, which `.squad/routing.md` (*Tiers*, row `security`) counts as network exposure, a security control.
Security areas touched: Network exposure (a new route reachable without login, `/profiles/{profile}/sessions/{session}/balance`); Parsing of external input (the new route's address segments, parsed by `PageAddress.TryParseProfile` and `TryParseSession`; `PageAddress.BalanceLink` added); Logging and showing external data (the page shows game names: `RegionBalance`, `RegionBalanceBuilder`)

## Problem / root cause

See [spec.md](spec.md), *Problem*.

## Verified facts

| # | Claim | Evidence | Status |
| - | ----- | -------- | ------ |
| 1 | The pages read a view through `Reader.ReadAsync(profileId, island, ReadsTradeRoutes, token)`; the trade routes are built only on a flag, the pattern the balance follows | `DataPageBase.cs:291`, `PageReader.cs` (`ReadAsync`, `Build`), `ProfileViewBuilder.cs` (`tradeRoutes ? CreateTradeRoutes(…) : null`) | confirmed |
| 2 | The builder already holds the latest tick's islands by key (`tickIslands`) and the regions with their islands and names | `ProfileViewBuilder.cs:38-80` | confirmed |
| 3 | The island list finds its region by any session of the address: `view.Regions.FirstOrDefault(region => region.SessionGuids.Contains(sessionGuid))` | `RegionIslands.razor.cs:79-84` | confirmed |
| 4 | Region sums of a good add the raw floats of the islands' first entries, widened to double, in island key order | `history.md` (*A good point*), `web-charts.md` (*Points, gaps and hourly means*) | confirmed |
| 5 | `PageFormat.Round(double)` (internal) and `PageFormat.Delta(double?)`, `Rate(double?)` exist | `PageFormat.cs:50,81,182` | confirmed |
| 6 | The delta colour class and the icon address are private in `IslandDetail` (`DeltaClass(float?)`, `IconAddress`); `GoodTrend` already reuses `IslandDetail.FindRegion` as `internal static` | `IslandDetail.razor.cs:113,125,135`; `GoodTrend.razor.cs:164` | confirmed |
| 7 | A trade-routes notice is ignored by a page whose `ReadsTradeRoutes` is false; a catalog notice reads every page again with details, an icons notice without details (rebuilding the view) | `DataPageBase.cs:398-422` | confirmed |
| 8 | `Goods in deficit` counts every entry of an island, a good carried twice included (spec E11) | `ProfileViewBuilder.cs:193`, `:172` | confirmed |
| 9 | A tick holds at most 256 islands with distinct keys | `contract.md` (*Bounds*, line 174) | confirmed |
| 10 | Reused texts exist in both languages: `ColumnGood`, `ColumnProduction`, `ColumnConsumption`, `ColumnDelta`, `ShowingGoodsFormat`, `UnnamedIsland`, `RegionsEntry`, `AllRegions` | `UiTexts.cs:37-63,141-147` | confirmed |
| 11 | `web-pages.md` is at `AREA_MAX_WORDS` (5,000; 4,986 by the challenge's count); its *Trade routes* section (lines 98–127) and the trade-routes paragraph of *Reads and memory* (lines 299–319) hold about 895 words | measured by a word split of the lines | confirmed |
| 12 | Record 0097 (trade routes, `Area: web-pages`) is released (`v1.0.0` exists) and stays unedited when its text moves to a new area document | `git ls-remote --tags origin` | confirmed |
| 13 | Existing call sites of `ProfileViewBuilder.Build` (4 and 5 parameters) and `PageReader.ReadAsync` (3 and 4 parameters) keep compiling, since both keep their overloads | `ProfileViewBuilderTests.cs:64-347`, `PageReaderTests.cs:96-408` | confirmed |

## Tests per criterion

| AC | Test(s) | Test file |
| -- | ------- | --------- |
| AC1 | `RegionIslandsRenderShowsGoodsBalanceLink`; `RegionBalanceRenderShowsHeadingRegionLineAndAsOf`, `RegionBalanceRenderShowsNoDeleteButton`, `RegionBalanceOtherSessionOfRegionShowsSameRegion`, `RegionBalanceAddressChangeToOtherRegionShowsOtherRegion` (region A's page, then region B's address: never A's table under B's address, during the read nor after it); `PageAddressBalanceLinkReturnsBalanceAddress` | `RegionIslandsTests.cs`, `RegionBalanceTests.cs`, `PageAddressTests.cs` |
| AC2 | `RegionBalanceBuilderBuildSumsRawValuesOfFirstEntries`, `RegionBalanceBuilderBuildListsGoodWhoseRoundedRegionDeltaIsNotZero` (three islands at `-0.004`), `RegionBalanceBuilderBuildLeavesBalancedGoodOut`, `RegionBalanceBuilderBuildValueNoIslandCarriesIsNull`, `RegionBalanceBuilderBuildIslandWithoutValuesAddsNothing` | `RegionBalanceBuilderTests.cs` |
| AC3 | `RegionBalanceBuilderBuildStatusFollowsRoundedRegionDelta` (DataRows: S2, S3, S4, `-1.004`/`+0.996`); `RegionBalanceRenderStatusTakesItsColour` | `RegionBalanceBuilderTests.cs`, `RegionBalanceTests.cs` |
| AC4 | `RegionBalanceBuilderBuildOrdersIslandCellsByDeltaThenKey`, `RegionBalanceBuilderBuildKeepsTenIslandsPerCellWithCount`; `RegionBalanceRenderIslandCellsLinkGoodPages` (`<name> (<delta>)`, `+<n> more`, `–`, `Unnamed island`) | `RegionBalanceBuilderTests.cs`, `RegionBalanceTests.cs` |
| AC5 | `RegionBalanceBuilderBuildKeepsFiveHundredRowsByStatusDeltaAndGuid`; `RegionBalanceRenderOrdersRowsByStatusDeltaAndName`, `RegionBalanceRenderShowsCapLine`, `RegionBalanceRenderShowsFallbackNamesWithoutIcon`, `RegionBalanceRenderShowsMarkupNamesAsText` | `RegionBalanceBuilderTests.cs`, `RegionBalanceTests.cs` |
| AC6 | `RegionBalanceAddressNamingNothingShowsNotFound` (DataRows: malformed profile, malformed session, unknown profile, session of no region), `RegionBalanceRegionWithoutValuesShowsNoValuesText`, `RegionBalanceNothingToListShowsNoBalanceText`, `RegionBalanceStatusTextShowsRegionsHeading` (both languages); `UiTextsBalanceTextsMatchSpec` (new, a DataRow per new text with English and German, modelled on `UiTextsTradeRoutesTextsMatchSpec`) | `RegionBalanceTests.cs`, `UiTextsTests.cs` |
| AC7 | `RegionBalanceTickOfProfileUpdatesRows`, `RegionBalanceCatalogNoticeShowsNewNamesAndOrder`, `RegionBalanceTradeRoutesNoticeOrOtherProfileLeavesPage` | `RegionBalanceTests.cs` |
| AC8 | `ProfileViewBuilderBuildWithoutBalanceSessionHoldsNoBalance`, `ProfileViewBuilderBuildWithBalanceSessionHoldsRegionBalance`; `PageReaderReadAsyncWithBalanceSessionBuildsBalance`; the caps by AC4 and AC5; logging: check: the Reviewer confirms `RegionBalance` and `RegionBalanceBuilder` take no logger | `ProfileViewBuilderTests.cs`, `PageReaderTests.cs` |
| AC9 | check: the Reviewer reads the `README.md` and `docs/USER_GUIDE.md` diff (both languages, statuses, link, E11) | — |

The page tests use the existing `PageTestHost` and `FakeProfileStateSource`; no new test double.

## Approach

**Build (one pass, bounded).** `ProfileViewBuilder.Build(…, balanceSession)` finds the region holding `balanceSession` as the
island list does (fact 3) and, when found, sets `ProfileView.Balance = RegionBalanceBuilder.Build(region, tickIslands, catalog, missingIcons)`;
otherwise `Balance` is `null`. `RegionBalanceBuilder.Build`:

1. Walks `region.Islands` in key order; an island the tick lacks or with no entries is skipped. `HasValues` is true when one
   island has entries.
2. Per island it takes the first entry of each product GUID (a `HashSet<int>` per island) and adds `Generation`,
   `Consumption`, `Delta` widened to `double` into the good's three nullable sums (a `null` value adds nothing). A non-null
   delta whose `PageFormat.Round` is below 0 adds `(key, name, delta)` to the good's deficit islands, above 0 to its surplus
   islands.
3. A good is listed when it has a deficit or surplus island, or its delta sum rounds to non-zero. Status: rounded sum `< 0`
   → `Deficit`; else a deficit island → `Coverable`; else `Surplus`.
4. Rows are ordered by status, rounded region delta (ascending for `Deficit`, descending otherwise) and product GUID; the
   first `MaxRows` (500) are kept, `RowCount` is the listed count. Each kept row keeps its first `MaxIslands` (10) islands
   per cell, ordered by rounded delta (ascending under deficit, descending under surplus) then key, with the full counts.
   Only kept rows get their name (`PageNames.Good`) and icon (as `ProfileViewBuilder.CreateRow`: an icon whose reference
   is missing is `null`); the transient per-good accumulator is dropped when `Build` returns.

The view holds no `ContractTickIsland` or state reference (N4). Islands are named by `IslandView.Name` (the island list's
name); the page applies `PageNames.Island` for an empty name.

**Page `RegionBalance`** (`@page "/profiles/{Profile}/sessions/{Session}/balance"`, `@inherits DataPageBase`): `AddressKey`
`(Profile, Session)`; `ResolveTarget` parses both as `RegionIslands` does (`PageMode.NotFound` otherwise); `BalanceSession`
returns the parsed session; `IsKnown` is as *Read guard in `DataPageBase`* says; no details read. Layout, top to bottom:

- `<PageTitle>Censio – {Heading}</PageTitle>`, `<h1 class="mud-typography mud-typography-h4">`; `Heading` is `GoodsBalance` in
  `PageMode.Ready`, otherwise `RegionsEntry`.
- Ready: `<p>` with `MudLink` to `PageAddress.RegionLink(profile, region.SessionGuids[0])` showing
  `PageNames.RegionText(region, view.Regions, Language)`, then ` · ` and `ProfileLabel(view)` (as `IslandDetail`).
- `DataStatus` unless `NotFound`; then the status text, or `NoRegionValues` when `HasValues` is false, or `NoBalance` when
  no row, or the table.
- `MudSimpleTable Dense Hover`, columns: `censio-icon` (empty heading), `ColumnGood`, `ColumnProduction`, `ColumnConsumption`,
  `ColumnDelta` (all three `censio-number`), `ColumnStatus`, `ColumnIslandsInDeficit`, `ColumnIslandsInSurplus`. The good's
  name is plain text (no link: the good's page is per island); the delta in a `span` with `IslandDetail.DeltaClass`; the
  status word in a `span` of `mud-error-text` (`Deficit`), `mud-success-text` (`Surplus`) or no class (`Coverable`).
- An island cell: per island a `MudLink` to `PageAddress.GoodLink(profile, key, product)` with the shown island name,
  followed by the text ` (<PageFormat.Delta>)` without colour, islands separated by `, `; after the last, when the count
  exceeds the shown, ` ` and `MoreIslandsFormat`; `–` when the count is 0.
- Rows rendered from `Balance.Rows` ordered by status, rounded region delta, then `Name.For(Language)`
  (`StringComparer.OrdinalIgnoreCase`), then GUID; under the table `ShowingGoodsFormat` when `RowCount > Rows.Count`.

**Read guard in `DataPageBase`.** `ReadOnceAsync` takes `BalanceSession` once into a local beside `profileId` and `island`
and passes it to `Reader.ReadAsync`. The shown view is dropped before the read (today `View.ProfileId != profileId ||
View.Island != island`, line 278) also when the session is set and `View.Balance?.Region.SessionGuids` does not contain it;
the check after the read (line 298, `ResolveTarget(…)` against the target, profile and island) also sets `_isPending`
when `BalanceSession` differs from the local. `RegionBalance.IsKnown` is `view.Balance is { } balance &&
balance.Region.SessionGuids.Contains(parsed session)`. For every other page `BalanceSession` is `null` and both checks
behave as today.

**Number texts.** Sums: `PageFormat.Rate(double? value, UiLanguage language)`; region delta:
`PageFormat.Delta(double? value, UiLanguage language)`; an island's delta in a cell: `PageFormat.Delta(float? value,
UiLanguage language)`; each with the page's `Language`.

**Link on the island list:** the paragraph of `AllRegions` becomes `AllRegions` ` · ` `GoodsBalance`, the second a `MudLink`
to `PageAddress.BalanceLink(profile, region.SessionGuids[0])`.

**Shared code:** `IslandDetail.DeltaClass` (taking `double?`, the `float?` call sites convert implicitly) and
`IslandDetail.IconAddress` become `internal static` and are called by `RegionBalance`, as `GoodTrend` calls
`IslandDetail.FindRegion`; no copy. `DataPageBase` passes `BalanceSession` (virtual, `null`) to the reader, so every
other page builds no balance.

**Texts** (`UiTexts`, English / German): `GoodsBalance` `Goods balance` / `Warenbilanz`; `ColumnStatus` `Status` /
`Status`; `ColumnIslandsInDeficit` `Islands in deficit` / `Inseln im Defizit`; `ColumnIslandsInSurplus` `Islands in surplus` /
`Inseln im Überschuss`; `StatusDeficit` `Deficit` / `Defizit`; `StatusCoverable` `Coverable` / `Ausgleichbar`;
`StatusSurplus` `Surplus` / `Überschuss`; `NoRegionValues` `No values for this region in the latest tick.` / `Keine Werte
für diese Region im letzten Tick.`; `NoBalance` `No deficits or surpluses in this region.` / `Keine Defizite oder
Überschüsse in dieser Region.`; `MoreIslandsFormat` `+{0} more` / `+{0} weitere`.

**Resource bound:** the page reads only through the existing `PageReader` (held state, or the one gated read); the bound
of N4 is observed on the built view (`RegionBalanceView.Rows.Count`, the island lists' `Count`) in the builder's tests.

**Cost of the build (measured once).** After G1 is green the Dev times `RegionBalanceBuilder.Build` (through
`ProfileViewBuilder.Build` with the session) on the largest tick the contract's bounds allow (`contract.md`, *Bounds*: 256
islands in one region, the entries spread to give the most distinct goods the bound admits, deltas mixed so every good is
listed), Release, .NET 11, in a throwaway test outside the repository: the median of 10 runs after a warm-up, and the bytes
allocated by one run (`GC.GetAllocatedBytesForCurrentThread` before and after). The Dev reports the commands and output
and writes one sentence with both figures into *Limits and errors* of `web-balance.md`, beside the 500 rows and 10 islands.
A build over one second is reported to the Lead before G2, not worked around.

Early draft PR: no

## Options considered

See [record 0122](../../docs/decisions/0122-region-goods-balance-on-a-page-of-its-own-from-raw-sums-of-the-latest-tick.md):
a section under the island list (lost: grows the list's view and render for every visit, no address of its own); sums of
rounded island deltas (lost: disagrees with the region chart); `Coverable` only by one surplus island per deficit island
(lost: a route can collect from several islands). Also weighed here: building the balance in the page from the profile
state (lost: a page keeps only a derived view, record 0074, and the state would have to reach the page); a `ViewRequest`
object instead of a sixth parameter (lost: one more type for one optional value, the parameter count stays at 6 of 7).

## Affected projects and types

| Project | Type / file | Change |
| ------- | ----------- | ------ |
| Censio.Server | `RegionBalanceBuilder`, `RegionBalanceView`, `BalanceRow`, `BalanceIsland`, `BalanceStatus` (new files) | the balance view and its builder |
| Censio.Server | `ProfileView`, `ProfileViewBuilder`, `PageReader`, `PageAddress`, `UiTexts` | balance property, overloads, link, texts |
| Censio.Server | `Components/Pages/RegionBalance.razor(.cs)` (new), `DataPageBase.cs`, `RegionIslands.razor`, `IslandDetail.razor.cs` | page, read parameter, link, shared helpers |

## Signatures (for the Dev's skeleton)

Types are public sealed classes with get and init accessors, every property required unless said otherwise; the property
type follows each name.

- `enum BalanceStatus`: values Deficit (0), Coverable, Surplus in this order, in a region named Values as in the page mode
  enum.
- `class BalanceIsland`: `BalanceIsland.Key` IslandKey, `BalanceIsland.Name` string, `BalanceIsland.Delta` float.
- `class BalanceRow`: `BalanceRow.ProductGuid` int, `BalanceRow.Name` ShownName, `BalanceRow.IconReference` string?,
  `BalanceRow.Production` double?, `BalanceRow.Consumption` double?, `BalanceRow.Delta` double?, `BalanceRow.Status`
  BalanceStatus, `BalanceRow.Deficits` IReadOnlyList of BalanceIsland, `BalanceRow.DeficitCount` int,
  `BalanceRow.Surpluses` IReadOnlyList of BalanceIsland, `BalanceRow.SurplusCount` int.
- `class RegionBalanceView`: `RegionBalanceView.Region` RegionView, `RegionBalanceView.HasValues` bool,
  `RegionBalanceView.Rows` IReadOnlyList of BalanceRow, `RegionBalanceView.RowCount` int.
- `class RegionBalanceBuilder` (public static): constants `RegionBalanceBuilder.MaxRows` (int, 500) and
  `RegionBalanceBuilder.MaxIslands` (int, 10); `public static RegionBalanceView Build(RegionView region, IReadOnlyDictionary<IslandKey, ContractTickIsland> tickIslands, PageCatalog? catalog, IReadOnlySet<string>? missingIcons)`.
- `ProfileView.Balance`: RegionBalanceView?, not required (null unless a page asks).
- `public static ProfileView Build(StoredProfileState state, PageCatalog? catalog, IReadOnlySet<string>? missingIcons, IslandKey? island, bool tradeRoutes, int? balanceSession)`
  in ProfileViewBuilder; the five-parameter overload calls it without a session.
- `public async Task<PageRead> ReadAsync(Guid profileId, IslandKey? island, bool tradeRoutes, int? balanceSession, CancellationToken cancellationToken)`
  in PageReader; the four-parameter overload calls it without a session.
- `public static string BalanceLink(Guid profileId, int sessionGuid)` in PageAddress, giving
  /profiles/{profile}/sessions/{session}/balance.
- `DataPageBase.BalanceSession`: protected virtual int?, an expression body returning null.
- `class RegionBalance` (public partial, the page): `RegionBalance.Profile` and `RegionBalance.Session`, string?, both
  component parameters with a setter, not required.
- `internal static string? DeltaClass(double? delta)` and `internal static string IconAddress(string reference)` in
  IslandDetail, private until now.
- In UiTexts, each a required string: `UiTexts.GoodsBalance`, `UiTexts.ColumnStatus`, `UiTexts.ColumnIslandsInDeficit`,
  `UiTexts.ColumnIslandsInSurplus`, `UiTexts.StatusDeficit`, `UiTexts.StatusCoverable`, `UiTexts.StatusSurplus`,
  `UiTexts.NoRegionValues`, `UiTexts.NoBalance`, `UiTexts.MoreIslandsFormat`.

The skeleton holds for real: the `@page` route, the page markup, the island list's link, the texts, `DataPageBase`'s
call with `BalanceSession`, and both delegating overloads.

## Test files

`tests/Censio.Server.Tests/RegionBalanceBuilderTests.cs` and `RegionBalanceTests.cs` (new, Tester);
`ProfileViewBuilderTests.cs`, `PageReaderTests.cs`, `PageAddressTests.cs`, `RegionIslandsTests.cs`, `UiTextsTests.cs`
(new tests added, Tester).

Existing test code that calls a changed signature: none (the overloads stay; `DeltaClass` and `IconAddress` have no test
call site). `RegionIslandsTests` that count the island list's links or paragraphs: the Tester adapts any that the new link
breaks.

Files of the change no unit test can cover: none.

## Areas

- `docs/areas/web-balance.md` (new, +900 words): index row *web-balance* — scope "The goods balance of a region: route
  and link, heading, columns, the listing rule, raw sums rounded once, statuses, island cells, order, the 500 rows and 10
  islands, texts, the difference to `Goods in deficit`, live updates, memory, logging"; not here: the frame, the other data
  pages, the charts.
- `docs/areas/web-trade-routes.md` (new, +950 words): index row *web-trade-routes* — the trade-routes page moved out of
  `web-pages.md` whole (its *Trade routes* section and the trade-routes paragraph with its measurement table of *Reads and
  memory*), with record 0097 under *Related decisions*.
- `docs/areas/web-pages.md` (5,000 → about 4,250, −750 words): the two moved parts replaced by one-line pointers; the
  route table gains the balance route and "Eight routes"; *Addresses* "one of the eight routes"; the heading bullet names
  `Goods balance` / `Warenbilanz`; *Island list* names the link; *Not here* drops "Deficits and surpluses per region" and
  points to `web-balance.md` and `web-trade-routes.md`; its index scope row drops the trade routes.
- `docs/areas/web-ui.md` (+10 words): *Texts* names `web-balance.md` and `web-trade-routes.md` as homes of page texts;
  *Not here* likewise. `docs/areas/web-charts.md` (−6 words): *Not here* drops "a region's goods list and deficits (#47".

## Documentation updates

All by the Dev, once the code is green:

- the four area documents and the two new ones above, with their index rows in `docs/areas/README.md`;
- `docs/ARCHITECTURE.md` (line 63): the list of data pages gains "the goods balance of a region", with record 0122 linked;
- `README.md` (English and German): the *Web pages* feature line names the goods balance per region;
- `docs/USER_GUIDE.md` (English after the *Pages* bullet, German after *Seiten*): a bullet *Goods balance* / *Warenbilanz*:
  the link, the columns, the three statuses with their meaning, the 500 rows and 10 islands, the island links to the good's
  page, latest tick only, and E11's difference to `Goods in deficit`;
- `.squad/project.md` (+14 words), text the Dev reports and the orchestrator writes: in *Network exposure* the data pages
  read `(`/regions`, `/trade-routes`, `/profiles/…` including `/profiles/{profile}/trade-routes` and
  `/profiles/{profile}/sessions/{session}/balance`)` and the links gain `[web-balance](../docs/areas/web-balance.md)`,
  `[web-trade-routes](../docs/areas/web-trade-routes.md)`; in *Logging and showing external data* `TradeRoutes,` is followed
  by `RegionBalance`, `RegionBalanceBuilder`, and the links gain the same two documents.

## Architecture check

No guarantee of `.squad/project.md` changes: the page needs no login like every data page (record 0006), reads no
history, stores nothing, and keeps only a derived view bounded by N4 (record 0074); regions follow record 0073.

## Security considerations

- [x] No limits on parsed input beyond the address segments, parsed by the existing `PageAddress` methods before any read.
- [x] Exceptions reaching the user: a failed read shows the existing `ReadFailed` text; nothing else.

Names reach the page as Razor text (no `MarkupString`), tested by `RegionBalanceRenderShowsMarkupNamesAsText`.

## Decision records

- `docs/decisions/0122-region-goods-balance-on-a-page-of-its-own-from-raw-sums-of-the-latest-tick.md` (Proposed, indexed).

## Challenge

1. Major — the tier is too low, a route reachable without login is a security control: accepted, tier `security`.
2. Minor — `DataPageBase`'s read guard ignores the session, so region A's balance could show under B's address: accepted,
   *Read guard in `DataPageBase`* in *Approach*, `IsKnown` checks the session, test `RegionBalanceAddressChangeToOtherRegionShowsOtherRegion`.
3. Minor — AC6 named a test that does not exist: accepted, `UiTextsBalanceTextsMatchSpec`.
4. Minor — `PageFormat.Delta` takes a language: accepted, *Number texts* in *Approach* names the three overloads.

## Security review

1. Blocking — tier `security`: done (Security reviews the diff in step 8).
2. Blocking — *Parsing of external input* added to *Security areas touched*.
3. Non-blocking — the cost of the build on a worst-case tick: fixed now, *Cost of the build* in *Approach*, `tasks.md`
   row 4; no `measurements.md` exists in this repository, so the figures go to `web-balance.md` only.

## Out of scope / follow-ups

Spec *Out of scope*; no follow-up issue.

## Security notes

Security plan review, feature 47, delta round. I checked the Lead's revision (commit cf3a5cd) against my three findings from the last round and read the rest of the revision for anything new.

**Verdict: approved.** All three findings are answered, and the revision adds no new security issue. One line in the plan still contradicts the new read guard; it does not block, and the verbatim fix is below.

### My three findings
1. **Tier, resolved.** `plan.md` line 4 now reads `Tier: security` and cites the `security` row of *Tiers* in `.squad/routing.md`. That means I review the diff in step 8.
2. **Missing security area, resolved.** Line 5 now lists "Parsing of external input": the new route's address segments go through `PageAddress.TryParseProfile` and `TryParseSession`, and `PageAddress.BalanceLink` is added.
3. **Build cost (non-blocking), resolved.**
   - *Cost of the build* in *Approach* and the new task row 4 cover it.
   - The Dev times the build once on the largest tick the contract allows: 256 islands in one region, as many distinct goods as possible, every good listed.
   - The result is the median of 10 runs after a warm-up, plus the bytes one run allocates. The Dev reports the commands and output and writes one sentence with both figures into `web-balance.md`.
   - A build over one second goes to the Lead before the page work (G2) starts.
   - Run order is right: the measurement comes after the builder (row 3) and before the page work.
   - In the diff review I will check that the report quotes the commands and output.

### What the revision adds
- **Read guard in `DataPageBase`.** I traced it against `/home/user/Censio/src/Censio.Server/Components/Pages/DataPageBase.cs` and it holds:
  - The session is read once into a local before the read.
  - The shown view is dropped when its balance does not hold that session.
  - The check after the read marks a re-read as pending when the session changed.
  - `IsKnown` checks `balance.Region.SessionGuids.Contains(session)`.
  - Every other page passes `null`, so their behaviour is unchanged.
  - `RegionBalanceAddressChangeToOtherRegionShowsOtherRegion` pins it, both during the read and after it. This also closes the wrong-region note I passed to the Lead last round.
- **Number texts.** These are just the language-taking overloads of `PageFormat.Rate` and `PageFormat.Delta`. No security relevance.
- **Text test.** `UiTextsBalanceTextsMatchSpec` replaces a test name that did not exist. No security relevance.

### Non-blocking finding
- **[NON-BLOCKING] Plan line 70 still gives the old `IsKnown`, `view.Balance is not null`.** Line 92 now gives the session-checking version, so a Dev who works from line 70 would bring back the race. Replace on line 70, verbatim:
  - `` `IsKnown` is `view.Balance is not null`; no details read. ``
  - with `` `IsKnown` is as *Read guard in `DataPageBase`* says; no details read. ``
  - Recommendation: fix now
