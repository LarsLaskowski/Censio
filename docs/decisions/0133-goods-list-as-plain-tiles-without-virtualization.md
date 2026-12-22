# 0133: The goods list is a grid of plain tiles without virtualization

- **Status:** Accepted
- **Date:** 2026-12-22
- **Area:** web-goods
- **Source:** Issue #317
- **Supersedes:** —

## Context

The goods page listed up to 500 goods as a bare bullet list in one column. Issue #317 asks for tiles that are easier to
scan, without making typing slower, and for a decision on virtualization. The recorded measurements
([`web-goods.md`](../areas/web-goods.md), *Measured cost*) cover building the view and searching, not rendering; the cap
of 500 goods bounds what is rendered ([record 0123](0123-goods-search-page-keeps-the-latest-ticks-goods-and-matches-both-shown-names.md)).

## Options considered

1. **A list styled as a CSS grid, each good a plain link with its icon and name** (chosen) — about as much markup per good
   as before and no component per good; the browser's page search, the tab order and screen readers reach every tile.
2. **`MudVirtualize`** — renders only the tiles in view; but it needs rows of a fixed height, while long names wrap, and
   the tiles outside the view are missing from the page search, the tab order and screen readers, for a bounded list.
3. **`MudGrid` with `MudCard` or `MudPaper` and `MudLink`** — ready-made looks; but three or more components for each of 500
   goods, and columns that follow the window's width, not the width beside the open navigation.
4. **Columns of a multi-column layout** — fills the width too; but the order then runs down each column, over the page's end.

## Decision

Option 1: all listed goods, at most 500, are rendered as plain tiles in a grid that chooses its columns by the available
width. The layout is stated in [`web-goods.md`](../areas/web-goods.md), *Layout*.

## Consequences

- A tile gains no figures or controls without another look at the cost of 500 of them.
- Raising the cap of 500 reopens the question of virtualization.
- A hovered tile changes its border and underlines the name, not its fill, so the palette needs no new contrast pair.
