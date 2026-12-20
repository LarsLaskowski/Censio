# 0128: The goods result tables share fixed column widths

- **Status:** Proposed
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

1. **One shared class on every result table, a fixed table layout and the same `<colgroup>` of six column classes with
   percentage widths** (chosen) — keeps one table per region with its heading as today, so the region links, the row
   order and the tests that read them stay; the widths are set once in `censio.css`. A headless Chrome probe with
   MudBlazor 9.16.0's style sheet showed every header cell at the same left and right edge in three tables of different
   content.
2. **One single table with one `<tbody>` per region**, the region heading as a full-width row and the total in a final
   body — aligns by construction, but moves the region headings (`h3` links) into table rows, changes the document outline
   and the hover rows, and rewrites the markup the existing tests read.
3. **Fixed pixel widths per column** — aligned too, but too wide for a narrow window and too narrow for a wide one.

## Decision

Every table of a goods result carries the class `censio-result-table`, a fixed table layout and the same `<colgroup>`
with the column classes `censio-col-island`, `censio-col-number` (four times) and `censio-col-link`, whose percentage
widths are defined once in `wwwroot/css/censio.css`; a cell's content wraps inside its column. The widths are stated in
[`web-goods.md`](../areas/web-goods.md), *Layout*.

## Consequences

- Column positions no longer depend on content: a long island name wraps instead of widening its column, and in a very
  narrow window a figure or a header can break inside its cell rather than overlap the next one.
- The widths are a guess at the content (island names up to about 30 % of the table, `Diagramme` and `12.345,67` within
  14 %); changing them is an edit of `censio.css` alone.
- The other data pages keep their automatic layout; the regions page has an issue of its own.
