# Spec: Spacing and a prominent route count on the trade routes page

Source: Issue #316
Status: Approved by Lead

## Problem

A player who opens `Trade routes` / `Handelsrouten` (`/trade-routes`, `/profiles/{profile}/trade-routes`) wants to know
first how many routes there are and whether any has problems. Today that answer is the summary line, a plain paragraph in
body size directly under the as-of line, followed at once by the table with no gap
(`src/Censio.Server/Components/Pages/TradeRoutes.razor`: `<p>` of `PageNames.TradeRoutesSummary`, then a
`MudSimpleTable` without a spacing class). It reads like part of the header and is easy to overlook; routes with problems
show only through the red numbers in the table. The goods and regions pages got a 16-pixel gap below the as-of line in
v1.1.1 (#313, #314); this page has none. Layout and presentation only: the figures, ordering, columns and reads stay as
they are ([`web-trade-routes.md`](../../docs/areas/web-trade-routes.md)).

## Scenarios

- S1: Given a profile with 62 routes, none with problems, when the player opens the page in English, then below the as-of
  line, separated by a gap, stand two figures with their labels: `62` `Trade routes` and `0` `with problems or lost ships`,
  each figure larger than the body text and neither in the error colour; the table follows after another gap. In German
  the labels read `Handelsrouten` and `mit Problemen oder verlorenen Schiffen`.
- S2: Given 4 routes of which 3 have major problems, minor problems or lost ships above 0, when the page shows them, then
  the figures read `4` and `3` and the problem figure with its label takes the palette's `Error` colour; the number `3`
  carries the meaning without the colour.
- S3: Given exactly one route, when the page shows it, then the route figure's label is singular: `1` `Trade route` /
  `1` `Handelsroute`.
- S4: Given a player using a screen reader, when it reads the page, then it reads the summary sentence of today in one
  piece, `62 trade routes, 0 with problems or lost ships.` / `62 Handelsrouten, 0 mit Problemen oder verlorenen Schiffen.`
  (singular `1 trade route, …` / `1 Handelsroute, …`), and does not read the two figures and labels again on their own.
- S5: Given the page is open, when a live update brings a new set in which a route now has problems, then the figures,
  the sentence and the colour of the problem figure follow the new set, as the table does today.
- S6: Given a page state without a table — `Loading…`, `No data yet. …`, `Not found.`, the read-failure text,
  `No trade routes received yet.`, `No trade routes in the latest data.` — then the page shows its text as today and no
  summary figures.

## Errors and edge cases

- E1: Every route has a problem: both figures are equal (`5` and `5`) and the problem figure takes the error colour.
- E2: A route whose lost ships or problem counts are 0 or negative does not count as a route with problems, as today
  (`TradeRouteView.HasProblem`: any of the three above 0).
- E3: Large counts are grouped as *Number formats* of [`web-pages.md`](../../docs/areas/web-pages.md) says, in the figures
  and in the sentence alike: `1,024` in English, `1.024` in German (1,024 routes is the contract's bound).
- E4: The dark theme and the German labels: the figures, their labels and the error colour stay readable at the text
  contrast level in both themes; the longer German problem label wraps rather than overlapping the route figure.

## Non-functional requirements

- N1: No change to the contract, persistence, the server state, the reads or the version; both figures and the sentence
  come from the one set of routes the page already holds, so they cannot disagree.
- N2: The gaps come from CSS classes, the same 16-pixel step (MudBlazor's `mt-4`) the goods and regions pages use below
  the as-of line; no inline `style` attribute.
- N3: Contrast: every colour pair the new block uses meets 4.5:1 in both themes ([`web-ui.md`](../../docs/areas/web-ui.md),
  *Contrast*); colour is never the only carrier of the problem count.
- N4: No web font, CDN or external request; everything is served by the server as today.

## Acceptance criteria

- AC1: With routes, the summary figures stand 16 pixels below the as-of line and the table 16 pixels below the summary
  figures, each gap from a CSS class (MudBlazor `mt-4` or a class in `censio.css` under `.censio-frame`), with no inline
  `style` attribute and no new font or external request (S1, N2, N4).
- AC2: With routes, the page shows the route count and the problem count as two separate figures, each larger than the body
  text and with its label — `Trade routes` / `Handelsrouten` (`Trade route` / `Handelsroute` for one route) and
  `with problems or lost ships` / `mit Problemen oder verlorenen Schiffen` — the numbers counted and grouped exactly as in
  the summary sentence, in English and in German; the two figures stand side by side and wrap onto the next line, never
  overlapping, when the window is too narrow for both (S1, S3, E2, E3, E4, N1).
- AC3: With a problem count above 0 the problem figure and its label take the palette's `Error` colour; at 0 neither figure
  takes it; after a live update the colour follows the new count (S2, S5, E1).
- AC4: The summary sentence (`<n> trade routes, <p> with problems or lost ships.` / the German text, singular for one route,
  numbers as in AC2) is present in the markup as one text for assistive technology, and the visible figures and labels are
  not exposed to it a second time (S4).
- AC5: In every state without a table (S6) the page shows its text unchanged and no summary figures (S6).
- AC6: The summary figures draw no background of their own, so their colour pairs are text primary and `Error` on the page
  background; each pair reaches 4.5:1 in the light and the dark theme, checked by the palette's contrast unit test (E4, N3).

## Out of scope

- The table: its columns, ordering, number formats, cell colours and the stations column; its markup stays as it is.
- The spacing inside the header (heading, profile name, as-of line): the goods and regions pages left it unchanged in
  #313 and #314, so this page matches them by leaving it too (*Open questions*).
- Filtering, sorting by the user, paging or search of the routes.
- The other pages, the frame, a phone or narrow layout.
- A green "all fine" colour at 0 problems.

## Open questions

- The issue asks for a consistent gap "in the header block (heading, profile name, as-of line)", using the same step and
  class as the other data pages. Answered: the goods (#321) and regions (#322) changes added no gap inside the header;
  they put `mt-4` on the first element below the as-of line. Doing the same here keeps the pages consistent, and the
  issue's own AC1 asks only for the gaps below the as-of line. The header keeps its spacing.
- Own class or MudBlazor utility? Answered: #313 and #314 introduced no shared class; both use `mt-4`. The plan may use it.
- Where do the new labels get documented? Answered: page texts are documented in their page's area document (the summary
  sentence in [`web-trade-routes.md`](../../docs/areas/web-trade-routes.md)); the texts table of `web-ui.md` holds only the
  frame's texts, so the labels go into `web-trade-routes.md`, not into `web-ui.md` as the issue's hint says. They are
  strings of `UiTexts` in both languages (record 0072).
- Singular label for one route? Answered: yes, matching the singular sentence (`Trade route` / `Handelsroute`).
- The issue cites *Colours and contrast* of `web-ui.md`. Answered: the section is *Contrast*. The unit test already checks
  `Error` on surface and on background in both themes (`CensioThemeTests.CensioThemeDeltaColoursMeetTextContrast`); only
  the list in `web-ui.md` says "on surface". With no fill of its own (AC6) the block adds no new pair.
- Naming: [`web-pages.md`](../../docs/areas/web-pages.md) already uses *Key figures* for the region figures
  (`KeyFigures`). Answered: this spec says "summary figures" for the two numbers, so the documents keep the terms apart.
- Chip, paper or own class? Answered: that is how the block is built, left to the plan within N2 to N4.

## Area documents

- [`docs/areas/web-trade-routes.md`](../../docs/areas/web-trade-routes.md): the *Behavior* bullet "Top to bottom" names the
  summary figures 16 pixels below the as-of line and the table 16 pixels below them; the summary-line bullet becomes the
  summary figures: the two figures with their labels in both languages and the singular, the error colour above 0, and the
  sentence kept as one text for assistive technology; *Scope* says "summary figures" for "summary line".
- [`docs/areas/web-ui.md`](../../docs/areas/web-ui.md), *Contrast*: the error-and-success bullet says "on surface and
  background", as the test checks, and names the trade routes' summary figures among its users.
- `docs/USER_GUIDE.md`, the *Trade routes* bullet in English and German: the route and problem counts shown at the top.
  `README.md` names the page only in its feature list and needs no change.

## Challenge

Devil's Advocate, spec challenge: 0 major, 3 minor objections.

1. The contrast premise was wrong: the test already checks `Error` on background; AC6 must check the pair really
   rendered. Accepted: the open question is corrected, AC6 now fixes that the block draws no fill of its own, so its pairs
   are text primary and `Error` on background (both tested); no duplicate test row; the `web-ui.md` bullet is corrected
   (*Area documents*).
2. AC2 and AC4 would pass on a wrong build if checked over the whole page text. Accepted as a test instruction, no spec
   change: the plan's tests read the sentence from its own element and assert that it is the one text for assistive
   technology (visually hidden, not `aria-hidden`), assert `aria-hidden="true"` on the visible figures, and read each
   figure and label from their own elements (`plan.md`, *Tests per criterion*).
3. E4's wrap rule had no criterion. Accepted: AC2 now states that the two figures wrap and never overlap, and names E4.
