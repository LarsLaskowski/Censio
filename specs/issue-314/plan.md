# Plan: Space the regions page and move the delete-history block below the table

Source: Issue #314
Tier: trivial — markup reorder and spacing classes on one page plus a decision record; the block's condition and all behavior stay.
Security areas touched: Network exposure (the history deletion's button on `/profiles/{profile}/regions`: only its position; `DeletionHostRule`, the handlers' checks and the dialog unchanged); Logging and showing external data (`Regions`: markup layout only, names stay text)

## Problem / root cause

`Regions.razor` lines 17–24 render the button and the inline refusal `<span>` after `DataStatus`, before the status text
or table; no element carries a spacing class, and MudBlazor's reset zeroes margins.

## Verified facts

| # | Claim | Evidence | Status |
| - | ----- | -------- | ------ |
| 1 | `mt-4` is `margin-top:16px !important`, `*{margin:0}`, `.mud-typography{margin:0}` (MudBlazor 9.16.0) | #313 plan facts 3–4; `GoodsSearch.razor` uses `mt-4` | confirmed |
| 2 | #313 introduced no spacing class; it used MudBlazor's `mt-4` and left the status `p` unspaced | commit 94649e2, `GoodsSearch.razor` lines 19–25 | confirmed |
| 3 | No test depends on the position; none pins "no button in `Not found.`" | `RegionsTests.cs` (`Buttons` by text; lines 447–493, 722–738) | confirmed |
| 4 | No released record states the button's position (record 0085 does not) | `docs/decisions/0085-*.md`; grep | confirmed |
| 5 | `Regions.razor` and `RegionsTests.cs` carry no analyzer diagnostic today | to verify: *Analyzer gate* on a scratch clone with a harmless edit in both, orchestrator, before step 6 (this session has no `dotnet`) | unverified |

## Acceptance criteria

- AC1: The regions table carries `mt-4`, and the delete-history block (a `div` holding the button) carries `mt-4`; no
  `style` attribute on either. The status text keeps its current markup (no class).
- AC2: The delete-history block follows the table, or the status text, in document order; no button stands between the
  as-of line and the table; the refusal text is a `p` with `mud-typography mud-typography-body2 mt-2`, the next element
  after the button inside the block.
- AC3: On `/profiles/{profile}/regions` exactly one `Delete history` / `Verlauf löschen` button in every state but `Not
  found.`; none on `/regions` and none in `Not found.` (unchanged).
- AC4: Untrusted host: button disabled, refusal text shown; trusted: enabled, no refusal text (unchanged).
- AC5: Dialog, `Cancel`, `Delete`, the failure text and the redirect to `/regions` behave as before.

## Tests per criterion

| AC | Test(s) | Test file |
| -- | ------- | --------- |
| AC1 | `RegionsLayoutSpacesTableAndDeleteBlock` (ready page: `.mud-simple-table` and the button's parent `div` carry `mt-4`, neither has `style`) | `tests/Censio.Server.Tests/RegionsTests.cs` |
| AC2 | `RegionsDeleteBlockFollowsTableWithHintBelowButton` (untrusted host, English and German DataRows: the block's previous element sibling is the table root; the button's next element sibling is the refusal `p` with `mud-typography-body2` and `mt-2`); `RegionsDeleteBlockFollowsNoDataText` (profile without tick: the block, with `mt-4`, directly follows the no-data `p`, which has no `class`) | same |
| AC3 | `RegionsNotFoundOffersNoDeleteHistory` (unknown profile GUID, host untrusted: no button, no refusal text); `RegionsProfileAddressOffersDeleteHistory`, `RegionsNewestAddressOffersNoDeleteHistory`, `RegionsDeleteDialogWhileLoadingNamesProfileAsSwitch` (existing, category AC3 added) | same |
| AC4 | `RegionsUntrustedHostDisablesButtonAndIgnoresEvent`, `RegionsProfileAddressOffersDeleteHistory` (existing, category AC4 added) | same |
| AC5 | `RegionsDeleteDialogShowsSpecTexts`, `RegionsDeleteConfirmedDeletesProfileOfDialog`, `RegionsDeleteCancelledDeletesNothing`, `RegionsDeleteFailedShowsFailureText` (existing, category AC5 added) | same |

## Approach

`Regions.razor`, top to bottom: h1; profile `p`; `DataStatus`; status `p` (unchanged, no class) or
`<MudSimpleTable Dense="true" Hover="true" Class="mt-4">`; then the moved block
`@if (Profile is not null && Mode != PageMode.NotFound)` (same condition) as
`<div class="mt-4">` with the `MudButton` (unchanged) and, when `DeletionAllowed == false`,
`<p class="mud-typography mud-typography-body2 mt-2">@Texts.DeleteHistoryHostRefused</p>`; then the `MudDialog`
(unchanged). A `p` is a block box, so the hint starts below the button. Header block and `censio.css` unchanged.

Early draft PR: no

## Affected projects and types

| Project | Type / file | Change |
| ------- | ----------- | ------ |
| Censio.Server | `Components/Pages/Regions.razor` | block moved, spacing classes |

## Signatures (for the Dev's skeleton)

None: no API member changes.

## Test files

`tests/Censio.Server.Tests/RegionsTests.cs` (Tester, step 6 mode `coverage`). Existing call sites affected: none.
Files no unit test can cover: none.

## Areas

- `docs/areas/web-pages.md` (4567 words, +75 words): *Regions* — new bullet: the table stands 16 pixels (MudBlazor's
  `mt-4`) below the as-of line. *Deleting a profile's history* — first bullet: the button stands in a block of its own
  below the table, or below the status text while the page shows none, 16 pixels (`mt-4`) below it; the refusal
  bullet's "follows it on the same line" becomes "stands below it, 8 pixels (`mt-2`) apart". *Related decisions*: 0129.

## Documentation updates

By the Dev, once green:
- `docs/areas/web-pages.md`: as *Areas*.
- `docs/USER_GUIDE.md` line 370: "has the button `Delete history`" → "has the button `Delete history` below its table";
  line 806: "hat die Schaltfläche `Verlauf löschen`" → "hat unter ihrer Tabelle die Schaltfläche `Verlauf löschen`".
- Swept without change: the other `web-*.md` (only "no button"), `history-deletion.md`, `web-ui.md`,
  `docs/ARCHITECTURE.md`, `README.md`; no changelog file.
- *Image build check* (`.razor` change): Dev, step 6.

## Architecture check

No guarantee touched: no new request or resource, no contract, store or host-rule change.

## Security considerations

- [x] No limits.
- [x] No exception reaches a user-visible message.

## Decision records

- `docs/decisions/0129-delete-history-button-below-the-regions-table.md` (Proposed).

## Out of scope / follow-ups

- Spacing inside the header block: shared by every data page (`DataStatus`); the goods page left it too.
