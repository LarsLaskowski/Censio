# Plan: Spacing on the goods result and the total shown once

Source: Issue #313
Tier: standard — the page stops rendering the total table for a single region (a behavior change of the documented result) and changes its layout; no security control is created, changed or removed.
Security areas touched: Logging and showing external data (`GoodsSearch` is listed there: only its markup layout changes; names stay rendered as text, nothing new is logged)

## Problem / root cause

1. No gaps: MudBlazor's reset sets `*{margin:0}` (`MudBlazor.min.css` 9.16.0) and `.mud-typography{margin:0}`, and
   `GoodsSearch.razor` puts no spacing class on the field, the `h2`, the `h3` or the `MudSimpleTable`s, so every element
   of the result touches the one above it, the total table the last region table included.
2. Duplicate total: `GoodsSearch.razor.cs`, `ResultTables`, yields `(null, [], Texts.RowTotal, result.Total)` after the
   regions unconditionally; `GoodsViewBuilder.CreateResult` builds `Total` with `GoodSums.Of` over the same rows as the
   one region's `Sum`, so the figures are identical.
3. Misaligned columns: each table has the automatic table layout, so each sizes its columns by its own content.

## Verified facts

| # | Claim | Evidence | Status |
| - | ----- | -------- | ------ |
| 1 | The total table is yielded for every non-empty result | `GoodsSearch.razor.cs` `ResultTables`, last `yield return`; razor loops `ResultTables(result)` only when `result.Regions.Count > 0` | confirmed |
| 2 | With one region the total equals the region's sum | `GoodsViewBuilder.CreateResult`: `Sum = GoodSums.Of(item.Rows)`, `Total = GoodSums.Of(carried.SelectMany(item => item.Rows))`; `Regions` holds only carrying regions | confirmed |
| 3 | No element of the result has a margin | `MudBlazor.min.css` 9.16.0: `*{…margin:0…}`, `.mud-typography{margin:0}`; no spacing class in `GoodsSearch.razor` | confirmed |
| 4 | MudBlazor's spacing utility `mt-4` is `margin-top:16px !important`, and the frame already uses MudBlazor utilities | `MudBlazor.min.css`: `.mt-4,.my-4{margin-top:16px !important}`; `DataStatus.razor` `Class="mb-3"` | confirmed |
| 5 | MudBlazor sets `width:100%` on the table inside a simple table | `MudBlazor.min.css` 9.16.0: `.mud-simple-table table{width:100%;…}` | confirmed |
| 5a | `MudSimpleTable`'s `Class` lands on an ancestor of its `<table>`, so `.censio-result-table table` matches | to verify: (strings `mud-table mud-simple-table` and `mud-table-container` in `MudBlazor.dll` suggest it) the Tester's `GoodsSearchResultTablesShareColumnGroup` selects `.censio-result-table table colgroup col` on the render, step 5 | unverified |
| 6 | `table-layout: fixed` with the same `<colgroup>` of percentage `col` classes aligns every column across tables of different content | Lead's probe: headless Chrome (`google-chrome --headless=new --dump-dom`), `MudBlazor.min.css` 9.16.0 and the CSS of *Approach*, three tables (a 60-character name, `12.345,67`, `2147483652`, with and without `Diagramme`; a two-letter name; a total row) at 1000 px: every header cell at `0-300 300-440 440-580 580-720 720-860 860-1000` in all three | confirmed |
| 7 | Single-region tests wait for or assert a `Total` row or two tables | `GoodsSearchTests.cs` lines 364, 371, 450, 579, 822, 854, 887, 923, 948, 959, 984, 996, 1024, 1028, 1034 | confirmed |
| 8 | The changed files carry no analyzer diagnostic today | *Analyzer gate* on a scratch clone with a harmless edit in `GoodsSearch.razor`, `GoodsSearch.razor.cs`, `GoodsSearchTests.cs`: "Diagnostics in changed files: 0" | confirmed |
| 9 | `docs/USER_GUIDE.md` names the total, the German text wrongly as `Total`-Zeile (the German page shows `Gesamt`, `UiTexts.cs` line 208) | `USER_GUIDE.md` lines 359 and 795 (related defect, fixed in *Documentation updates*) | confirmed |

## Acceptance criteria

- AC1: The search field, the good's heading (`h2`), every region heading (`h3`), every result table and the text `No
  island carries this good in the latest tick.` carry MudBlazor's spacing class `mt-4`; no inline `style` attribute.
- AC2: In a result with two or more regions every table, the total table included, carries `mt-4`, so consecutive
  tables and the last region table and the total table are 16 px apart.
- AC3: A result with exactly one region renders one table with its island rows and its `Sum` / `Summe` row, and no
  `Total` / `Gesamt` row (English and German).
- AC4: A result with two or more regions renders every region table with its `Sum` row and the total table with the sum
  of the raw values of all listed islands (figures unchanged).
- AC5: A well-formed good no island carries still shows `No island carries this good in the latest tick.` and no table.
- AC6: Every table of a result carries the class `censio-result-table` and the same `<colgroup>` of six `col` elements
  with the classes `censio-col-island`, `censio-col-number` ×4, `censio-col-link`, and `censio.css` gives them a fixed
  layout, so the six columns stand at the same positions and widths in every table, independent of the cell content.

## Tests per criterion

| AC | Test(s) | Test file |
| -- | ------- | --------- |
| AC1 | `GoodsSearchResultElementsCarrySpacingClass` (two regions: the field's root element, `h2`, each `h3` and each `.censio-result-table` carry `mt-4`; none of the `h2`, `h3` and `.censio-result-table` elements has a `style` attribute); `GoodsSearchUncarriedGoodShowsNoIslandText` (adapted: the text's `p` carries `mt-4`, category AC1 added) | `tests/Censio.Server.Tests/GoodsSearchTests.cs` |
| AC2 | `GoodsSearchRenderSeparatesTotalTableBySpacing` (two regions: three `.censio-result-table` elements, each with `mt-4`, the last one holding only the `Total` row) | same |
| AC3 | `GoodsSearchSingleRegionShowsSumWithoutTotal` (DataRows English `Alpha\|…;Sum\|…`, German `…;Summe\|…`; one `table`) | same |
| AC4 | `GoodsSearchRenderShowsSumAndTotalRows` (existing, unchanged, two regions) | same |
| AC5 | `GoodsSearchUncarriedGoodShowsNoIslandText` (existing, unchanged text and no-table asserts) | same |
| AC6 | `GoodsSearchResultTablesShareColumnGroup` (two regions, a short and a long island name, `0.00` and a five-digit figure: each `.censio-result-table table` has a `colgroup` whose `col` classes read `censio-col-island\|censio-col-number\|censio-col-number\|censio-col-number\|censio-col-number\|censio-col-link`, equal in every table); plus `check:` below | same |

- AC6, AC1, AC2 `check:` Dev, step 6, after the code is green: the probe of fact 6 repeated on the branch's real output —
  a static page in a scratch directory holding the markup a two-region render produces (bUnit `page.Markup`, a long and a
  short name, with and without the link, plus the total table) inside `<div class="censio-frame">`, linking the branch's
  `censio.css` and MudBlazor 9.16.0's `MudBlazor.min.css`; headless Chrome at 1000 px and 700 px width; reported: every
  header cell's left and right edge equal across the three tables, and the vertical gap between field, `h2`, `h3`, table
  and the next element 16 px.

## Approach

1. `ResultTables`: yield the total entry only when `result.Regions.Count > 1`; summary updated ("then the total when
   there are two or more regions"). The sums and the builder stay.
2. `GoodsSearch.razor`, spacing with MudBlazor's `mt-4` (one step of its 4 px scale, 16 px) on: the `MudTextField`
   (`Class="mt-4"`), the result `h2`, the `p` of `NoIslandCarriesGood`, each `h3`, and each `MudSimpleTable`. The list
   branch (`ul`, its texts) is out of scope and unchanged.
3. Each `MudSimpleTable` gets `Class="censio-result-table mt-4"` and, before `<thead>`, one `<colgroup>` with
   `<col class="censio-col-island" />`, four `<col class="censio-col-number" />` and `<col class="censio-col-link" />`.
   The colgroup stands once in the razor loop, so every table renders the same one.
4. `wwwroot/css/censio.css`, under `.censio-frame`:
   - `.censio-frame .censio-result-table table { table-layout: fixed; width: 100%; }`
   - `.censio-frame .censio-result-table th, .censio-frame .censio-result-table td { overflow-wrap: anywhere; }`
   - `.censio-frame .censio-col-island { width: 30%; }`
   - `.censio-frame .censio-col-number, .censio-frame .censio-col-link { width: 14%; }`
   Header repeated in every table, as today. Column set, order, number formats and delta colours unchanged.

Layout of the result, top to bottom, each 16 px below the previous element: field; `h2`; then per region `h3` and its
table; then, with two or more regions, the total table.

Early draft PR: no

## Options considered

- Total: leave out the region's `Sum` row instead, or keep both — record 0127.
- Alignment: one single table with a `<tbody>` per region (the issue's alternative), or fixed pixel widths — record 0128.
- Spacing: an own class in `censio.css` (`censio-gap`) instead of MudBlazor's `mt-4` — lost: MudBlazor's utility is
  already loaded, used by `DataStatus`, and is one step of a scale; an own class would duplicate it.

## Affected projects and types

| Project | Type / file | Change |
| ------- | ----------- | ------ |
| Censio.Server | `Components/Pages/GoodsSearch.razor.cs` | `ResultTables` condition |
| Censio.Server | `Components/Pages/GoodsSearch.razor` | spacing classes, table class, colgroup |
| Censio.Server | `wwwroot/css/censio.css` | four rules of step 4 |

## Signatures (for the Dev's skeleton)

None: the change adds or changes no API member; `ResultTables` keeps its private signature and changes its body only.
No skeleton work: steps 4 and 5 run on the unchanged code, where the new and adapted tests fail.

## Test files

`tests/Censio.Server.Tests/GoodsSearchTests.cs`.

Existing tests the Tester adapts in step 5 (single-region results that expect `Total` or two tables): drop the `Total`
row from the expectations at lines 364, 371, 450, 822, 1028, 1034; row-count waits for one region from 3 to 2 at lines
579, 887, 923, 948, 959, 984, 1024 and from 4 to 3 at line 854; line 996 `HasCount(2, … "table")` to 1 with its message.
Multi-region tests (lines 309–337, 1079) stay.

Files no unit test can cover: `wwwroot/css/censio.css` (a style sheet, outside `COVERAGE_PATHSPECS`); its effect is the
`check:` of AC6. No coverage exclusion follows.

## Areas

- `docs/areas/web-goods.md` (+75 words): *Result* — the total table follows only with two or more regions; with one region
  the region's `Sum` row is the only total. *Layout* — a new bullet: field, result heading, region headings, tables and
  the no-island text stand 16 px (MudBlazor `mt-4`) below the element before; the result tables share fixed column
  widths (island 30 %, each figure and the link column 14 % of the table width) so columns line up, and cell text wraps
  inside its column. *Related decisions*: 0127, 0128.

## Documentation updates

All by the Dev, once green:
- `docs/areas/web-goods.md`: as *Areas*.
- `docs/USER_GUIDE.md` line 359: "and a `Total`" → "and, for a good in two or more regions, a `Total`"; line 795: "und
  eine `Total`-Zeile" → "und, bei einer Ware in zwei oder mehr Regionen, eine `Gesamt`-Zeile" (fixes fact 9).
- Swept without hits to change: `docs/areas/web-ui.md` (*Resources* names `css/censio.css` as a file, no list of its
  rules), `docs/ARCHITECTURE.md` (names the goods search only), `README.md` (no goods table). No changelog file; the
  release-notes label is the orchestrator's.
- *Image build check* (`.razor` and a static web asset change): Dev, step 6.

## Architecture check

No guarantee of `.squad/project.md` is touched: no new request, font or external resource (`web-ui.md`, *Resources*),
no contract, store or version change; names stay text.

## Security considerations

- [x] No limits.
- [x] No exception reaches a user-visible message.

## Decision records

- `docs/decisions/0127-goods-result-shows-the-total-table-only-for-two-or-more-regions.md` (Proposed)
- `docs/decisions/0128-goods-result-tables-share-fixed-column-widths.md` (Proposed)

## Out of scope / follow-ups

- Spacing of the list branch (the `ul` and its texts under the field): the issue puts the list out of scope.
- The regions page and the other data pages (their own issue).

## Challenge notes

Devil's Advocate, plan mode, issue #313 (`/home/user/Censio/specs/issue-313/plan.md`, records `/home/user/Censio/docs/decisions/0127-goods-result-shows-the-total-table-only-for-two-or-more-regions.md` and `/home/user/Censio/docs/decisions/0128-goods-result-tables-share-fixed-column-widths.md`)

Most of the plan holds up. I checked these points and they are correct:
- The root cause in `GoodsSearch.razor.cs` lines 102–110: the last `yield return` always runs.
- `MudSimpleTable` takes a `Class` and puts `<table>` around its child content, so the plan's `<colgroup>` before `<thead>` is valid.
- MudBlazor sets `.mud-simple-table table{width:100%}`.
- Every test line the plan lists in `tests/Censio.Server.Tests/GoodsSearchTests.cs` is right: lines 364, 371, 450, 822, 1028 and 1034 (the `Total|` lines), the row-count waits, and `HasCount(2, … "table")` at line 996.
- Spacing with `mt-4` and the condition `Regions.Count > 1` meet the issue's criteria AC1–AC5.

### Objection 1 (major): the column widths are too narrow in the real layout, and the probe that should catch this does not use the real layout

The issue requires widths "wide enough for the longest island name and for `Diagramme` / `Charts`" and figures that "stand exactly above each other". The plan's widths do not meet that in the real page:
- **Real table width.** `MainLayout.razor` opens a persistent `MudDrawer` by default (`_drawerOpen = true`, `MainLayout.razor.cs` line 65; MudBlazor's drawer is 240 px wide). Inside it, `MudContainer` has 24 px gutters on each side. So at a 1000 px window the table is about 712 px wide, not 1000 px.
- **Space per column.** A 14 % column is then about 100 px. The dense padding of `MudSimpleTable` is `6px 16px` (`MudBlazor.min.css` 9.16.0), which leaves about 68 px for text.
- **What I ran.** Headless Chrome with MudBlazor 9.16.0's CSS and the plan's four rules, the table at 712 px and at 600 px, 14 px text. In the files under `/tmp/claude-0/s/071692836707/scratchpad/p313/` these cells wrapped onto two lines (40 px high instead of 20 px): the headers `Production`, `Consumption` and `Buildings`, the figures `12.345,67` and `+12.345,67`, and the link `Diagramme`.
- **Why it matters.** With `overflow-wrap: anywhere` a figure breaks in the middle (for example `12.345,` / `67`), and the existing test fixture already uses the 10-digit `2147483652`.
- **Why the plan misses it.** Fact 6 and the step-6 `check:` both lay the markup out in a bare `<div class="censio-frame">` at the window width. That has no drawer, no container gutters and no theme font size, so they cannot catch this.

What the Lead should change in the plan:
1. Run the probe and the `check:` inside the real frame: drawer open, `MudContainer` gutters, windows of 1280 px and 1000 px. Report both that the column edges line up and that no header, figure or link wraps.
2. Keep the four figure columns and the link column on one line (`white-space: nowrap`). Only the island column may wrap or get an ellipsis with a `title`.
3. Pick widths that hold in that frame. One option is a `min-width` on `.censio-result-table table`, the same in every table, with horizontal scrolling on its container. It keeps the columns aligned below that width.
4. Update record 0128 (*Consequences*: "`Diagramme` and `12.345,67` within 14 %") and the *Layout* text in `web-goods.md` to match.

### No minor objections

## Security notes

Security plan review: specs/issue-313/plan.md (records 0127 and 0128), base origin/main (ebda1b0)

**Tier:** `standard` is right. The plan creates, changes or removes no security control. It changes no limit, auth, token, logging, outbound call, resource loading or CSP behavior.

**Security areas touched:** the plan names "Logging and showing external data" (`GoodsSearch`, `.squad/project.md` line 26), and that is the complete list. No other area is touched: there are no CI, Docker or build changes and no new dependency.

What I read:
- `/home/user/Censio/src/Censio.Server/Components/Pages/GoodsSearch.razor`
- `/home/user/Censio/src/Censio.Server/Components/Pages/GoodsSearch.razor.cs` (`ResultTables`, lines 102-110)
- `/home/user/Censio/src/Censio.Server/wwwroot/css/censio.css`
- `/home/user/Censio/docs/areas/web-goods.md` (*Logging*, lines 109-110: names shown as text, never as markup)
- `/home/user/Censio/docs/areas/web-pages.md` (lines 239 and 249: the only CSP headers are `frame-ancestors 'self'` and the icon endpoint's own; neither restricts page styles)
- record 0128

Findings for showing external data:
- **Attributes:** the new `class` values (`mt-4`, `censio-result-table`, `censio-col-*`) and the `<colgroup>` are constant strings. No island, region or good name, and no search text, goes into an attribute.
- **Text rendering:** names still render through `@...` text expressions. The plan adds no `MarkupString` and no raw HTML.
- **No inline `style`:** AC1 forbids it, and nothing reaches CSS from external data.
- **CSS rules:** the four new rules in `censio.css` use no `url()`, `@import` or font. No resource is fetched from elsewhere, so the `web-ui.md` *Resources* guarantee holds, as the *Architecture check* says.
- **Long names:** `overflow-wrap: anywhere` with `table-layout: fixed` keeps a long external island name inside its column. It wraps instead of widening the table or running into the next column, which is no worse than today.
- **Hiding the total:** the total table is dropped only when it would repeat the one region's `Sum`. No data is lost or misattributed.
- **Logging:** nothing new is logged, so the *Logger arguments* check does not apply.

The plan has no parser or input guard, no resource-bound claim, and no security property that depends on measured or library behavior. Fact 5a is unverified, but it concerns layout only, and the Tester's AC6 test pins it. So no measurement from me was needed and I ran none.

No blocking or non-blocking security findings.
