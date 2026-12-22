# Spec: Folder, station and goods filters on the trade routes page

Source: Issue #320
Status: Draft

## Problem

A player with many trade routes (62 in the reported profile, up to 1,024 by the contract) sees all of them in one table on
the trade routes page. Nothing narrows it, so the routes of one folder, those that connect two islands or those that carry
one good are found only by reading every row. Today's page is described in
[`web-trade-routes.md`](../../docs/areas/web-trade-routes.md).

## Scenarios

- S1: Given a profile with trade routes, when the user opens the page, then a filter row with the fields `Folder`,
  `Stations` and `Goods` (`Ordner`, `Stationen`, `Waren`) stands between the summary figures and the table, no filter is
  set, and summary, rows and order are those of today.
- S2: When the user opens a field, then it offers its options, each with the number of routes that choosing it alone
  lists; typing narrows the options to those whose shown name contains the text.
- S3: When the user chooses the folder `Albion`, then the table lists the routes in `Albion` and in its sub-folders such
  as `Albion > Latium`, not those in `Albionx`. One folder can be chosen at a time.
- S4: When the user chooses the stations `Cinis` and `Nilopolis`, then the table lists the routes that stop at both, in
  any position and order. Each chosen island is shown and can be removed on its own.
- S5: When the user chooses one or more goods, then the table lists the routes that carry every chosen good, each loaded
  or unloaded at any station of the route.
- S6: When filters of several fields are set, then a route is listed only if it meets all of them, and the summary reads
  `12 of 62` `Trade routes` with the number of listed routes that have problems.
- S7: When the user uses `Reset filters` / `Filter zurücksetzen`, then every filter is cleared and the full list returns.
- S8: Given set filters, when a new trade-routes message arrives, then rows, counts and options follow it without a
  reload and the filters stay set.

## Errors and edge cases

- E1: No route meets the filters: instead of the table `No trade route matches the filters.` / `Keine Handelsroute passt
  zu den Filtern.`; the summary shows `0 of <n>` and 0 problems; the reset button stays in the filter row.
- E2: A chosen folder, island or good is missing from a new set: it stays chosen under the name it last had, so E1 usually
  applies; it can be removed, and it filters again when a later set holds it.
- E3: An empty folder is the option `–`, which lists only the routes without a folder. A folder that is literally named
  `–` is an option of its own.
- E4: A parent folder that holds no route itself (`Albion` when only `Albion > Latium` occurs) is not offered.
- E5: Islands are named as in the stations column, fallbacks included. Islands whose shown names are equal, letter case
  ignored, get their key appended, `Unnamed island (3245/1/0)`, so that the user can tell them apart.
- E6: No station of the set carries a good (a set stored by a release before goods were sent): there is no `Goods` field
  and no error. While a good is still chosen from an earlier set, the field stays, so that the good can be removed.
- E7: The profile has no trade routes, or the latest set is empty: today's texts and no filter row. Filters already set
  apply again when routes return.
- E8: The page changes to another profile (another address, or `/trade-routes` following the newest profile): all filters
  are cleared, because folders and islands belong to a profile.
- E9: More options match than a field shows at once: the first 100, then `Showing 100 of <n>.` / `100 von <n>
  angezeigt.`; typing reaches every option. No match: `No matches.` / `Keine Treffer.`
- E10: A folder, island or good name that looks like markup is shown as text in options, chosen values and rows.
- E11: The filters hide the route that the address highlights (`#route-<id>`): it is not listed and nothing else is
  highlighted; it is highlighted again once it is listed. A link opened from an island page starts without filters.

## Non-functional requirements

- N1: A filter change, typing in a field, a language switch and a theme switch read nothing and build no new profile view.
  The options and their counts are derived once per view and language, not per render.
- N2: Every bound of the contract works: 1,024 routes and folders, 52,428 stations (each possibly another island) and
  116,508 goods. A field renders at most 100 options (E9) and uses at most the first 100 characters of a typed text.
- N3: The retained memory of the page's view and of one open tab, without filters, with filters and after live updates, is
  measured again at the bounds and stated in the area document. Only the trade routes page's view holds the goods of
  all routes.
- N4: Filters and typed texts are state of the open page only: never in an address, a cookie, the database or a log.
- N5: No new package, web font or external request; the new texts exist in English and German; new text meets a contrast
  of 4.5:1 in both themes.
- N6: The fields, options, remove controls and the reset button work with the keyboard and have accessible names in both
  languages. A status message for assistive technology (`role="status"`, polite) holds `<m> of <n> trade routes` or
  the text of E1 while a filter is set, and is empty otherwise.

## Acceptance criteria

- AC1: The `Folder` field offers every distinct folder of the set once, ordered ordinally by its text with `–` for the
  empty folder first, each with the number of routes it lists; a parent folder without a route of its own is not offered
  (S2, E3, E4).
- AC2: Choosing a folder lists exactly the routes whose folder equals it or starts with it followed by ` > `, letter case
  respected; `–` lists exactly the routes with an empty folder (S3, E3).
- AC3: The `Stations` field offers every island that is a station of a route once, by the name of the stations column, with
  the key `(<session GUID>/<island ID>/<area index>)` appended to names that are equal ignoring letter case, ordered by
  that name (ordinal, letter case ignored) and then by key, each with its number of distinct routes (S2, E5).
- AC4: With one or more islands chosen, exactly the routes that have a station on every chosen island are listed, whatever
  the position, each once; removing an island widens the list accordingly (S4).
- AC5: The `Goods` field offers every good loaded or unloaded at a station once (product GUID 0 is none), with the name,
  fallback and icon of the goods page, ordered by the shown name (ordinal, letter case ignored) and then by GUID, each with
  its number of distinct routes. With one or more goods chosen, exactly the routes that carry every chosen good at any of
  their stations are listed (S2, S5).
- AC6: A set without any good shows no `Goods` field and no error, unless a good is still chosen (E6).
- AC7: Filters of different fields combine with and; the listed rows keep the columns, formats, colours and relative order
  of the unfiltered table (S6).
- AC8: While a filter is set, the first summary figure is `<m> of <n>` / `<m> von <n>` with its label in the number of
  `<n>`, the problem figure counts the listed routes only, and the hidden sentence reads `<m> of <n> trade routes, <p> with
  problems or lost ships.` / `<m> von <n> Handelsrouten, <p> mit Problemen oder verlorenen Schiffen.` (`1 of 1 trade
  route, …` / `1 von 1 Handelsroute, …`) (S6).
- AC9: Without a filter, the rendered summary and table are identical to those before this feature (S1).
- AC10: A filter result without a route shows the text of E1 in place of the table; the reset button is shown while at
  least one filter is set, clears every filter, restores the full list and moves the keyboard focus to the `Folder` field
  (S7, E1).
- AC11: A new trade-routes message updates options, counts, rows and summary and keeps the filters; a chosen value the new
  set lacks stays chosen, can be removed, raises no error, and applies again when it returns, also after a set without
  routes (S8, E2, E7).
- AC12: The filters are cleared when the page shows another profile, and no filter or typed text appears in an address or a
  log line (E8, N4).
- AC13: Typing narrows a field's options to those whose shown name (for a good its English or its German name) contains the
  trimmed text, letter case ignored; at most 100 options are rendered, with the line of E9 when more match and `No
  matches.` when none does (S2, E9, N2).
- AC14: Names with markup characters appear as text in the options, the chosen values and the table (E10).
- AC15: All new texts exist in both languages; fields, options, remove controls and reset are operable by keyboard with
  accessible names, and the status message behaves as N6 says; a language switch changes all of them at once and keeps the
  filters (N5, N6).
- AC16: A filter change, typing and a language switch cause no read through the page reader (N1).
- AC17: A highlighted route that the filters hide is not listed and causes no error; it is highlighted when listed again
  (E11).
- AC18: `web-trade-routes.md` states the measured view and tab memory at the contract's bounds as N3 asks (N3).

## Out of scope

- A filter by direction (loaded or unloaded): the meaning is confirmed ([`protocol.md`](../../docs/protocol.md)), but the
  issue's question is which routes carry a good, and the island page already names the routes that deliver one.
- A goods filter tied to a chosen station ("loads wood at Cinis"): both filters apply to the route as a whole.
- Any-of matching, several folders at once, saved or shareable filters, sorting by column, and goods shown in the table.
- Filters on the island page's trade routes section.

## Open questions

- Does a folder include its sub-folders? Answered: yes, on whole path segments, as the issue proposes. The separator
  ` > ` is taken from the issue's example; neither the protocol notes nor the anonymised recording confirms it. With any
  other separator each folder still works as an exact match and only the sub-folders are missing.
- Do several stations combine with and or or? Answered: and, as the issue proposes; several goods follow the same rule.
- Is the direction of a good a filter? Answered: no (*Out of scope*).
- Do filters go into the address? Answered: no. A folder has no identifier: its index shifts with every message, so a
  copied address could silently show another folder, and its name is private text. A reload shows the full list.
- What happens to a chosen value that vanishes? Answered: it stays chosen (E2), so a route that is missing from one message
  does not silently widen the list.
- Are the goods available? Answered: yes. Contract version 4 (#319, [record
  0135](../../docs/decisions/0135-contract-version-4-adds-the-goods-of-a-trade-route-station.md)) sends and stores them; the
  goods filter is part of this feature, not a later step.

## Area documents

- `docs/areas/web-trade-routes.md`: a section on the filters (fields, options and their order, matching, combination,
  summary, texts, live behavior, state) and the re-measured memory.
- `docs/areas/web-ui.md`: only what its texts and contrast sections enumerate, where the filters add to it.
- `docs/areas/web-pages.md`: the statement of what the trade-routes page's view holds, with the goods.
