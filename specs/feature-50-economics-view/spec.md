# Spec: Economics view

Source: Issue #50
Status: Draft

## Problem

A player who wants to know what their buildings cost and earn has no page for it. Every entry of a tick carries the
game's maintenance, income and profit of a good on an island ([`docs/protocol.md`](../../docs/protocol.md),
*AreaProductionStatistics*), and the server stores and holds them, but no web page shows them: only the Companion's
diagnostics window lists them, one raw row per entry. Nothing sums them per island or per region or shows where the
largest losses are.

"Chain" in the issue means one good with its buildings, as on the efficiency page
([`web-efficiency.md`](../../docs/areas/web-efficiency.md)): the catalog holds no recipes.

## Scenarios

- S1: Given a profile whose latest tick has entries for the islands of a region, when the player opens that region's
  island list, then after `All regions · Goods balance · Efficiency` there is ` · ` and the link `Economics` /
  `Wirtschaft` to the economics of the region's smallest session GUID. Following it, the page
  `/profiles/{profile}/sessions/{session}/economics` shows, top to bottom: the heading `Economics` / `Wirtschaft` (tab
  title `Censio – Economics` / `Censio – Wirtschaft`), the line `<region> · <profile>` (the region a link to its island
  list), the Companion banner and the as-of line of the latest tick, the region total line, the table of islands and the
  table of goods. Route and address follow the efficiency page
  ([`web-efficiency.md`](../../docs/areas/web-efficiency.md), *Route and link*).
- S2: Given the page of S1, the table of goods has one row per island and good (every island's first entry of each good,
  an entry with building count 0 included), with the columns: an unlabelled icon column, `Good`, `Island`,
  `Maintenance`, `Income`, `Profit`, `Buildings` (German `Ware`, `Insel`, `Unterhalt`, `Einkommen`, `Gewinn`,
  `Gebäude`). `Maintenance` is the entry's maintenance and `Profit` its profit, whole numbers with grouped thousands
  as the game reports them; `Income` is the entry's income, two decimals with grouped thousands as production on the
  goods table; `Buildings` the building count as on the goods table. The profit is the game's value, never recomputed
  from income and maintenance. Good and island names, icons and links are those of the efficiency page.
- S3: Given a profit below 0 in a row, an island sum or the region total, it shows with its minus sign (`-30`,
  German `-30`) in the palette's `Error` colour in the light and the dark theme, so the sign carries the meaning
  without the colour, as the delta on the goods table ([`web-pages.md`](../../docs/areas/web-pages.md), *Number
  formats*); a profit of 0 or above shows without a sign in the text colour.
- S4: Given the page of S1, the table of islands has the columns `Island`, `Maintenance`, `Income`, `Profit` (German
  `Insel`, `Unterhalt`, `Einkommen`, `Gewinn`), one row per island of the region with entries in the latest tick; each
  figure is the sum of that column over all rows of the island's goods, the rows beyond the 500 shown (E5) included.
  Maintenance and profit are summed as whole numbers without overflow, income from the raw values without narrowing and
  rounded once, after summing, for display. The island's name links to the island detail.
- S5: Given the page of S1, the region total line above the tables is `Region total: maintenance <m>, income <i>,
  profit <p>` / `Summe der Region: Unterhalt <m>, Einkommen <i>, Gewinn <p>`, the same sums over all rows of all
  islands of the region, formatted as S2 and S3.
- S6: Given the rows of S2, they are ordered by profit, the lowest (the largest loss) first; ties by island name, then
  good name (both as shown, ordinal, letter case ignored), then island key (session GUID, island ID, area index), then
  product GUID. The islands are ordered by their profit sum, the lowest first, then by island name as shown, then island
  key.
- S7: Given the page is open, when a tick of its profile is stored, or a catalog or an icon, then the page shows the new
  figures, names, icons and order without a reload; a trade-routes notice or a tick of another profile leaves it
  unchanged.
- S8: Given the German language is chosen, every text of the page is German and the numbers show German grouping and
  decimals (`1.234`, `1.234,50`).

## Errors and edge cases

- E1: An entry whose income is no value (the Companion sends a non-finite income as no value,
  [`contract.md`](../../docs/areas/contract.md)) shows `–` as its `Income` and adds nothing to the income sums; its
  maintenance and profit still count. Maintenance, profit and building count are integers in the contract and always
  carry a value.
- E2: An island none of whose rows has an income shows `–` as its income sum; a region none of whose rows has one shows
  `income –` / `Einkommen –` in the total line. A sum over some values is the sum of those, as the goods balance does
  ([`web-balance.md`](../../docs/areas/web-balance.md), *What is listed*).
- E3: An entry with building count 0 is a row and shows `0` as `Buildings` and the maintenance, income and profit the
  game reports for it (a value, never `–`, unless E1 applies); it is no special case in sums or order.
- E4: An island that carries a good twice counts with its first entry only, in the table of goods and in the sums, as the
  goods balance and the efficiency do.
- E5: More than 500 rows of goods: the 500 with the lowest profit show (ties by island key and product GUID, without
  names, so both languages show the same rows), ordered as S6, followed by `Showing 500 of <n> rows.` /
  `500 von <n> Zeilen angezeigt.`, `<n>` all rows of the region.
- E6: A negative maintenance (the contract does not bound its sign, though the game never sent one,
  [`docs/protocol.md`](../../docs/protocol.md)) is shown and summed as it is, without a colour.
- E7: A region none of whose islands has entries in the latest tick shows `No values for this region in the latest
  tick.` / `Keine Werte für diese Region im letzten Tick.` instead of the total line and the tables, under the heading
  `Economics` / `Wirtschaft`.
- E8: A page loading, a failed read, a profile without data, an address that is malformed or names an unknown profile or
  a session of no region of the profile: the texts of [`web-pages.md`](../../docs/areas/web-pages.md) (*Texts of a page
  that shows no figures*) with the heading `Regions` / `Regionen`; the address is not echoed. The address of any
  session of the region shows the same region.
- E9: An island with an empty name shows `Unnamed island` / `Unbenannte Insel`; a good the catalog lacks shows
  `Good <GUID>` / `Ware <GUID>` without an icon. Every name is shown as text, never as markup.

## Non-functional requirements

- N1: The figures are those of the profile's latest tick only; the page reads no older tick, no history and no trend.
- N2: The page reads only through the page reader, as every data page; its view is built only for a page that asks for
  it, holds at most 500 rows of goods plus one set of sums per island of the region and the region total, and holds no
  reference to the profile state or the tick. The cost of a build on the largest tick the contract allows is measured
  and stated, as for the efficiency ([`web-efficiency.md`](../../docs/areas/web-efficiency.md), *Limits and errors*).
- N3: The route is reachable without login like every data page (security area *Network exposure*); the page and its
  builder log nothing, and no name, figure or address is logged.
- N4: No new setting, stored data, contract change or Companion change.
- N5: No number is formatted with a culture; the texts live in the web UI's own table
  ([record 0072](../../docs/decisions/0072-web-ui-texts-from-an-own-table-without-culture-data.md)).

## Acceptance criteria

- AC1: For the entries of a tick from the pipe fixtures, each row's `Maintenance`, `Income`, `Profit` and `Buildings`
  show the entry's maintenance, income, profit and building count of the latest tick, formatted as S2 (S2, N1).
- AC2: Each island's maintenance, income and profit sums, and the region total's, equal the sums of those values over
  all its first entries, rows beyond the 500 shown included; the profit sum is the sum of the game's profits, not
  income minus maintenance; maintenance and profit sums do not overflow and the income sum is rounded once after summing
  (S4, S5, E4, E5).
- AC3: An entry with building count 0 shows `0` buildings and its reported values; an income that is no value shows
  `–` and adds nothing to a sum, and a sum without any income value shows `–` (E1, E2, E3).
- AC4: A negative profit in a row, an island sum or the region total shows its minus sign and the `Error` colour in the
  light and the dark theme; a profit of 0 or above and every maintenance show in the text colour (S3, E6).
- AC5: The rows and islands are ordered as S6, and more than 500 rows keep the 500 of E5 with its line (S6, E5).
- AC6: The page shows the heading, tab title, region line, banner, as-of line, region total line, the link from the
  island list, and the texts of E7–E9 in English and German, with numbers as S8 (S1, S5, S8, E7, E8, E9).
- AC7: A stored tick, catalog or icon of the profile updates the open page without a reload; a trade-routes notice or a
  tick of another profile does not (S7).
- AC8: `docs/USER_GUIDE.md` names, in English and German, the page and its columns, says that the profit is the game's
  own value, and that the unit (per minute) is assumed from the game's reference names, no source stating it.
- AC9: The view holds at most 500 rows of goods and the sums per island and region, no reference to the profile state or
  the tick, is built only for a page that asks for it, and its build cost on the largest tick the contract allows is
  measured; the page and its builder log nothing; no setting, stored data or contract changes (N2, N3, N4, N5).

## Out of scope

- Profit over time (trends), currency conversion, recipes and input/output production chains (the issue excludes them).
- Sorting by another column, filters, alerts, a navigation entry, a `Delete history` button on the page.
- A building count sum per island or region (the issue asks for the sums of maintenance, income and profit only).
- The island list's and the region overview's own figures, which stay unchanged apart from the new link.

## Open questions

- Which entries become rows? Answered: (Lead, from the issue's AC3) every island's first entry of each good, those with
  building count 0 included, as on the efficiency page.
- Which values can be missing? Answered: (code) only income: `ContractTickEntry` carries maintenance, profit and
  building count as `int`, income as `float?`, the Companion sending a non-finite income as no value; the issue's
  "values a tick does not carry" therefore means income, and an island without a good is no row (as on the efficiency).
- One table for the region or a section per island? Answered: (Lead) one table of goods over the region, so "largest
  loss first" compares across islands, plus a table of islands for the sums and the total line on top, the layout of the
  efficiency page; the Product Manager sees it at spec approval.
- How is a deficit marked without colour alone? Answered: (Lead) by the minus sign, with the `Error` colour that meets
  4.5:1 on surface in both themes ([`web-ui.md`](../../docs/areas/web-ui.md), *Contrast*), the rule the goods table's
  delta already follows; a positive profit gets no colour, as the issue names only a deficit.
- Number formats? Answered: (Lead) integers as counts, income (a float) as production.
- Page name? Answered: (Lead) `Economics` / `Wirtschaft`, route segment `economics`; the Product Manager sees it at spec
  approval.

## Area documents

- `docs/areas/web-economics.md` (new): route and link, heading and layout, the total line, the two tables and their
  columns, number formats and the deficit marking, the sums and the `–` cases, order and the 500-row cap, texts in both
  languages, live updates, memory with the measured build cost, logging.
- `docs/areas/web-pages.md`: the route in *Pages and routes*, the headings list, the link in *Island list*, a pointer
  section like *Efficiency*, and the area in its *Not here*.
- `docs/areas/README.md`: the index row of the new area, and the new area in the *Not here* of `web-pages`.

## Challenge notes

I challenged spec.md in `/home/user/Censio/specs/feature-50-economics-view/spec.md` once, in mode `spec`. It holds up: I found no major objections and two minor ones.

**Claims I checked against the code and documents (all hold):**
- **Data types.** In `ContractTickEntry`, maintenance, profit and building count are `int` and income is `float?` (`src/Censio.Contracts/ContractTickEntry.cs:48,53,58`). `ContractRules.IsAllowed` accepts only null or a finite value (`src/Censio.Contracts/ContractRules.cs:95-97`). So E1's statement that only income can be missing is correct.
- **Maintenance sign.** `docs/protocol.md:77` gives maintenance as "never negative, confirmed (sign)", and `docs/protocol.md:79` gives profit as within 1 of income minus maintenance. This matches E6 and the rule never to recompute profit.
- **Formatters already exist.**
  - `PageFormat.Number` gives a whole number with grouped thousands and is already used for the trade-routes counts.
  - `PageFormat.Count` (no grouping) is what the goods table uses for buildings.
  - `PageFormat.Rate(double?)` rounds to two decimals, midpoint away from zero, and turns negative zero into 0 (`src/Censio.Server/PageFormat.cs:37-53,129-143,207-215`).
  - So the formats in S2 and S4 can be built without anything new.
- **Island list link.** The links "Goods balance · Efficiency" sit in `src/Censio.Server/Components/Pages/RegionIslands.razor:11-14`, and `RegionPage` has only `Balance` and `Efficiency`. The S1 link fits the existing pattern.
- **Not a duplicate.** No web page shows maintenance, income or profit today; only the Companion diagnostics window does. `docs/areas/web-pages.md:324` lists Economics as later feature #50.
- **Copied patterns.** Layout, 500-row cap, tie order, live updates and memory follow `docs/areas/web-efficiency.md` consistently. The Error colour meets 4.5:1 on surface in both themes (`docs/areas/web-ui.md:97,109`).
- **Fixtures.** The pipe fixtures (`tests/Censio.Pipe.Tests/Fixtures/*.jsonl`) are already used by `tests/Censio.Server.Tests` (`PageReaderTests.cs`, `TrendFixture.cs`), so AC1 can be tested.

**Objections:**

1. `minor`: AC2 could pass on a build that recomputes profit.
   - **Why:** real entries carry a profit within 1 of income minus maintenance (`docs/protocol.md:79`), and the anonymiser keeps it that way (`src/Censio.Pipe/PipeFrameAnonymiser.cs:799-809`). A build that computes profit as income minus maintenance and rounds it to a whole number can therefore match the fixture values.
   - **Instruction for the Tester:** test the "game's value, not recomputed" part of AC2 with a synthetic entry whose profit is clearly not income minus maintenance (for example profit 7 with income 30.4 and maintenance 20). Also use an entry with income `null` and a non-zero profit. Assert that the row, the island sum and the region total show and add the given profit.

2. `minor`: the spec departs from the wording of the issue's AC2 without saying so.
   - **Why:** the issue says "Island and region sums equal the sum of the listed rows". The spec (S4, E5, AC2) includes the rows beyond the 500 shown and rounds income once after summing. With more than 500 rows, or after cent rounding, a reader adding up the listed rows gets a different total.
   - **Instruction for the Lead:** keep the behavior, which is the same as the efficiency and goods balance pages. Add an `Answered:` open question that names this difference from the issue's AC2, so the Product Manager sees it at spec approval. Have `docs/USER_GUIDE.md` (AC8) say that the sums cover all of the region's goods, including rows that are not listed, and are rounded once.
