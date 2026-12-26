**Tier: `patch/security`, no `plan.md`.** The change adds a layout class to existing markup: no logic, control flow, dependency, permission or schema change. It is `/security` only because `RegionEfficiency`, `RegionEconomics` and `RegionWorkforce` are listed under *Logging and showing external data* in `.squad/project.md` (*Security areas*). It changes no control: no text, encoding, link or route. The review round is therefore `squad-security` in mode `diff`.

## Claims of the issue, checked against the code
Read in the code at the current head; nothing was built or run, because `dotnet` is not on this shell's path.

| Claim | Result |
| --- | --- |
| Efficiency and economics: no gap between the two tables | True. In both pages the second `MudSimpleTable` directly follows the first, and neither has a spacing class. |
| Workforce: the table starts directly below the heading area | True. The table has no `Class`. |
| A gap between heading area and first table (efficiency, economics) | Already there on `main` since #382, which is after v1.2.0: `RegionFilterBar.razor` has `mt-4 mb-4`. No edit needed. |
| "The gap the other pages have" | It is MudBlazor's `mt-4`, 16 pixels: `Regions.razor`, `IslandDetail.razor`, `TradeRoutesTable.razor`, `GoodsSearch.razor`; records 0128, 0129 and 0130. No new record is needed. |

**Related places with the same defect, included:**
- The workforce drill-down: its `h2` and its table have no gap to what stands above them. `IslandDetail` already uses `mt-4` on its section heading and on the table below it.
- The island list (`RegionIslands.razor`): its table stands directly below the as-of line, exactly like the workforce table. The issue does not name this page, but it is the same one-attribute fix.

**Left alone:** the text `No row matches the filters.` and the "Showing … of …" lines. The issue is about tables, and those lines belong to the table above them.

## Acceptance criteria
- **AC1** On the efficiency page and on the economics page, the table of goods carries `mt-4` (16 pixels below the table of islands).
- **AC2** On the workforce page, the table carries `mt-4` (16 pixels below the as-of line).
- **AC3** On the workforce page with a cell selected, the drill-down heading and its table each carry `mt-4`.
- **AC4** On the island list of a region, the table carries `mt-4`.
- **AC5** Order, columns, texts and links of these pages are unchanged (the existing tests stay green).

## Step A: `squad-tester`, one launch, on the unfixed head
Add these six assertion lines to five existing tests in `/home/user/Censio/tests/Censio.Server.Tests/`. No new test methods or files (budget). Add no `TestCategory`: the ids on these tests belong to earlier issues.

| File and test | Line to add at the end of the asserts | Covers |
| --- | --- | --- |
| `RegionEfficiencyTests.cs`, `RegionEfficiencyRenderShowsHeadingRegionLineTablesAndAsOf` | `Assert.IsTrue(page.FindAll(".mud-simple-table")[GoodsTable].ClassList.Contains("mt-4"), "The table of goods should stand 16 pixels below the table of islands");` | AC1 |
| `RegionEconomicsTests.cs`, `RegionEconomicsRenderShowsHeadingRegionLineTotalTablesAndAsOf` | the same line | AC1 |
| `RegionWorkforceTests.cs`, `RegionWorkforceRenderShowsHeadingRegionLineTableAndAsOf` | `Assert.IsTrue(page.Find(".mud-simple-table").ClassList.Contains("mt-4"), "The table should stand 16 pixels below the as-of line");` | AC2 |
| `RegionWorkforceTests.cs`, `RegionWorkforceSelectCellShowsDrillDown` | `Assert.IsTrue(page.Find("h2").ClassList.Contains("mt-4"), "The drill-down heading should stand 16 pixels below the table");` | AC3 |
| the same test | `Assert.IsTrue(page.FindAll(".mud-simple-table")[DrillDownTable].ClassList.Contains("mt-4"), "The drill-down table should stand 16 pixels below its heading");` | AC3 |
| `RegionIslandsTests.cs`, `RegionIslandsShowsIslandsWithFiguresAndLinks` | `Assert.IsTrue(page.Find(".mud-simple-table").ClassList.Contains("mt-4"), "The table should stand 16 pixels below the as-of line");` | AC4 |

The orchestrator then confirms that all five tests fail on these assertions. In the drill-down test the heading assertion fails first and hides the table assertion; its message in the red run is enough, because the table assertion guards edit 5 on its own.

## Step B: orchestrator, production edits
All under `/home/user/Censio/src/Censio.Server/Components/Pages/`. Each edit is one line.

1. `RegionEfficiency.razor`: the **second** `<MudSimpleTable Dense="true" Hover="true">` (in the `else` after `Texts.NoFilteredRow`) becomes `<MudSimpleTable Dense="true" Hover="true" Class="mt-4">`. The first table stays. (AC1)
2. `RegionEconomics.razor`: the same edit on its **second** table. (AC1)
3. `RegionWorkforce.razor`: the same edit on the **first** table. (AC2)
4. `RegionWorkforce.razor`: the `h2` class becomes `class="mud-typography mud-typography-h6 mt-4"`. (AC3)
5. `RegionWorkforce.razor`: the same table edit on the **second** table, the drill-down. (AC3)
6. `RegionIslands.razor`: the same edit on its only table. (AC4)

## Step C: orchestrator, area documents
Insert these lines and change no existing line. All under `/home/user/Censio/docs/areas/`.

- `web-efficiency.md` (+25 words or so), *Route and link*, after the bullet `Top to bottom: …`:
  ``- The table of goods stands 16 pixels (MudBlazor's `mt-4`) below the table of islands, the filter fields 16 pixels above it.``
  The filter fields stand above the table of **islands**, so use this wording instead:
  ``- The table of islands stands 16 pixels below the filter fields, the table of goods 16 pixels (`mt-4`) below that table.``
- `web-economics.md`, same section and place: the same final line.
- `web-workforce.md` (+25 words or so), *Route and link*, after the bullet `Top to bottom: …`, two lines:
  ``- The table stands 16 pixels (MudBlazor's `mt-4`) below the as-of line, the heading of the drill-down 16 pixels below what``
  ``  stands above it, and the table of the drill-down 16 pixels below that heading.``
- `web-pages.md` (+14 words), *Island list*, as its last bullet, after `With trade routes a last column counts …`:
  ``- The table stands 16 pixels (MudBlazor's `mt-4`) below the as-of line.``
  The file has 4,963 words by `wc`, so it stays under `AREA_MAX_WORDS` (5,000). `decision-check.py` confirms it.

Not needed: a decision record, `ARCHITECTURE.md`, `USER_GUIDE.md`, `README.md` or a changelog (the repository has none).

## Budget
- Production: 6 lines replaced = 12 changed lines.
- Tests: 6 added lines.
- Documents: 5 added lines.
- Total: **23 of 30** (`PATCH_MAX_LINES`). Confirm with `scope-check.py --tier patch`.

## Gates and checks
- *Format*, then the production-code row of *Gates of a patch*: *Format check*, *Analyzer gate*, *Test with coverage*, *Coverage gate*.
- *Image build check* from `.squad/stack.md`, run by the orchestrator before the review, because `.razor` files change.
- **Method length (RH2008):** the edited tests span 21 to 33 lines and grow by 1 or 2. Tests of up to 55 lines already exist in the project, so I expect no finding.
- **Diagnostics the four test files already carry:** unverified, because the gate could not run here. I expect none: `.editorconfig` is unchanged since they were last edited (2026-12-18 and 2026-12-22). If the gate reports an old one after all, 7 lines of budget remain; a larger cleanup comes back to me.

**Options considered**
- A rule in `censio.css` for consecutive tables: lost, because record 0129 deliberately uses MudBlazor's utility classes and adds no stylesheet rule for spacing.
- Only the three pages the issue names: lost, because the island list would keep the identical defect for one attribute.

Tests: no new double, no signature change, no other call sites affected.

RESULT: DONE
