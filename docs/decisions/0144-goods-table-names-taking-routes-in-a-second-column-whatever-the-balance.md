# 0144: The goods table names the routes that take a good away in a second column, whatever the balance

- **Status:** Accepted
- **Date:** 2026-12-24
- **Area:** web-trade-routes
- **Source:** Issue #350
- **Supersedes:** 0137 — amends only that the island page names, beside a good, the routes that deliver it: it now also names those that take it away.

## Context

Record [0137](0137-island-pages-name-the-routes-that-deliver-a-good-in-deficit.md) shows a good's trade routes only where the
island lacks the good. A good produced for a route looks like an unused surplus. In the recorded data 69 pairs of island and
good are loaded by a route, of which 3 are in deficit and 10 at zero, so the balance does not tell whether a good is taken away.

## Options considered

1. **A second column, filled for every good a route loads at the island** (chosen) — each column answers one question, and a
   good that is brought and taken away shows both. Con: a wider table.
2. **One column for both directions** — narrower, but every line needs its direction, the limit of three routes would be
   shared by both, and `No route` for an uncovered deficit would stand beside routes that take the good away.
3. **The second column only for goods in surplus** — hides the route that takes a good the island itself lacks.
4. **A text for a good no route takes away, as `No route` does for a deficit** — most goods are consumed where they are
   made, so the column would be full of a remark that calls for no action.

## Decision

The goods table of the island page gets a second trade route column that names the routes loading the good at the island and the
other islands where they unload it, independent of the balance and empty without such a route. The rules are in
[web-trade-routes](../areas/web-trade-routes.md).

## Consequences

- The view keeps its bound: both columns together name at most as many routes and islands as the set has loaded and unloaded
  goods, because each stands for a different one of them. Stops and names stay shared.
- A tick may list a good more than once, and each entry is a row. Each column shows a good's routes once, so the shown cells
  keep the bound too: the new column in the good's first row, `Delivered by` in its first row in deficit (issue #366), because
  the good's first row may have no deficit, and its routes would then show nowhere.
- The link says that a route is set up to load the good, never how much it takes; amounts are issue #349.
- Two columns that differ in when they are filled: an empty `Delivered by` means no deficit, an empty `Delivered to` no
  route; in a further row of the same good, either may only mean that an earlier row names the routes.
