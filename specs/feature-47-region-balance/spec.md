# Spec: Deficits and surpluses per region

Source: Issue #47
Status: Draft

## Problem

A player who runs several islands in one region sees today only per island which goods are in deficit: the region
overview and the island list count `Goods in deficit` per island and region, and the goods table of one island shows its
deltas ([`web-pages.md`](../../docs/areas/web-pages.md)). The good's page charts one good summed over the region, but only
from one island's page and one good at a time ([`web-charts.md`](../../docs/areas/web-charts.md)). To learn whether a
deficit on one island is matched by a surplus on another — one a trade route could move over — the player opens every
island and compares the rows by hand, and cannot see at a glance which goods the region as a whole lacks.

## Scenarios

The figures are those of the profile's latest tick, as on the other data pages; a good's figures on an island are those of
the island's first entry of the good. An island is *in deficit* for a good when its delta, rounded as *Number formats* of
`web-pages.md` says, is below 0, and *in surplus* when it is above 0. The region's production, consumption and delta of a
good are each the sum over the region's islands that carry that value, as the region chart of the good's page sums them.

- S1: Given a profile whose region `Latium` has islands with values in the latest tick, when the user opens the island
  list of `Latium` and follows the link `Goods balance` / `Warenbilanz` next to `All regions`, then the page
  `Goods balance` shows under its heading `Latium · <profile>` (the region a link back to its island list), the banner and
  the as-of line, and a table with one row per good of the region that has an island in deficit or in surplus or a
  region delta that is not `0.00`, with the columns (an unlabelled icon column, then) `Good`, `Production`, `Consumption`,
  `Delta`, `Status`, `Islands in deficit`, `Islands in surplus` (German `Ware`, `Produktion`, `Verbrauch`, `Delta`,
  `Status`, `Inseln im Defizit`, `Inseln im Überschuss`).
- S2: Given a good with island A at delta `-2.00` and island B at `+3.00`, when the page shows it, then its row shows the
  region delta `+1.00`, the status `Coverable` / `Ausgleichbar`, `A (-2.00)` under islands in deficit and `B (+3.00)`
  under islands in surplus: B produces more than A lacks.
- S3: Given a good with island A at `-3.00` and island B at `+1.00`, then the row shows `-2.00` and the status
  `Deficit` / `Defizit` in the error colour, with A and B listed as in S2: the region as a whole lacks the good, and B
  covers only part of A's deficit.
- S4: Given a good no island of the region is in deficit for and that has an island in surplus or a region delta above
  `0.00`, then the row shows the status `Surplus` / `Überschuss` in the success colour and `–` under islands in deficit.
- S5: When the user follows an island's name in either island column, then the good's page of that good on that island
  opens, with its chart of the good over the region ([`web-charts.md`](../../docs/areas/web-charts.md)).
- S6: Given the page is open, when the Companion sends a new tick of the profile, then the rows, statuses and island lists
  follow it without a reload, as on the other data pages.

## Errors and edge cases

- E1: An address whose profile or region is malformed or unknown shows `Not found.` / `Nicht gefunden.`; a profile without
  data, a profile still loading and a failed read show the texts of *Texts of a page that shows no figures* of
  `web-pages.md`, the banner included as there.
- E2: A region none of whose islands has entries in the latest tick shows, instead of the table,
  `No values for this region in the latest tick.` / `Keine Werte für diese Region im letzten Tick.`
- E3: A region with values but no good to list (every island's delta of every good rounds to `0.00` or is no value)
  shows `No deficits or surpluses in this region.` / `Keine Defizite oder Überschüsse in dieser Region.`
- E4: An island the latest tick lacks or that has no entries adds nothing and is listed in no row; nothing is shown as
  zero and no older tick is used. A value that is no value adds nothing to its sum; a sum no island carries a value for
  shows `–`. An island delta of `-0.004` shows no deficit, as on the goods table.
- E5: An island that carries a good twice counts with its first entry only, as the charts do; the island's goods table
  still shows both rows.
- E6: More than 500 goods to list: the first 500 in the page's order are shown and `Showing 500 of <n> goods.` /
  `500 von <n> Waren angezeigt.` follows the table.
- E7: More than 10 islands in one island cell: the 10 first in the cell's order are shown, then `+<n> more` /
  `+<n> weitere`.
- E8: Without a catalog, or for a good the catalog lacks, the good is `Good <GUID>` / `Ware <GUID>` without an icon, and
  the region is named as on the island list; an island with an empty name is `Unnamed island` / `Unbenannte Insel`.
- E9: A region, island or good name that looks like markup is shown as text.

## Non-functional requirements

- N1: Order: the rows by status (`Deficit`, `Coverable`, `Surplus`), within a status by region delta (the most negative
  first for `Deficit`, otherwise the largest first), then by shown good name (ordinal, letter case ignored), then product
  GUID. The islands of a cell by their delta, the most negative first under deficit and the largest first under surplus,
  then by shown name and island key.
- N2: Number formats, colours and the good's icon are those of the goods table (`web-pages.md`, *Number formats*, *Island
  detail*); the status `Coverable` takes the text colour, and every status reads by its word without the colour.
- N3: The page is a data page reachable without login like the island list (security area *Network exposure*), shows only
  names and figures the other data pages already show (*Logging and showing external data*), and logs nothing of its own;
  no name, figure or address is logged.
- N4: It reads only the profile's state as the other data pages do (held state or the one gated read), no history and no
  trend; after building its view it keeps at most the 500 shown rows with at most 10 islands per cell and holds no
  reference to the profile state. Building the view is one pass over the region's entries of the latest tick.
- N5: No new setting, stored data or contract change; desktop browsers, both languages and both themes as the frame
  ([`web-ui.md`](../../docs/areas/web-ui.md)); no navigation entry of its own and no `Delete history` button.
- N6: `README.md` and `docs/USER_GUIDE.md` describe the page in English and then in German, so external testers can try it.

## Acceptance criteria

- AC1: The island list of a region links `Goods balance` / `Warenbilanz` to the region's balance page at an address of the
  profile and a session of the region; the page has the heading `Goods balance` / `Warenbilanz`, the tab title
  `Censio – Goods balance` / `Censio – Warenbilanz`, the line `<region> · <profile>` with the region linking to its island
  list, the banner and the as-of line, and neither a navigation entry nor a `Delete history` button (S1, N5).
- AC2: A good is listed exactly when an island of the region is in deficit or in surplus for it or its rounded region delta
  is not `0.00`; its production, consumption and delta are the sums of S1's rule over the islands' first entries, a value
  no island carries is `–`, and islands without values in the latest tick add nothing (S1, E4, E5).
- AC3: The status is `Deficit` when the rounded region delta is below 0, else `Coverable` when an island is in deficit,
  else `Surplus`, with the colours of N2 (S2, S3, S4, N2).
- AC4: The island cells list each island in deficit, respectively in surplus, as `<name> (<delta>)` in N1's order, the name
  a link to the good's page of that island, at most 10 then `+<n> more` / `+<n> weitere`, and `–` for none (S2, S3, S4,
  S5, E7, E8).
- AC5: The rows follow N1's order, at most 500 with the line of E6; goods and regions are named and iconed as E8 says, and
  every name is text, never markup (N1, E6, E8, E9).
- AC6: The texts of E1, E2 and E3 show in their cases, in English and German (E1, E2, E3).
- AC7: A stored tick of the profile updates an open page without a reload; a trade-routes notice and a tick of another
  profile leave it unchanged (S6).
- AC8: The page keeps only the view N4 bounds and logs nothing of its own (N3, N4).
- AC9: `README.md` and `docs/USER_GUIDE.md` describe the page, its statuses and its link in English and German (N6).

## Out of scope

- Whether a trade route already moves a good between the listed islands: the trade-routes message carries no goods.
- Balances over time, trends or charts on this page (the good's page charts the region sum), and alerts on a new deficit
  (#52).
- Goods across regions or the whole profile, search for a good (#48), efficiency, economics, workforce (#49 to #51),
  sorting by column and the phone layout (#53).
- A change of the `Goods in deficit` figures of the region overview and the island list.

## Open questions

- Does the balance show on the island list or on a page of its own? Answered: (Lead decision) a page of its own, linked from the
  island list; the island list keeps its size and reads, and the balance needs no trend read.
- What does "islands that could cover a deficit" mean? Answered: (Lead decision) the islands in surplus of the same good in the same
  region, each with its surplus, beside the islands in deficit; `Coverable` says that their surpluses together reach at
  least what the deficits lack (a rounded region delta of 0 or above). Moving goods between regions is not considered.
- Which goods are listed? Answered: (Lead decision) those with an island in deficit or in surplus or a region delta other than
  `0.00` (AC2); balanced goods are left out, since the page is about deficits and surpluses.
- Which unit do the numbers have? Answered: unknown ([`pipe.md`](../../docs/areas/pipe.md), *Residual risks*); the page, like the goods table,
  shows the numbers without a unit.

## Area documents

- A new area document `docs/areas/web-balance.md` (index row in `docs/areas/README.md`): the balance page — its route and
  link, heading, columns, the listing rule, the sums, the statuses, the island cells, order, limits, texts, live updates,
  memory and logging.
- `docs/areas/web-pages.md`: the new route in *Pages and routes* (eight routes) and in *Addresses*, a pointer to
  `web-balance.md`, the link on the island list, and the #47 entry removed from *Not here*. The document stands at 4,986
  words against `AREA_MAX_WORDS` 5,000, so the plan makes room (a split) before it adds to it.
- `docs/areas/web-ui.md` (*Texts*): the new texts in English and German; `docs/areas/web-charts.md`: #47 removed from
  *Not here*.
- `.squad/project.md` (*Network exposure*, *Logging and showing external data*): the new route and the page's types.

## Challenge notes

Devil's Advocate, mode `spec`: /home/user/Censio/specs/feature-47-region-balance/spec.md

The spec mostly holds up. I checked these claims against the code and docs and found them correct:
- `docs/areas/web-pages.md` has 4,986 words against `AREA_MAX_WORDS` 5000 (`.squad/tools/squad_settings.py:50`).
- There are seven routes today (web-pages.md:16-26), so the new one makes eight.
- The `All regions` link is on the island list (web-pages.md:64).
- The region chart adds up the islands' first entries, and an island without the value adds nothing (web-charts.md:78-80).
- The good-page route can take any island/good pair (web-pages.md:24, 272-275).
- Nothing like this page exists yet: #47 appears under *Not here* in web-pages.md:356 and web-charts.md:293.

I found no major objections and four minor ones.

1. **minor – Say whether the region delta is summed before or after rounding, and test the edge cases.** The two documents the spec relies on disagree:
   - web-pages.md:133 says "a delta is rounded to two decimals … before anything is derived from it", which reads as summing the rounded island deltas.
   - S1 says to sum "as the region chart of the good's page sums them", and that chart adds the raw values (web-charts.md:78-80).

   The two readings give different results. Island A at -1.004 (shown `-1.00`) and B at +0.996 (shown `+1.00`):
   - Summing raw values gives -0.008, which rounds to `-0.01`, so the status is `Deficit`.
   - Summing rounded values gives `0.00`, so the status is `Coverable`.

   Two islands at -0.004 each:
   - Summing raw values lists the good as `Deficit` with `–` in both island cells.
   - Summing rounded values does not list the good at all.

   As written, AC2 and AC3 pass with either build. Instruction for the Lead:
   - State in S1 that the region's production, consumption and delta are sums of the raw values, rounded once after summing, as the region chart does. (Or pick the other rule, but state it.)
   - Add an edge case for a `Deficit` or `Surplus` row with no island in either cell.
   - Add these two cases to AC2 and AC3 so a test pins the rule.

2. **minor – Explain in the docs that the island list counts deficits differently.** The island list's `Goods in deficit` counts every entry, duplicate goods included: `GoodsInDeficit = island.Entries.Count(entry => entry.Delta is { } delta && PageFormat.Round(delta) < 0)` (`/home/user/Censio/src/Censio.Server/ProfileViewBuilder.cs:193`). The region overview adds those counts up per island (`ProfileViewBuilder.cs:172`), so its figure counts island-good pairs. The new page counts goods by first entry (E5).
   - An island that carries a good twice therefore shows a higher deficit count on the island list than on the balance page.
   - A region's `Goods in deficit` is never the number of `Deficit` and `Coverable` rows.

   The spec rightly keeps those figures unchanged (*Out of scope*). Instruction: in `web-balance.md` and in the README and user guide text (N6/AC9), say that the island list and region overview count deficits per island entry, while this page counts each good once per region, so the numbers can differ.

3. **minor – Name the route.** AC1 says only "an address of the profile and a session of the region". Users can bookmark and copy this address, and *Addresses* (web-pages.md:268-276) checks addresses segment by segment, so the spec should fix it. Instruction: name the route in S1 and AC1 (for example `/profiles/{profile}/sessions/{session}/balance`, parsed as on the island list, with the region addressed by its smallest session GUID as in web-pages.md:30). Add to E1 that a well-formed session of no region of the profile is `Not found.`.

4. **minor – Cover the no-data heading and the catalog and icon updates.**
   - Heading: other pages switch their heading and tab title to `Regions` / `Regionen` while they show no data, a loading text or an error text (web-pages.md:32-35). E1 and AC1 do not say what this page shows in those states. Instruction: say the page follows that rule (or name its own heading) in E1, and test it under AC6.
   - Updates: a stored catalog or icon updates an open page without a reload and rebuilds its view (web-pages.md:183-188). A catalog changes the shown good names, which feed N1's order and E8's fallback. AC7 tests only ticks, trade-routes notices and ticks of another profile. Instruction: add to S6 and AC7 that a stored catalog or icon re-renders the page with the new names, icons and order, without reading trends.
