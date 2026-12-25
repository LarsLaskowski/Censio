# Spec: Overview chart of the island page below the goods table

Source: Issue #353
Status: Approved by Lead

## Problem

On an island's page the chart `Overview` / `Übersicht` stands between the as-of line and the goods table. A player opens
the page mostly for the table, but the heading, controls, 300-pixel chart and legend push it far down, while the chart's
lines hardly change on a well organised island.

## Scenarios

- S1: Given an island with goods and a profile with trade routes, when the player opens the island's page, then the goods
  table follows the as-of line, the section `Trade routes` / `Handelsrouten` follows the table, and the chart `Overview` /
  `Übersicht` is last, with its heading, controls, range line, drawing and legend together.
- S2: Given a profile without trade routes, when the player opens the island's page, then the chart follows the goods table.
- S3: Given the island list, when the player follows an island's number in the column `Trade routes`, then the island's
  page opens at its section `Trade routes`, and nothing of the chart stands above the section, so its loading, drawing
  or failing does not push the section down the page.

## Errors and edge cases

- E1: The table's notes (`Showing 500 of <n> goods.`, the reload text of the trends) stay directly under the table, above
  the section and the chart.
- E2: An island without values in the latest tick shows `No values for this island in the latest tick.` in the table's
  place; the section, where there is one, and then the chart follow it.
- E3: No route stops at the island: the section with `No trade route stops at this island.` stands above the chart.
- E4: The chart is loading, has no values in the period, or its read failed: its text shows in the chart's new place.
- E5: While the page itself shows `Loading…`, `No data yet. …`, `Not found.` or the reload text, there is no chart, as today.

## Non-functional requirements

- N1: The chart's heading keeps the same distance from what stands above it as the heading `Trade routes` does.
- N2: The goods table stands 16 pixels below the as-of line, as on the region overview.

## Acceptance criteria

- AC1: With goods and trade routes, the island's page shows, in this order, the as-of line, the goods table with its
  notes, the section `Trade routes` and the chart `Overview` with its controls under its heading; the chart's heading has
  the spacing of the section's heading, the goods table stands 16 pixels below the as-of line, and the chart headings of
  the good's page keep their present spacing (S1, E1, E3, N1, N2).
- AC2: Without trade routes the chart follows the goods table and its notes; without values for the island it follows
  the text that replaces the table and the section, where there is one; while the page shows a status text instead of
  its figures there is no chart (S2, E2, E5).
- AC3: With the address `<island address>#trade-routes` the page scrolls once to the section, and in every state of the
  chart (loading, drawn, no values, failed) no part of the chart stands above the section (S3, E4).

## Out of scope

- The chart's content, controls, stored choice, reads and their order, and live updates: unchanged.
- The good's page with its two charts and their spacing, still reached by the good's name in the goods table.
- Collapsing the chart, or a setting for its position.
- Holding the chart in place when a live update adds or removes rows above it.

## Open questions

- Where does the chart stand relative to the section `Trade routes`? Answered: after it, last on the page (Lead). The
  section belongs to the table (`Delivered by` and `Delivered to` name its routes), the chart is what the player needs
  least often, and the chart can then no longer push the target of the island list's link down. The options weighed are in
  record 0147.
- Does the shift of #351 remain? Answered: no longer while a chart loads (#369, record 0145); a chart that ends
  without values or with a failed read still gives its space back. Below the section it pushes nothing down; on
  a short page the browser may still adjust the scroll position when the chart gives its space back.

## Area documents

- `docs/areas/web-charts.md`: *Where the charts are* names the new place; *States of a chart* no longer gives the
  trade routes section as an example of what follows a chart.
- `docs/areas/web-pages.md`: *Island detail* places the chart last, after the table and the section.
- `docs/areas/web-trade-routes.md`: *Island list and island page* says that the chart follows the section.
- Not an area document, but also untrue afterwards: the picture `docs/images/web-island-goods.png` and its text in
  `docs/USER_GUIDE.md`, English and German. This change renews both: the picture is generated as record 0121 says and
  shows everything its text names.

## Challenge

1. S3 and two answers claimed that the section never moves: accepted. They now say only that the chart no longer
   pushes the section down.
2. AC1 would pass on a build that shifts the good's page: accepted. AC1 now fixes the spacing of that page's chart
   headings, with a test of its own in the plan.
3. The spec did not say whether the picture is renewed: accepted. It is renewed in this change, together with both
   texts, because either one alone would contradict the other.

## Amendments

| Criterion | Change | Reason | Step | Decided by |
| --------- | ------ | ------ | ---- | ---------- |
| AC1 | added: the goods table stands 16 pixels below the as-of line (N2) | the chart's legend gave the table its gap, which the move takes away | 2 | Lead |
