# Spec: Overview chart of the island page below the goods table

Source: Issue #353
Status: Draft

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
  page opens at its section `Trade routes`, and nothing of the chart stands above the section, so its loading, drawing or failing does not push the section down the page.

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

## Acceptance criteria

- AC1: With goods and trade routes, the island's page shows, in this order, the as-of line, the goods table with its
  notes, the section `Trade routes` and the chart `Overview` with its controls under its heading; the chart's heading has
  the spacing of the section's heading (S1, E1, E3, N1).
- AC2: Without trade routes the chart follows the goods table and its notes; without values for the island it follows
  the text that replaces the table and the section, where there is one; while the page shows a status text instead of
  its figures there is no chart (S2, E2, E5).
- AC3: With the address `<island address>#trade-routes` the page scrolls once to the section, and in every state of the
  chart (loading, drawn, no values, failed) no part of the chart stands above the section (S3, E4).

## Out of scope

- The chart's content, controls, stored choice, reads and their order, and live updates: unchanged.
- The good's page with its two charts, still reached by the good's name in the goods table.
- Collapsing or hiding the chart, a link to it, or a setting for its position.
- Holding the chart in place when a live update adds or removes rows above it.

## Open questions

- Where does the chart stand relative to the section `Trade routes`? Answered: after it, last on the page (Lead). The
  section belongs to the table (`Delivered by` and `Delivered to` name its routes), the chart is what the player needs
  least often, and the chart can then no longer push the target of the island list's link down. The other order,
  between table and section, would push the routes down as the table is pushed down today. The cost: on an island with
  many routes the chart is far down.
- Does the shift of #351 remain? Answered: no longer while a chart loads (#369, record 0145); a chart that ends
  without values or with a failed read still gives its space back. Below the section it pushes nothing down; on a short page the browser may still adjust the scroll position when the chart gives its space back.

## Area documents

- `docs/areas/web-charts.md`: *Where the charts are* names the new place; *States of a chart* no longer gives the
  trade routes section as an example of what follows a chart.
- `docs/areas/web-pages.md`: *Island detail* places the chart last, after the table and the section.
- `docs/areas/web-trade-routes.md`: *Island list and island page* says that the chart follows the section.
- Not an area document, but also untrue afterwards: the picture `docs/images/web-island-goods.png` and its text in
  `docs/USER_GUIDE.md`, English and German (record 0121).

## Challenge notes

Mode: spec, issue #353. The order (table, `Trade routes`, `Overview` last), the scope and E1-E5 hold against the code. In particular, E5 "as today" is right: `StatusText` is null exactly in `PageMode.Ready` (`DataPageBase.cs:116-123`), so no status text shows together with a chart today. No major objection.

**Minor objections**

1. **S3 and two "Answered" sentences claim too much; the section can still move.**
   - Evidence, chart below the section:
     - A chart that ends without values or with a failed read drops its 300 px and its legend (`TrendChart.razor:5-12`, record 0145 *Consequences*).
     - If the page is then too short below the section, the browser clamps the scroll position and the section slides down in the window.
     - I reproduced this in headless Chrome with a synthetic page: a 713 px viewport, 300 px of routes, and a chart area shrinking from 360 to 24 px. The section heading went from 80 px to 279 px from the top. This was not measured on the real page.
   - Evidence, content above the section: the line `The trends cannot be read right now. …` is added under the table, above the section, when the trends read fails later (`IslandDetail.razor`, `_sparklines.IsFailedFor`). So "nothing that loads later can then move the target" is false independently of the chart.
   - Neither case is worse than today, and AC3's order check stays valid.
   - Instruction for the Lead:
     - In S3, replace "the chart's loading, drawing or failing does not move the section" with "nothing of the chart stands above the section, so its loading, drawing or failing does not push the section down the page".
     - In the first open question, replace "nothing that loads later can then move the target of the island list's link" with "the chart can then no longer push the target of the island list's link down".
     - In the second, replace "Below the section it moves nothing on this page" with "Below the section it pushes nothing down; on a short page the browser may still adjust the scroll position when the chart gives its space back".
     - Do not write an absolute "does not move" into `web-charts.md` or `web-trade-routes.md`.

2. **AC1 would pass on a build that changes the good's page (changes AC1).**
   - Evidence: the chart's heading is in the shared component (`TrendChart.razor:3`, no `mt-4`), which `GoodTrend.razor:23-24` uses twice. The section's heading has `mt-4` (`IslandDetail.razor:111`). The quickest way to meet N1 is to add `mt-4` in `TrendChart`, which shifts both charts of the good's page. *Out of scope* names that page but does not say its spacing stays.
   - Instruction: add to AC1 "the headings of the good's page keep their present spacing", and have a test assert that the good page's chart headings do not get the new spacing.

3. **The spec does not say whether the picture is renewed in this change.**
   - Evidence: *Area documents* calls `docs/images/web-island-goods.png` and its text untrue afterwards but names no action. The alt texts say "above the goods table" / "über der Warentabelle" (`docs/USER_GUIDE.md:349` and `:786`). Record 0121 leaves a misleading image to a release-preparation pull request. Changing only the alt text would make it contradict the image.
   - Instruction: state one outcome. Either regenerate the image as record 0121 describes and change both alt texts in the same pull request (`/usr/bin/google-chrome` is present in this session), or leave image and alt texts together for the release preparation. If regenerated, check that the crop still shows everything the alt text names, since the chart now stands at the end of the page.
