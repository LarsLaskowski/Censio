# Spec: Show a deficit as covered when trade routes supply enough of the good

Source: Issue #346
Status: Draft

## Problem

A player who runs specialised islands sees a good in deficit on every island that lives on imports, also where the
supplying islands produce more than enough. `Delivered by` names the route, but not whether the supply suffices, so a
real shortage is lost among deficits that are none. In the recorded sample (`protocol-3-trade-routes.jsonl`, latest
entries of each island) 165 goods are in deficit, a route unloads 70 of them, and by the rule below 40 are covered and
30 are not.

## Scenarios

**Terms.** *Deficit* and *surplus* are a good's delta on an island below and above 0, rounded to two decimals as the
pages show it. An island *supplies* another with a good when a counting route loads the good at the first and unloads
it at the second, directly or over further islands between them. A deficit is *covered* when the surplus of its
suppliers meets it in full, each unit of surplus used once, whichever way the surplus is split among the islands that
draw on it, as long as the split delivers as much as possible in total.

- S1: Given island A with barley at -2.00 and island B at +6.45, and a route that loads barley at B and unloads it at A,
  when the user opens A's page, then the barley row shows the delta `-2.00` in the text colour instead of the error
  colour, and below it in the same cell `Covered by trade route` / `Durch Handelsroute gedeckt`. `Delivered by` is as today.
- S2: Given B has only +1.50, then A's row looks as today: the delta in the error colour, no marker.
- S3: Given A produces part of its need itself, then only the rest, its delta, has to be supplied; a supplier that
  consumes the good gives only its surplus.
- S4: Given two suppliers with +1.20 and +0.80 and A at -2.00, then A is covered: suppliers add up.
- S5: Given one supplier with +3.00 and two islands at -2.00 each, then neither is covered, as the surplus does not
  reach for both. With +4.00 both are. An island a second supplier can relieve is counted so: with a further supplier of
  +1.00 for one of the two, both are covered at +3.00.
- S6: Given B brings the good to a stopover that neither produces nor consumes it, and a second route takes it on to A,
  then A is judged by B's surplus. A stopover with a deficit of its own draws on the same surplus.
- S7: Given the supplier lies in another region or session, then it counts like any other.
- S8: Given covered goods, then `Goods in deficit` on the start page, the region overview and the island list counts only
  the deficits that are not covered.
- S9: Given the user opens the good in the goods search, then each island's row shows colour and marker as in S1. The
  sum rows are as today.
- S10: Given an open page of S1, S8 or S9, when a new tick or a new trade-routes message changes what is covered, then
  the page follows without a reload.

## Errors and edge cases

- E1: A route without ships, or with no more ships than lost ships, does not count. A route with problems, or with some
  ships lost, counts: the data does not say what a problem stops, and the trade routes page shows it. That `ships`
  includes the lost ships is assumed (`docs/protocol.md` confirms only that the lost ships never exceed the ships).
- E2: No trade routes received, or a set that carries no good at any station: no marker, and every figure as today.
  The latest stored set counts whatever its age, as for `Delivered by`.
- E3: Routes that form a loop, load and unload the good at the same island, or name a station twice: the page shows its
  result as usual, and no surplus counts twice.
- E4: A station on an island that neither the profile's island list nor its latest tick holds passes nothing on (an
  island with an empty name is known), as it may belong to someone else. A known
  island the latest tick has no values for has neither surplus nor deficit, but can be a stopover.
- E5: A delta that is no value is neither surplus nor deficit. The entry with product GUID 0 is no good.
- E6: An island that lists a good several times needs the sum of its rows in deficit and has a surplus only when no row is
  in deficit. When covered, each of its rows in deficit has the marker.
- E7: A delta that rounds to `0.00` needs nothing and supplies nothing. A surplus equal to the need covers it.

## Non-functional requirements

- N1: At the bounds of the contract (1,024 routes, 52,428 stations, 116,508 goods, 256 islands with 512 entries each) a
  page still shows its result; the added time and memory are measured and stated in the area document, as for the
  present pages.
- N2: No change of the contract, the database, the configuration or the Companion, and no new log message.
- N3: The marker is text, so its meaning does not rest on the colour.

## Acceptance criteria

- AC1: On the island page a covered deficit shows its delta in the text colour with the marker below it, in the
  page's language; a deficit that is not covered looks as today, and `Delivered by` is unchanged in both cases
  (S1, S2, N3).
- AC2: A deficit is compared by its rounded delta with the rounded surplus of its suppliers, added up over them; an
  equal surplus covers it, and a surplus 0.01 smaller does not (S2, S3, S4, E7).
- AC3: Surplus shared by several islands counts once: the examples of S5 give neither, both and both covered, in every
  order of routes and islands (S5).
- AC4: Supply is followed over one and over several stopovers, a stopover's own deficit drawing on the same surplus,
  and loops, same-island handling and repeated stations end with the right result (S6, E3).
- AC5: A supplier in another region or session counts (S7).
- AC6: A route with no ships, or no more ships than lost ships, supplies nothing; one with problems or some lost ships
  supplies (E1).
- AC7: Without trade routes, or with a set that carries no good, every page shows what it shows today (E2).
- AC8: A station on an unknown island passes nothing on, a known island without values can be a stopover, and a delta
  without a value and product GUID 0 neither need nor supply (E4, E5).
- AC9: A good listed several times on an island follows E6 (E6).
- AC10: `Goods in deficit` on the start page, the region overview and the island list leaves covered deficits out (S8).
- AC11: The goods search marks an island's covered deficit as the island page does and leaves its sum rows as they are
  (S9).
- AC12: An open start page, region overview, island list, island page and goods search follow a new tick and a new
  trade-routes message without a reload (S10).
- AC13: The chart line of an island that counts every negative delta is named `Goods with negative delta` / `Waren mit
  negativem Delta`, its values unchanged (S8).
- AC14: The recorded sample gives 40 covered deficits of 165 (S1, S5).
- AC15: With a profile at the bounds of N1 each page of AC12 shows its result, and the measured time and memory stand in
  the area document (N1).
- AC16: Contract version, database schema, settings and the list of log messages are unchanged (N2).

## Out of scope

- Whether the ships really carry enough: amounts, capacity and travel time are not in the data (record 0135, #349).
  The user guide says that the marker compares production and consumption only.
- Showing the chain of islands behind a delivery, and goods that only pass through an island: #358.
- A deficit the island's own buildings could meet: #354.
- The goods balance: it compares a region's islands without regard to routes, and its statuses keep that meaning.
- Coverage in the history: no past trade routes are stored, so the charts count every negative delta (AC13).

## Open questions

- What does the marker look like? Answered: (Lead) a line of text below the delta, which loses the error colour but
  keeps its number (S1).
- Is there a separate state for "partly covered"? Answered: (Lead) no. The issue wants an insufficient supply to stay a
  deficit, and where islands share a short surplus no data says which of them gets how much. `Delivered by` already
  tells a deficit with a route from one without.
- "Sufficient" without amounts? Answered: (Lead) production against consumption only, as the issue says; the delta is
  generation minus consumption without trade (`docs/protocol.md`).
- Does a covered good still count in `Goods in deficit`, and do other views follow? Answered: (Product Manager,
  2027-01-02) no, it no longer counts on the start page, the region overview and the island list (S8). The marker shows on
  the island page and in the goods search (S1, S9), the goods balance is unchanged, and the island page's chart line keeps
  its values under the new name (AC13).

## Area documents

- `docs/areas/web-coverage.md` (new, as `web-pages.md` and `web-trade-routes.md` are near their word limit): the terms, the
  rule, which routes count, the edge cases, the marker, the limits and measurements.
- `web-trade-routes.md`, `web-pages.md`, `web-goods.md`, `web-charts.md`, `server.md`: the changed figure, colour, line
  name and live updates, each by a pointer to the new document.
- `web-balance.md`: its sentence that the trade-routes message names no goods is wrong since contract version 4; it says
  instead that the status ignores the routes.

## Challenge notes

Mode spec, issue #346, head edb2eb2. The feature rule holds up; I found no reason to change what is built. There are six minor objections, all exact edits or notes for the Lead.

**Checked and confirmed**
- **AC14 and the figures in *Problem*:** I decoded `tests/Censio.Pipe.Tests/Fixtures/protocol-3-trade-routes.jsonl` with a throwaway script (latest frame of each island, last route frame, max-flow per good). It gives 165 deficits, 70 of them unloaded by a route, and 40 covered under "covered in every split that delivers the most".
  - Under "covered in some such split" the result is 51, so AC14 tells the two readings apart.
  - All 57 routes have ships and 0 lost ships, and no station is unknown. AC14 therefore proves nothing about E1 or E4; AC6 and AC8 need their own tests.
- **AC12 is real work:** only the trade routes page, the island page and the island list follow the trade-routes notice today (`DataPageBase.cs:190`, `RegionIslands.razor.cs:107`, `docs/areas/web-pages.md:199-201`). The start page, the region overview and the goods search do not.
- **AC13:** the chart shares `ColumnGoodsInDeficit` with the tables (`TrendChart.razor.cs:176`), so it needs a text of its own.

**Objections**

1. **minor, changes AC15: N1 understates the contract's bound and sets no limit.**
   - The contract bounds a tick at 524,288 entries and pairs in total (`ContractReader.cs:45`), not 512 entries per island. `web-goods.md` (*Measured cost*) already measures 256 islands of 2,048 goods.
   - Stations may name up to 52,428 distinct islands, and `web-trade-routes.md` measures that set as *distinct*.
   - `ProfileViewBuilder.Build` calls `CreateRegions`, which computes the key figures, for every page. The coverage cost therefore also reaches pages outside AC12 unless the plan prevents it.
   - "Measured and stated" passes at any duration.
   - Edit N1. As it stands: "(1,024 routes, 52,428 stations, 116,508 goods, 256 islands with 512 entries each) a page still shows its result; the added time and memory are measured and stated in the area document, as for the present pages." It should read: "(1,024 routes, 52,428 stations, also on as many distinct known islands, 116,508 goods, 256 islands with 2,048 entries each) a page still shows its result; the added time and memory are measured against a ceiling the plan sets, and stated in the area document. A page that shows no coverage does not pay for it, or its added time is measured too."
   - Edit AC15. As it stands: "the measured time and memory stand in the area document (N1)". It should read: "the measured time and memory are within the plan's ceiling and stand in the area document (N1)".

2. **minor, changes AC7: AC7 contradicts AC13.** AC13 renames the chart line on every island page, with or without routes, so a literal AC7 test on the island page would fail on a correct build. Edit AC7. As it stands: "every page shows what it shows today (E2)". It should read: "every page shows what it shows today, apart from the line name of AC13 (E2)".

3. **minor: E4 "does not know by name" is ambiguous.** A known island can have an empty name and is shown as `Unnamed island` (`web-pages.md`, *Island list*). In the code, unknown means the key is missing from the name map (`ProfileViewBuilder.CreateStop`). Edit E4. As it stands: "A station on an island the server does not know by name passes nothing on". It should read: "A station on an island that neither the profile's island list nor its latest tick holds passes nothing on (an island with an empty name is known)".

4. **minor: the spec does not say what happens with old routes.** The stored set has its own receive time and can be older than the tick, for example after another savegame is loaded or when the game stops sending routes. Until now that only affected `Delivered by`; now it also lowers the `Goods in deficit` counts. Add to E2: "The latest stored set counts whatever its age, as for `Delivered by`." State the same under the limits in `web-coverage.md`.

5. **minor: E1 rests on an unconfirmed meaning.** `docs/protocol.md` confirms only that lost ships never exceed ships. It does not say that `ships` includes the lost ones, and the fixture's ship counts are perturbed (`Fixtures/README.md`). The rule is reasonable, but add to E1: "That `ships` includes the lost ships is assumed (`docs/protocol.md` confirms only that the lost ships never exceed the ships)." Word it as an assumption in `web-coverage.md` too.

6. **minor: documents missing from the spec's list.** *Area documents* leaves out the user guide and the decision record. Carry these into the plan:
   - **`docs/USER_GUIDE.md`, English and German:**
     - *Start page*: "`Goods in deficit` counts a good once for each island that lacks it" becomes untrue.
     - *Regions and islands*: "delta (red for a deficit, …)" becomes untrue.
     - *Goods balance*: the reason its rows differ from the counts now also includes covered deficits.
     - *Goods search*: add the marker.
     - *Charts*: the line name changes, also in the alt text of `web-island-goods.png` (lines 349 and 786). Check whether that image shows the old name and must be generated again (record 0121).
   - **Decision record:** 0137 is released (its commit is in v1.2.0), so it cannot be edited. Write a new record that names 0137 under *Supersedes* and says what it amends. Its sentence "The link says that a route is set up to unload the good, never that it brings enough" stays true of the link. The new record adds that the marker compares production and consumption only.
