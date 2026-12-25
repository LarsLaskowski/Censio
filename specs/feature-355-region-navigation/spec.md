# Spec: List the regions and their pages in the navigation

Source: Issue #355
Status: Approved by Lead

## Problem

A player who compares the goods balance, efficiency, economics and workforce of a region, or one of them across regions,
has no direct way between these pages: only the region's island list links to them. Each switch means going back to the
island list, for another region through `Regions` first, and choosing the page again.

## Scenarios

*Region group* below means a region's name in the navigation with its five entries: `Islands`, `Goods balance`,
`Efficiency`, `Economics`, `Workforce` (German `Inseln`, `Warenbilanz`, `Effizienz`, `Wirtschaft`, `Arbeitskräfte`).

- S1: Given a profile with data, when any page opens, then the navigation lists, indented between `Regions` and `Goods`,
  one region group for each region the profile's region overview lists, with the same names in the same order.
- S2: Given a page of a region, when it is loaded, then the group of that region is open and the others are closed. When
  the user selects another entry of the group, that page of the same region opens. A move to a page of another region of
  the profile opens that region's group too and closes none.
- S3: Given a closed group, when the user selects the region's name, then the group opens in place, without leaving the
  page, and its entries lead to that region's pages. Selecting the name again closes it. Several groups may be open.
- S4: Given a page of a region, then exactly one entry of the region groups is marked: the entry of the page shown.
  An island's page and a good's page on an island belong to `Islands` of their region.
- S5: Given an address with a profile, then the groups are those of that profile and every entry leads to that profile's
  pages. Given an address without one (`/`, `/regions`, `/goods`, `/trade-routes`), they are those of the profile with the
  newest data, and follow it when another profile becomes the newest.
- S6: Given an open page, when the shown profile gets its first island in a further region, a catalog that names or
  regroups the regions arrives, or the user switches the language, then the groups follow without a reload. After a new
  catalog a group is open when it holds a session of a group that was open.

## Errors and edge cases

- E1: No profile, or a profile whose region overview shows `No data yet. …`: no region group; the navigation is as today.
- E2: The address names an unknown or malformed profile: no region group. It names a known profile but an unknown or
  malformed session: the profile's groups are listed, none opened by the address and none marked. The session alone
  decides: an unknown or malformed island or good in a known region opens the group and marks `Islands`, although the
  page shows `Not found.`
- E3: The profile's regions are still being read, or the read fails: no region group and no text about it in the
  navigation; the four entries of today work. After a failure only the next page the user opens, or a chart range chosen
  on the page (which reads the page again), tries again; no tick or catalog does, as on the pages. Groups already shown for the same profile stay while they are read again and when that
  read fails.
- E4: Another profile is chosen: the groups of the earlier profile disappear at once, so no entry leads to a profile that
  is not shown.
- E5: The address names a session of a region that is not its smallest: the same group is opened and marked.
- E6: The shown profile is deleted: its groups disappear.
- E7: Without a catalog each session is a group `Region <session GUID>`, as on the overview.
- E8: The user closes the group of the page shown: it stays closed, with nothing marked in it, until the next page of that
  region is opened. A change of only the query or the fragment (`#trade-routes`) opens no page: it neither reopens the
  group nor reads again after a failure.
- E9: The list is longer than the window is high: the navigation scrolls on its own and every entry stays reachable. A
  region name wider than the navigation wraps and is shown in full.

## Non-functional requirements

- N1: The groups never delay the page of the same address: neither its prerender nor its content waits for them, and for a
  profile the server does not hold, a read made for the navigation starts only after the page's own read ended. Such a
  read goes through the pages' one-read-at-a-time reader, where reads of other open pages queue with it (record 0074), and
  is cancelled and leaves the queue once another profile is shown, the page is closed or the prerender is aborted. Of a
  profile the navigation keeps only each region's names, GUID and session GUIDs, no profile state and no island figures.
- N2: A tick, a new catalog, a move to another page of the same profile and a language or theme switch close no open
  group, whether the user or the address opened it. The open groups are kept for the open page only: not in a cookie, and
  a reload starts as S2 says.
- N3: A region's name is a button usable by keyboard that tells assistive technology whether its group is open. Texts, the
  mark and the focus ring keep the contrast levels of `docs/areas/web-ui.md` in both themes.
- N4: Names are shown as text, never as markup; the navigation logs no name, address or value.
- N5: No new setting, address, cookie or external resource.

## Acceptance criteria

- AC1: The navigation lists between `Regions` and `Goods` one group for each region the profile's overview lists, with
  the overview's names (fallback and GUID suffix included, as text) and order (S1, E7, N4).
- AC2: Each group holds the five entries in the order and texts above, in English and German, each leading to the existing
  address of that page for the group's region and the shown profile (S1, S2, S5, N5).
- AC3: On each of the five region pages, on an island's page and on a good's page exactly one group entry is marked, the
  one S4 names, whichever session of the region the address names (S4, E5).
- AC4: On a first load the group of the address's region is open and all others are closed; without a region in the
  address all are closed. A later move within the profile opens the group of the new address and closes none (S2, E5).
- AC5: Selecting a region's name opens or closes its group without changing the address; the name is a button that exposes
  the open state, and other groups are unaffected (S3, N3).
- AC6: Open groups stay open, and a group the user closed stays closed, over a tick, a language switch, a theme switch and
  a change of only the query or fragment; the next page opened in a closed group's region opens it again (E8, N2).
- AC7: On an address without a profile the groups are those of the newest profile and change when another profile becomes
  the newest; on an address with a profile they are that profile's and a tick of another profile leaves them (S5).
- AC8: A new region, a new catalog and a language switch change the groups of an open page without a reload. After a
  catalog that regroups the regions, exactly the groups holding a session of an open group are open, and the mark is in the
  group holding the session of the address, if that group is open (S6, N2).
- AC9: No group is shown without a profile, without data, for an unknown or malformed profile and after the shown profile
  is deleted. An unknown or malformed session of a known profile opens and marks none; an unknown or malformed island or
  good in a known region opens the group and marks `Islands` (E1, E2, E6).
- AC10: While the regions of a newly shown profile are read, and after that read failed, no group is shown, also none of
  the earlier profile, and the four entries of today work. After a failure the next page opened reads again; a tick, a
  catalog and a change of only the query or fragment do not (E3, E4, E8).
- AC11: A repeated read of the same profile, running or failed, leaves its groups in place (E3).
- AC12: For a profile the server does not hold, no read for the navigation reaches the source before the page's own read
  ended, and the page's content is shown while a read for the navigation is blocked. That read goes through the pages'
  reader and is cancelled when another profile is shown or the page is closed (N1).
- AC13: In a browser, in both themes, a list higher than the window scrolls inside the navigation, a long region name wraps
  and is readable in full, and the keyboard focus on a region's name shows the focus ring (E9, N3).

## Out of scope

- A layout for narrow windows, phones and tablets (#53). The navigation button keeps closing and opening the whole
  navigation, whatever the window's width.
- Entries for single islands, region icons, and remembering the open groups over a reload.
- The links on the island list, which stay as they are; the texts, addresses and content of the pages.
- Regions without islands of the shown profile.

## Open questions

- Does the menu follow record 0073 or always show the known regions? Answered: it follows the record and lists what the
  overview lists. The pages of a region without islands show `Not found.`, no region may be written into the code, and the
  catalog also holds sessions that are no playable map (record 0073).
- Which profile is the shown one on an address without a profile? Answered: the newest one, as those pages show it
  (record 0077, `docs/areas/web-pages.md`).
- Can the groups be collapsed? Answered: yes. Three open regions add 18 lines to the four of today; opening only the
  current region keeps the list short, and every other page is one click further away.
- What happens in a narrow window? Answered: nothing new; the web UI is for desktop browsers and #53 owns the rest.
- Is the region's name a link? Answered: no, it only opens and closes the group; `Islands` leads to the island list,
  so no two entries have the same target.

## Area documents

- `docs/areas/web-ui.md`: *Frame* — the region groups, their place, entries, marking, opening and closing, which profile
  they follow, and what shows without data or after a failed read; *Texts* — the entries' texts.
- `docs/areas/web-pages.md`: *Regions* — the overview's names, order and listing rule also hold for the navigation; *Reads
  and memory* — the navigation as a further caller of the reader; the pages linked from the island list are linked from
  the navigation too.
- `docs/areas/web-balance.md`, `web-efficiency.md`, `web-economics.md`, `web-workforce.md`: the navigation as a second way
  to the page, where they name the island list's link as the way there.
- Beside the area documents, `docs/USER_GUIDE.md` in English and German: the sentence of *Web interface* that lists the
  navigation's entries, and the entries on the goods balance, efficiency, economics and workforce, whose way there is today
  the island list's link.

## Challenge

- M1 (the navigation's read can delay the page): accepted. N1 and AC12 now state the order after the page's own read, the
  cancellation and that nothing of the page waits; reads of other open pages queue as record 0074 accepts. Whether the
  groups come from what the page's read already produced or from a read of their own is the plan's choice; both meet AC12.
- m1 (AC4 against AC6 and N2): accepted. AC4 takes the proposed wording; an address-opened group stays open after a move to
  another region, so moving never closes a group (S2, N2).
- m2 (unknown island of a known region): accepted. The session in the address alone decides (E2, AC9).
- m3 (open groups after a regrouping catalog): accepted (S6, N2, AC8).
- m4 (retry after a failure, query and fragment): accepted. No notice retries, and a change of only the query or fragment
  opens no page (E3, E8, AC6, AC10).
- m5 (retained data): accepted. N1 names what the navigation keeps; the plan names the type that holds it.
- m6 (user guide): accepted. Listed under *Area documents*.
