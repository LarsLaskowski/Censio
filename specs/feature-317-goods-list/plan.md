# Plan: Goods list as tiles with a right-sized search field

Source: Issue #317 | [spec.md](spec.md)
Tier: standard — it changes what the goods page does (tiles, count, clear button, dropped pending text) and creates or
changes no security control.
Security areas touched: Logging and showing external data (`GoodsSearch` shows good names and the typed text)

## Problem / root cause

See [spec.md](spec.md), *Problem*. The defect E5 corrects: `GoodsSearch` sets only `_searchText`, while MudBlazor's delay
still runs and then applies the text in the field.

## Verified facts

`MB` is MudBlazor 9.16.0 (`lib/net11.0/MudBlazor.dll`), decompiled; `probe` is a throwaway bUnit run of the design below
in a scratch worktree, with a controlled clock.

| # | Claim | Evidence | Status |
| - | ----- | -------- | ------ |
| 1 | MB's own clear button has `tabindex="-1"`, the name `Localizer["MudInput_Clear"]`, and is hidden for white space | MB `MudInput.BuildRenderTree`, `ShowClearButton` | confirmed |
| 2 | MB applies the field's text when the delay ends **or the field loses the focus**. At the end of the delay it reads the text when it applies it; on blur it reads the text, then awaits the cancelling of the delay, then applies what it read, so a text cleared or dropped during that wait is still applied unless the component rejects it | MB `MudDebouncedInput.OnDebouncedUpdateAsync`, `MudBaseInput.OnBlurredAsync`, `MudDebouncedInput.SynchronizePendingValueForValidationAsync`; Reviewer's browser run on a cold server; Devil's Advocate's bUnit run: typing and blur filter the list without the clock | confirmed |
| 11 | A mouse press blurs the field before the click arrives, so the list changes under the pointer; the field set back to the applied text on `mousedown`, which comes before the blur, prevents it | Devil's Advocate's Chromium run: without it the wrong good or none opened; with it the pressed good in all six cases, held 100 and 400 ms | confirmed |
| 3 | `TextChanged` fires at each input, before the delay; without `Text` passed back, a render at that moment can reset an unfocused field to its old value | MB `MudBaseInput.SetTextAndUpdateValueAsync`, `SetParametersAsync` | confirmed |
| 4 | When `/goods` switches the profile, the field is created anew and has to start with the applied text | probe: `GoodsSearchWithoutProfileFollowsNewestProfile` failed until the component took its text from `Value` in `OnInitialized` | confirmed |
| 5 | With the design, the only other existing test of `GoodsSearchTests` that fails is `GoodsSearchTypingFiltersList` ("The search should need no button") | probe | confirmed |
| 6 | `.mud-input-control.mud-input-outlined-with-label` has the margins 8 px and 4 px; the field's frame (`.mud-input-outlined-border`) fills `.mud-input` | MB `MudBlazor.min.css` | confirmed |
| 7 | The outline of `censio.css` does not reach the input; the focused field's frame is 2 px in the primary colour | MB `MudBlazor.min.css` (`.mud-input>input.mud-input-root:focus`, `.mud-input-outlined:focus-within`) | confirmed |
| 8 | No existing test counts how often the goods are matched; `GoodsSearchProbe` gives only the shown goods | `GoodsSearchProbe.cs`, `GoodsSearchTests.cs` | confirmed |
| 9 | The colours used here are pairs `CensioThemeTests` checks: text primary and primary on surface and background, action default and lines on both | `CensioThemeTests.cs`, `CensioTheme.cs` | confirmed |
| 10 | The rendered distances, widths, wrapping and focus indicators are as the spec says | to verify: in a browser, by the Reviewer in step 8 (*Tests per criterion*), measured before by the Dev in step 6 | unverified |

## Tests per criterion

| AC | Test(s) | Test file |
| -- | ------- | --------- |
| AC1 | `GoodsSearchFieldRenderShowsIconLabelAndLimit` (both languages) | `tests/Censio.Server.Tests/GoodsSearchFieldTests.cs` |
| AC1 | manual: the Reviewer measures the field in a browser (below) | — |
| AC2 | `GoodsSearchFieldClearButtonFollowsText` (none, text, white space, before the delay ends; both languages; no `tabindex` of -1), `GoodsSearchFieldClearEmptiesAndFocusesField`, `GoodsSearchFieldStartsWithAppliedText`, `GoodsSearchFieldClearIgnoresLateText` | `tests/Censio.Server.Tests/GoodsSearchFieldTests.cs` |
| AC2 | `GoodsSearchClearShowsListOrResult` (list, result), `GoodsSearchClearDropsPendingText` (with and without a blur of the input before the click), `GoodsSearchBlankTextShowsListOrResult` (list, result) | `tests/Censio.Server.Tests/GoodsSearchTests.cs` |
| AC3 | `GoodsSearchTileIsSingleLinkWithIconAndName` (with and without icon), `GoodsSearchPressingTileDropsPendingText` (with and without an applied text; steps below), `GoodsSearchSelectingTileDropsPendingText` (a click without a press, as assistive technology sends it), `GoodsSearchLeavingFieldAppliesText`, `GoodsSearchAddressChangeDropsPendingText`, existing `GoodsSearchSelectingGoodClearsField` | `tests/Censio.Server.Tests/GoodsSearchTests.cs` |
| AC3 | `GoodsSearchFieldClearIgnoresLateText`, `GoodsSearchFieldDroppedTextIsNotApplied` (dropped, emptied) | `tests/Censio.Server.Tests/GoodsSearchFieldTests.cs` |
| AC3 | manual: the Reviewer presses tiles in a browser (below) | — |
| AC4 | `PageNamesGoodsCountGivesSingularPluralAndGrouping` (0, 1, 2, 1204; both languages) | `tests/Censio.Server.Tests/PageNamesTests.cs` |
| AC4 | `GoodsSearchCountShowsMatches` (all, search, 501 goods), `GoodsSearchCountAbsentWithoutTiles` (no match, no goods, result) | `tests/Censio.Server.Tests/GoodsSearchTests.cs` |
| AC5 | existing tests of the list, the cap, the texts and the live updates, `GoodsSearchTypingFiltersList` adapted | `tests/Censio.Server.Tests/GoodsSearchTests.cs`, `tests/Censio.Server.Tests/GoodsMatcherTests.cs` |
| AC6 | manual: the Reviewer measures the grid in a browser (below) | — |
| AC7 | existing `CensioThemeCreatePalettesMeetContrastLevels` | `tests/Censio.Server.Tests/CensioThemeTests.cs` |
| AC7 | manual: the Reviewer checks hover and focus in a browser (below) | — |
| AC8 | `GoodsSearchListElementsCarrySpacingClass` (list, cap, no match, no goods), existing `GoodsSearchResultElementsCarrySpacingClass` | `tests/Censio.Server.Tests/GoodsSearchTests.cs` |
| AC8 | manual: the Reviewer measures the distances in a browser (below) | — |
| AC9 | `GoodsSearchTextChangeMatchesOnce`, `GoodsSearchLanguageSwitchMatchesOnce`, `GoodsSearchThemeSwitchAndRenderMatchNothing`, existing `GoodsSearchTypingReadsNothing` | `tests/Censio.Server.Tests/GoodsSearchTests.cs` |
| AC10 | `GoodsSearchFullListRendersPlainTiles` (500 tiles, at most 4 elements each, no `MudLink` in the list) | `tests/Censio.Server.Tests/GoodsSearchTests.cs` |
| AC11 | existing `GoodsSearchSearchTextInNoLinkOrLog` | `tests/Censio.Server.Tests/GoodsSearchTests.cs` |
| AC11 | existing `ProgramGetRootLoadsResourcesOnlyFromOwnOrigin` | `tests/Censio.Server.Tests/ProgramTests.cs` |
| AC12 | `GoodsSearchStatusHoldsCountOrNoMatchText` (both languages; role `status`; the same element before and after typing; empty over a result and without goods), `GoodsSearchVisibleCountAndNoMatchHiddenFromAssistiveTechnology` | `tests/Censio.Server.Tests/GoodsSearchTests.cs` |

The existing tests named for AC3, AC5, AC7, AC8, AC9 and AC11 get this spec's criterion id as a further category.

`GoodsSearchPressingTileDropsPendingText`: input, mouse down on a tile that does not match the typed text, blur of the
input, click, all without advancing the clock. After the blur the list and the count are unchanged and the field holds the
applied text; after the click and the good's address the result shows and the field is empty, and both stay once the clock
passes the delay. `GoodsSearchLeavingFieldAppliesText`: input and blur alone filter the list without advancing the clock;
it passes from the start.

**Browser check** (AC1, AC3, AC6, AC7, AC8): headless Chromium (`/opt/pw-browsers`, Playwright under
`/opt/node22/lib/node_modules`) against the Release server with `Censio:Ingest:RequireToken=false` and a scratch data
directory, filled over `/ingest` with a catalog and ticks as `docs/areas/contract.md` states; script and data stay in the
scratch directory. One long name without spaces is among the goods. Tolerance 1 px, in the light theme, hover and focus in both:

- Window 1,600 px: field 480 px, several equal columns of at least 220 px, count beside the field.
- Content width 320 px: one column, count below the field, `scrollWidth` of the content not above its `clientWidth`.
- 16 px from the as-of line to the field's frame, and from the frame to the grid, the no-match text, the no-goods text
  and the result's heading; 16 px from the grid to the line of the cap.
- At least seven goods; within 300 ms of typing, a real mouse down on a tile, held 100 and 400 ms, then mouse up: on a tile
  that does not match the text and on one that matches at another position, each with and without an applied text. The
  pressed good opens every time.
- Tab reaches the field, the clear button and each tile once, each with a visible indicator no neighbour covers.

## Approach

**Search field.** New component `GoodsSearchField` ([record 0134](../../docs/decisions/0134-goods-search-field-as-an-own-component-with-its-own-clear-button.md)).
It holds the field's text as `string? _text`, taken from `Value` in `OnInitialized` (fact 4), and renders

- `<div class="censio-search-field">` with the `MudTextField` (`T="string"`, `@bind-Text="_text"`, `Value`,
  `ValueChanged`, and label, `Immediate`, 300 ms, `MaxLength` and `Variant` of today; `Adornment.Start` with
  `Icons.Material.Filled.Search`). Both `Text` and `Value` are passed: fact 3.
- after it, while `_text` is not empty, a `MudIconButton` (`Icons.Material.Filled.Clear`, `Size.Small`, `aria-label` from
  `Texts.ClearSearch`, class `censio-clear-button`). Its handler empties `_text`, hands `string.Empty` to `ValueChanged`
  and focuses the text field.

`Empty()` empties `_text`; `DropPendingText()` sets it back to `Value`, the applied text. Both request a render. No timer code
of our own; instead `ApplyAsync`, the text field's `ValueChanged`, hands a text on only while `_text` still holds it (fact 2).
How the text field gets its state back (`_rejected`): record 0134.

**Pressing a tile** (fact 11). The tile list has one `mousedown` handler, on the `<ul>`, that calls `DropPendingText()`; the
tile's click handler then empties the field. Why not empty on the press, and what a press without a click does: record 0134.

The clear button gets no such handler: going back to an empty applied text would remove it before its click. A press on it
applies the typed text until the click empties the field; the button stays in place.

**Page.** `GoodsSearch` keeps `_searchText` as the applied text and a reference to the component. One private method
empties both; the tile's click handler and `OnParametersSet` call it, the latter as today only when `Good` changed, before
a first render without a component. The search block replaces the text field for every shown view, list or result:

```razor
<div class="censio-goods-search mt-4">
    <GoodsSearchField @ref="_field" @bind-Value="_searchText" />
    <span class="mud-typography mud-typography-body1" aria-hidden="true">12 goods</span>
    <div class="censio-visually-hidden" role="status">12 goods</div>
</div>
```

The status element is always there, so a change of its text is announced; what it and the visible count hold when is stated
in `docs/areas/web-goods.md`, *List and matching*. The match is taken before the block, by the list's `GetMatch` call.

**Tiles** ([record 0133](../../docs/decisions/0133-goods-list-as-plain-tiles-without-virtualization.md)).
`<ul class="censio-tiles mt-4" onmousedown>`, per good `<li><a class="censio-tile mud-paper" href onclick>`, in it the `<img>` of today
when there is an icon, and `<span class="censio-tile-name">`. The cap line, the no-match and the no-goods `<p>` get `mt-4`.

**`censio.css`**, all under `.censio-frame`:

- `censio-goods-search`: wrapping flex row, centred, gap 8 px by 16 px. `censio-search-field`: `position: relative`,
  `flex: 0 1 480px`, `min-width: 0`; in it the margins of `.mud-input-control` are 0 (fact 6), and the input always keeps
  room at its end for the button. `censio-clear-button`: absolute, at the end, vertically centred.
- `censio-tiles`: grid `repeat(auto-fill, minmax(min(220px, 100%), 1fr))`, gap 8 px (room for the focus ring of 4 px),
  no padding, `list-style-type: ""` (`none` makes Safari drop the list semantics).
- `censio-tile`: full height of its cell, grid columns `24px 1fr` with a gap, centred, a 1 px border in the lines colour;
  the name always stands in column 2, so a missing icon leaves its place empty without an element. Hover: border in the
  primary colour and the name underlined; the fill does not change. `censio-tile-name`: `overflow-wrap: anywhere`,
  `min-width: 0`.

**Resource bound** (AC9): the page's one call of `GoodsMatcher.Find` moves into `FindMatch`, which `GoodsSearchProbe`
overrides to count the calls and then calls the base.

Early draft PR: no

## Options considered

The list (virtualization, MudBlazor's grid and cards, a multi-column layout) and the field (`Clearable`, markup in the page,
`@key`, the end adornment) are weighed in records 0133 and 0134. Two more:

- **The visible count itself as the status element:** lost, because it is absent over a result and without a match, and an
  element inserted together with its text is not announced reliably.
- **`role="alert"` or moving the focus to the list:** lost, both interrupt typing (N5).

## Affected projects and types

| Project | Type / file | Change |
| ------- | ----------- | ------ |
| `Censio.Server` | `Components/GoodsSearchField.razor`, `.razor.cs` | new |
| `Censio.Server` | `Components/Pages/GoodsSearch.razor`, `.razor.cs` | search block, tiles, emptying, `FindMatch` |
| `Censio.Server` | `PageNames.cs`, `UiTexts.cs` | count, three texts |
| `Censio.Server` | `wwwroot/css/censio.css` | rules above |

## Signatures (for the Dev's skeleton)

GoodsSearchField in Censio.Server.Components, a public sealed partial component. Value is an editor-required parameter that
starts empty, ValueChanged a parameter, Texts a cascading parameter that starts with the English texts:

- `public string Value { get; set; }`
- `public EventCallback<string> ValueChanged { get; set; }`
- `public UiTexts Texts { get; set; }`
- `public void Empty()`
- `public void DropPendingText()`

GoodsSearch:

- `protected virtual GoodsMatch FindMatch(GoodsView goods, string text)`

PageNames, the number formatted by PageFormat.Number:

- `public static string GoodsCount(int count, UiLanguage language)`

UiTexts, required and init-only like its other texts:

- `public string GoodsCountFormat { get; init; }` — "{0} goods" / "{0} Waren"
- `public string GoodsCountOneFormat { get; init; }` — "{0} good" / "{0} Ware"
- `public string ClearSearch { get; init; }` — "Clear search" / "Suche leeren"

The skeleton holds the three texts and FindMatch for real: the texts are required members, and FindMatch is only the moved
call, which existing tests need.
Existing files the skeleton changes: GoodsSearch.razor.cs, PageNames.cs, UiTexts.cs.

## Test files

`tests/Censio.Server.Tests/`: `GoodsSearchFieldTests.cs` (new), `GoodsSearchTests.cs`, `GoodsSearchProbe.cs` (counts the calls of
`FindMatch`), `PageNamesTests.cs`, `UiTextsTests.cs` (the three texts in `UiTextsGoodsTextsMatchSpec`).

Adapted by the Tester: `GoodsSearchTypingFiltersList` expects the clear button as the only one instead of none. No signature
with existing callers changes.

Files of the change no unit test can cover: `censio.css`, which no coverage measure counts; the browser check covers it.

## Areas

- docs/areas/web-goods.md (+370 words): *Layout* (search block, field width, icon, clear button, count, grid, tile, hover, spacing
  of the list's elements), *List and matching* (tiles for the list with icon and link; count, its grouping and when it shows;
  status message; when a typed text takes effect, the end of the delay or leaving the field, and when it is dropped), *Limits and errors* (all tiles rendered, record 0133), *Related decisions*.
- docs/areas/web-ui.md (+45 words): *Focus ring*.

## Documentation updates

Owner Dev, written against the finished code:

- `docs/areas/web-goods.md`: as above. Sentences the change makes untrue: "the search field … and, below it, the list or the
  result", "as a list of its icon … as a link", and the enumeration of the elements that stand 16 pixels below the one before.
- `docs/areas/web-ui.md`: *Focus ring* says "a control that takes the keyboard focus shows a 2 px outline"; add the exception
  of the search field, whose frame turns 2 px wide in the primary colour. *Texts* only points to `web-goods.md` for the texts of
  that page and stays.
- `docs/USER_GUIDE.md`, *Goods search* / *Warensuche*: tiles, the count and the clear button, English and German.
- `.squad/project.md` (+1 words): `GoodsSearchField` after `GoodsSearch` in *Logging and showing external data*; the Dev
  reports the text, the orchestrator writes it.

Owner Tester: `docs/UNIT_TESTS.md` (Test doubles +8 words): `GoodsSearchProbe` also counts the matches.

Checked and unchanged: `README.md` (names the search only in general), `docs/ARCHITECTURE.md`, `docs/areas/web-pages.md` (its lists
name the page, not its layout), `docs/areas/README.md`.

## Architecture check

No guarantee of `.squad/project.md` is touched: no route, read, setting, store or outbound call changes, and names keep being
rendered as text.

## Security considerations

- [x] Limits on parsed input: the text is still cut by `GoodsMatcher.Normalize` after decoding, in UTF-16 code units; the
  field's `maxlength` stays a convenience.
- [x] Exceptions that reach the user: none.
- The typed text stays in the field's `value` and in memory. The status message holds only the count or a fixed text, never
  the typed text.
- Good names reach the page through Razor's encoding, in the tile as before in the link; `href` and `src` still come from
  `PageAddress.GoodsResultLink` and `IslandDetail.IconAddress`.

## Decision records

- `docs/decisions/0133-goods-list-as-plain-tiles-without-virtualization.md` (Proposed)
- `docs/decisions/0134-goods-search-field-as-an-own-component-with-its-own-clear-button.md` (Proposed)

## Challenge

- M1 (major), MudBlazor applies the pending text on blur, so a mouse press on a tile filters the list before the click:
  accepted, confirmed in the decompiled source. Fact 2 is corrected and fact 11 added; *Approach* sets the field back to the
  applied text on `mousedown` (`DropPendingText`, *Signatures*); the AC3 test raises the press and the blur, and the browser
  check presses tiles with a real mouse. Record 0134 and, as amendments, E5 and AC3 of the spec say the same.
  - Clear button: the same blur happens, but the button stays and the outcome is right (*Approach*); no handler.
  - Tab, then Enter on a tile: Tab applies the typed text at once, so nothing is pending any more, and focus reaches the clear
    button before any tile. The user picks from the filtered list, which is what the text was typed for. Accepted, in E5.

## Out of scope / follow-ups

- A link in a shown result, pressed within 300 ms of typing over it, is replaced by the list the text asks for, as today;
  the result view is out of the spec's scope.
- #325 keeps the icon in the result's heading and on the other pages; the tiles settle its part about the goods list.
