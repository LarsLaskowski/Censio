# Plan: Game time as the default time axis of the charts

Source: Issue #352 | [spec.md](spec.md)
Tier: standard — the charts open on another axis for every browser without a stored choice, a visible behavior change that touches no security control
Security areas touched: Network exposure (the preference cookies: how `UiPreferences` reads `censio-chart-axis`)

## Problem / root cause

See [spec.md](spec.md): the default axis is real time, on which pauses leave the chart mostly empty.

## Verified facts

| # | Claim | Evidence | Status |
| - | ----- | -------- | ------ |
| 1 | The default axis stands in two places | `ChartChoice.Default` and the fallback in `UiPreferences.ReadChartChoice` (every value but `game` gives `RealTime`) | confirmed |
| 2 | Everything else takes the default from `ChartChoice.Default` | search for `ChartChoice.Default`: `App`, `Routes`, `MainLayout`, `DataPageBase`, `TrendControls` | confirmed |
| 3 | Both pages pass the chosen axis to every chart, so the own initial value of `TrendChart.Axis` (`RealTime`) never shows | `GoodTrend.razor`, `IslandDetail.razor`: `Axis="ChartChoice.Axis"` | confirmed |
| 4 | A range choice stores the axis too | `MainLayout.ChooseChartAsync` writes both cookies; `TrendControls.ChooseRangeAsync` keeps the axis | confirmed |
| 5 | The reads do not depend on the axis | `TrendReader` uses only `Choice.Range`; `AddressKey` of both pages holds only the range | confirmed |
| 6 | A point without a game time is not drawn on the game-time axis, so page tests whose points lack one would draw no chart on the new default | `TrendSeriesBuilder.IsOnGameAxis`, `TrendChart.HoldsNoValue`; `FakeHistoryTrends.CreateGoodTrend`, `HourlyTrend`, `CreateFiguresTrend` set none | confirmed |
| 7 | Stored history always has game times where an island holds an entry, so real charts do not lose points | `TickRow.GameTime` and `HistoryPoint.LastGameTime` are not nullable; `HourTotals` | confirmed |
| 8 | Records 0022, 0089 and 0090 are released and none names a default axis | `git tag --contains`, their text | confirmed |
| 9 | The files to edit carry no analyzer diagnostic today | to verify: *Analyzer gate* in step 7, Code Officer | unverified |

## Tests per criterion

| AC | Test(s) | Test file |
| -- | ------- | --------- |
| AC1 | `UiPreferencesReadChartChoiceUnknownValueGivesDefault`, `UiPreferencesReadChartChoiceUnknownPartKeepsOtherPart`, `AppPassesStoredChartChoiceOfRequest` | `tests/Censio.Server.Tests/UiPreferencesTests.cs`, `tests/Censio.Server.Tests/AppTests.cs` |
| AC2 | `UiPreferencesReadChartChoiceKnownValues`, `UiPreferencesReadChartChoiceUnknownPartKeepsOtherPart`, `AppPassesStoredChartChoiceOfRequest` | `tests/Censio.Server.Tests/UiPreferencesTests.cs`, `tests/Censio.Server.Tests/AppTests.cs` |
| AC3 | `GoodTrendDefaultChoiceDrawsGameTimeAxis`, `IslandDetailDefaultChoiceDrawsGameTimeAxis` | `tests/Censio.Server.Tests/GoodTrendTests.cs`, `tests/Censio.Server.Tests/IslandDetailTests.cs` |
| AC4 | `GoodTrendRangeChoiceKeepsAndStoresGameTime`, `TrendControlsClickInvokesChooseChartWithChoice` | `tests/Censio.Server.Tests/GoodTrendTests.cs`, `tests/Censio.Server.Tests/TrendControlsTests.cs` |
| AC5 | `UserGuideDescribesTimeAxesInBothLanguages` | `tests/Censio.Server.Tests/RepositoryDocumentTests.cs` |

- AC1: the unknown-value test asserts `ChartRange.LastDay` and `ChartAxis.GameTime` literally beside the comparison with
  `ChartChoice.Default`, so a wrong default and a wrong fallback cannot cancel out. The rows with an unknown or absent
  axis expect `GameTime`.
- AC2: new rows (`"Week"`, `"real"`) and (`null`, `"real"`) expect `LastDay` with `RealTime`: only the comparison with `real`
  keeps them off the new default. The known-value rows pass before the change too.
- AC3: rendered in the frame without an initial choice. Assert that `Game time` is the selected item, every `TrendChart`
  has `Axis` `GameTime`, each chart is drawn, and its time axis carries no label.
- AC4: from the default choice, choosing `Last 7 days` leaves `Game time` selected and stores `censio-chart-axis=game` and
  `censio-chart-range=week`. The range rows of the controls test expect `GameTime`; its axis rows click `Real time` /
  `Echtzeit` and expect `RealTime`.
- AC5: one `[DataRow]` per language with its part of the guide; it asserts that this part holds each sentence of
  *Documentation updates*, read through `RepositoryDocument.Read` (which normalizes CRLF).

## Approach

- `ChartChoice.Default` gets `Axis = ChartAxis.GameTime`, its XML summary names the game-time axis.
- `UiPreferences.ReadChartChoice` gives `RealTime` exactly for the stored value `real` (ordinal, whole) and `GameTime`
  otherwise. `StoredValue`, cookie names and values stay.
- `TrendChart.Axis` keeps its own initial value (fact 3). The buttons keep their order. No new output.

Early draft PR: no

## Options considered

1. **Keep real time as the default** — leaves the issue's problem.
2. **Wait for time labels on the axis** — reopens record 0090, whose labels were misleading or a larger rework.
3. **Wait until the runs of an older savegame are kept apart** — needs a recording nobody has; a follow-up issue.
4. **Reset a stored `real` once** — overrides deliberate choices; the issue rules it out.
5. **Change the default, keep the axis and stored choices** (chosen) — record 0146.

## Affected projects and types

| Project | Type / file | Change |
| ------- | ----------- | ------ |
| `Censio.Server` | `src/Censio.Server/ChartChoice.cs` | default axis and its summary |
| `Censio.Server` | `src/Censio.Server/UiPreferences.cs` | fallback of `ReadChartChoice` |

## Signatures (for the Dev's skeleton)

None: no member is added and no signature changes, only a property's value and a method's fallback.

## Test files

The files of *Tests per criterion*, and `tests/Censio.Server.Tests/FakeHistoryTrends.cs`. A changed or new test carries its
new criterion id beside the ids it has.

Existing test code the new default affects, all adapted by the Tester before the Dev starts:

- `FakeHistoryTrends.CreateGoodTrend`: each point gets a game time, 120,000 ms apart, from 1,750,000,000. `GameTimeTrend` of
  `GoodTrendTests` then duplicates it and is deleted.
- `GoodTrendTests.HourlyTrend`: each hour gets a first and a last game time from its hour number, less than 15 minutes
  between one hour's last and the next one's first, so the three hours stay joined.
- `IslandDetailTests.CreateFiguresTrend`: game times as above; the copy with game times in
  `IslandDetailAxisChangeRedrawsWithoutRead` goes.
- `GoodTrendAxisChangeRedrawsWithoutRead`, `IslandDetailAxisChangeRedrawsWithoutRead`, `IslandDetailAxisChoiceReadsNoTrends`:
  they click `Game time`, now selected already, and would prove nothing. They click `Real time` instead; the first two
  assert that time labels appear.
- `UiPreferencesTests`, `AppTests`, `TrendControlsTests`: the rows named above.

The Tester's report lists any other test of `Censio.Server.Tests` that the new default breaks (found once the Dev is done) and
adapts it. A literal used four times or more in a file becomes a constant (S1192), such as `"Time axis"`.

Files of the change no unit test can cover: none.

## Areas

- `docs/areas/web-charts.md (+150 words)`: the default axis, twice in *The controls*; in *Game-time axis* one bullet on an older
  savegame; the link to record 0146.
- `docs/areas/web-ui.md (+25 words)`: *Stored choices*.

## Documentation updates

All by the Dev, once the code is green.

- `docs/areas/web-charts.md`: *The controls*: `Game time` / `Spielzeit` is the default, and a browser without a stored choice or
  with an unknown value opens `Last 24 hours` on `Game time`. *Game-time axis*: a bullet **After an older savegame** with the
  content of E4 (runs that mix, runs that stand apart with an empty stretch, the place of the newest points, the hour with
  ticks of both runs). *Related decisions*: record 0146.
- `docs/areas/web-ui.md`, *Stored choices*: a choice of the range or the axis writes both chart cookies, so a range choice
  also stores the axis shown.
- `docs/areas/README.md`, row `web-charts`: "(the last 24 hours by default)" is followed by the game-time axis as the default.
- `docs/USER_GUIDE.md`, *Charts* and *Diagramme*. English sentences (AC5):
  - `The time axis is ``Game time`` by default: it leaves no gap for a pause of the game and has no time labels.`
  - `The period counts real time on both axes.`
  - `A line is interrupted, never drawn to zero, where a value is missing or more than 15 minutes of the time of the chosen axis pass.`
  - `Hovering a point shows its time and values, on ``Game time`` also its game time, which is not the play time the game shows for a savegame.`
  - `After you load an older savegame, ``Game time`` orders the points by game time: the two runs can mix or stand apart with an empty stretch, and the newest points need not be at the right end; ``Real time`` shows the runs one after the other.`

  German sentences (AC5), where the list of periods also reads `Gesamt` instead of `Alle`:
  - `Die Zeitachse ist standardmäßig ``Spielzeit``: Sie lässt bei einer Spielpause keine Lücke und hat keine Zeitbeschriftung.`
  - `Der Zeitraum zählt auf beiden Achsen die Echtzeit.`
  - `Eine Linie wird unterbrochen, nie auf null gezogen, wo ein Wert fehlt oder mehr als 15 Minuten in der Zeit der gewählten Achse vergehen.`
  - `Über einen Punkt zu fahren zeigt seine Zeit und Werte, auf ``Spielzeit`` auch seine Spielzeit; sie ist nicht die gespielte Zeit, die das Spiel für einen Spielstand zeigt.`
  - `Nach dem Laden eines älteren Spielstands ordnet ``Spielzeit`` die Punkte nach der Spielzeit: Die beiden Durchläufe können sich mischen oder mit einer leeren Strecke dazwischen stehen, und die neuesten Punkte müssen nicht am rechten Ende liegen; ``Echtzeit`` zeigt die Durchläufe nacheinander.`
  - ``(`Letzte Stunde`, `Letzte 24 Stunden`, `Letzte 7 Tage`, `Gesamt`)``

  A doubled backtick above stands for a single one in the guide. The rest of both paragraphs stays, without saying
  anything twice.
- Swept without a hit: `README.md`, `docs/ARCHITECTURE.md`, `docs/UNIT_TESTS.md`, `.squad/project.md` name no default axis.

## Architecture check

No guarantee of `.squad/project.md` is touched; `docs/ARCHITECTURE.md` does not describe the axis.

## Security considerations

The cookie is still compared whole with fixed values, and never echoed, logged or stored; an unknown value ends in a fixed
default as before.

- [x] Every byte or length limit on parsed input: no limits.
- [x] Every exception that can reach a user-visible message: none.

## Decision records

- `docs/decisions/0146-charts-start-on-the-game-time-axis-without-time-labels.md` (Proposed)

## Out of scope / follow-ups

- Follow-up issue: `[UI] Keep the game time axis readable after loading an older savegame` (text in the Lead's spec result).
- The two screenshots stay (spec, *Out of scope*).

## Challenge notes

Plan challenge, issue #352, head 3ffb2f6. The plan holds up, with one minor objection.

**m1 (minor, tightens the check of AC5 without changing its text): the German guide names the range `Alle` twice, and the plan changes only one.**
- Evidence: `/home/user/Censio/docs/USER_GUIDE.md` line 801 has `Alle` in the list of periods and again in "`Letzte 7 Tage` und `Alle` zeigen einen Punkt je Stunde (`Stundenmittel`)".
- `plan.md` (*Documentation updates*) changes only "the list of periods" and says "The rest of both paragraphs stays". The AC5 test asserts only the listed sentences, so it would pass with the second `Alle` left in. The button reads `Gesamt`.
- Why minor: it is a one-word fix that the Dev and Tester can make without a plan change.
- Instruction for the Dev: in the *Diagramme* paragraph, replace both occurrences of `Alle` as a range name with `Gesamt`.
- Instruction for the Tester: in the German row of `UserGuideDescribesTimeAxesInBothLanguages`, also assert that the German part no longer contains `Alle` in backticks. Those two are its only occurrences in the guide today.

**What I checked**
- **Facts 1 to 6:** confirmed in the code. I did not recheck facts 7 and 8, and fact 9 stays unverified, as the plan says.
- **Trial of the plan:** in a scratch worktree I made both production edits, gave `CreateGoodTrend`, `HourlyTrend` and `CreateFiguresTrend` game times, and pointed the three axis tests at `Real time`.
  - `Censio.Server.Tests` ran with 2,155 passed, 12 failed and 1 skipped. Analyzers were off, so this says nothing about diagnostics.
  - All 12 failures are existing rows of `AppPassesStoredChartChoiceOfRequest` (4), `TrendControlsClickInvokesChooseChartWithChoice` (6) and `UiPreferencesReadChartChoiceUnknownPartKeepsOtherPart` (2). The plan already names all three tests, and no other test broke.
  - The planned assertion "time labels appear" on `Real time` works with the three-point fixtures on both pages.
- **Not tried:** the new AC3, AC4 and AC5 tests.
- **Need, alternatives, scope and tier:** no objection.

**Incident for the orchestrator: I edited a scratch directory that was not mine.**
- **What happened:** at about 10:33 UTC my first trial tried to create a worktree at `/tmp/claude-0/s/955089925222/scratchpad/wt`. That path already existed, so the create failed, but my command carried on inside it.
- **What I changed there:** my script was set to change the default axis in `src/Censio.Server/ChartChoice.cs` and the fallback in `src/Censio.Server/UiPreferences.cs`. I then started a Release build of `tests/Censio.Server.Tests` there.
- **State now:** the directory was gone when I looked at 10:43. I did not remove it and do not know who owned it.
- **What to do:** if another member (perhaps Security) was using `scratchpad/wt` around 10:33, treat any build, test or measurement it took there from then on as suspect, and have it repeated.
- **Cleanup:** I stopped only my own stalled build. I ran the trial above in a separate new worktree, which I have removed. I edited nothing in the repository working tree; its only change is `specs/feature-352-game-time-default/log.md`, which is not mine.
