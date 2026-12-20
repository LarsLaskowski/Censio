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
| 6 | With the CSS of *Approach* every column stands at the same edges in every table, and no header, figure or link wraps, in the real frame at 1280 and 1000 px | Lead's probe (revise): headless Chrome, `MudBlazor.min.css` 9.16.0, the frame's layout classes (`mud-layout mud-drawer-open-persistent-left`, a 240 px drawer, `mud-main-content`, `mud-container mud-container--gutters mud-container-maxwidth-lg`), MudBlazor's body2/subtitle2 variables at 14 px, the theme's font stack (rendered by Liberation Sans, Arial's metrics) and DejaVu Sans as a wider face; three tables, English and German (a 60-character name, `12.345,67`, `+12.345,67`, `2147483652`, `Diagramme`, a two-letter name, a total). 1280 px: table 992 px, header edges `264-712 712-824 824-936 936-1048 1048-1160 1160-1256` in all three; 1000 px: table 712 px, `264-432 432-544 … 880-976` in all three; no figure, header or link cell on two lines or overflowing; 900 px: the table container scrolls, edges still equal | confirmed |
| 6a | The frame opens a persistent 240 px drawer by default and puts the page in a `MudContainer` with 24 px gutters, max width 1280 px | `MainLayout.razor` (`MudDrawer` `Variant="DrawerVariant.Persistent"`, `MudContainer`), `MainLayout.razor.cs` line 65 `_drawerOpen = true`; `MudBlazor.min.css` `.mud-container--gutters{padding-left:24px;padding-right:24px}` (≥ 600 px) | confirmed |
| 6b | The widest single-line texts of the figure and link columns at 14 px: `Consumption` 90.5 px (DejaVu 93.8), `2147483652` 84.0 (90.6), `+12.345,67` 74.8 (84.5), `Diagramme` 77.1 (83.7) | Lead's probe, same fonts, `white-space: nowrap` spans | confirmed |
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
  layout with fixed widths for the figure and link columns, one shared minimum width and a horizontally scrolling
  container, so the six columns stand at the same positions and widths in every table, independent of the cell content,
  and figures, headers and links stay on one line.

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
  the markup a two-region render produces (bUnit `page.Markup`; a long and a short name, `12.345,67`, `2147483652`, with
  and without the link, plus the total table), English and German, placed in the frame of fact 6a (the layout classes,
  drawer and container of fact 6, the theme's typography variables) with the branch's `censio.css` and MudBlazor 9.16.0's
  `MudBlazor.min.css`; headless Chrome at 1280 px and 1000 px windows. Reported per width: every header cell's left and
  right edge equal across the three tables; no cell of the figure and link columns on more than one line or wider than
  its column (range client rects, `scrollWidth`); the gap between field, `h2`, `h3`, table and the next element 16 px.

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
   - `.censio-frame .censio-result-table .mud-table-container { overflow-x: auto; }`
   - `.censio-frame .censio-result-table table { table-layout: fixed; width: 100%; min-width: 44rem; }`
   - `.censio-frame .censio-result-table table tr > th, .censio-frame .censio-result-table table tr > td { padding-left: 8px; padding-right: 8px; white-space: nowrap; }`
     (beats MudBlazor's dense `6px 16px`, specificity 0,2,3 against 0,2,2, and `censio.css` loads after MudBlazor's sheet in `App.razor`)
   - `.censio-frame .censio-result-table table tr > :first-child { white-space: normal; overflow-wrap: anywhere; }`
   - `.censio-frame .censio-col-number { width: 7rem; }` and `.censio-frame .censio-col-link { width: 6rem; }`; the
     island `col` has no width and takes the rest.
   Sizing (fact 6b): 7rem = 112 px leaves 96 px of text after 2 × 8 px padding, above `Consumption` (90.5–93.8 px) and
   `2147483652`; 6rem leaves 80 px for `Diagramme` (77.1–83.7 px; the DejaVu figure is the worst case of a font the
   theme does not name). The minimum 44rem = 704 px = 4 × 112 + 96 + 160 px for the island column, so a 1000 px window
   with the drawer open (712 px table) does not scroll; below it the container scrolls, each table on its own.
   Header repeated in every table, as today. Column set, order, number formats and delta colours unchanged.

Layout of the result, top to bottom, each 16 px below the previous element: field; `h2`; then per region `h3` and its
table; then, with two or more regions, the total table.

Early draft PR: no

## Options considered

- Total: leave out the region's `Sum` row instead, or keep both — record 0127.
- Alignment: one single table with a `<tbody>` per region (the issue's alternative), or percentage widths for every column (the first draft, too narrow in the real frame) — record 0128.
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

- `docs/areas/web-goods.md` (+110 words): *Result* — the total table follows only with two or more regions; with one region
  the region's `Sum` row is the only total. *Layout* — a new bullet: field, result heading, region headings, tables and
  the no-island text stand 16 px (MudBlazor `mt-4`) below the element before; the result tables share fixed column
  widths (each figure column 7rem, the link column 6rem, the island column the rest, 8 px cell padding), a minimum
  width of 44rem below which each table scrolls sideways, figures, headers and the link on one line, and an island name
  that wraps inside its column. *Related decisions*: 0127, 0128.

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

## Challenge

Devil's Advocate, plan mode. Confirmed without objection: the root cause, the `colgroup` inside `MudSimpleTable`, its
`width:100%`, the listed test lines, `mt-4` and the condition `Regions.Count > 1`.

### Objection 1 (major): the 14 % columns are too narrow in the real frame, and the probe used a bare frame — accepted

The frame's open 240 px drawer and the container's 24 px gutters leave a 712 px table at a 1000 px window (fact 6a), so
14 % columns wrapped headers, figures and `Diagramme`. Changed:
1. Probe and `check:` now run in the frame of fact 6a at 1280 and 1000 px and report aligned edges and no wrapped or
   overflowing figure, header or link cell (facts 6, 6b; the AC6 `check:`).
2. Figure and link cells `white-space: nowrap`; only the island column wraps (`overflow-wrap: anywhere`). No ellipsis:
   the whole name stays readable.
3. Widths that hold: figure columns 7rem, link 6rem, island the rest, cell padding 8px, a shared `min-width: 44rem`
   with `overflow-x: auto` on the table container (*Approach* step 4). The probe found no wrap at 1280 and 1000 px and a
   scroll at 900 px with edges still equal. Accepted limit, in record 0128: below 704 px each table scrolls on its own,
   so columns line up only while the tables are scrolled alike.
4. Record 0128 (*Options considered*, *Decision*, *Consequences*) and the *Layout* text planned for `web-goods.md`
   (*Areas*) say the same. AC6 now names the nowrap and the minimum width; its unit test is unchanged.

## Security review

Security's plan review: `APPROVED`, no blocking or non-blocking findings; nothing left to decide. The revision adds
constant class names and CSS without `url()`, `@import` or a font, so its observations (constant attributes, names as
text, no external resource) still hold.
