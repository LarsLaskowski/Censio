# 0128: The goods result tables share fixed column widths

- **Status:** Accepted
- **Date:** 2026-12-20
- **Area:** web-goods
- **Source:** Issue #313
- **Supersedes:** —

## Context

The result of the goods search ([`web-goods.md`](../areas/web-goods.md), *Result*) shows one `MudSimpleTable` per region
and one for the total, all with the same six columns. MudBlazor gives each table the full width
(`.mud-simple-table table { width: 100% }`) and the browser's automatic table layout sizes each table's columns by its own
content, so the figures do not stand above each other from table to table (the reporter measured the `Produktion` column
ending at about 540, 423 and 467 pixels in three tables of one result). The issue makes aligned columns a requirement,
independent of cell content. The page's own styles live in `wwwroot/css/censio.css` under `.censio-frame`, and no style or
font is fetched from elsewhere ([`web-ui.md`](../areas/web-ui.md), *Resources*).

## Options considered

1. **One shared class on every result table, a fixed table layout, the same `<colgroup>` of six column classes, fixed
   widths for the figure and link columns with the island column taking the rest, and one shared minimum width with
   sideways scrolling below it** (chosen) — keeps one table per region with its heading as today, so the region links,
   the row order and the tests that read them stay; the widths are set once in `censio.css`. A headless Chrome probe in
   a reproduction of the frame (open 240 px drawer, container gutters, MudBlazor 9.16.0's style sheet and the theme's
   14 px text) put every header cell at the same edges in three tables of different content at 1280 and 1000 px windows,
   with no figure, header or link on two lines.
2. **Percentage widths for every column** (the plan's first draft: island 30 %, the others 14 %) — aligned, but in the
   real frame a 1000 px window leaves a 712 px table, and 14 % wrapped `Consumption`, `12.345,67` and `Diagramme`.
3. **One single table with one `<tbody>` per region**, the region heading as a full-width row and the total in a final
   body — aligns by construction, also while scrolling, but moves the region headings (`h3` links) into table rows,
   changes the document outline and the hover rows, and rewrites the markup the existing tests read.

## Decision

Every table of a goods result carries the class `censio-result-table`, a fixed table layout and the same `<colgroup>`
with the column classes `censio-col-island`, `censio-col-number` (four times) and `censio-col-link`; the figure and link
columns have fixed widths and stay on one line, the island column takes the rest and wraps, and every table has the same
minimum width, below which its container scrolls sideways. The values are defined once in `wwwroot/css/censio.css` and
stated in [`web-goods.md`](../areas/web-goods.md), *Layout*.

## Consequences

- Column positions no longer depend on content: a long island name wraps instead of widening its column, and figures,
  headers and the link never break.
- The widths are sized to the widest texts measured at 14 px (`Consumption`, a ten-digit building count, `Diagramme`) with
  a narrower cell padding than MudBlazor's dense default; a longer header text or a larger theme font needs new widths,
  an edit of `censio.css` alone.
- Below the minimum width (a window narrower than about 1000 px with the drawer open) each table scrolls on its own, so
  the columns line up only while the tables are scrolled alike; closing the drawer widens the tables again.
- The other data pages keep their automatic layout; the regions page has an issue of its own.
