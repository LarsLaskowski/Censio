# Spec: Show a deficit as covered when trade routes supply enough of the good

Source: Issue #346
Status: Approved by Lead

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
- E8: A good for which an island's need or surplus passes 10,000,000,000 per minute is not judged: its deficits stay
  deficits.

## Non-functional requirements

- N1: At the bounds of the contract (1,024 routes, 52,428 stations, also on as many distinct known islands, 116,508 goods,
  256 islands with 2,048 entries each) a page still shows its result; the added time and memory are measured against a
  ceiling the plan sets, and stated in the area document. A page that shows no coverage does not pay for it.
- N2: No change of the contract, the database, the configuration or the Companion, and no new log message.
- N3: The marker is text, so its meaning does not rest on the colour.

## Acceptance criteria

- AC1: On the island page a covered deficit shows its delta in the text colour with the marker below it, in the
  page's language; a deficit that is not covered looks as today, and `Delivered by` is unchanged in both cases
  (S1, S2, N3).
- AC2: A deficit is compared by its rounded delta with the rounded surplus of its suppliers, added up over them; an
  equal surplus covers it, and a surplus 0.01 smaller does not (S2, S3, S4, E7). A good
  beyond the limit of E8 stays a deficit (E8).
- AC3: Surplus shared by several islands counts once: the examples of S5 give neither, both and both covered, in every
  order of routes and islands (S5).
- AC4: Supply is followed over one and over several stopovers, a stopover's own deficit drawing on the same surplus,
  and loops, same-island handling and repeated stations end with the right result (S6, E3).
- AC5: A supplier in another region or session counts (S7).
- AC6: A route with no ships, or no more ships than lost ships, supplies nothing; one with problems or some lost ships
  supplies (E1).
- AC7: Without trade routes, or with a set that carries no good, every page shows what it shows today,
  apart from the line name of AC13 (E2).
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
- AC15: With a profile at the bounds of N1 each page of AC12 shows its result, the measured time and memory are within the
  plan's ceiling and stand in the area document, and a page that shows no coverage derives none (N1).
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
- `docs/USER_GUIDE.md` (English and German) says what the marker and the counts mean. A new record amends record 0137, which
  is released.

## Challenge

Six minor objections of the Devil's Advocate, no major one.

1. N1 understated the contract's bound and set no limit: accepted. N1 and AC15 name the real bounds and a ceiling, and
   pages without coverage derive none.
2. AC7 contradicted AC13: accepted, AC7 excepts the line name.
3. "Does not know by name" was ambiguous: accepted, E4 reworded.
4. Nothing was said about old routes: accepted, E2 says the latest stored set counts whatever its age.
5. E1 rests on an unconfirmed meaning: accepted, E1 names the assumption, and the area document will too.
6. The user guide and a decision record were missing: accepted, added to *Area documents*; the plan lists the sentences.

Found while planning: amounts are compared as whole hundredths, so a bound is needed; E8 states it and AC2 covers it.
