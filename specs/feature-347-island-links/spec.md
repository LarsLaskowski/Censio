# Spec: Island names in the trade route views link to the island page

Source: Issue #347
Status: Draft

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
- N2: The links look and behave like the route name links (keyboard, open in a new tab). Their address holds the profile's
  identity and the island's three numbers, never a name.
- N3: No limit on the listed stations is added: at the bounds of the contract every known station is a link.
- N4: The memory of an open tab, measured as in *Memory* of [`web-trade-routes.md`](../../docs/areas/web-trade-routes.md)
  with its sets, stays at most twice the value documented there today, for the trade routes page and the island page.
  The derived views of both pages do not grow.

## Acceptance criteria

- AC1: In `Delivered by`, each source island the server knows is a link to `/profiles/{profile}/islands/{session}/{island}/{area}`
  of that island, with the shown name as its text (S1, E2, E3, E5, N2).
- AC2: On the trade routes page, with and without a profile in its address, each station whose island the server knows is
  a link to that island's page of the profile shown, at every occurrence (S2, E2, E3, E4, E5, N2).
- AC3: In the section `Trade routes` of the island page, the stations of other known islands are links as in AC2, and every
  station of the shown island is plain text (S3, E4).
- AC4: A station or source island the server does not know is plain text with its fallback name in all three places, and
  becomes a link when an update makes the island known (E1, E6).
- AC5: The text of the station and `Delivered by` cells is the same as before, and no separator lies inside a link (N1).
- AC6: The retained memory of the derived views and of an open tab of both pages is measured again at the documented sets
  with every known station a link, meets N4, and the area document states the new values, with the time of a filter
  change (N3, N4).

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

## Challenge notes

Devil's Advocate, mode `spec`, issue #347. The scope, the three places and the edge cases hold up. I have four minor objections; the first decides how the links must be built.

**Claims checked and confirmed**
- "A station with the fallback name is exactly one without a page" is correct. Stops and regions come from the same `names` map (`src/Censio.Server/ProfileViewBuilder.cs`, `Build`, `CreateRegions`, `CreateStop`), and the island page answers `Not found.` only when no region holds the island (`IslandDetail.IsKnown`).
- "`Delivered by` never names the shown island" is correct: `FindSources` skips it.
- E6 needs no new notice handling: `DataPageBase.OnStateChanged` ignores only Companion notices on a page that follows trade routes.
- S2 on `/trade-routes` works, because `View.ProfileId` is known there.

**How I measured (objection 1)**
- I used a throwaway copy outside the repository, Release build, with a minimal `Renderer` that discards batches. It rendered `TradeRoutesTable` alone.
- The set had 1,024 routes and 52,428 stations over 256 islands, all known. I made two runs per variant, and the memory values were identical in both.
- I did not measure the whole tab or the island page. The tab estimates below add my table differences to the documented tab values.

| Stations cell | First render | After 1 / 2 updates | Back to all routes (filter removed) |
| --- | --- | --- | --- |
| Plain text (today) | 30.1 MiB | 35.7 / 39.1 MiB | 7 to 14 ms |
| `MudLink` | 250.3 MiB | 373.3 / 378.9 MiB | 241 to 341 ms |
| Plain `<a>` with MudLink's classes, own address string per station | 67.5 MiB | 80.6 / 84.0 MiB | 43 to 60 ms |
| Plain `<a>`, no class attribute, one address string per island | 30.1 MiB | 35.8 / 39.2 MiB | 22 to 32 ms |

**Objections**

1. **minor, changes AC6: N2 and N4 together rule out the obvious implementation, and the spec does not say so.**
   - Why it matters: N4's ceiling for the bound set's first render is 2 x 34.0 = 68 MiB.
     - `MudLink`, which the route names use (`src/Censio.Server/Components/TradeRoutesTable.razor` line 26), adds about 220 MiB. That puts the tab at roughly 254 MiB.
     - A plain `<a>` that copies MudLink's classes adds about 37 MiB. That gives roughly 71 MiB, also over the ceiling.
     - Only the last variant leaves clear room.
   - Instruction for the plan: do not use `MudLink` for stations. Use a plain `<a>` without a class attribute per link, styled by a CSS rule on the cell so that colour, hover and focus match the route name links (N2). Share one address string per island and hold it outside the derived view, because N4 forbids the view to grow.
   - Measure this before the rest is built. Check `DeliveryCell` against N4 as well; I did not measure it.
   - Why minor: N4 can be met, and the Lead can settle this in the plan.

2. **minor, changes AC6: N4 does not say which documented value the factor applies to, and the filter time has no limit.**
   - *Memory* in `docs/areas/web-trade-routes.md` gives several tab states per set (first render, filter chosen, one and two live updates). N4 says only "the value documented there today".
   - Instruction: state that the factor holds for each documented row and set, compared with the same row.
   - AC6 asks to state "the time of a filter change", but any value would pass. Set a ceiling. Today's documented range is 2 to 24 ms, and the table above shows what each variant costs.
   - Why minor: it sharpens a criterion and does not change what is built.

3. **minor, changes AC2: no criterion keeps the route names on the trade routes page as plain text.**
   - `TradeRoutesTable` links route names whenever `LinkProfile` is set, and `TradeRoutes.razor` line 70 deliberately does not pass it. The obvious way to give that page a profile for its station links is to pass `LinkProfile`. Every route name would then become a link to the page already shown.
   - AC5 covers only the text of the station and `Delivered by` cells. I found no assertion on route name links in the `TradeRoutes*Tests.cs` files I searched.
   - Instruction: add to AC2 "the route names on the trade routes page stay plain text", and give the station links a parameter of their own.
   - The existing assertion in `tests/Censio.Server.Tests/IslandDetailTests.cs` (about line 1589) reads every `tbody a` as a route name link. The Tester must narrow it to the route column, not loosen it.
   - Why minor: one sentence and one parameter fix it.

4. **minor: the user guide is missing from the documents to update.**
   - `docs/USER_GUIDE.md` line 355 describes `Delivered by` and the section, and says what a route name opens. Line 361 describes the trade routes page. The German counterpart of line 355 is line 792.
   - Instruction: say in the English and the German part that an island name opens the island's page, and add the file to the plan's document list.
   - Why minor: documentation only.

**Note for the Dev (not an objection):** inside `TradeRoutesTable`'s `for` loop, copy `route.Stations[index]` to a local variable before using it in a component's child content. My `MudLink` variant threw `ArgumentOutOfRangeException` until I did, because the child content runs after the loop has ended.
