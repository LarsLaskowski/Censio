# Spec: Island names in the trade route views link to the island page

Source: Issue #347
Status: Approved by Lead

## Problem

A player who looks at a good in deficit or at a route wants to see the islands it involves. Goods and route names can be
clicked there, island names are plain text, so the player goes back to the island list and searches for the island.

## Scenarios

- S1: Given the island page with a good in deficit, when the column `Delivered by` names islands after `from` / `von`,
  then each island name is a link, and a click opens that island's page.
- S2: Given the page `Trade routes`, when a route lists its stations, then each station's name is a link to its island's
  page of the profile shown, also on `/trade-routes`, whose address names no profile.
- S3: Given the island page, when the section `Trade routes` lists the routes that stop there, then each station is a link
  as in S2, except the stations of the island already shown: they stay plain text.

## Errors and edge cases

- E1: A station whose island the server does not know (shown as `Island <session>/<island>/<area>` / `Insel …`) is plain
  text in all three places. The other islands of the same route are links.
- E2: An island known only without a name is a link with the text `Unnamed island` / `Unbenannte Insel`.
- E3: An island the profile once had and the latest tick lacks is a link; its page exists and says that it has no values.
- E4: An island a route visits twice is a link at each of its stations; the shown island (S3) is plain text at each.
- E5: An island name that looks like markup is shown as text inside its link.
- E6: When an open page receives a tick that makes an island known, its stations become links with that update, without a
  reload.

## Non-functional requirements

- N1: Names, order, the separators ` → ` and `, `, `from` / `von`, `–` for a route without stations and
  `and <n> more` / `und <n> weitere` stay as they are. Separators are not part of a link.
- N2: The links have the colour, the underline on hover and focus and the focus outline of the route name links, in the
  text size of their cell, and work with the keyboard and in a new tab. Their address holds the profile's identity and
  the island's three numbers, never a name.
- N3: No limit on the listed stations is added: at the bounds of the contract every known station is a link.
- N4: Memory and time, measured as in *Memory* of [`web-trade-routes.md`](../../docs/areas/web-trade-routes.md) with its
  sets: every documented value of an open tab of the trade routes page and of the island page (each row and each set)
  stays at most twice the value that same cell states today (a range: its upper end). The derived views of both pages do
  not grow. One filter change, rendering included, takes at most 100 ms (median) with each set.

## Acceptance criteria

- AC1: In `Delivered by`, each source island the server knows is a link to `/profiles/{profile}/islands/{session}/{island}/{area}`
  of that island, with the shown name as its text (S1, E2, E3, E5, N2).
- AC2: On the trade routes page, with and without a profile in its address, each station whose island the server knows is
  a link to that island's page of the profile shown, at every occurrence; the route
  names of this page stay plain text (S2, E2, E3, E4, E5, N2).
- AC3: In the section `Trade routes` of the island page, the stations of other known islands are links as in AC2, and every
  station of the shown island is plain text (S3, E4).
- AC4: A station or source island the server does not know is plain text with its fallback name in all three places, and
  becomes a link when an update makes the island known (E1, E6).
- AC5: The text of the station and `Delivered by` cells is the same as before, and no separator lies inside a link (N1).
- AC6: The retained memory of the derived views and of an open tab of both pages is measured again at the documented sets
  with every known station a link, and the time of a filter change; all meet N4, and the area document states the new
  values (N3, N4).

## Out of scope

- Links in the filter fields of the trade routes page and their chosen values, which select and do not navigate.
- Keeping the filters of the trade routes page when the player follows a link and comes back: they belong to the open page
  ([record 0139](../../docs/decisions/0139-trade-routes-filtered-in-the-open-page-by-exact-folder-and-all-chosen-stations-and-goods.md)).
- A link to the target's section `Trade routes` or to a good: the link opens the island's page at its address without a fragment.

## Open questions

- Which stations have an island page? Answered: every island of the profile's island list and of its latest tick, the
  set that also names the stations (`ProfileViewBuilder.Build`); a station with the fallback name is exactly one without
  a page. The island list keeps every island the profile ever had ([`server-state.md`](../../docs/areas/server-state.md)).
- Can `Delivered by` name the shown island? Answered: no, it is never among the sources (`ProfileViewBuilder.FindSources`).
- How much may the links cost? Answered: (Lead) no documented ceiling exists, only measured values and the accepted
  risk of [record 0097](../../docs/decisions/0097-latest-trade-routes-per-profile-stored-as-rows-on-a-page-of-their-own.md);
  N4 sets one for this change.

## Area documents

- [`web-trade-routes.md`](../../docs/areas/web-trade-routes.md): the stations cell, the `Delivered by` cell and the section of
  the island page name the links and their two exceptions; *Links and highlight* gives the address; *Limits and errors* and
  *Memory* the render tree and the values measured again.
- No area document, but its reader's text: `docs/USER_GUIDE.md`, English and German, says that an island name opens the
  island's page.

## Challenge

Devil's Advocate, mode `spec`: 0 major, 4 minor.

1. **N2 and N4 rule out the obvious implementation (`MudLink`).** Accepted: the plan uses plain links styled by their cell
   and one shared address text per island, and measures both pages. N2 now names what has to match the route name links;
   the text size is the cell's, as the station names have it today.
2. **N4 does not name the value the factor applies to, and the filter time has no limit.** Accepted: N4 compares each
   documented cell with itself and limits a filter change to 100 ms, below what a user notices as a delay.
3. **No criterion keeps the route names on the trade routes page plain text.** Accepted: added to AC2; the plan gives the
   station links a parameter of their own and has the Tester narrow the existing assertion to the route column.
4. **The user guide is missing.** Accepted: named under *Area documents* and in the plan's documentation updates.
