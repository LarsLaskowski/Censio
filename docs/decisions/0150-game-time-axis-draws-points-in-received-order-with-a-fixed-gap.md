# 0150: The game-time axis draws the points in the order received, with a fixed gap at every jump

- **Status:** Proposed
- **Date:** 2026-12-27
- **Area:** web-charts
- **Source:** Issue #371
- **Supersedes:** 0090 (amends it only: a point no longer sits at its absolute game time, and the width of a gap no longer
  tells the length of an outage; its decision against time labels stands)

## Context

[0090](0090-game-time-axis-places-points-without-time-labels.md) sorts the points of a range by game time. After an older
savegame is loaded the game time goes back, so two runs zigzag through each other or stand apart with a wide empty
stretch, and the newest points are not at the right end. The axis is the default
([0146](0146-charts-start-on-the-game-time-axis-without-time-labels.md)). The game sends no savegame key, and a folded hour
keeps only the smallest and largest game time of its ticks. No recording shows the game time going back; the rule reacts
to the numbers, whatever their cause.

## Options considered

1. **Hide the points of the earlier run** — one clean line; drops data the range promises, and right after the load the
   chart is nearly empty.
2. **Keep the order by game time, close the empty stretch only** — runs over the same game time still zigzag.
3. **Received order, a gap only where the game time goes back, real distance elsewhere** — keeps the length of an outage;
   returning to the newer savegame is a jump forward, which looks the same as an outage and opens the stretch again.
4. **Received order, the same fixed gap at a jump back and at every jump forward of more than 15 minutes** (chosen) — one
   rule without a guess about the game's speed; the length of an outage shows in the tooltips only.

For an hour with ticks of two runs: **split it into two means** — a folded hour cannot be split, so the chart would
change with the fold; **a limit on the hour's spread of game times** — lets a line of hours through and moves an hour that
holds the tick after a game start; **a limit of 3 hours on the distance of a joined point** (chosen) — at the fastest rate
recorded, about 2.4 times real time, a joined hour lies at most about 2.65 hours after the point before it.

## Decision

Option 4 with the 3-hour limit. On `Game time` the points stand in the order received; a line breaks and the axis moves on
by 15 minutes where the game time goes back or rises by more than 15 minutes, and otherwise by the difference of the game
times, at most 3 hours. The rules are in [`web-charts.md`](../areas/web-charts.md), *Game-time axis*.

## Consequences

- The newest point is always at the right end.
- Reloading a savegame a few minutes old leaves a short gap in the line.
- Should the game run faster than about 2.7 times real time, an hour of play may be drawn closer than it is; nothing else
  depends on the speed.
- Ticks of two playthroughs received at the same time, as a merge can leave them, change places at every tick and are not
  readable on this axis; `Real time` remains for them.
