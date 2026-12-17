# Spec: Efficiency view

Source: Issue #49
Status: Draft

## Problem

A player who wants to know where buildings run below their potential has no page for it. The island detail shows each
good's average productivity, one island at a time ([`web-pages.md`](../../docs/areas/web-pages.md), *Island detail*),
but the perfect generation the tick carries for every entry (the amount at full productivity,
[`docs/protocol.md`](../../docs/protocol.md)) is shown nowhere on the server, and nothing compares islands or goods
across a region. Finding the weakest goods means opening every island and reading numbers side by side.

"Chain" in the issue means one good with its buildings: the catalog holds no recipes
([`game-catalog.md`](../../docs/areas/game-catalog.md)), so the page shows no input/output chains.

## Scenarios

- S1: Given a profile whose latest tick has entries for the islands of a region, when the player opens that region's
  island list, then after `All regions · Goods balance` there is ` · ` and the link `Efficiency` / `Effizienz`. When the
  player follows it, the page `/profiles/{profile}/sessions/{session}/efficiency` shows, top to bottom: the heading
  `Efficiency` / `Effizienz` (tab title `Censio – Efficiency` / `Censio – Effizienz`), the line `<region> · <profile>`
  (the region a link to its island list), the Companion banner and the as-of line of the latest tick, the line
  `Productivity of the region: <p>` / `Produktivität der Region: <p>`, the table of islands and the table of goods.
- S2: Given the page of S1, the table of goods has one row per island and good, with the columns: an unlabelled icon
  column, `Good`, `Island`, `Production`, `Perfect production`, `Efficiency`, `Productivity`, `Buildings` (German
  `Ware`, `Insel`, `Produktion`, `Optimale Produktion`, `Effizienz`, `Produktivität`, `Gebäude`). `Production` is the
  entry's generation, `Perfect production` its perfect generation, both formatted as production on the goods table;
  `Efficiency` is 100 × generation / perfect generation, computed from the raw values and rounded once to a whole
  percent; `Productivity` is the entry's average productivity and `Buildings` its building count, both as on the goods
  table. The good's name and icon are those of the goods table and the name links to the good's page on that island;
  the island's name links to the island detail.
- S3: Given the rows of S2, they are ordered by rounded `Efficiency`, the lowest first; rows whose `Efficiency` is `–`
  come last. Ties are ordered by island name, then good name (both as shown, ordinal, letter case ignored), then island
  key (session GUID, island ID, area index), then product GUID.
- S4: Given an entry whose generation is above its perfect generation (the game's perfect generation is not an upper
  bound), its `Efficiency` shows the value above 100 %, e.g. `112%`, not capped.
- S5: Given the page of S1, the table of islands has the columns `Island`, `Productivity` (German `Insel`,
  `Produktivität`), one row per island of the region with entries in the latest tick. An island's productivity is
  100 × the sum of the summed productivity over the sum of the building counts of its goods' rows, rounded once to a
  whole percent; the region's productivity in the line of S1 is the same over all rows of the region. The islands are
  ordered by rounded productivity, the lowest first, `–` last, then by island name, then island key.
- S6: Given the page is open, when a tick of its profile is stored, or a catalog or an icon, then the page shows the new
  figures, names, icons and order without a reload; a trade-routes notice or a tick of another profile leaves it
  unchanged.
- S7: Given the German language is chosen, every text of the page is German and the percent figures show as `87 %`.

## Errors and edge cases

- E1: An entry with perfect generation 0 (every entry with building count 0 has it, and some with buildings,
  [`docs/protocol.md`](../../docs/protocol.md)), below 0, or no value, or with a generation that is no value: its
  `Efficiency` shows `–`; nothing divides by zero.
- E2: An island with the sum of building counts 0 over the rows that count shows `–` as its productivity; a region whose
  islands all do shows `Productivity of the region: –`.
- E3: An entry whose summed productivity is no value adds neither its summed productivity nor its building count to the
  island's and the region's productivity; its row still shows. An entry whose average productivity or another shown
  value is no value shows `–` in that cell.
- E4: An island that carries a good twice counts with its first entry only, in the table of goods and in the
  productivity (as the goods balance, [`web-balance.md`](../../docs/areas/web-balance.md)).
- E5: More than 500 rows of goods: the 500 with the lowest rounded `Efficiency` show (`–` last, ties by island key and
  product GUID, without names, so both languages show the same rows), ordered as S3, followed by
  `Showing 500 of <n> rows.` / `500 von <n> Zeilen angezeigt.`, `<n>` all rows of the region.
- E6: A region none of whose islands has entries in the latest tick shows `No values for this region in the latest
  tick.` / `Keine Werte für diese Region im letzten Tick.` instead of the line and the tables, under the heading
  `Efficiency` / `Effizienz`.
- E7: A page loading, a failed read, a profile without data, an address that is malformed or names an unknown profile or
  a session of no region of the profile: the texts of [`web-pages.md`](../../docs/areas/web-pages.md) (*Texts of a page
  that shows no figures*) with the heading `Regions` / `Regionen`; the address is not echoed. The address of any
  session of the region shows the same region, as on the balance.
- E8: An island with an empty name shows `Unnamed island` / `Unbenannte Insel`; a good the catalog lacks shows
  `Good <GUID>` / `Ware <GUID>` without an icon. Every name is shown as text, never as markup.

## Non-functional requirements

- N1: The figures are those of the profile's latest tick only; the page reads no older tick, no history and no trend.
- N2: The page reads only through the page reader, as every data page; its view is built only for a page that asks for
  it, holds at most 500 rows of goods plus one figure per island of the region, and holds no reference to the profile
  state or the tick. The cost of a build on the largest tick the contract allows is measured and stated, as for the
  balance ([`web-balance.md`](../../docs/areas/web-balance.md), *Limits and errors*).
- N3: The route is reachable without login like every data page (security area *Network exposure*); the page and its
  builder log nothing, and no name, figure or address is logged.
- N4: No new setting, stored data, contract change or Companion change.
- N5: No number is formatted with a culture; the texts live in the web UI's own table
  ([record 0072](../../docs/decisions/0072-web-ui-texts-from-an-own-table-without-culture-data.md)).

## Acceptance criteria

- AC1: For the entries of a tick from the pipe fixtures, each row's `Production` and `Perfect production` show the
  entry's generation and perfect generation, and its `Efficiency` is 100 × generation / perfect generation computed in
  `double` from the raw values and rounded once to a whole percent, midpoint away from zero, from the latest tick only (S2, N1).
- AC2: An entry with perfect generation 0, below 0 or no value, or with no generation, shows `–` as `Efficiency`, sorts
  after every row with a value, and no division by zero happens (E1, S3).
- AC3: A generation above the perfect generation shows its `Efficiency` above 100 %, not capped (S4).
- AC4: An island's productivity equals 100 × the sum of summed productivity over the sum of building counts of its rows
  whose summed productivity is a value, rounded once; the region's the same over all its rows; a sum of building counts
  of 0 shows `–` (S5, E2, E3, E4).
- AC5: The rows are ordered as S3, the islands as S5, and more than 500 rows keep the 500 of E5 with its line (S3, E5).
- AC6: The page shows the heading, tab title, region line, banner, as-of line, the link from the island list, and the
  texts of E6–E8 in English and German, with percent figures as S7 (S1, S7, E6, E7, E8).
- AC7: A stored tick, catalog or icon of the profile updates the open page without a reload; a trade-routes notice or a
  tick of another profile does not (S6).
- AC8: `docs/USER_GUIDE.md` explains, in English and German, the page, its columns, that `Efficiency` can exceed
  100 % because the perfect generation is no upper bound, and that the game's unit of generation is not known (it is
  assumed per minute).
- AC9: The view holds at most 500 rows of goods and one figure per island, no reference to the profile state or the
  tick, is built only for a page that asks for it, and its build cost on the largest tick the contract allows is
  measured; the page and its builder log nothing; no setting, stored data or contract changes (N2, N3, N4, N5).

## Out of scope

- Recipes, input/output production chains, trends of efficiency over time and links to the trend charts (the issue
  leaves them to later issues).
- Sorting by another column, filters, alerts, a navigation entry, a `Delete history` button on the page.
- The island list's and the region overview's own figures, which stay unchanged.

## Open questions

- Which entries become rows? Answered: (Lead, from the issue) every island's first entry of each good, those with
  building count 0 included; they show `–` and sort last (the issue's AC2 names "no buildings").
- One table for the region or a section per island? Answered: (Lead) one table of goods for the region, so "lowest ratio
  first" compares across islands, plus a table of islands for the per-island productivity; the Product Manager sees the
  layout at spec approval.
- How is the ratio rounded? Answered: (Lead) to a whole percent like the productivity
  ([`web-pages.md`](../../docs/areas/web-pages.md), *Number formats*), once, from the raw values.
- What is a row cap? Answered: (Lead) 500 rows, as the goods table and the balance.

## Area documents

- `docs/areas/web-efficiency.md` (new): route and link, heading and layout, the two tables and their columns, the
  ratio and the weighted productivity with their rounding, the `–` cases, order and the 500-row cap, texts in both
  languages, live updates, memory with the measured build cost, logging.
- `docs/areas/web-pages.md`: the route in *Pages and routes*, the headings list, the link in *Island list*, a pointer
  section like *Goods balance*, and the area in its *Not here*.
- `docs/areas/README.md`: the index row of the new area.

## Challenge notes

Devil's Advocate, mode `spec`: feature #49 "Efficiency view", /home/user/Censio/specs/feature-49-efficiency-view/spec.md

The spec has no major problems. I checked these claims against the code and docs and they hold:
- The goods table's `Production` is `entry.Generation` (/home/user/Censio/src/Censio.Server/ProfileViewBuilder.cs:247).
- `PerfectGeneration`, `SummedProductivity` and `AverageProductivity` are `float?` and `BuildingCount` is a plain `int` (/home/user/Censio/src/Censio.Contracts/ContractTickEntry.cs:33,43,63,68).
- Building-count-0 entries have perfect generation and summed productivity 0, and perfect generation is not an upper bound (/home/user/Censio/docs/protocol.md:75,81,85-88).
- Average productivity is 100 × summed / count, so 100 × Σsummed / Σcount is the building-weighted mean the issue asks for.
- "First entry only" and the 500-row selection without names follow the balance (/home/user/Censio/src/Censio.Server/RegionBalanceBuilder.cs:48-64).
- No efficiency page exists yet (/home/user/Censio/docs/areas/web-pages.md:318 lists #49 as a later feature), and the goods search shows no productivity, so nothing overlaps.
- Real pipe fixtures exist for AC1 (/home/user/Censio/tests/Censio.Pipe.Tests/Fixtures/*.jsonl).

Objections, all minor:

1. **minor** (S5, AC4: how the sums are done is not stated). Sum the building counts in 64 bits (`long`), as the island list does (/home/user/Censio/src/Censio.Server/ProfileViewBuilder.cs:227; web-pages.md *Number formats*). Widen summed productivity to `double` before summing. Round the island and region productivity once, after summing, midpoint away from zero. Why it matters: up to 524,288 entries (`MaxEntriesAndPairs`, /home/user/Censio/src/Censio.Contracts/ContractReader.cs:45) whose `int` building count no rule bounds would overflow an `int` sum. Also, `PageFormat.Percent` only takes `float?` (/home/user/Censio/src/Censio.Server/PageFormat.cs:99), so the double ratio must not be narrowed to `float` before it is rounded.

2. **minor** (S5, E5, AC4: which rows the productivity covers when the 500-row cap applies). State that the island and region productivity cover all the region's first entries, not only the 500 rows shown. Add a test with more than 500 rows whose productivity counts a row that is not shown. Why it matters: the issue's AC4 says "its listed goods", and with a cap that can be read as only the shown rows.

3. **minor** (S2, S7, a negative ratio). Nothing makes generation non-negative: `ContractRules.CheckEntry` only checks that the floats are allowed (/home/user/Censio/src/Censio.Contracts/ContractRules.cs:533-540). A small negative generation over a positive perfect generation (e.g. -0.3 %) rounds to -0.0. Today `PageFormat.Percent` renders that as `-0%`, because it uses `Math.Round(...).ToString("0")` without the negative-zero guard that `PageFormat.Round` has (PageFormat.cs:106 vs. 183-188). Specify that a rounded negative zero shows `0%` / `0 %` and sorts as 0, and add a test for it.

4. **minor** (S4, E1, a huge ratio). A tiny positive perfect generation, such as `float.Epsilon`, with a large generation gives a ratio near 1e83. Keep the rounded efficiency a `double` for sorting and formatting, and never cast it to `int` or `long`. Add a test that this row shows a finite figure, is not capped and sorts last among the rows with a value.

5. **minor** (S1, S5: two details left open). Make the island list's `Efficiency` link point to the region's smallest session, as `PageAddress.BalanceLink` does for the balance (/home/user/Censio/src/Censio.Server/PageAddress.cs:90; web-balance.md *Route and link*). In the table of islands, state whether the island name links to the island detail, as it does in the table of goods (S2); the obvious choice is yes, shown as text and `Unnamed island` when empty (E8).
