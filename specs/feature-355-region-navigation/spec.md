# Spec: List the regions and their pages in the navigation

Source: Issue #355
Status: Draft

## Problem

A player who compares the goods balance, efficiency, economics and workforce of a region, or one of them across regions,
has no direct way between these pages: only the region's island list links to them. Each switch means going back to the
island list, for another region through `Regions` first, and choosing the page again.

## Scenarios

*Region group* below means a region's name in the navigation with its five entries: `Islands`, `Goods balance`,
`Efficiency`, `Economics`, `Workforce` (German `Inseln`, `Warenbilanz`, `Effizienz`, `Wirtschaft`, `Arbeitskräfte`).

- S1: Given a profile with data, when any page opens, then the navigation lists, indented between `Regions` and `Goods`,
  one region group for each region the profile's region overview lists, with the same names in the same order.
- S2: Given a page of a region, when it is loaded, then the group of that region is open and the others are closed. When the
  user selects another entry of the open group, that page of the same region opens.
- S3: Given a closed group, when the user selects the region's name, then the group opens in place, without leaving the
  page, and its entries lead to that region's pages. Selecting the name again closes it. Several groups may be open.
- S4: Given a page of a region, then exactly one entry of the region groups is marked: the entry of the page shown.
  An island's page and a good's page on an island belong to `Islands` of their region.
- S5: Given an address with a profile, then the groups are those of that profile and every entry leads to that profile's
  pages. Given an address without one (`/`, `/regions`, `/goods`, `/trade-routes`), they are those of the profile with the
  newest data, and follow it when another profile becomes the newest.
- S6: Given an open page, when the shown profile gets its first island in a further region, a catalog that names or
  regroups the regions arrives, or the user switches the language, then the groups follow without a reload.

## Errors and edge cases

- E1: No profile, or a profile whose region overview shows `No data yet. …`: no region group; the navigation is as today.
- E2: The address names an unknown or malformed profile: no region group. It names a known profile but an unknown or
  malformed region: the profile's groups are listed, none opened by the address and none marked.
- E3: The profile's regions are still being read, or the read fails: no region group and no text about it in the
  navigation; the four entries of today work. After a failure the next page the user opens tries again. Groups
  already shown for the same profile stay while they are read again and when that read fails.
- E4: Another profile is chosen: the groups of the earlier profile disappear at once, so no entry leads to a profile that
  is not shown.
- E5: The address names a session of a region that is not its smallest: the same group is opened and marked.
- E6: The shown profile is deleted: its groups disappear.
- E7: Without a catalog each session is a group `Region <session GUID>`, as on the overview.
- E8: The user closes the group of the page shown: it stays closed, with nothing marked in it, until the next page of that
  region is opened.
- E9: The list is longer than the window is high: the navigation scrolls on its own and every entry stays reachable. A
  region name wider than the navigation wraps and is shown in full.

## Non-functional requirements

- N1: The page's content never waits for the region groups, and the navigation reads a profile the server does not hold
  only through the pages' one-read-at-a-time reader (record 0074).
- N2: A tick, a move to another page of the same profile and a language or theme switch keep open what the user opened.
  The open groups are kept for the open page only: not in a cookie, and a reload starts as S2 says.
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
- AC4: Opening a page of a region opens its group; on a first load all others are closed, and on an address without a
  region all are closed (S2, E5).
- AC5: Selecting a region's name opens or closes its group without changing the address; the name is a button that exposes
  the open state, and other groups are unaffected (S3, N3).
- AC6: Groups the user opened stay open, and a group the user closed stays closed, over a tick, a language switch and a
  theme switch; opened groups also stay open on a move to another page of the same profile (E8, N2).
- AC7: On an address without a profile the groups are those of the newest profile and change when another profile becomes
  the newest; on an address with a profile they are that profile's and a tick of another profile leaves them (S5).
- AC8: A new region, a new catalog and a language switch change the groups of an open page without a reload (S6).
- AC9: No group is shown without a profile, without data, for an unknown or malformed profile and after the shown profile
  is deleted; an unknown or malformed region of a known profile opens and marks none (E1, E2, E6).
- AC10: While the regions of a newly shown profile are read, and after that read failed, no group is shown, also none of the
  earlier profile, and the four entries of today work; the next page opened reads again (E3, E4).
- AC11: A repeated read of the same profile, running or failed, leaves its groups in place (E3).
- AC12: The page's content is shown while the navigation's read is still waiting, and that read of a profile not held goes
  through the pages' reader (N1).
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
