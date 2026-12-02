# Spec: Deficits and surpluses per region

Source: Issue #47
Status: Approved by Lead

## Problem

A player with several islands in a region sees deficits only per island: the overview and the island list count
`Goods in deficit`, an island's goods table shows its deltas ([`web-pages.md`](../../docs/areas/web-pages.md)), and the
good's page charts one good over the region at a time. To learn whether a deficit on one island is matched by a surplus on
another, the player compares every island's rows by hand and cannot see which goods the region as a whole lacks.

## Scenarios

The figures are those of the profile's latest tick, as on the other data pages; a good's figures on an island are those of
the island's first entry of the good. An island is *in deficit* for a good when its delta, rounded as *Number formats* of
`web-pages.md` says, is below 0, and *in surplus* when it is above 0. The region's production, consumption and delta of a
good are each the sum of the raw values over the region's islands that carry that value, as the region chart of the
good's page sums them, rounded once after summing; a rounded region delta below, above or equal to `0.00` decides as the
shown text does.

- S1: Given a profile whose region `Latium` has islands with values in the latest tick, when the user opens the island
  list of `Latium` and follows the link `Goods balance` / `Warenbilanz` next to `All regions`, then the page
  `/profiles/{profile}/sessions/{session}/balance` (the session the region's smallest session GUID) `Goods balance` shows under its heading `Latium · <profile>` (the region a link back to its island list), the banner and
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
  follow it without a reload, as on the other data pages; a stored catalog or icon shows the new names, icons and order
  without a reload, and no trend is read.

## Errors and edge cases

- E1: An address whose profile or session is malformed (parsed as on the island list), whose profile is unknown, or whose
  well-formed session belongs to no region of the profile shows `Not found.` / `Nicht gefunden.`; any session of the region
  shows the region's page. A profile without data, a profile still loading and a failed read show the texts of *Texts of a
  page that shows no figures* of `web-pages.md`, the banner included as there. In every state but the shown table and the
  texts of E2 and E3, the heading and tab title are `Regions` / `Regionen`, as on the other data pages.
- E2: A region none of whose islands has entries in the latest tick shows, instead of the table,
  `No values for this region in the latest tick.` / `Keine Werte für diese Region im letzten Tick.`
- E3: A region with values but no good that AC2 lists shows `No deficits or surpluses in this region.` / `Keine Defizite oder Überschüsse in dieser Region.`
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
- E10: A row can have no island in either cell: three islands at `-0.004` each are in deficit on no island, but sum to
  `-0.012`, shown `-0.01`, so the good is listed as `Deficit` with `–` in both cells. Island A at `-1.004` (`-1.00`) and
  B at `+0.996` (`+1.00`) sum to `-0.008`, shown `-0.01`: `Deficit`, not `Coverable`.
- E11: The island list and the region overview count `Goods in deficit` per island entry, a good carried twice by one island
  included, and add them over the islands; this page counts each good once per region, so the numbers differ.

## Non-functional requirements

- N1: Order: the rows by status (`Deficit`, `Coverable`, `Surplus`), within a status by rounded region delta (the most
  negative first for `Deficit`, otherwise the largest first), then by shown good name (ordinal, letter case ignored), then
  product GUID. The 500 rows of E6 are chosen by status, rounded region delta and product GUID, without the name, so the
  same goods show in both languages. The islands of a cell by their rounded delta, the most negative first under deficit
  and the largest first under surplus, then by island key (session GUID, island ID, area index).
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
- N6: `README.md` and `docs/USER_GUIDE.md` describe the page in English and then in German, so external testers can try it,
  with E11's difference to the `Goods in deficit` counts.

## Acceptance criteria

- AC1: The island list of a region links `Goods balance` / `Warenbilanz` to
  `/profiles/{profile}/sessions/{smallest session GUID}/balance`; the page has the heading `Goods balance` / `Warenbilanz`, the tab title
  `Censio – Goods balance` / `Censio – Warenbilanz`, the line `<region> · <profile>` with the region linking to its island
  list, the banner and the as-of line, and neither a navigation entry nor a `Delete history` button; an address of any
  other session of the region shows the same region (S1, N5).
- AC2: A good is listed exactly when an island of the region is in deficit or in surplus for it or its rounded region delta
  is not `0.00`; its production, consumption and delta are the raw sums of the islands' first entries, rounded once (E10's
  three islands at `-0.004` give a listed `-0.01`), a value no island carries is `–`, and islands without values in the
  latest tick add nothing (S1, E4, E5, E10).
- AC3: The status is `Deficit` when the rounded region delta is below 0, else `Coverable` when an island is in deficit,
  else `Surplus`, with the colours of N2; E10's islands at `-1.004` and `+0.996` give `Deficit` (S2, S3, S4, N2, E10).
- AC4: The island cells list each island in deficit, respectively in surplus, as `<name> (<delta>)` in N1's order, the name
  a link to the good's page of that island, at most 10 then `+<n> more` / `+<n> weitere`, and `–` for none (S2, S3, S4,
  S5, E7, E8).
- AC5: The rows follow N1's order, at most 500 with the line of E6; goods and regions are named and iconed as E8 says, and
  every name is text, never markup (N1, E6, E8, E9).
- AC6: The texts of E1, E2 and E3 show in their cases, in English and German, with the heading and tab title of E1 (E1,
  E2, E3).
- AC7: A stored tick of the profile updates an open page without a reload, and a stored catalog or icon re-renders it with
  the new names, icons and order; a trade-routes notice and a tick of another profile leave it unchanged (S6).
- AC8: The page keeps only the view N4 bounds and logs nothing of its own (N3, N4).
- AC9: `README.md` and `docs/USER_GUIDE.md` describe the page, its statuses, its link and E11's difference in English and
  German (N6, E11).

## Out of scope

- Whether a trade route already moves a good between the listed islands: the trade-routes message carries no goods.
- Balances over time, trends or charts on this page (the good's page charts the region sum), and alerts on a new deficit
  (#52).
- Goods across regions or the whole profile, search for a good (#48), efficiency, economics, workforce (#49 to #51),
  sorting by column and the phone layout (#53).
- A change of the `Goods in deficit` figures (E11).

## Open questions

- Does the balance show on the island list or on a page of its own? Answered: (Lead decision) a page of its own, linked from the
  island list.
- What does "islands that could cover a deficit" mean? Answered: (Lead decision) the islands in surplus of the same good in the same
  region, each with its surplus (S2, S3, AC3). Moving goods between regions is not considered.
- Which unit do the numbers have? Answered: unknown ([`pipe.md`](../../docs/areas/pipe.md), *Residual risks*); no unit is shown.

## Area documents

- A new area document `docs/areas/web-balance.md` (index row in `docs/areas/README.md`): the balance page — its route and
  link, heading, columns, the listing rule, the sums, the statuses, the island cells, order, limits, texts, live updates,
  memory and logging.
- `docs/areas/web-pages.md`: the new route in *Pages and routes* (eight routes) and in *Addresses*, a pointer to
  `web-balance.md`, the link on the island list, and the #47 entry removed from *Not here*. The document stands at 4,986
  words against `AREA_MAX_WORDS` 5,000: the plan moves the trade-routes page into a new area document
  `docs/areas/web-trade-routes.md` first.
- `docs/areas/web-ui.md` (*Texts*): the new texts in English and German; `docs/areas/web-charts.md`: #47 removed from
  *Not here*.
- `.squad/project.md` (*Network exposure*, *Logging and showing external data*): the new route and the page's types.

## Challenge

Devil's Advocate, spec challenge: no major objection, four minor ones.

1. Rounding of the region sums (minor) — accepted: S1 states raw sums rounded once, as the region chart; E10 adds the rows
   with no island in either cell and the `-1.004` / `+0.996` case; AC2 and AC3 name both cases.
2. The `Goods in deficit` counts differ (minor) — accepted: E11 states the difference; N6, AC9 and `web-balance.md` carry it.
3. The route (minor) — accepted: S1 and AC1 name `/profiles/{profile}/sessions/{session}/balance`; E1 adds a session of no
   region as `Not found.` and any session of the region as the region's page.
4. Heading without data, catalog and icon updates (minor) — accepted: E1 and AC6 give `Regions` / `Regionen` as the other
   pages do; S6 and AC7 add the catalog and icon notices.
