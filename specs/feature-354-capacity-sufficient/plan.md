# Plan: Mark a deficit that the island's own production would meet at full output

Source: Issue #354, [spec.md](spec.md)
Tier: standard — two pages show a deficit differently, from values the server already holds; no security control changes.
Security areas touched: Logging and showing external data (`DeltaCell`, `ProfileViewBuilder`, `GoodsViewBuilder`)

## Problem / root cause

See *Problem* in [spec.md](spec.md): the goods rows carry production, consumption and delta, not the values at full output.

## Verified facts

| # | Claim | Evidence | Status |
| - | ----- | -------- | ------ |
| 1 | `PerfectGeneration` and `PerfectConsumption` reach the page builders as `float?`, finite or no value | `ContractTickEntry`; `ContractFloatJsonConverter` refuses non-finite values, `ContractMessageConverter` sends them as no value | confirmed |
| 2 | Both are stored and read back, so a tick stored before the update has them | `TickReader` (`EntriesSql`); test `ServerStoreStoreTickReadsBackEveryValueFromNewConnection` | confirmed |
| 3 | Only the island page and a good's result render `DeltaCell`; the sum and total rows render a plain `span` | search for `DeltaCell` in `src/Censio.Server` | confirmed |
| 4 | The counts come from `ProfileViewBuilder.Figure`, which reads the coverage and not the rows | the method | confirmed |
| 5 | Both pages already rebuild their view on a tick and on a trade-routes message | `IslandDetailCoverageFollowsTradeRoutesAndTick`, `GoodsSearchFollowsTradeRoutesAndTick` | confirmed |
| 6 | The entry factories of the existing page and view tests give no marker: no perfect generation, or 1.75 against a consumption at full output of 2.25 | `PageTestHost.Entry`; `Entry` in `ProfileViewBuilderTests` and `GoodsViewBuilderTests` | confirmed |
| 7 | 36 of the 165 deficits of the last tick of `protocol-3-trade-routes.jsonl` meet the comparison | decoded with a throwaway script; the Devil's Advocate found the same | confirmed |
| 8 | Production at full output: with the same buildings and the production moving between below 50 % and above 90 % of it, 187 of 202 goods keep it within a factor of 1.5; it equals the production in about 79 % of the entries with buildings; the production is higher in 159 of 31,522 entries | the same script over the three fixtures | confirmed |
| 9 | Consumption at full output equals the consumption in 23,852 of 26,682 consuming entries and is below it in 73 | as 8 | confirmed |
| 10 | Record 0151 is unreleased, and no record covers this choice | latest tag `v1.2.1` is `aa54a41`, before `593d8bc` | confirmed |

## Tests per criterion

| AC | Test(s) | Test file |
| -- | ------- | --------- |
| AC1 | `DeltaCellSufficientShowsMarkerInTextColour` (both languages); `IslandDetailSufficientDeficitShowsMarker` (with a stored route set and without one; 1.27 / 5.00, at full output 19.33 / 6.00, shows `-3.73`); a `DataRow` in `UiTextsEveryPageTextHasBothLanguages` | `tests/Censio.Server.Tests/DeltaCellTests.cs`, `tests/Censio.Server.Tests/IslandDetailTests.cs`, `tests/Censio.Server.Tests/UiTextsTests.cs` |
| AC2 | `FullProductionRuleComparesWithHigherConsumption` (rows below); `IslandDetailInsufficientProductionStaysDeficit` | `tests/Censio.Server.Tests/FullProductionRuleTests.cs`, `tests/Censio.Server.Tests/IslandDetailTests.cs` |
| AC3 | `FullProductionRuleRoundsToTwoDecimals` (rows below) | `tests/Censio.Server.Tests/FullProductionRuleTests.cs` |
| AC4 | `FullProductionRuleMissingOrZeroValuesGiveNoMarker`, `FullProductionRuleMissingFullConsumptionUsesConsumption` (rows below); `IslandDetailRepeatedGoodJudgesEachRow` | `tests/Censio.Server.Tests/FullProductionRuleTests.cs`, `tests/Censio.Server.Tests/IslandDetailTests.cs` |
| AC5 | `DeltaCellCoveredAndSufficientShowsCoverageOnly` | `tests/Censio.Server.Tests/DeltaCellTests.cs` |
| AC6 | `IslandDetailSufficientDeficitKeepsDeliveredBy` (`No route`, and a route that delivers too little) | `tests/Censio.Server.Tests/IslandDetailTests.cs` |
| AC7 | `GoodsSearchSufficientDeficitShowsMarker` (the island's row marked; sum row red, without a marker) | `tests/Censio.Server.Tests/GoodsSearchTests.cs` |
| AC8 | `ProfileViewBuilderSufficientDeficitsStayInFigures` (the row is marked; island and region count it) | `tests/Censio.Server.Tests/ProfileViewBuilderTests.cs` |
| AC9 | `IslandDetailMarkerFollowsTradeRoutesAndTick`, `GoodsSearchMarkerFollowsTradeRoutesAndTick` (marked; a route covers it: the coverage marker; a tick that ends both: red) | `tests/Censio.Server.Tests/IslandDetailTests.cs`, `tests/Censio.Server.Tests/GoodsSearchTests.cs` |
| AC10 | `ProfileViewBuilderFixtureMarksThirtySixDeficits` (rows in deficit 165, marked 36, over all islands, without coverage) | `tests/Censio.Server.Tests/ProfileViewBuilderTests.cs` |
| AC11 | the existing `ServerStoreStoreTickReadsBackEveryValueFromNewConnection` and `ServerDatabaseOpenCurrentSchemaKeepsDataAndReportsOpened`, unchanged; the Reviewer confirms that the diff touches no contract, migration, setting or log method | `tests/Censio.Server.Data.Tests/ServerStoreTests.cs`, `tests/Censio.Server.Data.Tests/ServerDatabaseTests.cs` |

Inputs of `FullProductionRuleTests` as production / consumption / production at full output / consumption at full output;
the delta is production minus consumption unless given. Each guard has a row only it rejects:

- Higher consumption: 1 / 5 / 19 / 6 yes; 1 / 5 / 4 / 2 no (consumption of the moment); 0.94 / 3.68 / 4.98 / 5.80 no
  (consumption at full output); 0 / 5 / 0 / 5 no (no buildings).
- Rounding: 1 / 5 / 5 / 5 yes; 1 / 5 / 4.99 / 5 no; 1 / 4 / 4.99 / 5 no; 1 / 5.004 / 4.996 / 5.004 yes (the raw values
  would say no); 0 / 5 / 19 / 5 yes.
- No marker: consumption missing, delta -1, 19 at full output; production at full output missing; 0 / 0 / 0 / 0 with
  delta -1 (only the "above 0.00" guard); 6 / 5 / 19 / 5 and 4.996 / 5 / 19 / 5 (only the deficit guard).
- Consumption at full output missing: 1 / 5 / 5 / missing yes; 1 / 5 / 4.99 / missing no.

## Approach

- **Rule.** One new static class (public like `RegionEfficiencyBuilder`: `Censio.Server` shows its tests no internals)
  holds the comparison of E1 to E4 for one entry, with `PageFormat.IsDeficit` and
  `PageFormat.Round` so it follows the shown values. It knows no routes.
- **Rows.** `ProfileViewBuilder.CreateRow` and `GoodsViewBuilder.CollectRegion` set the new flag of their rows from the
  entry, whether or not the deficit is covered. `Figure` is not touched, so the counts stay.
- **Cell.** `DeltaCell` decides the precedence in one place: a private member gives the marker text (coverage first, then
  full production, else none), in `if` statements, not a nested conditional. With a text the delta has no colour class and
  one `div` follows the `span`.
- **Layout.** As the coverage marker: the text below the delta in the same cell, same class `censio-covered`, which wraps it.
  The class keeps its name; no stylesheet change. In German the longest word (`ausreichend`) is shorter than `Handelsroute`, so the column does not grow. In English `Sufficient` and `production` are about three letters longer than `Covered`, so the `Delta` column of the island page can grow slightly, which is accepted; the goods search has fixed column widths.
- **Cost.** At most three roundings and one flag per shown row, no lookup and no state of its own.

Early draft PR: no

## Options considered

1. **The flag on the rows from one rule, the precedence in the cell** (chosen).
2. **One enum for the state of a deficit on the rows** instead of two flags — excludes an impossible pair, but changes the
   flag #346 just added with its tests, and hides from the rows that a covered deficit is also sufficient.
3. **Part of `DeficitCoverage`** — that is derived per state over all islands and cached; this needs one entry only, and
   would then leave the counts by mistake.
4. **Comparison with the consumption of the moment only**, and **leaving marked deficits out of the count** — record 0152.

## Affected projects and types

| Project | Type / file | Change |
| ------- | ----------- | ------ |
| `Censio.Server` | `FullProductionRule` | new |
| `Censio.Server` | `GoodRow`, `GoodIslandRow` | new flag |
| `Censio.Server` | `ProfileViewBuilder`, `GoodsViewBuilder` | set the flag |
| `Censio.Server` | `Components/DeltaCell.razor`, `Components/DeltaCell.razor.cs` | new parameter, marker and colour |
| `Censio.Server` | `Components/Pages/IslandDetail.razor`, `Components/Pages/GoodsSearch.razor` | pass the flag |
| `Censio.Server` | `UiTexts` | one text in both languages |

## Signatures (for the Dev's skeleton)

- `public static class FullProductionRule` in `src/Censio.Server/FullProductionRule.cs`
- `public static bool IsSufficient(ContractTickEntry entry)` on `FullProductionRule`
- `public bool IsSufficientAtFullProduction { get; init; }` on `GoodRow` and on `GoodIslandRow`
- `public bool IsSufficientAtFullProduction { get; set; }` on `DeltaCell`, a component parameter
- `public required string SufficientAtFullProduction { get; init; }` on `UiTexts`

The skeleton holds the text of `UiTexts` in both languages for real, so its test row passes in step 5. Only
`IsSufficient` throws; the builders do not call it, the pages do not pass the flag and the markup of `DeltaCell` ignores
it yet, otherwise every existing page test would break.

## Test files

- New: `tests/Censio.Server.Tests/FullProductionRuleTests.cs`.
- Extended: `tests/Censio.Server.Tests/DeltaCellTests.cs`, `tests/Censio.Server.Tests/IslandDetailTests.cs`,
  `tests/Censio.Server.Tests/GoodsSearchTests.cs`, `tests/Censio.Server.Tests/ProfileViewBuilderTests.cs`,
  `tests/Censio.Server.Tests/UiTextsTests.cs`.
- `tests/Censio.Server.Tests/PageTestHost.cs` gets one shared factory for an entry with values at full output (the delta
  computed from production and consumption), used by all the files above instead of a copy in each.

Existing test code that calls a changed signature: none; every new member is optional at its call sites.
Files no unit test can cover: none.

## Areas

- `docs/areas/web-coverage.md (+330 words)`: the scope and title widen to the markers of a deficit; a new section with the
  rule at full production (E1 to E4), the text, the precedence of coverage, that the counts keep a marked deficit and why
  a marker comes and goes; *What the pages show*: a deficit with neither marker is red; *Related decisions*: 0152.
- `docs/areas/web-pages.md (+0 words)`: *Number formats*, "a covered deficit not" becomes "a marked deficit not". The
  document is close to its limit: nothing else is added.
- `docs/areas/web-goods.md (+5 words)`: the sentence on a covered deficit in a good's result names both markers.
- `docs/areas/web-trade-routes.md (+0 words)`: "A covered deficit" becomes "A marked deficit" in *Stops and deliveries*.

## Documentation updates

All for the Dev, written against the code as built:

- The area documents above, and the row of `web-coverage` in `docs/areas/README.md` (both markers).
- `docs/USER_GUIDE.md`, English and German: *Regions and islands* (the delta is red for a deficit without a marker; the new
  marker, the two consumptions it compares with, that it names no cause and can come and go from tick to tick, that the
  deficit still counts, so the count can exceed the red rows, and that `No route` stays) and *Goods search* (both markers).
- `README.md`, English and German: the sentence of *Live and history* on the marked deficit names the second marker.
- `docs/protocol.md`: the row *Perfect generation, perfect consumption* and the list below it get facts 8 and 9 with the
  anonymiser's precision (each entry scaled by its own factor of 0.80 to 1.20); the meaning stays *assumed*.

Checked and unchanged: `docs/ARCHITECTURE.md`, `docs/areas/web-balance.md`, `docs/areas/web-charts.md` and
`docs/areas/web-ui.md` state nothing about the marker that changes; `.squad/project.md` names the builders and the cell.

## Architecture check

No guarantee is touched. The pages keep derived views only (record 0074): the rows gain a flag, no reference to the tick.

## Security considerations

- [x] Limits on parsed input: no limits; no input is parsed, the values are finite or missing (fact 1).
- [x] Exceptions that reach a user: none. The marker is a fixed text of `UiTexts`, rendered as text; no external value is
  added to the pages, and nothing is logged.

## Decision records

- `docs/decisions/0152-deficit-met-at-full-production-is-marked-and-still-counts.md` (Proposed)

## Out of scope / follow-ups

None beyond the spec's *Out of scope*.

## Challenge notes

Plan challenge, issue #354 (mode `plan`). The plan holds up: no major objection, five minor ones.

**Checked and confirmed**
- **Fact 1:** `ContractMessageConverter.cs:200-201` passes both full-output values on as `float?`.
- **Fact 2:** `TickReader.cs:37,201-202` and `TickWriter.cs:184-185` read and store both values. Ticks stored before the update therefore have them.
- **Fact 3:** `DeltaCell` is rendered only in `IslandDetail.razor:72` and `GoodsSearch.razor:116`. The sum and total row is a plain `span`.
- **Fact 4:** `ProfileViewBuilder.Figure` (line 491) counts from the entries and the coverage, not from the rows. The counts stay as they are.
- **Fact 6:** the three named entry factories give no marker (`PageTestHost.cs:441-442`, `ProfileViewBuilderTests.cs:1379-1383`, `GoodsViewBuilderTests.cs:341-342`).
- **Fact 10:** v1.2.1 is an ancestor of 593d8bc, which carries record 0151, so 0151 is unreleased.
- **Visibility:** `Censio.Server` has no `InternalsVisibleTo`, so the rule class does have to be public.
- **Rule inputs:** I worked through the listed rows by hand against `PageFormat.Round` and `IsDeficit`. Their expected results are right, apart from the gap in m2.
- **Need, tier and scope:** they fit. I found no further page that shows a deficit's delta through `DeltaCell`. The goods balance is excluded explicitly.

**Not re-run:** I read the code and ran no build, test or fixture decoding. The sample figures (36 of 165, and facts 8 and 9) rest on the Lead's script, and for 36 of 165 also on the spec challenge.

**Minor objections**

- **m1 (Tester): the shared factory cannot build some of the listed inputs.**
  - Evidence: *Test files* says the `PageTestHost` factory computes the delta from production and consumption and is "used by all the files above". *Tests per criterion* needs a given delta of -1 for the row with missing consumption and for `0 / 0 / 0 / 0`. A computed delta would be missing or 0 there, so the deficit guard would reject the row instead of the guard under test.
  - Instruction: give the factory an optional explicit delta that overrides the computed one, and use it for those two rows.
  - Minor because the plan already lists the right inputs ("unless given").

- **m2 (Tester): the row "consumption missing, delta -1, 19 at full output" names no consumption at full output.**
  - Evidence: if that value is missing too, an implementation that just takes whichever consumption is present can still return "no" without having the guard E3 asks for.
  - Instruction: set the consumption at full output to 5 in that row. 19 would then meet it, and only the missing consumption of the moment rejects the row.
  - Minor because one input value settles it.

- **m3 (Lead): the *Layout* claim "so no column grows" is wrong for the English island page.**
  - Evidence: it compares the English word `production` with the German `Handelsroute`. The longest word of the English marker today is `Covered` (7 letters); the new text has `Sufficient` and `production` (10 each). The island table has no fixed layout (`IslandDetail.razor:30`, class `mt-4` only), and `.censio-covered` wraps only between words (`censio.css:24-26`). The goods search has fixed 7rem columns (`censio.css:124-144`), so its columns do not grow.
  - Edit in `plan.md`:
    - As it stands: "The longest words (`ausreichend`, `production`) are shorter than `Handelsroute`, so no column grows."
    - Should read: "In German the longest word (`ausreichend`) is shorter than `Handelsroute`, so the column does not grow. In English `Sufficient` and `production` are about three letters longer than `Covered`, so the `Delta` column of the island page can grow slightly, which is accepted; the goods search has fixed column widths."
  - Minor because the effect is a few pixels and needs no stylesheet change.

- **m4 (Dev): facts 8 and 9 need their sample named in `docs/protocol.md`.**
  - Evidence: `docs/protocol.md:26` defines *confirmed* as the 90-minute recording, or all four where stated. The row at line 75 already gives 20,980 of 21,091 entries, so 111 above perfect generation. Fact 8 gives 159 of 31,522 from the three anonymised fixtures. Side by side without a source, the two counts read as a contradiction.
  - Instruction: keep the existing figure, and introduce the new ones with "in the three anonymised fixtures under `tests/Censio.Pipe.Tests/Fixtures/`". Do not mark them plainly *confirmed*.
  - Minor because it only concerns wording in a document.

- **m5 (Dev): the user guide should connect the marker to the figure the user can look up.**
  - Evidence: the value compared is already shown on the `Efficiency` page as `Perfect production` / `Optimale Produktion` (`UiTexts.cs:84,242`; `docs/USER_GUIDE.md:357`). The marker says "full production" / "voller Produktion", and the plan's *Documentation updates* do not link the two terms.
  - Instruction: in *Regions and islands* (English and German), say that full production is the figure the `Efficiency` page shows as `Perfect production` / `Optimale Produktion`.
  - Minor because it adds half a sentence and changes no behavior.
