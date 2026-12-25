# Plan: Overview chart of the island page below the goods table

Source: Issue #353 | [spec.md](spec.md)
Tier: standard — the order of the island page changes for its users, no security control does
Security areas touched: none

## Problem / root cause

See [spec.md](spec.md).

## Verified facts

| # | Claim | Evidence | Status |
| - | ----- | -------- | ------ |
| 1 | The chart is rendered between `DataStatus` and the status text or table; the section `Trade routes` is the last block | `src/Censio.Server/Components/Pages/IslandDetail.razor` | confirmed |
| 2 | The chart shows only in `PageMode.Ready` with a view, when `StatusText` is null | `IslandDetail.razor`; `StatusText` in `DataPageBase.cs` | confirmed |
| 3 | `TrendChart` is shared with the good's page, which uses it twice; its `h2` has no margin class, the section's `h2` has `mt-4` | `TrendChart.razor`, `GoodTrend.razor`, `IslandDetail.razor` | confirmed |
| 4 | The page scrolls after the first render of `AddressScroll`, once | `AddressScroll.cs` | confirmed |
| 5 | #351 is fixed: a loading chart keeps the drawn chart's height; one without values or with a failed read does not | record 0145, `TrendChart.razor` | confirmed |
| 6 | A wrapper with `mt-4` gives the chart's heading the same gap as the section's heading | to verify: both gaps measured in the browser on the page of the picture run, by the orchestrator, step 6 | unverified |

## Tests per criterion

| AC | Test(s) | Test file |
| -- | ------- | --------- |
| AC1 | `IslandDetailOverviewStandsBelowTableAndTradeRoutes` (English and German; a stopping route and none; failed trends read, so its line stands under the table), `IslandDetailOverviewHeadingHasSectionSpacing` | `tests/Censio.Server.Tests/IslandDetailTests.cs` |
| AC1 | `GoodTrendChartHeadingsKeepTheirSpacing` | `tests/Censio.Server.Tests/GoodTrendTests.cs` |
| AC2 | `IslandDetailOverviewFollowsTableWithoutTradeRoutes` (more than 500 goods, so the `Showing 500 of` line shows), `IslandDetailOverviewFollowsNoValuesText` (with and without trade routes), `IslandDetailStatusTextShowsNoOverview` (loading, no data, not found, failed read) | `tests/Censio.Server.Tests/IslandDetailTests.cs` |
| AC3 | `IslandDetailRoutesLinkScrollsToSectionAboveOverview` (chart loading, drawn, without values, failed) | `tests/Censio.Server.Tests/IslandDetailTests.cs` |

- Order tests compare the document order of the as-of line, tables, notes, headings, `.censio-chart-controls` and the
  chart's content, not mere presence.
- The spacing test expects an `mt-4` on the `Overview` heading or an ancestor of it inside the page;
  `GoodTrendChartHeadingsKeepTheirSpacing` expects none for both headings and rejects an `mt-4` put into `TrendChart`. It
  and `IslandDetailStatusTextShowsNoOverview` pass before the change too: they hold present behavior.

## Approach

In `IslandDetail.razor` the block that renders `TrendChart` moves, with its condition and parameters unchanged, to the
end of the file, after the block of the trade routes section, and is wrapped in `<div class="mt-4">`. `TrendChart`,
`GoodTrend`, `IslandDetail.razor.cs` and the style sheet do not change. Reads and their order stay in
`ReadDetailsAsync`, which the markup's order does not affect.

Layout: as-of line; goods table and its notes, or the no-values text; `h2` `Trade routes` and its table or text, when
the profile has trade routes; `h2` `Overview`, controls, range line, chart, legend.

The picture: the orchestrator generates `docs/images/web-island-goods.png` as record 0121 describes, from the built
checkout with synthetic data, in English and the light theme. The profile has no trade routes, and the crop runs from
the page's frame down to the chart's legend, so everything the alt text names is visible. Then it adds synthetic trade
routes and measures fact 6. A difference between the two gaps goes to the Lead.

Early draft PR: no

## Options considered

- Position: after the trade routes (chosen), between table and section, or collapsible at its old place — record 0147.
- Spacing by a wrapper in the page (chosen): one line, no API. A margin inside `TrendChart` would shift the good's page
  (AC1); a class parameter on `TrendChart` adds API for one caller.
- Picture now (chosen) or at the release preparation: later would leave the guide's picture contradicting the page.

## Affected projects and types

| Project | Type / file | Change |
| ------- | ----------- | ------ |
| Censio.Server | `Components/Pages/IslandDetail.razor` | chart block moved to the end, in a wrapper |

## Signatures (for the Dev's skeleton)

none — the change is markup only.

## Test files

`tests/Censio.Server.Tests/IslandDetailTests.cs` and `tests/Censio.Server.Tests/GoodTrendTests.cs`, both extended.

Existing test code that calls a changed signature: none. The existing order test,
`IslandDetailSectionListsRoutesThatStop`, looks at tables and the section's heading only and stays as it is.

Files no unit test can cover: none.

## Areas

- `docs/areas/web-pages.md` (+45 words): *Island detail*, *Related decisions*.
- `docs/areas/web-charts.md` (+5 words): *Where the charts are*, *States of a chart*.
- `docs/areas/web-trade-routes.md` (+10 words): *Island list and island page*.

## Documentation updates

By the Dev, once the code is green:

- `docs/areas/web-pages.md`, *Island detail*: the sentence "Above the goods table, under the as-of line, the chart …" now
  places the chart last on the page, after the goods table (or the text in its place) and the trade routes section where
  there is one; *Related decisions* gets record 0147.
- `docs/areas/web-charts.md`: *Where the charts are* no longer says "between the as-of line and the goods table" but
  last on the page, linking `web-pages.md`. *States of a chart*: the trade routes section is no example of what follows a
  chart any more; the second chart of a good's page is. The document has room for about 50 words.
- `docs/areas/web-trade-routes.md`, *Island list and island page*: the overview chart follows the section, or the table
  without trade routes. No claim that the section never moves.
- `docs/USER_GUIDE.md`, English and German: the alt text of `web-island-goods.png` names the goods table with its columns
  above the overview chart; the bullet *Charts* / *Diagramme* says that an island's page shows its chart at the end.

By the orchestrator: `docs/images/web-island-goods.png` (*Approach*).

Checked and unchanged: `docs/ARCHITECTURE.md`, `README.md` (its picture shows the good's page), `docs/areas/web-trends.md`
and `docs/areas/web-ui.md` (no position named). The repository has no changelog file.

## Architecture check

No guarantee is touched.

## Security considerations

- [x] Limits on parsed input: no limits; nothing is parsed.
- [x] Exceptions that reach a user-visible text: none new; the chart's failure text is unchanged.

## Decision records

- `docs/decisions/0147-island-overview-chart-last-on-the-page.md` (Proposed)

## Out of scope / follow-ups

- `docs/images/web-good-charts.png` is left to a release preparation (record 0121); this change does not affect its page.

## Challenge notes

Plan challenge, issue #353, head a6d5e9ef. The plan holds up on need, position, scope and tests. There is one minor objection.

**Checked against the code**
- Facts 1 to 5 are correct (`IslandDetail.razor`, `TrendChart.razor`, `GoodTrend.razor`, `AddressScroll.cs`, record 0145).
- Fact 6 (the chart and section headings have the same gap) stays unverified. The MudBlazor package is not in this session's NuGet cache, so I could not read its style sheet. The plan's browser measurement is the right check.
- No existing `IslandDetailTests` assertion I read depends on the chart standing above the table.
- `FakeHistoryTrends.GoodsFailure` lets the trends read fail while the chart is still drawn, so the planned AC1 case can be built.
- I found no other text in `docs/` or `README.md` that states the chart's old position, beyond the files the plan names.

**Objections**

1. **minor, changes AC1: the goods table loses the space above it, and the plan does not mention it.**
   - **Evidence:**
     - The goods table in `src/Censio.Server/Components/Pages/IslandDetail.razor` (line 36) is `<MudSimpleTable Dense="true" Hover="true">`, with no spacing class.
     - Today its space comes from the chart legend above it (`.censio-chart-legend`, `padding: 26px 0 16px` in `wwwroot/css/censio.css`).
     - After the move it directly follows the as-of `<p>` of `DataStatus`. The current `docs/images/web-island-goods.png` shows consecutive paragraphs with almost no gap, so the table's card will probably sit right against the as-of line. I inferred this from the picture and did not measure it.
     - `Regions.razor` line 23 uses `Class="mt-4"` for the same position, and `docs/areas/web-pages.md` line 60 documents those 16 pixels.
     - `RegionIslands.razor` and the region balance, efficiency, economics and workforce tables have no such class, so the application does not follow one rule here.
   - **Instruction:**
     - Dev: add `Class="mt-4"` to the goods table in `IslandDetail.razor`, and state the 16 pixels below the as-of line in `web-pages.md`, *Island detail*.
     - Tester: assert the class on the goods table, as `RegionsLayoutSpacesTableAndDeleteBlock` does in `tests/Censio.Server.Tests/RegionsTests.cs`.
     - Orchestrator: look at this gap in the picture run too, next to fact 6.
     - Leave the other pages' tables as they are.
   - **Why minor:** it is one class on an element of the same file, and neither the chosen order nor the approach changes.
