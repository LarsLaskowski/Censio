# 0147: The overview chart of the island page stands last, after the trade routes

- **Status:** Accepted
- **Date:** 2026-12-25
- **Area:** web-pages
- **Source:** Issue #353
- **Supersedes:** —

## Context

The chart `Overview` stood between the as-of line and the goods table of the island page and pushed the table, which users
mostly open the page for, far down. The section `Trade routes` follows the table, and the island list links to it
([`web-trade-routes.md`](../areas/web-trade-routes.md), *Links and highlight*).

## Options considered

1. **Last on the page, after the trade routes** (chosen) — table and routes, which name each other, stay together, and
   the chart cannot push the link's target down.
2. **Between the goods table and the trade routes** — nearer to the table, but it pushes the routes down as it did the
   table, and a chart that ends without values moves the section after the page scrolled to it.
3. **Keep the place and make the chart collapsible** — a further stored choice and control for what a move solves.

## Decision

Option 1. The page sets the chart apart itself, so the charts of the good's page keep their spacing. The layout is
stated in [`web-pages.md`](../areas/web-pages.md), *Island detail*.

## Consequences

- On an island with many goods or routes the chart is far down, and a live update that adds rows moves it.
- On a short page the browser may still adjust the scroll position when a chart ends without values and gives its space
  back.
