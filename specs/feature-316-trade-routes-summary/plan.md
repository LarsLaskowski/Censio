# Plan: Spacing and a prominent route count on the trade routes page

Source: Issue #316 | [spec.md](spec.md)
Tier: standard — a visible behavior change of one page (new markup, texts, a helper and two CSS rules) that creates, changes or removes no security control.
Security areas touched: Logging and showing external data (`PageNames`, `TradeRoutes`: the page shows two counts derived from the received routes; the new block renders no name)

## Problem / root cause

See [spec.md](spec.md), *Problem*.

## Verified facts

| # | Claim | Evidence | Status |
| - | ----- | -------- | ------ |
| 1 | The summary is a plain `<p>` and the table follows it with no spacing class | `TradeRoutes.razor:31-32` | confirmed |
| 2 | The sentence and both counts come from `PageNames.TradeRoutesSummary`, which counts `route.HasProblem` (major, minor or lost above 0) and groups both numbers with `PageFormat.Number` | `PageNames.cs:250-258`, `TradeRouteView.cs:53` | confirmed |
| 3 | `TradeRoutesSummary` has two callers: the page and `PageNamesTests.PageNamesTradeRoutesSummaryCountsRoutesWithProblems` | `grep -rn TradeRoutesSummary src tests` | confirmed |
| 4 | The goods and regions pages space with MudBlazor's `mt-4` below the as-of line and add no CSS class for it | `GoodsSearch.razor:25`, `Regions.razor:23`, record 0129 | confirmed |
| 5 | The page content sits in `MudMainContent` / `MudContainer` without a paper, so on the palette's background | `MainLayout.razor:38-51` | confirmed |
| 6 | The contrast tests check text primary on background and `Error` on background in both themes | `CensioThemeTests.cs:45,67` (`CensioThemeCreatePalettesMeetContrastLevels`), `:113-120` (`CensioThemeDeltaColoursMeetTextContrast`) | confirmed |
| 7 | The table cells mark a count above 0 with the class `mud-error-text`; `PageTestHost.Colour` reads MudBlazor's text-colour classes on an element or inside it | `TradeRoutes.razor.cs:32-46`, `PageTestHost.cs:351` | confirmed |
| 8 | No visually-hidden class exists in the server yet | `grep -rn "sr-only\|visually-hidden" src/Censio.Server` (no hit) | confirmed |
| 9 | Page texts are documented in their page's area document; `web-ui.md` *Texts* holds only the frame's texts | `web-ui.md:132-140`, `web-trade-routes.md:21` | confirmed |
| 10 | `PageNames.cs`, `UiTexts.cs`, `TradeRoutes.razor.cs`, `TradeRoutesTests.cs`, `PageNamesTests.cs`, `UiTextsTests.cs`, `CensioThemeTests.cs` carry no analyzer diagnostic today | *Analyzer gate* on a scratch worktree of `2db96df` with a one-letter comment edit in each file: "Diagnostics in changed files: 0", PASS | confirmed |
| 11 | MudBlazor's `mt-4` is a 16-pixel top margin | `web-pages.md:58`, `web-goods.md:35` | confirmed |
| 12 | ARIA 1.2 forbids a name (`aria-label`) on a generic `div` | WAI-ARIA 1.2, role `generic`, "Name From: prohibited" | confirmed |

## Tests per criterion

All tests carry the id of this spec's criterion. Existing tests in these files carry ids from an older working record; the
ids below are the ones of [spec.md](spec.md).

| AC | Test(s) | Test file |
| -- | ------- | --------- |
| AC1 | `TradeRoutesSummaryAndTableSpacedBelowAsOfLine`: with routes, the element after the as-of paragraph is `div.censio-route-summary`, which carries `mt-4`; the table's root follows it and carries `mt-4`; no element of the block and not the table root has a `style` attribute. N4 is covered by the existing `ProgramTests.ProgramGetRootLoadsResourcesOnlyFromOwnOrigin` | `tests/Censio.Server.Tests/TradeRoutesTests.cs` |
| AC2 | `TradeRoutesSummaryShowsFiguresWithLabels` (DataRows: English and German with 4 routes and 3 with problems; English and German with one route, singular label): reads each `.censio-summary-figure` from its own element, its number span (class `mud-typography-h5`) and label span (class `mud-typography-body1`), never from the page text. `PageNamesTradeRoutesSummaryGivesFiguresAndLabels` (the DataRows of the existing summary test: negative counts, singular, `1,000` / `1.000`): `RouteCount`, `RouteLabel`, `ProblemCount`, `ProblemLabel`, `HasProblems`. `UiTextsTradeRoutesTextsMatchSpec`: three new DataRows for the labels. The wrap rule: `check:` the Reviewer, step 8, reads the two rules in `censio.css` (*Approach*) | `TradeRoutesTests.cs`, `tests/Censio.Server.Tests/PageNamesTests.cs`, `tests/Censio.Server.Tests/UiTextsTests.cs` |
| AC3 | `TradeRoutesSummaryProblemFigureColouredOnlyAboveZero` (DataRows: no route with problems → number and label of both figures `none`; 3 of 4 → the problem figure's number and label `error`, the route figure `none`; every route with a problem → as before, both numbers equal), by `PageTestHost.Colour`. `TradeRoutesSummaryFollowsNewerMessage`: arrange a set without problems, act a newer message with one route with a problem, assert the new numbers, the new sentence and the problem figure in `error` | `TradeRoutesTests.cs` |
| AC4 | `TradeRoutesSummarySentenceIsOnlyAssistiveText` (DataRows: English, German, singular): exactly one `.censio-route-summary .censio-visually-hidden`, its text the sentence, without `aria-hidden`; every `.censio-summary-figure` has `aria-hidden="true"`; the block holds no other text node outside those figures. Adapted: `TradeRoutesCountsAboveZeroShowErrorColour` asserts the sentence on the hidden element instead of the page text; `PageNamesTradeRoutesSummaryCountsRoutesWithProblems` reads `.Sentence` | `TradeRoutesTests.cs`, `PageNamesTests.cs` |
| AC5 | `TradeRoutesWithoutTableShowsNoSummary` (DataRows: routes never received, empty set, unknown profile, no tick at `/trade-routes`, each in English and German where its text differs): its text as today and no `.censio-route-summary`. Loading and the failed read take the same branch (`StatusText`), which renders before the block: `check:` the Reviewer, step 8 | `TradeRoutesTests.cs` |
| AC6 | Existing, unchanged: `CensioThemeCreatePalettesMeetContrastLevels` (text primary on background) and `CensioThemeDeltaColoursMeetTextContrast` (`Error` on background), both themes. `TradeRoutesSummaryAndTableSpacedBelowAsOfLine` also asserts that the block holds no `.mud-paper`, `.mud-chip` or `mud-*-filled` element. `check:` the Reviewer, step 8: the new `censio.css` rules set no `background` and no `color` | `tests/Censio.Server.Tests/CensioThemeTests.cs`, `TradeRoutesTests.cs` |

## Approach

Layout (fixed here, not by the Tester), replacing `TradeRoutes.razor:31`:

```razor
var summary = PageNames.TradeRoutesSummary(routes.Routes, Language);
<div class="censio-route-summary mt-4">
    <p class="censio-visually-hidden">@summary.Sentence</p>
    <div class="censio-summary-figure" aria-hidden="true">
        <span class="mud-typography mud-typography-h5">@summary.RouteCount</span>
        <span class="mud-typography mud-typography-body1">@summary.RouteLabel</span>
    </div>
    <div class="censio-summary-figure" aria-hidden="true">
        <span class="mud-typography mud-typography-h5 @ProblemClass">@summary.ProblemCount</span>
        <span class="mud-typography mud-typography-body1 @ProblemClass">@summary.ProblemLabel</span>
    </div>
</div>
<MudSimpleTable Dense="true" Hover="true" Class="mt-4">
```

`ProblemClass` stands for `mud-error-text` when `summary.HasProblems`, else nothing. Write it inline in the markup as
`@(summary.HasProblems ? "mud-error-text" : null)`, the same class the table cells use. The route figure comes first,
then the problem figure. The number comes before its label on one baseline. No paper, chip or fill. The table markup
stays as it is apart from `Class="mt-4"`.

`censio.css`, under `.censio-frame`, three new rules and nothing else:

- `.censio-route-summary`: `display: flex; flex-wrap: wrap; align-items: baseline; gap: 8px 32px;`
- `.censio-summary-figure`: `display: flex; flex-wrap: wrap; align-items: baseline; gap: 0 8px;` — no width, so a long
  German label wraps inside its figure or moves the figure to the next line.
- `.censio-visually-hidden`: `position: absolute; width: 1px; height: 1px; margin: -1px; padding: 0; border: 0;
  overflow: hidden; clip-path: inset(50%); white-space: nowrap;` (the usual screen-reader-only pattern).

None of them sets `background` or `color` (AC6).

`PageNames.TradeRoutesSummary` counts once and returns a `TradeRoutesSummaryView`. The view holds the sentence (format
unchanged), both numbers from `PageFormat.Number`, the route label (`TradeRoutesFigureOneLabel` for exactly one route,
else `TradeRoutesFigureLabel`), the problem label and `HasProblems` (the problem count above 0). Because one method
builds both the sentence and the figures, they cannot drift apart (N1). It is a pure function, so it needs no resource
bound.

New `UiTexts` strings, English / German:

- `TradeRoutesFigureLabel`: `Trade routes` / `Handelsrouten`
- `TradeRoutesFigureOneLabel`: `Trade route` / `Handelsroute`
- `TradeRoutesProblemsFigureLabel`: `with problems or lost ships` / `mit Problemen oder verlorenen Schiffen`

The new markup renders only inside the existing `else` branch with routes, so loading, failure, not-found, no-data,
never-received and empty states show no block (AC5). Live updates re-render the page as today, so S5 needs no new
code.

Early draft PR: no

## Options considered

1. Presentation: plain figures with a hidden sentence (chosen), filled chips or papers, `aria-label` on the block,
   only enlarging the visible sentence, or the sentence visible next to the figures. Why the others lost:
   [record 0130](../../docs/decisions/0130-trade-routes-summary-as-two-figures-with-a-hidden-sentence.md).
2. The helper. Changing `TradeRoutesSummary` to return one view (chosen) keeps a single counting place. A second method
   that returns only the two numbers, beside the string method (the issue's hint), counts the routes twice, in two
   places that could drift apart, and duplicates the label choice.
3. Spacing. `mt-4` (chosen) matches the goods and regions pages. A shared spacing class in `censio.css` was not
   introduced by #313 or #314, so it would be the only one of its kind.

## Affected projects and types

| Project | Type / file | Change |
| ------- | ----------- | ------ |
| Censio.Server | `TradeRoutesSummaryView.cs` (new) | the summary as the page shows it |
| Censio.Server | `PageNames.cs` | `TradeRoutesSummary` returns the view |
| Censio.Server | `UiTexts.cs` | three labels, English and German |
| Censio.Server | `Components/Pages/TradeRoutes.razor` | the block and `mt-4` on the table |
| Censio.Server | `wwwroot/css/censio.css` | three rules |
| Censio.Server.Tests | `TradeRoutesTests.cs`, `PageNamesTests.cs`, `UiTextsTests.cs` | tests as above |

`TradeRoutes.razor.cs` is unchanged.

## Signatures (for the Dev's skeleton)

- `public sealed class TradeRoutesSummaryView` in a new file `src/Censio.Server/TradeRoutesSummaryView.cs`, namespace
  Censio.Server, its members in one region named Properties, each a public required init-only property:
  - `TradeRoutesSummaryView.Sentence` (string)
  - `TradeRoutesSummaryView.RouteCount` (string)
  - `TradeRoutesSummaryView.RouteLabel` (string)
  - `TradeRoutesSummaryView.ProblemCount` (string)
  - `TradeRoutesSummaryView.ProblemLabel` (string)
  - `TradeRoutesSummaryView.HasProblems` (bool)
- Changed: `public static TradeRoutesSummaryView TradeRoutesSummary(IReadOnlyList<TradeRouteView> routes, UiLanguage language)`
  in `PageNames` (was string).
- New public required init-only string properties in UiTexts, with their real strings in both language
  instances: `UiTexts.TradeRoutesFigureLabel`, `UiTexts.TradeRoutesFigureOneLabel`, `UiTexts.TradeRoutesProblemsFigureLabel`.

The skeleton sets `<p>@PageNames.TradeRoutesSummary(routes.Routes, Language).Sentence</p>` in the page so it builds. The
block, the CSS and the view's figure values are left to step 6.

## Test files

`tests/Censio.Server.Tests/TradeRoutesTests.cs`, `tests/Censio.Server.Tests/PageNamesTests.cs`,
`tests/Censio.Server.Tests/UiTextsTests.cs`. `tests/Censio.Server.Tests/CensioThemeTests.cs` is cited, not changed.

Existing call sites of the changed signature: `PageNamesTests.PageNamesTradeRoutesSummaryCountsRoutesWithProblems`
(reads `.Sentence`) and `TradeRoutesTests.TradeRoutesCountsAboveZeroShowErrorColour` (reads the hidden element), both
adapted by the Tester in step 5. The other trade-routes tests either assert on the table, the heading, the banner or
the as-of time, or render no block; the new criteria handle none of their inputs differently, so they stay unchanged.

Files of the change no unit test can cover: `censio.css`. It is a stylesheet and bUnit applies no CSS. Its rules are
the `check:` rows above; it has no coverage exclusion because coverage measures no CSS.

## Areas

- `docs/areas/web-trade-routes.md (+90 words)`, 1,041 words now:
  - *Scope*: "summary line" becomes "summary figures".
  - *Behavior*, bullet "Top to bottom": "a summary line and the table" becomes "the summary figures 16 pixels (`mt-4`)
    below the as-of line and the table 16 pixels below them".
  - The summary-line bullet is replaced. It states the two figures (number larger than the body text, then its label,
    side by side and wrapping), the three labels in English and German, the `Error` colour of the problem figure above
    0, the unchanged sentence as visually hidden text, and that the figures are hidden from assistive technology. The
    record 0130 link goes under *Related decisions*.
- `docs/areas/web-ui.md (+8 words)`, 2,268 words now: the *Contrast* bullet "Error and success on surface" becomes
  "on surface and background, 4.5:1 (the colours of the delta in the goods table and of the trade routes' problem
  figure)".
- `docs/areas/README.md`: the index row of web-trade-routes says "summary figures" for "summary line" (+0 words).

## Documentation updates

All Dev's, written in step 6 once the code is green:

- the three area-document edits under *Areas*;
- `docs/USER_GUIDE.md`, the *Trade routes* bullet (English, line 360): "The page opens with the number of routes and of
  routes with problems, the latter in red when above 0." The same in the German bullet (line 796): "Oben stehen die
  Zahl der Routen und die Zahl der Routen mit Problemen, letztere rot, wenn sie über 0 liegt."

`README.md` lists the page only in its feature list and is not changed, and neither is `docs/ARCHITECTURE.md`. There is
no changelog file; the PR carries its release-notes label.

## Architecture check

No guarantee of `docs/ARCHITECTURE.md` or `.squad/project.md` is touched. Resources still come from the server only
(the block uses system fonts and local CSS), and nothing changes in the contract, persistence, state or reads.

## Security considerations

- [x] No limits: no input is parsed; the block shows two counts and fixed texts, never a received name.
- [x] Exceptions reaching the user: none. The helper formats integers and cannot throw on any route set.

## Decision records

- `docs/decisions/0130-trade-routes-summary-as-two-figures-with-a-hidden-sentence.md` (Proposed)

## Out of scope / follow-ups

See [spec.md](spec.md), *Out of scope*. No follow-up issue.

## Challenge notes

Devil's Advocate, plan challenge for specs/feature-316-trade-routes-summary/ (issue #316, read via `gh api`)

The plan holds up. I checked its verified facts against the code and found them accurate:
- `TradeRoutes.razor:31-32`: the summary is a plain `<p>` and the table has no class.
- `PageNames.cs` `TradeRoutesSummary` counts `HasProblem` once and groups both numbers with `PageFormat.Number`.
- `Regions.razor` and `GoodsSearch.razor` use `Class="mt-4"` below `DataStatus`.
- `MainLayout.razor:5` puts the page inside `.censio-frame`, so the new CSS rules apply.
- No visually-hidden class and no key-figure markup exist yet, so there is nothing to reuse.
- `PageTestHost.Colour` reads `mud-error-text` on an element or inside it.
- The USER_GUIDE bullets are at lines 360 and 796.
- The issue's "Colours and contrast" section is really *Contrast* (`web-ui.md:109`), and its texts-table hint is wrong. Both are already handled in the spec.

The existing page-text checks (`TradeRoutesTests.cs:193, 250, 308, 362`) still pass with the new block. Its text adds no "Not found.", no address and no empty-state text.

Need, alternatives, scope, tier and target host give no objection. No installer and no external format are involved.

Minor objections (for the plan's *Challenge notes*):

1. Instruction to the Dev: in `TradeRoutes.razor`, do not write `@{ var summary = PageNames.TradeRoutesSummary(routes.Routes, Language); }` as the *Approach* snippet shows. The line sits inside the `else { ... }` code block, where Razor rejects a nested `@{` (RZ1010). Write `var summary = PageNames.TradeRoutesSummary(routes.Routes, Language);` directly, as `GoodsSearch.razor` does with `var match = GetMatch(goods);`. Why minor: the build error points straight at it and the planned layout stays the same.

2. Instruction to the Tester: in `TradeRoutesSummarySentenceIsOnlyAssistiveText`, the clause "the block holds no other text node outside those figures" contradicts the hidden sentence, which is itself a text node outside the figures. Assert instead that the block's direct children are exactly the one `.censio-visually-hidden` element and the two `.censio-summary-figure` elements, with no other non-whitespace text. Why minor: it is a wording fix to one assertion, and the intent (no second exposed text) is clear.

Relevant files:
- /home/user/Censio/specs/feature-316-trade-routes-summary/plan.md
- /home/user/Censio/src/Censio.Server/Components/Pages/TradeRoutes.razor
- /home/user/Censio/src/Censio.Server/Components/Pages/GoodsSearch.razor
- /home/user/Censio/tests/Censio.Server.Tests/TradeRoutesTests.cs
