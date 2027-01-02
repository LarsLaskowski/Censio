# Spec: Mark a deficit that the island's own production would meet at full output

Source: Issue #354
Status: Approved by Lead

## Problem

A player reads the island page to find goods the island lacks. An island can show a deficit, in red and with `No route`,
for a good it has enough buildings for, because the buildings produce less at the moment than they could. The page shows
this like a shortage that needs more buildings or a route. Only the `Efficiency` page shows the difference, without
naming the consumption.

What the recorded samples (`tests/Censio.Pipe.Tests/Fixtures`) show about the production at full output ("perfect
generation"; the anonymiser keeps its ratio to production and consumption of the same entry):

- It stays the same while the production changes: of 202 goods on islands whose production moved between below 50 % and
  above 90 % of it with the same buildings, 187 kept it within a factor of 1.5. That is as exact as the samples allow:
  the anonymiser scales each entry by its own factor between 0.80 and 1.20. About 78 % of the entries with buildings
  produce exactly this amount.
- It is no strict upper bound: in under 1 % of the entries the production is higher. This can only hide a marker, never
  show a wrong one.
- The consumption of the moment can be too low a measure: it drops when consumers stand still, which a real shortage can
  cause. In 464 of the 1,960 deficits whose production at full output meets it, the consumption at full output ("perfect
  consumption") is higher, and in 61 it is more than the production at full output.
- The case is common and often short: in the last tick of `protocol-3-trade-routes.jsonl`, 36 of 165 deficits would be
  met at full output by both measures. Over the three recordings, half of such deficits (907 of 1,781) are gone in the
  next tick.

## Scenarios

- S1: Given an island that produces 1.27 of a good, consumes 5.00 (6.00 at full output) and would produce 19.33 at full
  output, and no route covers the deficit, when the user opens the island page, then the delta `-3.73` stands in the
  text colour instead of red, and below it in the same cell `Sufficient at full production` / `Bei voller Produktion
  ausreichend`.
- S2: Given a deficit whose production at full output is below its consumption of the moment or at full output, or a
  good the island has no buildings for, then the row looks as today: a red delta without this text.
- S3: Given a deficit that trade routes cover and that the island's production at full output would also meet, then the
  cell shows `Covered by trade route` / `Durch Handelsroute gedeckt` only, as today.
- S4: Given a good marked as in S1, then `Delivered by` shows what it shows today: the delivering routes, or `No route`
  beside the marker.
- S5: Given a good marked as in S1, when the user opens the good in the goods search, then the island's row is marked
  the same way; the sum and total rows have no marker.
- S6: Given a good marked as in S1, then `Goods in deficit` on the start page, the region overview and the island list
  counts it as today.
- S7: Given an open island page or goods search result, when a new tick or trade-routes message changes the comparison
  or the coverage, then the marker appears, changes or goes without a reload.

## Errors and edge cases

- E1: The production at full output is compared with the higher of the consumption of the moment and the consumption at
  full output, all rounded to two decimals as the pages show figures: equal is sufficient, 0.01 less is not.
- E2: A production of the moment of 0.00 with buildings is marked like any other when S1's comparison holds.
- E3: A consumption or a production at full output without a value, or a production at full output that is not above
  `0.00`, gives no marker. Without a value for the consumption at full output, the consumption of the moment alone
  decides. A delta that rounds to `0.00` or above is no deficit and has none either.
- E4: An island that lists a good several times (no recording does) has each row judged by its own figures.
- E5: A profile without trade routes shows the marker too; it does not depend on them.

## Non-functional requirements

- N1: The text names no cause (full storage, missing input, missing workforce), since the game's data holds none, and
  does not promise that the deficit will end.
- N2: No change to the contract, the database, the configuration or the log; data stored before the update is judged
  too.

## Acceptance criteria

- AC1: on the island page a deficit no route covers, whose production at full output is at least its consumption, of the
  moment and at full output, shows its delta in the text colour with `Sufficient at full production` / `Bei voller
  Produktion ausreichend` below it in the same cell, with and without trade routes in the profile (S1, E5, N1).
- AC2: a deficit whose production at full output is below the consumption of the moment, or only below the consumption
  at full output, or of a good without buildings (its production at full output is 0), shows the red delta and no marker
  (S2).
- AC3: the comparison, with either consumption, uses the values rounded to two decimals: equal is sufficient, 0.01 less
  is not, and a production of the moment of 0.00 does not prevent the marker (E1, E2).
- AC4: a missing consumption, a missing or not positive production at full output, and a delta that is no deficit give
  no marker; a missing consumption at full output leaves the decision to the consumption of the moment; each row of a
  repeated good is judged by its own figures (E3, E4).
- AC5: a covered deficit shows only the coverage marker, whatever its production at full output (S3).
- AC6: `Delivered by` of a marked good is unchanged, `No route` included (S4).
- AC7: the goods search marks an island's row as the island page does, and its sum and total rows never (S5).
- AC8: `Goods in deficit` on the start page, the region overview and the island list counts a marked deficit (S6).
- AC9: on the island page and in a good's result the marker follows a new tick and a new trade-routes message without a
  reload (S7).
- AC10: in the last tick of `protocol-3-trade-routes.jsonl`, 36 of the 165 deficits meet the comparison, coverage left
  aside (S1).
- AC11: data stored before the update gets the marker, and contract version, database schema, settings and log lines
  stay unchanged (N2).

## Out of scope

- Why the buildings produce less, and storage levels: the game's data holds neither.
- Goods bought from traders: the decoded data holds no purchases, so they keep `No route`.
- The goods balance, the efficiency page, the charts and the history: unchanged.
- The rule for covered deficits: production an island could reach at full output is no surplus for other islands.
- A smoothing over several ticks: the marker, like every figure of the page, describes the latest tick.

## Open questions

- Does a marked deficit still count in `Goods in deficit`, and which pages show the marker? Answered: (Product Manager)
  it still counts on the start page, the region overview and the island list; the island page and the goods search show
  the marker, with the delta in the text colour (Lead), so the count can be higher than the number of red rows. The data
  cannot tell a full storage from missing input or workforce, so leaving it out of the count could hide a real shortage.
- What does the marker say? Answered: (Lead) `Sufficient at full production` / `Bei voller Produktion ausreichend`: it
  states the comparison as a condition and names neither a cause nor the storage.
- How does it combine with `Delivered by` and `Covered by trade route`? Answered: (Lead) `Delivered by` stays as it is,
  because `No route` remains true; a covered deficit keeps its one marker, because it is already shown as no shortage.
- Which consumption does the comparison use, since it drops when consumers stand still? Answered: (Lead) the higher of
  the consumption of the moment and at full output, so a good that falls short once all consumers work is not marked. It
  is stricter than the issue's wording and hides the marker in 61 of 1,960 cases. *Perfect consumption* is assumed like
  *perfect generation*; it equals the consumption in 23,852 of 26,682 consuming entries and is below it in 73, hence the
  higher of the two.
- Does *perfect generation* mean the production at full output? Answered: (Lead) the samples support it (*Problem*); the
  game documents it nowhere, so `docs/protocol.md` keeps it as assumed and gains the evidence.

## Area documents

- `docs/areas/web-coverage.md`: its scope widens to the markers of a deficit; the comparison, its edge cases, the text,
  the precedence of coverage, the pages and that the counts keep a marked deficit.
- `docs/areas/web-pages.md`, `docs/areas/web-goods.md`, `docs/areas/web-trade-routes.md`: the delta's colour, the marked
  row and `Delivered by`, each with a link to `web-coverage.md`.
- `docs/protocol.md`: the evidence for *perfect generation* with its precision (factor 1.5), and the figures for
  *perfect consumption*; both stay assumed.
- Beside the area documents, `docs/USER_GUIDE.md` in English and German: which deltas are red, the marker with what it
  compares and does not say, that the count keeps marked deficits, and the marking in the goods search.

## Challenge

- M1 (consumption at full output ignored): accepted, option (a). The production at full output must also meet the
  consumption at full output; *Problem*, S1, S2, E1, E3, AC1 to AC4, AC10 (36 instead of 38) and a new open question say
  so. Option (b), a stated limit, lost: the marker would reassure in just the case where a shortage has stopped the
  consumers. The Product Manager's answer on count and pages is not affected.
- m1 (neutral colour beside an unchanged count): accepted; the first open question states it as the Lead's choice.
- m2 (missing documents): accepted for the user guide and `docs/protocol.md`. Rejected for `docs/areas/web-ui.md`: it
  does not list `Covered by trade route` either; the marker texts live in `web-coverage.md`.
- m3 (noise of the anonymiser): accepted; *Problem* and the outline for `docs/protocol.md` name the factor.
- m4 (good without buildings): accepted; AC2 names the production at full output of 0, the building count is not
  checked.
