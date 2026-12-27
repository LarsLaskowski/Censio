# Plan: Keep the game-time axis readable after loading an older savegame

Source: Issue #371, [spec.md](spec.md)
Tier: standard — the drawing of one chart axis changes; no security control, dependency, build or stored data is touched
Security areas touched: Logging and showing external data (`TrendChart`, `TrendSeriesBuilder`): game times from the Companion decide places on the axis; no new text, markup or log line

## Problem / root cause

See *Problem* in [spec.md](spec.md). `TrendSeriesBuilder.Build` sorts the points of the game-time axis by game time and
places each at its absolute game time.

## Verified facts

| # | Claim | Evidence | Status |
| - | ----- | -------- | ------ |
| 1 | Points are sorted by game time and drawn as one line | `TrendSeriesBuilder.Build`, `OrderBy(point => point.GameTime)`, then `BuildGameLine` | confirmed |
| 2 | An hourly mean sits at its largest game time; the break is measured to the next point's smallest | `BuildGameLine`, `BreaksBeforeInGameTime` | confirmed |
| 3 | `TrendView.Points` is in time order, an hourly point before the ticks of its hour, at most 2,880 points | `docs/areas/history.md` (*Times first*, *Parts*); `TrendWindow.Extend` keeps the order and the cap | confirmed |
| 4 | The tooltip finds its point by the drawn place, computed apart from the series; the first point at a place wins | `TrendChart.DrawnTime`, `CreateDrawn` (`TryAdd`), `TooltipLines` | confirmed |
| 5 | The start of the axis is not visible: no labels, and the rounding of labels does not move the axis ends | `TimeLabelFormat` gives `''`; MudBlazor 9.17.0 XML documentation of `TimeLabelSpacingRoundingPadSeries` (default: axis start and end unaltered) | confirmed |
| 6 | `BreaksBeforeInGameTime` and `GameAxisTime` have no callers outside `TrendSeriesBuilder`, `TrendChart` and `TrendSeriesBuilderTests`; the sparklines use `BreaksBefore` | search over `src` and `tests` | confirmed |
| 7 | The smallest game time of a folded hour can be that of the tick without entries | `docs/areas/history.md`, *Game times of an hour* | confirmed |
| 8 | The files to edit carry no analyzer diagnostic today | *Analyzer gate* on a scratch copy with one comment word changed in each of the five C# files: 0 diagnostics, PASS | confirmed |
| 9 | Record 0090 is released (v0.4.0 and later), 0146 is in no tag | `git ls-remote --tags origin`, `git ls-tree` per tag | confirmed |
| 10 | The game time goes back when an older savegame is loaded | to verify: a recording of such a load, by the Product Manager when one is made; nothing in this change waits for it | unverified |

## Tests per criterion

| AC | Test(s) | Test file |
| -- | ------- | --------- |
| AC1 | `TrendSeriesBuilderGameAxisKeepsReceivedOrder`, `TrendChartGameAxisNewTickAfterJumpBackIsRightmost` | `TrendSeriesBuilderTests.cs`, `TrendChartTests.cs` |
| AC2 | `TrendSeriesBuilderGameAxisJumpBackLeavesFixedGap` | `TrendSeriesBuilderTests.cs` |
| AC3 | `TrendSeriesBuilderGameAxisJumpForwardLeavesFixedGap` | `TrendSeriesBuilderTests.cs` |
| AC4 | `TrendSeriesBuilderGameAxisJoinedPointsKeepGameTimeDistance` | `TrendSeriesBuilderTests.cs` |
| AC5 | `TrendSeriesBuilderGameAxisJoinedHourLiesAtMostThreeHoursAfter` | `TrendSeriesBuilderTests.cs` |
| AC6 | `TrendSeriesBuilderGameAxisHourOfTwoRunsEndsEarlierSection` | `TrendSeriesBuilderTests.cs` |
| AC7 | `TrendChartGameAxisTooltipNamesPointOfItsSection` | `TrendChartTests.cs` |
| AC8 | `TrendChartGameAxisAlternatingExtremesIsDrawn` | `TrendChartTests.cs` |
| AC9 | `UserGuideDescribesTimeAxesInBothLanguages` (sentences changed) | `RepositoryDocumentTests.cs` |

Inputs that matter:

- AC1: 500:00, 20:00, 502:00 in received order (S3). The chart test renders a second read with one more tick after a jump
  back and hovers the last point of a line; the tooltip names the new tick.
- AC2: rows for a jump back of 480 hours, of one minute and of 1 ms, checked on all three lines. The 1 ms row is rejected
  only by the new comparison in `BreaksBeforeInGameTime`.
- AC3: 15 minutes and 1 ms between ticks, and an hour whose smallest game time lies 16 minutes after the point before it.
- AC4: a 2-minute step over an 18-minute real pause, exactly 15 minutes, and equal game times.
- AC5: previous point at 20:00; hours 20:02 to 28:20 (3 hours on), 19 s to 20:20 (20 minutes on), 20:02 to 23:00 (exactly
  3 hours on). The first row is held only by the 3-hour limit.
- AC6: an hour ending at 500:10 with smallest 20:00, then an hour ending at 20:50 (new section) and, as the other case
  (E5), one ending at 500:40 (joined, 30 minutes on).
- AC7: two sections that both hold game time 11:00 with different values and real times; each tooltip names its own. A
  second row with two consecutive points of one game time: the first is named.
- AC8: 2,880 ticks alternating between -62,135,596,800,000 and 253,402,300,799,999 ms, one row starting at each end.

## Approach

All in `Censio.Server`, over the points a chart already holds; the reads and stores stay as they are.

- **One placement.** `TrendSeriesBuilder.PlaceOnGameAxis` walks the points of the view in their order, skips those
  `IsOnGameAxis` refuses, and gives each its place and whether the line is interrupted before it. Series and tooltip both
  use it, so they cannot disagree.
- **Places.** The first point lies at `DateTime.UnixEpoch` (fact 5). Each further place is the earlier one plus `GapAfter`
  when interrupted, else plus the difference of the two `GameTime` values, at most 3 hours (a private constant beside
  `GapAfter`). The limit applies to every joined point; a joined tick lies at most 15 minutes on anyway. No step exceeds 3
  hours, so 2,880 points span at most 360 days and no place can overflow (E6).
- **Interruption.** `BreaksBeforeInGameTime` also returns `true` when the later point's `GameTime` is lower than the
  earlier one's. Equal game times do not interrupt. Its measure from largest to smallest stays.
- **Lines.** `BuildGameLine` takes the placed points. Before an interrupted point that follows a point with a value, it
  adds the no-value point halfway into the gap, so it shares no place with a real point. Points without a value stay
  breaks.
- **Tooltip.** `TrendChart.CreateDrawn` fills `PointsByTime` from `PlaceOnGameAxis` on `Game time` and from `LocalTime` on
  `Real time`; `TryAdd` stays, `DrawnTime` goes. The tooltip's text already comes from the point itself.
- `HoldsNoValue`, `TimeLabelFormat` and the sparklines stay unchanged. No new user-visible output.

Early draft PR: no

## Options considered

1. Hide the earlier run: loses data and leaves a nearly empty chart right after the load.
2. Close the empty stretch but keep the order by game time: the zigzag stays.
3. Fixed gap only at a jump back: returning to the newer savegame opens the stretch again.
4. Received order with a fixed gap at every jump (chosen).
5. For the hour of two runs: two means (a folded hour cannot be split) or a limit on the hour's spread (spec challenge,
   major 1); a limit on the distance is chosen.
6. Start the axis at the first point's game time: keeps some test values, but needs a clamp near the end of `DateTime`.

## Affected projects and types

| Project | Type / file | Change |
| ------- | ----------- | ------ |
| `Censio.Server` | `PlacedTrendPoint.cs` (new) | a point with its place and interruption |
| `Censio.Server` | `TrendSeriesBuilder.cs` | `PlaceOnGameAxis`; `Build`, `BuildGameLine`, `BreaksBeforeInGameTime` |
| `Censio.Server` | `Components/TrendChart.razor.cs` | `CreateDrawn`; private `DrawnTime` goes |

## Signatures (for the Dev's skeleton)

- `public sealed class PlacedTrendPoint`, with three required init properties: Point (a TrendPoint), Place (a DateTime) and
  IsInterrupted (a bool: the line breaks before the point; false for the first)
- `public static IReadOnlyList<PlacedTrendPoint> PlaceOnGameAxis(TrendView view)` in TrendSeriesBuilder

The signature of the existing break check stays as it is.

## Test files

All in `tests/Censio.Server.Tests/`: `TrendSeriesBuilderTests.cs`, `TrendChartTests.cs`, `RepositoryDocumentTests.cs`.
`PlacedTrendPoint` holds no logic and needs no test class.

No signature changes, but the Tester adapts these existing tests of `TrendSeriesBuilderTests.cs` with the new ones:

- `TrendSeriesBuilderGameAxisPlacesPointsInGameOrder` states the old order: replaced by the AC1 test.
- `TrendSeriesBuilderGameAxisLeavesOutNoEntriesTick`, `TrendSeriesBuilderGameAxisJoinsPauseAndBreaksAfter15GameMinutes`,
  `TrendSeriesBuilderGameAxisHourlyFromLargestToNextSmallest`, `TrendSeriesBuilderGameAxisKeepsNoValuePointAsBreak`:
  expected places counted from the first point, 15 minutes after an interruption.
- `TrendSeriesBuilderBreaksBeforeInGameTimeComparesMappedTimes`: the row from 2,000,000 to 1,000,000 expects `true`.

Files no unit test can cover: none.

## Areas

- `docs/areas/web-charts.md` (+40 words): *Game-time axis*, see below; 4,942 words now, so at most 4,982.

## Documentation updates

For the Dev:

- `docs/areas/web-charts.md`: the point's place in the first bullet; *Which points* (received order, no longer game-time
  order; the first point of equal places stays); *An hourly mean* (3-hour limit); *Gaps* (jump back, fixed 15-minute
  width); *After an older savegame* rewritten (sections, current run at the right end, the hour of two runs, two
  playthroughs received at once); *Limit of a folded hour* (its distance is the true one up to 3 hours); in *Related
  decisions* the shorter title of 0146 and a line for 0150, and in the line of 0090 only its time labels. The old text
  goes; the document must stay under 5,000 words.
- `docs/USER_GUIDE.md`: the last sentence of the bullet *Charts* / *Diagramme* becomes exactly:
  - "After you load an older savegame, `Game time` shows the runs one after the other with a short gap between them and the current one at the right end; the width of a gap on this axis does not tell how much game time is missing."
  - "Nach dem Laden eines älteren Spielstands zeigt `Spielzeit` die Durchläufe nacheinander mit einer kurzen Lücke dazwischen und den aktuellen am rechten Ende; die Breite einer Lücke auf dieser Achse sagt nicht, wie viel Spielzeit fehlt."

Swept without a hit to change: `docs/ARCHITECTURE.md`, `README.md`, `docs/areas/history.md` (it links the section, whose
name stays), `docs/areas/web-trends.md`, `docs/protocol.md`, `.squad/project.md` (its entries stay true). The repository
keeps no changelog file.

## Architecture check

No guarantee of `.squad/project.md` is weakened. Dropped ticks still show as a gap, never as zeros (record 0031): the line
stays interrupted, only the gap's width is fixed.

## Security considerations

- [x] Limits on parsed input: no limits added; game times outside `DateTime` are left out as today, and no accepted game
  time can move a place by more than 3 hours.
- [x] Exceptions that can reach a user-visible message: none.

## Decision records

- `docs/decisions/0150-game-time-axis-draws-points-in-received-order-with-a-fixed-gap.md` (Proposed), amends 0090
- `docs/decisions/0146-charts-start-on-the-game-time-axis-without-time-labels.md`, unreleased, edited in place

## Out of scope / follow-ups

As in the spec. No follow-up issue: a recording of an older savegame being loaded is welcome, but nothing waits for it.

## Challenge notes

Plan challenge, issue #371, head 684a949. The plan holds up: it builds what the spec asks for, and I found no major objection. Two minor notes follow for the Dev and Tester.

**Checked and confirmed**
- **Facts 1, 2, 4 and 6:** confirmed in `/home/user/Censio/src/Censio.Server/TrendSeriesBuilder.cs:73-121, 216-242` and `/home/user/Censio/src/Censio.Server/Components/TrendChart.razor.cs:200-210, 356-381`. A search over `src` and `tests` finds no other callers.
- **Fact 3:** the order and the cap are kept in `TrendWindow.Extend`.
- **Fact 5:** confirmed in the MudBlazor v9.17.0 source, `TimeSeries.razor.cs`, `ApplyLabelRounding`. Without `TimeLabelSpacingRoundingPadSeries`, only the label offset changes. The axis minimum and maximum stay at the data, so starting at `DateTime.UnixEpoch` is not visible.
- **Fact 9:** each of the four latest tags (v1.0.0 to v1.2.0) holds exactly one of the records 0090 and 0146. That fits 0090 being released and 0146 not.
- **Placement:** a joined point never has a lower game time than the one before it, so places never go backwards. The total span is bounded, so no place can overflow.
- **Existing tests:** the list of tests to adapt is complete for `TrendSeriesBuilderTests.cs`. The game-axis tests in `TrendChartTests.cs`, `GoodTrendTests.cs` and `IslandDetailTests.cs` check tooltip texts, labels and the chosen axis, not absolute places.
- **Not run:** I did not run the build or the tests. Fact 8 (*Analyzer gate*) is not rechecked. Fact 10 stays unverified, as the plan says.

**Minor objections**

1. **minor (Tester, AC6): the planned input does not test the first half of the criterion.**
   - AC6 says the mixed hour is "joined to the earlier run's hours". The plan's AC6 input starts with the mixed hour itself ("an hour ending at 500:10 with smallest 20:00"), so no earlier hour exists to join it to.
   - Instruction: put an hour of the earlier run before the mixed hour in both cases, for example one whose largest game time is 499:20. Assert that the line to the mixed hour is not interrupted and that the mixed hour lies the difference of the two largest game times further on (50 minutes in this example, under the 3-hour limit).
   - Why minor: the AC5 row "19 s to 20:20 after 20:00" already catches a build that measures the jump back from the smallest game time. Only the test for this criterion is incomplete.

2. **minor (Dev): some sentences become untrue that the plan does not name.** After the change, a point's place is no longer its mapped game time, but these texts still say so:
   - `/home/user/Censio/src/Censio.Server/TrendSeriesBuilder.cs:87-91`: the summary of `GameAxisTime`, "Maps a game time in milliseconds to its place on the game-time axis". Say that it gives the game time as a `DateTime`, or `null` outside its range, and that the place comes from `PlaceOnGameAxis`.
   - `/home/user/Censio/src/Censio.Server/TrendSeriesBuilder.cs:110`: the summary of `BreaksBeforeInGameTime`, "the places are compared, never the raw game times". Say that the mapped game times are compared, and add the jump back.
   - `/home/user/Censio/docs/areas/web-charts.md:117`, in *Gaps*: "the rule compares the places of the points, never the raw numbers, so no game time wraps it". Reword it the same way when you edit that bullet.
   - Why minor: these are wording changes in files the plan already edits, with no effect on behavior.

## Security notes

Security plan review, issue #371, `specs/feature-371-game-time-axis/` (`spec.md` and `plan.md`), head 684a949.

I reviewed by reading `TrendSeriesBuilder.cs`, `TrendChart.razor.cs`, `TrendPoint.cs`, `TrendWindow.cs`, record 0150 and `docs/areas/web-charts.md` (*Game-time axis*). I ran no build, test or measurement.

**Tier and areas**
- `standard` is right. The change creates, alters or removes no security control: no route, token, escaping, path or permission.
- The one listed area, logging and showing external data, is complete. The plan touches no parser, contract, SQL, log call, dependency or build file.

**External input: game times are any `long` the Companion sends**
- **Out of range:** `IsOnGameAxis` stays the filter, so values outside `DateTime`, including `long.MinValue` and `long.MaxValue`, get no place. `BreaksBeforeInGameTime` falls back to the point's own game time when `FirstGameTime` has no place.
- **Overflow:** two accepted game times differ by at most about 3.2e14 ms (about 3.2e18 ticks). That fits in a `long`, so neither the difference nor its conversion to ticks can wrap before the 3-hour limit applies. The new "lower than" test is a plain comparison.
- **Places:** a joined point never steps backwards, because a lower game time always interrupts. Steps are 0 to 3 hours for joined points and exactly 15 minutes for interrupted ones. At 2,880 points the span is under 360 days from the Unix epoch, far from both ends of `DateTime`.
- **Less exposure than today:** accepted game times can currently stretch the axis over about 10,000 years, where the 365-day label step gives thousands of label intervals. After the change `LabelSpacing` always finds a step with at most 8 intervals.
- **Cost:** placement is one linear pass over a view already capped at 2,880 points. There is at most one added break point per drawn point and line, as today. Nothing new is retained beyond the drawn chart.
- **AC8** pins the extremes through the real chart component, starting from each end.

**Output**
- Tooltip text still comes from the point itself through the render tree (`RenderTooltip`), and the game-time label format stays empty. No external text reaches markup.
- Using one placement for series and tooltip removes the risk of the two disagreeing. The halfway break point shares no place with a real point, so it cannot take over a tooltip.

**Findings**

Blocking: none.

[NON-BLOCKING] `src/Censio.Server/Components/TrendChart.razor.cs:376` and `:422-424`: `CreateDrawn` can throw on an empty point set. This exists today and the plan does not cause it. I found it by reading and did not reproduce it.
- **Sequence:** a chart is drawn on `Real time` from read A, whose points with values all have game times outside `DateTime`. Read B, with valid game times, arrives and waits for the browser's offset. The user then switches to `Game time`.
- **Effect:** `_hasNoValues` is computed for B, but line 424 redraws A. `pointsByTime` is empty, so `Keys.Min()` throws in `OnParametersSet`, which would end that viewer's circuit.
- **Reach:** it needs out-of-range game times from a sender that `/ingest` accepts, plus that timing. No data is exposed.
- **Smallest fix:** in the redraw branch of `OnParametersSet`, set `_drawn = null` when `HoldsNoValue(drawn.Read.View!, Axis)` is true, instead of calling `CreateDrawn`.

Recommendation: issue
