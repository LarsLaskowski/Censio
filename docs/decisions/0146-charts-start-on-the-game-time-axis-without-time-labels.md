# 0146: The charts start on the game-time axis, without time labels

- **Status:** Accepted
- **Date:** 2026-12-25
- **Area:** web-charts
- **Source:** Issue #352
- **Supersedes:** —

## Context

The charts offer a real-time and a game-time axis ([0022](0022-chart-time-axis-real-or-game-time.md)) and started on
real time. After a few days with pauses in playing that chart is mostly empty, while the game-time axis shows one
readable line. The game-time axis has no time labels
([0090](0090-game-time-axis-places-points-without-time-labels.md)). When this was decided, it ordered all points by game
time, so after an older savegame was loaded the two runs mixed or stood apart; record
[0150](0150-game-time-axis-draws-points-in-received-order-with-a-fixed-gap.md) changed that. The choice is kept per
browser, and a choice of the range stores the axis with it
([0089](0089-chart-ranges-wide-ones-as-hourly-means-read-at-request.md)).

## Options considered

1. **Keep real time as the default** — labels, and the runs one after the other; every pause opens a gap, for every
   player who takes a break.
2. **Game time as the default once it has time labels** — reopens 0090, whose labels were misleading or a larger rework.
3. **Game time as the default once the runs of an older savegame are kept apart** — readable in that case too, but
   holds back the gain for everyone else until then.
4. **Game time as the default at once** (chosen) — ends the empty charts now; the runs of an older savegame are kept
   apart by a change of its own (0150).

For browsers that hold a stored `real`: **reset it once** — would also reach players who only ever changed the range, but
overrides a deliberate choice, which cannot be told from it; **keep it** (chosen).

## Decision

Option 4. A browser without a stored time axis, or with an unknown value, starts on `Game time`; a stored axis stays as it
is. The rules are in [`web-charts.md`](../areas/web-charts.md).

## Consequences

- A new player reads a time from the tooltip only, until they switch to `Real time`.
- A player who only ever changed the range before this change stays on `Real time`.
- The default holds after loading an older savegame too, because the axis keeps the runs apart (0150).
