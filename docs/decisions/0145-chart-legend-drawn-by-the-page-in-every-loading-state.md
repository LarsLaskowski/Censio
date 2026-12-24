# 0145: The chart legend is the page's own, shown while the chart loads too

- **Status:** Proposed
- **Date:** 2026-12-24
- **Area:** web-charts
- **Source:** Issue #351
- **Supersedes:** 0086 — amends its legend only: the page draws it, not MudBlazor; the charts stay MudBlazor's
  time-series chart.

## Context

The `Loading…` text of a chart reserved the 300 pixels of the drawing, but not the legend below it. MudBlazor 9.17.0
draws its legend about 0.2 seconds after the chart: measured in Chromium at 1,280 pixels, the area is 300 pixels high
while loading, then 330, then 362, and higher where the legend wraps. What follows the chart moved down when a page was
loaded, and moved up and down again by 32 pixels at every stored tick, because a new read re-creates the chart element.

## Options considered

1. **A fixed larger height for the loading text and the chart** — one style rule; wrong as soon as the legend wraps,
   which depends on the window, the language and the font.
2. **An invisible copy of MudBlazor's legend that reserves its space** — keeps MudBlazor's legend; the copy must match
   its markup and margins and breaks silently with an update, and every name is in the page twice.
3. **A legend of our own under the drawing, the same element while loading and when drawn** — wraps the same in both
   states and does not wait for MudBlazor; a few lines of markup and style of our own.
4. **Keep the chart element across reads** — ends the movement at a tick, not the one at a page load, and drops the
   reveal at each new read.

## Decision

Option 3: MudBlazor's legend is switched off, and the chart component writes the line names with their colours under the
drawing, in the loading state too. The rules are in [`web-charts.md`](../areas/web-charts.md).

## Consequences

- The height of the chart area no longer depends on when MudBlazor draws its legend.
- The names pass through the render tree as before, so they are written as text.
- A chart that ends without a drawing (no values, a failed read) still gives its space back, so what follows moves up
  once; keeping an empty area for good was not wanted.
- A MudBlazor update no longer changes the legend; its look is ours to maintain.
