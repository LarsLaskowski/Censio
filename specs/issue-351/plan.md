# Plan: Content below a chart stays in place while the chart loads

Source: Issue #351
Tier: standard — the chart component renders its loading and drawn states differently; no security control changes.
Security areas touched: Logging and showing external data (`TrendChart` is listed there)

## Problem / root cause

`TrendChart.razor` shows `<p class="censio-chart-loading">` (`min-height: 300px`, `censio.css`) and then a `MudChart` of
`Height="300px"` with `ShowLegend = true` (`UpdateOptions`). MudBlazor puts its legend **below** the 300 pixels and fills
it only about 0.2 s after the drawing. The area is therefore 300, then 330, then 362 pixels high (more when the
legend wraps), and what follows moves **down** in two steps. The element is keyed by `ReadNumber`, so every new read
(a stored tick, a range choice) re-creates it: the area shrinks to 330 and grows back, and the content moves **up** 32
pixels and down again. That is the only upward movement found and probably what the reporter saw.

## Verified facts

Measured with `specs/issue-351/measure.js` (headless Chromium, a Release build of this branch's base, fixture
`protocol-3-trade-routes.jsonl` replayed at speed 10), per animation frame.

| # | Claim | Evidence | Status |
| - | ----- | -------- | ------ |
| 1 | The loading state is taller than the drawn chart (the issue's possible cause) | the loading state is shorter: 300 px against 362 px at 1280 and 700 px | refuted |
| 2 | Content moves when the page is reloaded | island and good page: 300 → 330 → 362 px; at 500 px 426 (island) and 394 (good) | confirmed |
| 3 | A range choice moves it too | 330 → 362 px | confirmed |
| 4 | An axis choice moves it too | no new chart element and no change in 5 of 6 cases; the sixth fell together with a tick, whose new element moved it | refuted |
| 5 | A stored tick moves it up and down | 362 → 330 → 362 px at every tick | confirmed |
| 6 | The chart code is the one of the reported version | no difference in `TrendChart.razor*` or the loading rule between `v1.2.0` and the head | confirmed |
| 7 | With `ShowLegend = false` the chart is 300 px high from its first frame | prototype of *Approach* | confirmed |
| 8 | The approach holds in every measured case | prototype: 24 of 24 cases without a change (362 px at 1280 and 700, 394 px at 500); on the base 18 of 24 fail | confirmed |
| 9 | The existing suite needs only the call sites of *Test files* | `Censio.Server.Tests` on the prototype with those three adapted: 2161 passed, 0 failed | confirmed |
| 10 | The files to edit carry no analyzer diagnostic | *Analyzer gate* on the prototype: 0 in changed files | confirmed |

## Acceptance criteria

- AC1: While a chart shows `Loading…` (no read yet, or waiting for the browser's offset) and once it is drawn, the same
  legend element follows the 300-pixel area directly: the three line names of the chart's kind in the shown language, in
  line order. MudBlazor's own legend is not drawn.
- AC2: Each legend entry carries the colour of its line in the shown theme, and names and colours follow a language or
  theme switch.
- AC3: A chart with a failed read or without values shows its text and no legend.
- AC4: On the island page and the good page, at window widths of 1280, 700 and 500 pixels, the distance from the top of
  the chart area to what follows the chart does not change on a reload, a range choice, an axis choice or a stored tick.

## Tests per criterion

| AC | Test(s) | Test file |
| -- | ------- | --------- |
| AC1 | `TrendChartLoadingAndDrawnShowSameLegend` (rows: kind × language; compares the legend's markup before and after the offset answers, its preceding sibling, and that no `.mud-chart-legend` exists), `TrendChartLoadingTextReservesChartHeight` (kept; both rows also find the legend) | `tests/Censio.Server.Tests/TrendChartTests.cs` |
| AC2 | `TrendChartCarriesThemePaletteAndAnimationClass` (adapted) | `tests/Censio.Server.Tests/TrendChartTests.cs` |
| AC2 | `GoodTrendShowsHeadingLinksAndChartHeadings` and the language-switch test that reads `_germanLegend` (both adapted) | `tests/Censio.Server.Tests/GoodTrendTests.cs` |
| AC3 | `TrendChartWithoutDrawingShowsNoLegend` (rows: failed read, no values); cannot fail yet, deferred to step 6 | `tests/Censio.Server.Tests/TrendChartTests.cs` |
| AC4 | manual: the orchestrator, on a local Release build of the branch head, with `measure.js` (*Approach*); exit code 0, 24 `PASS` lines, and new drawings above 0 in the `reload` and `range` cases and in at least one `live ticks` case per page | — |

## Approach

1. `TrendChart.razor`: order the states as failed read, no values, otherwise the area. The area holds the
   `censio-chart` element when `_drawn` is set, else the `Loading…` paragraph; then the legend, written **once** after that
   choice so both states share it; then the cap line, as today only for a drawn chart.
2. The legend is `<div class="censio-chart-legend">` with one `<span class="censio-legend-item">` per line, holding an
   empty `<span class="censio-legend-marker" style="background-color: …">` and the name as text. Names come from
   `LineNames`, colours from `_palette` (`UpdateOptions` runs on every parameter change, so it is set while loading).
3. `TrendChart.razor.cs`: `ShowLegend = false`.
4. `censio.css`, under `.censio-frame`, keeping today's look and 62 pixels for one row:
   - `.censio-chart-legend`: flex, wrapping, centred, `gap: 12px 18px`, `padding: 26px 0 16px`, `font-size: 0.875rem`
   - `.censio-legend-item`: flex, items centred, `gap: 4px`
   - `.censio-legend-marker`: 12 by 12 pixels, `border-radius: 50%`

Layout: the legend stays centred under the drawing as today; new is only that it is visible during `Loading…`.

Running AC4: start the built server with `CENSIO__INGEST__REQUIRETOKEN=false` on a local port and run
`node specs/issue-351/measure.js http://127.0.0.1:<port> <sender command>`. The sender is a scratch console program that
prints `ReplaySender.ProfileId` and runs `PipeReplayRunner` over the fixture at speed `10`; the Lead's is built in the
session scratchpad (path in the hand-back). It is never committed.

Early draft PR: no

## Options considered

The four options and why three lost are in record 0145 (fixed larger height, invisible copy of MudBlazor's legend, own
legend, chart element kept across reads). Also weighed: keeping the area's height for a chart without values, so that
nothing moves there either. It lost because it leaves an empty block of 362 pixels above the goods table for good.

## Affected projects and types

| Project | Type / file | Change |
| ------- | ----------- | ------ |
| Censio.Server | `Components/TrendChart.razor` | state order, own legend |
| Censio.Server | `Components/TrendChart.razor.cs` | MudBlazor's legend off |
| Censio.Server | `wwwroot/css/censio.css` | three legend rules |

## Signatures (for the Dev's skeleton)

none

## Test files

`tests/Censio.Server.Tests/TrendChartTests.cs` and `tests/Censio.Server.Tests/GoodTrendTests.cs`.

Existing call sites, adapted by the Tester in step 5: `.mud-chart-legend-marker` in
`TrendChartCarriesThemePaletteAndAnimationClass`; the two `.mud-chart-legend-item` queries in `GoodTrendTests`, which go
through the drawing's parent element and must start at the first `.censio-chart-legend` instead.

Files of the change no unit test can cover: none (`censio.css` is no measured code; AC4 checks its effect).

## Areas

- `docs/areas/web-charts.md (+70 words)`: *States of a chart*, *Tooltip, axes and times*, *Related decisions*.
- `docs/areas/web-ui.md (+10 words)`: the sentence on the charts' own style rules.

## Documentation updates

Owner: the Dev.

- `docs/areas/web-charts.md`
  - *States of a chart*: the bullet "The `Loading…` text of a chart keeps the chart's 300 pixels of height …" becomes: the
    text keeps the 300 pixels and the legend stands under it as under the drawn chart, so what follows does not move when
    the chart appears, is read again or its range changes; a chart that ends without values or with a failed read gives
    the space back.
  - *Tooltip, axes and times*: "the legend sits under the chart" adds that it is the page's own, not MudBlazor's.
    *Markup* stays true (the names still pass through the render tree); *Colours* stays true.
  - *Related decisions*: a line for record 0145.
- `docs/areas/web-ui.md`, *Resources*: "the rule of our own for them is the reveal" becomes the reveal, the loading height
  and the legend.
- `README.md`, `docs/USER_GUIDE.md`, `docs/ARCHITECTURE.md`: no change; none describes the legend or the loading state.

## Architecture check

No guarantee is touched: no new script, package, request or stored data.

## Security considerations

- [x] Byte or length limits on parsed input: no limits.
- [x] Exceptions that reach a user-visible message: none.

The legend's names are the fixed texts of `LineNames` (`UiTexts`), written as text through the render tree, and its inline
style takes only a colour of `TrendPalette`; no name, value or other text from the game reaches either.

## Decision records

- `docs/decisions/0145-chart-legend-drawn-by-the-page-in-every-loading-state.md` (Proposed)

## Out of scope / follow-ups

- Below about 440 pixels the as-of line (`DataStatus`) wraps once the browser's offset is known, which moves the whole page,
  chart included, by one or two lines of 20 pixels. It is not the chart, and phone widths wait for #53 (record 0032).
- The cap line (`Showing the newest 2,880 of …`) and the text of a chart without values are known only after the read and
  still move what follows once.
- For a profile the server does not hold, the interactive page shows `Loading…` instead of the whole prerendered content
  until the database read answers (`docs/areas/web-pages.md`, record 0074), so the content disappears and comes back. This
  is the documented page behaviour, not the chart's; read from the code, not measured.

## Challenge notes

Plan challenge for issue #351, `/home/user/Censio/specs/issue-351/plan.md` at e7da0f6.

The plan holds up. The root cause and the approach are confirmed, and there are four minor objections.

**What I checked**

I used my own Playwright script, `/tmp/claude-0/s/184730486353/scratchpad/da/abs.js`. It logs page positions per frame, not only the chart-to-table distance. I ran it against the Lead's scratch build of the base and a scratch build of the prototype. Nothing was built or run in the repository.

- **Base, on reload:**
  - Chart to following content goes 300 -> 330 -> 362 px at 1280 and 700.
  - At 500 it ends at 426 px (island) and 394 px (good).
  - Every movement on reload is downward, also when the page is reloaded scrolled down. The issue's "loading is taller" cause is refuted, as the plan says.
- **Prototype, on reload:** the content below stays at the same page position at 1280, 700 and 500 on both pages. At 400 the chart-to-content distance is constant, and the whole page moves 20 px through the as-of line, as *Out of scope* says.
- **Controls:** their height does not change between the prerendered and the interactive page at any width.
- **Not re-measured:** live ticks, range choice and axis choice. For those I rely on the plan's figures.
- **Legend look:** text colour, font size and line height equal MudBlazor's. The one-row legend adds 62 px, as today.
- **Alternatives, need, tier:** no simpler option found. `standard` fits.

**Objections**

1. **minor: `measure.js` can pass a lasting shift (Orchestrator, before the AC4 run).**
   - Evidence: `report` empties the log with `window.log.splice(0)`, while `record` logs only entries that differ from the last one. If a range, axis or tick case moves the content once and it stays there, the log holds one entry, `distances.size` is 1 and the case prints `PASS`. AC4 says the distance "does not change", so this would be a false pass.
   - Instruction: keep the last entry as the start of the next case, for example `window.log.splice(0, window.log.length - 1)` after copying the whole log for the report. Then run the 24 cases.
   - Why minor: it is a one-line fix in a work-folder script, and the approach does not depend on it.

2. **minor: no named test covers the theme-switch half of AC2 (Tester).**
   - Evidence: AC2 says the legend's colours follow a theme switch. `TrendChartCarriesThemePaletteAndAnimationClass` only renders with a fixed theme. `GoodTrendThemeSwitchRedrawsWithoutRead` (`/home/user/Censio/tests/Censio.Server.Tests/GoodTrendTests.cs`, from line 661) switches the theme but asserts only `LineColours`, the drawn lines. A legend that kept the old palette after a switch would pass.
   - Instruction: in `GoodTrendThemeSwitchRedrawsWithoutRead`, also assert that the markers of each chart's `.censio-chart-legend` carry the dark palette in line order after the switch. Tag it for AC2.
   - Why minor: the planned code already takes the colours from `_palette`, which `UpdateOptions` renews on a theme change.

3. **minor: the new sentence for *States of a chart* promises too much (Dev, `/home/user/Censio/docs/areas/web-charts.md`).**
   - Evidence: the plan's text says what follows "does not move when the chart appears, is read again or its range changes" and names only no values and a failed read as exceptions. The plan's own *Out of scope* says the cap line also moves what follows, because it appears only with the drawn chart.
   - Instruction: name the cap line as a third exception in that sentence.
   - Why minor: it is wording only.

4. **minor: *Out of scope* misses one case where the content below the chart still jumps (Lead or orchestrator, plan text and working record).**
   - Evidence, from reading the code, not measured: for a profile the server does not hold, `PageReader.ReadAsync` reads the database. Meanwhile `DataPageBase.ReadOnceAsync` calls `Show(PageMode.Loading, null)` when the interactive page starts. `IslandDetail.razor` then renders neither the chart nor the goods table, so the prerendered content disappears and comes back. `measure.js` cannot show this: it samples only while both elements exist, and it replays into a held profile.
   - Instruction: add it as a third follow-up bullet. Do not widen this fix. It is the documented behaviour of `/home/user/Censio/docs/areas/web-pages.md` (table row "a read of a profile that is not held", line 184, and record 0074), and the whole page is replaced, which does not match the reported "slightly".
   - Why minor: the reported movement is fixed without it.
