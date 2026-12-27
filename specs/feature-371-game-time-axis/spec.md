# Spec: Keep the game-time axis readable after loading an older savegame

Source: Issue #371
Status: Draft

## Problem

A player who loads an older savegame opens a chart on `Game time`, the default axis since #352, and cannot follow the
playthrough they are in. All points of the range are sorted by game time into one line, whichever run they belong to:

- where both runs cover the same game time, their points alternate and the line zigzags;
- where they do not, the new run stands at the left edge, the earlier one at the right, and most of the chart is empty;
- on `Last 7 days` and `All`, an hour with ticks of both runs can draw a line across that empty stretch.

The newest values, which the player opens the chart for, are then not at the right end. The way out today is `Real time`,
where every pause of the game is a gap. The present rules are in
[`web-charts.md`](../../docs/areas/web-charts.md), *Game-time axis*.

In this spec a *jump back* is a drawn point whose game time is lower than that of the drawn point received before it, and a
*section* is the points between two jumps back. A tick without any entry is not drawn on this axis, as today, and so
never makes a jump.

## Scenarios

- S1: Given ticks of a run at game times 10:00 to 12:00 and then, after loading an older savegame, ticks from 11:00 to
  11:30, when the player opens `Last 24 hours` on `Game time`, then the chart shows two sections in the order they were
  received: the earlier run, a short gap, and the current run at the right end. No line joins them and none zigzags.
- S2: Given an older savegame from long before the oldest point of the range (a run at 500:00, then one at 20:00), when
  the player opens the chart, then the sections stand next to each other with the same short gap, not 480 hours apart.
- S3: Given the player returns to the newer savegame afterwards (500:00, then 20:00, then 502:00), when they open the
  chart, then the three stretches stand in that order, and the jump forward is a short gap too.
- S4: Given `Last 7 days` or `All` and an hour with ticks of both runs, when the player opens the chart, then the hour is
  one mean, as today, in its place between the hours before and after it, and the line to it is at most 3 hours of axis
  long, however far apart the runs are.
- S5: Given a range in which the game time never goes back and never jumps ahead by more than 15 minutes between two
  points, when the player opens the chart, then it looks as it does today, pauses of the game included.
- S6: Given an open chart on `Game time`, when the first tick with values after the load arrives, then it appears at the
  right end without a reload, as every newer tick does.
- S7: Given any of these charts, when the player hovers a point, then the tooltip shows the real time, the values and the
  true game time of that point, also where two sections cover the same game time.

## Errors and edge cases

- E1: Several jumps back in one range: each starts a new section; the sections stay in the order received.
- E2: A short jump back (a savegame a few minutes old is reloaded): a new section too, so the line has a short gap there.
- E3: Two consecutive drawn points with the same game time: no jump; both lie at the same place, as today.
- E4: More than 15 minutes of game time without a point inside a run (the Companion was off while the game ran): the line
  breaks, as today, but the gap has the short fixed width. The tooltips on both sides tell how much is missing.
- E5: A jump back inside one hour that the hourly means do not reveal (the next hour's largest game time is higher again):
  the hours stay joined; nothing marks the jump.
- E6: Game times at the ends of the accepted range, alternating: the chart is drawn without an exception and without an
  empty stretch wider than the gap.
- E7: A tick that arrives late for an hour already folded can stand beside that hour's mean with a lower game time: it may
  be drawn as a section of its own until the next retention run folds it.
- E8: A folded hour in which the game was started: its smallest game time is that of the tick without entries the game
  sends after a load, often close to 0. The hour is joined to the point before it, as today, and lies at its true
  distance up to the 3 hours of AC5.

## Non-functional requirements

- N1: The gap is 15 minutes of game time wide on the axis, everywhere and in every range, whatever the real distance.
- N2: The history is not changed: no database migration, no contract change, no Companion update. The rule applies to data
  already stored, folded hours included.
- N3: A chart reads no more than today, and a switch of the axis still reads nothing.
- N4: No new setting, no new control and no new text in the charts.

## Acceptance criteria

- AC1: On `Game time` the points are drawn in the order they were received, so the point received last is at the right
  end, also after one or several jumps back and after a new tick arrives on an open chart (S1, S6, E1).
- AC2: At a jump back every line of the chart is interrupted, and the first point after it lies 15 minutes of axis after
  the point before it, however far and however little the game time went back (S1, S2, E1, E2, N1).
- AC3: Where the game time rises by more than 15 minutes between two points (from the earlier point's largest to the later
  one's smallest), every line is interrupted and the later point lies 15 minutes of axis after the earlier one (S3, E4,
  N1).
- AC4: Between two joined points the distance on the axis is the difference of their game times; an equal game time gives
  the same place, exactly 15 minutes do not interrupt, and a pause of the game leaves no gap (S5, E3). AC5 is the only exception.
- AC5: An hourly mean joined to the point before it lies at the difference of their largest game times after that point,
  but at most 3 hours of axis after it. So after an hour ending at 20:00, an hour from 20:02 to 28:20 lies 3 hours further
  on, and an hour whose smallest game time is 19 seconds and whose largest is 20:20 lies 20 minutes further on (S4, E8).
- AC6: On `Last 7 days` and `All`, an hour that holds the end of one run and the start of an older one is one mean, joined
  to the earlier run's hours. The following hour starts a new section when its largest game time is lower than the mixed
  hour's; otherwise it follows AC3 to AC5 (S4, E5).
- AC7: The tooltip of each point shows that point's own real time, values and game time, also when a point of another
  section has the same game time. Of points at the same place (E3) it names the first, as today (S7, E3).
- AC8: Game times at both ends of the accepted range, alternating over a full chart of 2,880 points, give a chart without
  an exception (E6).
- AC9: The user guide, English and German, says that after loading an older savegame `Game time` shows the runs one after
  the other with a short gap and the current one at the right end, and that the gap's width does not tell how much game
  time is missing (S1, E4).

## Out of scope

- Hiding the earlier run, or naming or colouring the sections.
- Time labels on the game-time axis ([record 0090](../../docs/decisions/0090-game-time-axis-places-points-without-time-labels.md)).
- Splitting an hour with ticks of both runs into two means: a folded hour keeps only sums, so the chart would change once
  the hour is folded. `Real time` shows the same mean.
- Ticks of two playthroughs received at the same time, as a merge of two profiles can leave them: they alternate, each
  change is a jump, and the chart is not readable on this axis.
- Telling savegames apart: the game sends no savegame key ([`protocol.md`](../../docs/protocol.md)).
- `Real time`, the sparklines and the trend arrows, which do not use the game time.
- E7 (no criterion: a passing state of one tick), N2, N3 and N4 (nothing is added; the review checks the diff).

## Open questions

- Which of the issue's three ways? Answered: (Lead) sections in the order received, with the empty stretches closed. Hiding
  the earlier run loses data the range promises, and leaves a nearly empty chart right after the load. Closing the
  stretch alone leaves the zigzag.
- Why does the short gap also replace long gaps inside a run (E4)? Answered: (Lead) returning to the newer savegame (S3)
  is a jump forward, which looks the same in the data as a long outage. One rule for both needs no guess about the game's
  speed. The price is that the width of an outage can no longer be read from the axis, which has no labels anyway.
- Does the game time really go back after loading an older savegame? Answered: unverified. No
  recording shows it; in the one with two loads the game time continued after the second. The feature does not depend on
  it: it reacts to game times that go back, whatever the cause, and without such points S5 holds. Tests use made-up ticks.
  A recording of such a load would confirm the case and belongs in `protocol.md` when one exists.
- Why 3 hours in AC5? Answered: (Lead) a joined hour starts at most 15 minutes after the point before it, and at the
  fastest rate in the recordings, about 2.4 times real time, one real hour holds about 2.4 hours of game time. The true
  distance is then at most about 2.65 hours, so the limit leaves ordinary play alone. That the game never runs faster is
  unverified; if it does, such an hour is only drawn a little closer.

## Area documents

- [`docs/areas/web-charts.md`](../../docs/areas/web-charts.md), *Game-time axis*: order received, sections, the fixed gap,
  the hour with ticks of two runs; replaces the paragraph *After an older savegame* and the sentences on game-time order
  and placement. The document has 4,942 of its 5,000 words: if the new text does not fit, the section moves to a new
  document `web-game-time-axis.md`.

## Challenge

- Major 1, the 10-hour limit of AC5 lets a line of more than 8 hours through: accepted. AC5 now limits the distance to 3
  hours, not the spread of the hour; S4, AC4 and the open question follow, and AC5 names the forward jump as an example.
- Minor 1, a folded hour with a game start was misplaced: accepted. The new limit never places a point farther away than
  its true distance and ignores the smallest game time; E8 and the second example of AC5 cover it.
- Minor 2, AC6 contradicts E5: accepted. AC6 has the condition, and E5 is its other case.
- Minor 3, AC7 cannot hold for points at the same place: accepted. AC7 keeps today's rule that the tooltip names the first.
- Minor 4, name the records: accepted. Record 0090 is released (since v0.4.0): a new record names it under *Supersedes*
  and amends its placement by game time and the width of an outage's gap; its decision against time labels stands. Record
  0146 is in no release: it is edited in place (title and index row, option 4, the consequence on the follow-up issue).
