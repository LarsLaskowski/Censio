# Spec: Game time as the default time axis of the charts

Source: Issue #352
Status: Draft

## Problem

A player who has never touched the time-axis switch sees the charts on `Real time`. After a few days with pauses in
playing, most of the chart is empty: short fragments and single dots between wide gaps. The same data on `Game time` is
a readable line, but the player has to find the switch first.

## Scenarios

- S1: Given a browser without a stored time axis, when the player opens a good's page or an island's page, then
  `Game time` (`Spielzeit`) is selected and every chart of the page is drawn on the game-time axis.
- S2: Given a browser that stored `Real time` or `Game time`, when the player opens a chart page, then the stored axis
  is selected, as today.
- S3: Given a browser without a stored time axis, when the player chooses only another range, then the charts stay on
  `Game time`, also on the next page and after a reload.

## Errors and edge cases

- E1: The stored axis is unknown (`GAME`, `x`, markup): it counts as no stored choice, so the page opens on
  `Game time`. A known stored range beside it still applies, and an unknown range beside a known axis leaves the axis.
- E2: The browser keeps no cookies: every page opens on `Game time`; the switch still changes the open page.
- E3: A browser that has only ever changed the range holds a stored `real`, because each choice stores range and axis
  together. It cannot be told from a deliberate choice, so it stays on `Real time` until the player switches.
- E4: The player loaded an older savegame, so the game time went back. Each measure stays one line in game-time order:
  where both runs cover the same game time, their points alternate and the line zigzags if the values differ; the newest
  points lie inside the line, not at its right end, until the game time passes the earlier run. `Real time` shows the
  runs one after the other. Unchanged by this feature, and the user guide says it.

## Non-functional requirements

- N1: Compatibility: cookie names, values and lifetime stay; no stored cookie is rewritten or removed by an update.

## Acceptance criteria

- AC1: Without a stored time axis, or with an unknown one, a page request gives the time axis `Game time`, whatever the
  stored range is; the range is still read on its own, `Last 24 hours` by default (S1, E1, E2).
- AC2: A stored `real` gives `Real time` and a stored `game` gives `Game time`, whatever the stored range is
  (S2, E1, E3, N1).
- AC3: With the default choice, the good's page and the island's page show `Game time` selected in the time-axis switch
  and draw their charts on the game-time axis (S1).
- AC4: Choosing only a range from the default choice keeps `Game time` and stores `game` as the time axis (S3).
- AC5: The user guide says, in English and in German, that `Game time` is the default, that the time of a point is in
  its tooltip, that the period counts real time on both axes, and that after loading an older savegame the points of
  both runs mix on `Game time` while `Real time` keeps them apart (E4).

## Out of scope

- Time labels on the game-time axis (*Open questions*).
- Separating or hiding the overwritten run after an older savegame was loaded: a follow-up issue.
- Any change to the ranges, the order of the two buttons, the sparklines of the tables (always real time) or how
  either axis draws its points.
- New screenshots: both images show `Real time` selected, which stays a valid view; record 0121 leaves renewing a
  misleading image to a release-preparation pull request.

## Open questions

- Is an axis without time labels good enough as the default? Answered: yes (Lead). The default view is for the course
  of the economy; the range line names the period, the tooltip gives real and game time of every point, and `Real time`
  with labels is one remembered click away. Labels would reopen
  [record 0090](../../docs/decisions/0090-game-time-axis-places-points-without-time-labels.md), which found none that
  are not misleading or a larger rework.
- How do overlapping runs look? Answered: from the code (`TrendSeriesBuilder.Build` sorts all points by game time into
  one series per measure): as in E4, one zigzagging line and not two lines. Accepted for the default (Lead): it affects
  only the overlapping stretch, while real-time gaps affect everyone who pauses. That the game time goes back on such a
  load is the issue's statement; no recording in [`protocol.md`](../../docs/protocol.md) shows it.
- Does the range count real time on both axes? Answered: yes, the period of receive time up to the latest tick
  ([`web-charts.md`](../../docs/areas/web-charts.md), *Range*); it stays.
- Which documents name `Real time` as the default? Answered: only `web-charts.md` (*The controls*, twice). The user
  guide names no default axis, and no decision record does: 0022 and 0090 describe the switch and the axis, 0089 names
  only the default range.

## Area documents

- `docs/areas/web-charts.md`: *The controls* names `Game time` as the default, also for an unknown stored value;
  *Game-time axis* says how the points of two runs mix after an older savegame was loaded.
- `docs/areas/web-ui.md`: *Stored choices* says that a range choice stores the axis shown with it.
