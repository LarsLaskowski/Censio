# Plan: Link goods in deficit with the trade routes on the region and island views

Source: Issue #319 | [spec.md](spec.md)
Tier: standard — new page content, a contract version, a migration and a buffer rule change behavior; no authentication, permission, listener or server route changes, and the new contract bounds are input handling.
Security areas touched: Ingest token and Companion authentication (`ContractTradeRoutes` through `/ingest`, the version of the hello), Server database (two columns, a migration), Parsing of external input (`ContractReader`, `LiveBufferUpgrade`, `PageAddress`), Logging and showing external data (route, folder and island names on two more pages), Outbound calls (live sending raises buffered messages)
Plan size: one released contract, the buffered messages, a migration and three pages change together, each with its own criteria.

## Problem / root cause

See [spec.md](spec.md), *Problem*.

## Verified facts

| # | Claim | Evidence | Status |
| - | ----- | -------- | ------ |
| 1 | The flag "loading" means taken aboard at the station | `protocol-3-trade-routes.jsonl` decoded: figures in the spec's *Open questions* | confirmed |
| 2 | In that fixture 165 goods are in deficit, 66 delivered by one route, 4 by two, 95 by none; no route calls twice at an island, 27 cross regions, 72 of 120 stations repeat a good | the same script | confirmed |
| 3 | Contract version 3 is released, and so are records 0096 and 0097 | `git show v1.1.1:src/Censio.Contracts/ContractReader.cs`; both records precede the tag | confirmed |
| 4 | A version 3 message after a version 4 hello closes the connection unacknowledged, and the Companion resends it | `IngestSession.HandleMessageAsync` (`PolicyViolation`), `ContractReader.ReadOtherVersion` (no id); `live-sending.md`, *Order and resend* | confirmed |
| 5 | The profile rules of a buffered message are skipped when the reader returns no message | `LiveSender.ProfileOf`, `ResolveBuffered` | confirmed |
| 6 | A tick or session event of version 3 differs from version 4 in the number only | this plan changes `ContractTradeRouteStation` alone | confirmed |
| 7 | A frame holds at most 116,508 goods (1,048,576 bytes at 9 bytes each) and 256 per station | `PipeProtocol.MaxFrameLength`, `MaxStationGoods`, `PipeMessageParser.MinGoodSize` | confirmed |
| 8 | A message at every bound stays below 24 MiB: 13 MB today, 24 bytes more per station for the empty lists, 12 bytes per good, under 16 MB | arithmetic from `contract.md`, *Bounds* | confirmed |
| 9 | Merging and deleting a profile's routes move or remove whole station rows, so columns need no new SQL there | `ServerStore.MergeTradeRoutesAsync`, `DeleteTradeRoutesAsync` | confirmed |
| 10 | A notice reads trends unless its kind is `Icons` or the latest tick is unchanged and no details are due | `DataPageBase.ReadAfterNoticeAsync`, `IsDetailsRead` | confirmed |
| 11 | No file this plan edits carries a diagnostic today | *Analyzer gate* in a scratch worktree with 46 of these files touched: 0 | confirmed |
| 12 | In an interactive page `NavigationManager.Uri` holds the fragment; Blazor's own scroll to a fragment and `scrollIntoView` end at the same row, below the app bar, a live update does not scroll again, and the target stays in view once the chart above it has drawn | to verify: Dev, step 6 of G2, headless Chromium (`/opt/pw-browsers`) on a local Release run fed with the fixture, a held and an unheld profile, the S1 link also with `overflow-anchor: none`; each result in its report | unverified |

## Tests per criterion

| AC | Test(s) | Test file |
| -- | ------- | --------- |
| AC1 | `RegionIslandsTradeRoutesColumnShowsLinkedCount`, `ProfileViewBuilderCountsRouteOncePerIsland` | `RegionIslandsTests`, `ProfileViewBuilderTests` |
| AC2 | `IslandDetailSectionListsRoutesThatStop`, `IslandDetailWithoutStoppingRouteShowsText`, `IslandDetailWithoutValuesShowsSection` | `IslandDetailTests` |
| AC3 | `ProfileViewBuilderFixtureDeliveriesMatchFacts`, `ProfileViewBuilderDeliveryNamesSourcesOnce`, `DeliveryCellShowsThreeRoutesThenCount`, `DeliveryCellWithoutSourceShowsNameAlone`, `ProfileViewBuilderDeliverySourcesShareStopsAndNames`, `DeliveryCellRendersEachSourceNameAsOwnText` | `ProfileViewBuilderTests`, `DeliveryCellTests` |
| AC4 | `DeliveryCellWithoutRouteShowsPlainText`, `IslandDetailGoodNotInDeficitHasEmptyCell` | `DeliveryCellTests`, `IslandDetailTests` |
| AC5 | `RegionIslandsWithoutTradeRoutesShowsNoColumn`, `IslandDetailWithoutTradeRoutesShowsNoColumnOrSection`, `IslandDetailRoutesWithoutGoodsHideOnlyColumn` | `RegionIslandsTests`, `IslandDetailTests` |
| AC6 | `PageAddressTradeRouteFragmentReadsBack`, `TradeRoutesAddressedRouteIsHighlighted`, `TradeRoutesUnknownRouteShowsNoHighlight`, `AddressScrollScrollsOncePerAddress`, `TradeRoutesUpdateDoesNotScrollAgain` | `PageAddressTests`, `TradeRoutesTests`, `AddressScrollTests` |
| AC7 | `RegionIslandsTradeRoutesMessageUpdatesCountWithoutTrendRead`, `IslandDetailTradeRoutesMessageUpdatesWithoutTrendRead`, `RegionsIgnoresTradeRoutesNotice` (exists) | `RegionIslandsTests`, `IslandDetailTests`, `RegionsTests` |
| AC8 | `TradeRoutesFixtureReplayListsLastFrameRoutes`, `IslandDetailShowsColumnsInOrder`, `RegionIslandsShowsIslandsWithFiguresAndLinks` (all exist, assertions unchanged) | `TradeRoutesTests`, `IslandDetailTests`, `RegionIslandsTests` |
| AC9 | `ContractReaderReadsStationGoods`, `ContractReaderRefusesStationGoodsFormAndBounds`, `ContractWriterWritesStationGoods`, `ContractMessageConverterTradeRoutesCarryDistinctGoodsByDirection`, `ContractMessageConverterLargestFramesCrossTheContract`, `ServerStoreTradeRoutesAtBoundsReadBack` | `ContractReaderTests`, `ContractWriterTests`, `ContractMessageConverterTests`, `ServerStoreTests` |
| AC10 | old Companion: `ContractReaderRefusesVersionThree`, `IngestSessionVersionThreeHelloNamesBothVersions`; old server (refusal of contract version 3, received 4, supported `[3]`): `ContractReaderVersionThreeServerRefusalReadsBothVersions`, `ReplaySenderVersionThreeServerReportsVersionNotSupported` | `ContractReaderTests`, `IngestSessionTests`, `ReplaySenderTests` |
| AC11 | `ServerStoreTradeRoutesKeepGoods`, `ServerStoreMergeMovesStationGoods`, `ServerDatabaseUpdateKeepsRoutesWithoutGoods` | `ServerStoreTests`, `ServerStoreMergeTests`, `ServerDatabaseTests` |
| AC12 | `LiveBufferUpgradeRaisesVersionThreeMessage`, `LiveBufferUpgradeRefusesTradeRoutesAndDamagedMessage`, `LiveSenderVersionThreeMessagesSentInOrder`, `LiveSenderVersionThreeTradeRoutesDroppedAndCounted`, `LiveSenderVersionThreeMessageOfDeletedProfileDropped`, `LiveSenderVersionThreeMessageOfOtherProfileSwitches`, `LiveSenderVersionThreeMessageOfMergedProfileMoves`, `LiveSenderProfileUnreadableEntryDroppedAndCounted` | `LiveBufferUpgradeTests`, `LiveSenderTests`, `LiveSenderProfileTests`, `LiveSenderMergeTests` |
| AC13 | `PipeMessageReaderFixtureConfirmsLoadingDirection` | `PipeMessageReaderTests` |
| AC14 | `UiTextsTradeRouteLinksInBothLanguages`, `DeliveryCellMarkupNamesShownAsText`, `CensioThemeHighlightedRowMeetsContrast` | `UiTextsTests`, `DeliveryCellTests`, `CensioThemeTests` |
| AC15 | check: the Reviewer finds every figure of task 9's report in `web-trade-routes.md`, `server-state.md` and `history.md` | — |
| AC16 | check: `grep -nE "(version\|Vertragsversion) 3" README.md docs/USER_GUIDE.md` finds no contract version, and both language parts hold the texts of *Documentation updates* | — |

- The version 3 inputs of AC12 are the examples of `docs/areas/contract.md` at tag `v1.1.1`, copied as raw string literals,
  never output of the new writer with the number replaced. The refused trade-routes cases: one with stations, `"routes":[]`,
  and a route with `"stations":[]`.
- AC3's two memory tests: `Assert.AreSame` of each source with the stop in its route's `Stations` and of its name with the
  string of the held state; and the cell's render tree frames (a small `Renderer` in the test, since markup merges
  neighbouring texts) hold each name as the same string instance, no frame a joined text.
- AC9's largest frames: one with 52,428 stations at the caps, one with 256 goods in each station until 1 MiB is full
  (`PipeFrameBuilder`), and one real frame of the fixture.
- Already green on the skeleton, so deferred to step 6: AC13, AC8, `RegionsIgnoresTradeRoutesNotice` and
  `ContractReaderVersionThreeServerRefusalReadsBothVersions`.

## Approach

Early draft PR: no

**Contract.** `ContractTradeRouteStation` gets `loads` and `unloads`: lists of product GUIDs in pipe order, any int32,
repeats allowed. The converter writes each product once per list. `ContractScanner` classifies the two properties of a
station as one new array kind and counts its items per station (both lists together, restarted at each station object) and per
message; `ContractRules` checks the same bounds and refuses a `null` list. `CurrentVersion` and `ContractError.InvalidText`
become 4, as do the four texts of `CompanionTexts`.

**Buffer.** `LiveBufferUpgrade.Read` reads a message with `ContractReader`. When the reader names version 3, it finds the
root's `contractVersion` token with `Utf8JsonReader`, writes the number 4 in its place into a copy and reads that once more.
It returns a raised message only when it is a tick, a session start or a session end: any other type, a trade-routes message
without stations included, gives no message although it is valid in version 4.
`LiveSender.ResolveBuffered` uses the returned message and bytes for every profile rule and drops (`DropInFlight`) an entry
without a message, also when no profile list is set; the present sending of an unreadable entry ends. One message is held at a time, as today.

**Storage.** Migration `AddTradeRouteGoods` (made with `dotnet ef`, `docs/CONTRIBUTING.md`) adds the nullable BLOB columns
`Loads` and `Unloads` to `TradeRouteStations`. `TradeRouteGoodsColumn` packs GUIDs as little-endian int32; `NULL` reads as an
empty list, a last incomplete number is ignored.

**Views.** `ProfileViewBuilder` counts the distinct routes per island for every view (one pass over the stations, `null`
without a set) into `IslandView.TradeRouteCount`. With the routes flag set, a request without an island keeps the whole set
as today, and one with an island keeps only the routes that stop there plus `Deliveries`: for each product in deficit among
the shown rows, the routes that unload it at the island and, per route, the other islands that load it, each once in station
order. A source is the stop object of the route's own `Stations`, not a new one. One pass per route over its goods with a lookup by product, never a scan per good. `Deliveries` is `null` when the set
has routes but no good at all, and empty when nothing is delivered.

**Pages.**

- `DataPageBase` gets `FollowsTradeRoutes` (default: `ReadsTradeRoutes`), which decides whether the notice is followed;
  a `TradeRoutes` notice asks for no details, like `Icons`. `RegionIslands` sets only `FollowsTradeRoutes`, `IslandDetail`
  sets `ReadsTradeRoutes`.
- The table of the trade routes page moves unchanged into the component `TradeRoutesTable`, used by that page (names as
  text, with the highlighted ID) and the island page (names as links). It is the one home of columns and colours.
- Island list: right-aligned last column `Trade routes`, a `MudLink` to `<island>#trade-routes` above 0, plain `0`.
- Goods table: last column `Delivered by`, cell component `DeliveryCell`. Each route is a block of its own: the linked name,
  then the word `from`, each island name and each `, ` as a text of its own, never a joined or formatted string; after three blocks `and <n> more` as text. No route: `No route` as text without a colour
  class.
- Island section after the goods table, its texts and lines (or after `No values…`): an `h2` `Trade routes`
  (`mud-typography-h6`, `mt-4`, `id="trade-routes"`), then the table or the text of E2. No count, summary or as-of time.
- Links to a route are `/profiles/{profile}/trade-routes#route-<id>`. The page takes the ID from the fragment only in
  exactly that form (`-` and at most ten digits, int32); any other fragment is ignored and never shown, logged or handed to
  the browser. Highlighted rows get the class `censio-route-highlight` (drawer background, a 4 pixel bar in the primary
  colour before the first cell) and `aria-current="true"`; the first of them also the `id`.
- `AddressScroll` renders nothing. After its first interactive render it calls `censio.scrollToElement` with its `Target`,
  if any, and never again; a failed or cancelled call is swallowed like in `MainLayout.StoreAsync`, without a log line. It
  stands once beside the table and once beside the section, outside every row, so a reordered table creates no new one.
  `scroll-margin-top: 80px` keeps both targets below the 64 pixel app bar.
- The chart above the goods table draws after that one scroll. When fact 12 shows that the section leaves the viewport with
  `overflow-anchor: none`, `TrendChart` reserves the chart's 300 pixels while it shows `Loading…` (a class on that text, on
  every page with a chart); there is never a second scroll (AC6).

**New texts** (`UiTexts`, English / German): the column headings, section heading and link texts of S1 to S3, `No route`,
`from` / `von`, `and {0} more` / `und {0} weitere`, and the text of E2.

## Options considered

- Contract form and version, buffered messages, page layout, storage: records 0135 to 0138.
- A flag type instead of the count in every view: would change about 25 test call sites of `ReadAsync` and `Build` to save
  one integer per island.
- Relying on Blazor's own scroll to a fragment: it runs once at the navigation, when an unheld profile still shows
  `Loading…`.
- Highlighting with the CSS `:target`: does not follow Blazor's navigation without a page load.

## Affected projects and types

| Project | Type / file | Change |
| ------- | ----------- | ------ |
| `Censio.Contracts` | `ContractTradeRouteStation`, `ContractReader`, `ContractScanner`, `ContractRules`, `ContractError` | goods, bounds, version |
| `Censio.Companion.Core` | `ContractMessageConverter`, `LiveSender`, `LiveBufferUpgrade` (new), `CompanionTexts` | goods, buffered messages, version texts |
| `Censio.Server.Data` | `ServerStore`, `TradeRouteStationRow`, `CensioDbContext`, `TradeRouteGoodsColumn` (new), `Migrations/` | two columns |
| `Censio.Server` | `ProfileViewBuilder`, `IslandView`, `GoodRow`, `TradeRoutesView`, `RouteDelivery` (new), `PageNames`, `PageAddress`, `UiTexts` | views, names, addresses |
| `Censio.Server` | `DataPageBase`, `RegionIslands`, `IslandDetail`, `TradeRoutes`, `TrendChart` (only if fact 12 asks), `TradeRoutesTable`, `DeliveryCell`, `AddressScroll` (new), `censio.css`, `censio.js` | pages |

## Signatures (for the Dev's skeleton)

Written as "name: type"; every property is get and init, a component parameter get and set.

Group G1:

- Contract station, both required: `Loads: IReadOnlyList<int>`, `Unloads: IReadOnlyList<int>`
- Contract reader constants: `MaxGoodsPerStation: int = 256`, `MaxRouteGoods: int = 116508`
- Public static class `LiveBufferUpgrade` with `Read(ReadOnlyMemory<byte> utf8Json): (ContractMessage? Message, ReadOnlyMemory<byte> Utf8Json)`
- Internal static class `TradeRouteGoodsColumn` with `Pack(IReadOnlyList<int> goods): byte[]` and `Unpack(byte[]? column): IReadOnlyList<int>`
- Station row, both nullable byte arrays with setters: `Loads`, `Unloads`

In the skeleton the converter and the store give both lists empty, and the current version stays 3 until step 6.

Group G2:

- Island view: `TradeRouteCount: int?`
- Good row, computed by the rule of the goods-in-deficit figure: `IsInDeficit: bool`
- Public sealed class `RouteDelivery`, both required: `Route: TradeRouteView`, `Sources: IReadOnlyList<TradeRouteStop>`
- Trade routes view: `Deliveries: IReadOnlyDictionary<int, IReadOnlyList<RouteDelivery>>?`
- Page names, static: `OrderDeliveries(IReadOnlyList<RouteDelivery> deliveries, UiLanguage language): IReadOnlyList<RouteDelivery>`
- Page address, static: `TradeRoutesSection: string = "trade-routes"`, `TradeRouteTarget(int routeId): string`, `TradeRouteLink(Guid profileId, int routeId): string`, `IslandRoutesLink(Guid profileId, IslandKey island): string`, `TryParseTradeRoute(string? address, out int routeId): bool`, `IsTradeRoutesSection(string? address): bool`
- Page base, protected virtual: `FollowsTradeRoutes: bool`
- Component `TradeRoutesTable`: `Routes: IReadOnlyList<TradeRouteView>`, `LinkProfile: Guid?`, `HighlightedRoute: int?`, `Language: UiLanguage`, `Texts: UiTexts`
- Component `DeliveryCell`: `ProfileId: Guid`, `Deliveries: IReadOnlyList<RouteDelivery>`, `Language: UiLanguage`, `Texts: UiTexts`
- Public sealed class `AddressScroll`, a component without markup: `Target: string?`
- Texts, required strings, real in the skeleton: `ColumnTradeRoutes`, `ColumnDeliveredBy`, `NoDeliveringRoute`, `DeliverySourcesPrefix`, `MoreRoutesFormat`, `NoIslandTradeRoutes`

The table component with the page's present markup is real in the skeleton, so the existing tests of the page stay green.

## Test files

New: `LiveBufferUpgradeTests` (`tests/Censio.Companion.Core.Tests/`), `DeliveryCellTests` and `AddressScrollTests`
(`tests/Censio.Server.Tests/`), `TradeRouteGoodsColumnTests` (`tests/Censio.Server.Data.Tests/`, coverage pass). The others exist.

Existing call sites:

- `new ContractTradeRouteStation` stands once in each of `ProfileViewBuilderTests`, `PageReaderTests`, `ServerStateTests`,
  `TradeRoutesTests`, `RegionsTests`, `ContractWriterTests`, `ServerStoreTests`, `ServerStoreMergeTests`, `HistoryStoreTests`:
  the Dev adds empty lists in step 4.
- Literals of contract version 3 and station JSON in `ContractReaderTests`, `ContractWriterTests`, `IngestSessionTests`,
  `IngestClient` (every builder, the default of `Hello`; its trade-routes stations get both lists), `LiveSenderTests`,
  `ReplaySenderTests`, `TrayMenuTests`: the Tester moves them to 4 in step 5. The version 1 and 2 refusal cases stay, their
  `supported:` text becomes 4.
- `ContractReaderTests` uses version 4 as the unsupported later one: every such case moves to 5 with its label (the bound
  rows from line 187, `tick version 4` at 267 and 457, `version 4 hello` at 399, 754 with 761, the hellos from 771, the
  refusals from 842 and from 871 with 885, 1030, 1849, 1850). Move these first, then 3 to 4. `OtherVersionRows` (362) gets
  3 and 5 in place of 4.
- `LiveSenderProfileUnreadableEntrySentOnCurrentConnection` (`LiveSenderProfileTests`) asserts what record 0136 ends: the
  Tester rewrites it in step 5 as `LiveSenderProfileUnreadableEntryDroppedAndCounted` (`AC12`): the entry never reaches the
  server, is dropped and counted, and the next tick goes out on the same connection without a reconnect.

No unit test can cover `wwwroot/js/censio.js` (no test runner; already excluded in `ci.yml`): fact 12 exercises it.

## Areas

- `docs/areas/live-buffer.md` (new, +1150 words): name `live-buffer`; scope "The Companion's buffer of waiting live messages: folder and files, order and resend, limits, start, unreadable files, messages of an earlier contract version, menu line, dropped messages".
- `docs/areas/live-sending.md` (-930 words): *Buffer* becomes a pointer; the version.
- `docs/areas/web-trade-routes.md` (+550 words)
- `docs/areas/web-pages.md` (+110 words)
- `docs/areas/contract.md` (+180 words)
- `docs/areas/server-data.md` (+60 words)
- `docs/areas/server-state.md` (+60 words)
- `docs/areas/web-ui.md` (+20 words)
- `docs/areas/history.md` (+30 words)
- `docs/areas/ingest.md` (+0 words)
- `docs/areas/replay-sending.md` (+10 words)
- `docs/areas/companion-texts.md` (+0 words)

## Documentation updates

All owned by the Dev, written in G3 against the code, except the fixture README.

- `docs/protocol.md`, *TradeRoutes and ItemOffers*: direction *confirmed* with the spec's counts, amount *assumed*.
- `contract.md`: version 4 in *Scope*, every example, the texts and *Versions* (what version 3 lacked); the station form and
  "a route's goods … do not cross" (line 51); the bounds and their arithmetic; *Value rules*; record 0135.
- `server-data.md`: the station row, line 87 on. `server-state.md`: the re-measured set and store call.
  `history.md`: the row on replacing a set, re-measured. `history-deletion.md` lines 111 and 121: "without goods" added.
- `web-trade-routes.md`: *Scope*, the rules of S1 to S4 with E1 to E11, texts, the memory table with both island page cases of task 9; "Only this page keeps the
  profile's routes" (line 49) is no longer true; records 0137 and 0138.
- `web-pages.md`: columns of *Island list* and *Island detail*; *Live updates* ("every other page ignores it"); *Reads and
  memory* ("every other page keeps none of them"); each as a short pointer.
- `web-ui.md`, *Contrast*: text primary and error on drawer background.
- `ingest.md`, hello steps 2 to 4: they still say version 2; now 4. `replay-sending.md` lines 81, 86, 166 and
  `companion-texts.md` lines 101, 127: version 4.
- `live-buffer.md`: the moved text with the rule of AC12. "The JSON exactly as sent" gets its exception: a raised message
  differs from its file in the version number. The drop of an entry the contract reader refuses is a rule of its own, apart
  from *Unreadable files* (header, length, hash). Pointers to *Buffer* follow it in `companion.md`, `pipe.md`,
  `companion-settings.md`, `contract.md`, `replay-sending.md`, `local-mode.md`, `companion-log.md` where they mean the buffer.
- `docs/areas/README.md`: the row of `live-buffer`, the scopes of `live-sending` and `web-trade-routes`.
- `docs/ARCHITECTURE.md` lines 61 and 62: version 4, record 0135; line 66: `live-buffer.md`, record 0136; line 63: the island
  pages show the routes that deliver a good.
- `docs/USER_GUIDE.md`, English and German: contract version 4 (lines 258, 306, 608, 695, 743); *What is sent* (311, 748)
  names the goods of the routes; the island pages (355 and its German line) and *Trade routes* (361, 798) describe column, section and
  link; *Update* (81, 492): waiting ticks are kept.
- `README.md`: version 4 (109, 284).
- `.squad/project.md` (+14 words): `LiveBufferUpgrade` in *Parsing of external input* and in the integration surface of a
  contract message; `TradeRoutesTable` and `DeliveryCell` in *Logging and showing external data*.
- `tests/Censio.Pipe.Tests/Fixtures/README.md`: the facts of AC13 and AC3 (Tester).
- `SECURITY.md`: checked, no change (it lists names, and goods are none).

## Architecture check

No guarantee of `.squad/project.md` changes. Buffered ticks stay in order and bounded, and the update no longer endangers
them; dropped messages are counted. Windows-only code is not touched. The server's listener and routes stay as they are.

## Security considerations

- [x] Limits on parsed input: the two goods bounds count JSON array items in the scan, before anything is deserialized; the
  message bound applies to the raw bytes. Numbers have no decoding that multiplies them. The fragment is parsed after at
  most 11 characters of the number.
- [x] Exceptions that reach a user-visible message: none. A refused message shows the fixed contract texts, a failed scroll
  call shows nothing.
- Route, folder and island names stay text nodes; the address and the browser call hold only `route-<int32>` or
  `trade-routes`.
- A buffered file is still checked by header, length and hash; a raised message passes the strict reader and the list of
  three types before it is sent.
- Resource bounds: the island page keeps the routes of one island. Its sources over all goods are at most the set's loaded
  goods (116,508), reached with two routes; each is a reference to a stop the view already holds, whose name is the string of
  the held state, and the cell renders that string itself, so no text grows with names times sources (only the short
  fallback of E4 is formatted). The render tree grows with the sources. Tests observe this through `ProfileView.TradeRoutes`
  and the cell's frames; task 9 measures the worst case.

## Decision records

- `docs/decisions/0135-contract-version-4-adds-the-goods-of-a-trade-route-station.md` (Proposed)
- `docs/decisions/0136-buffered-messages-of-contract-version-3-raised-when-sent.md` (Proposed)
- `docs/decisions/0137-island-pages-name-the-routes-that-deliver-a-good-in-deficit.md` (Proposed)
- `docs/decisions/0138-goods-of-a-station-stored-as-two-packed-columns.md` (Proposed)

## Challenge

- Minor 1, a test that pins the sending of an unreadable entry: accepted, confirmed at `LiveSenderProfileTests`. Rewritten and
  renamed by the Tester (*Existing call sites*); *Approach* says that the old behavior ends; `live-buffer.md` states the
  version number as the difference to the file and keeps this drop apart from *Unreadable files*.
- Minor 2, incomplete version literals: accepted, confirmed by a search. `IngestClient` is listed and in task 2; the cases of
  `ContractReaderTests` with 4 as the unsupported version move to 5; AC10 gets two tests for a server of version 3.
- Minor 3, the page grows above the target: accepted. Fact 12 checks the S1 link after the chart has drawn, with and without
  scroll anchoring; if the section leaves the viewport without it, `TrendChart` reserves the height while loading, and
  the Tester covers that in the coverage pass. No second scroll.

## Security review

- Blocking, the island page's memory: resolved. (1) `DeliveryCell` renders the word, each name and each separator as a text of
  its own; `DeliverySourcesFormat` became the plain word `DeliverySourcesPrefix`, so nothing is formatted around names.
  (2) Task 9 measures the named case for view and open tab. (3) The bound in *Security considerations* is corrected.
  (4) Two tests under AC3 pin shared stops, shared names and separate texts. The islands per route stay uncapped, as S2
  promises them all: the retained text no longer multiplies, and what remains is a render tree that grows with the sources,
  about 2.2 times the stations of the trade routes page's worst case (an estimate, so task 9 measures it). Above 168 MiB for a
  tab after a live update, three times that page's 56.1 MiB, the Dev reports it and the Lead decides before G3 ends.
- Non-blocking, a trade-routes message without stations: fixed now, and stricter than asked: `LiveBufferUpgrade` raises only
  ticks and session events, so no other type passes. The test gets both empty forms; record 0136 says it.

## Out of scope / follow-ups

The spec's *Out of scope*. The pull request carries the label `breaking-change`: Companion and server are updated together.
