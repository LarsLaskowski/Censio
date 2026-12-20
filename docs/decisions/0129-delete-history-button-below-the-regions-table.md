# 0129: The delete-history button stands below the regions table, its hint below the button

- **Status:** Accepted
- **Date:** 2026-12-20
- **Area:** web-pages
- **Source:** Issue #314
- **Supersedes:** —

## Context

The region overview of a profile (`/profiles/{profile}/regions`) showed the outlined `Delete history` button, and on a
page of an untrusted host its long refusal text (about 150 characters in German) on the same line, directly between the
as-of line and the regions table, with no gap to either ([`web-pages.md`](../areas/web-pages.md), *Deleting a profile's
history*). A rarely used, destructive action took the most prominent place of the page and pushed the table down. The
goods page solved its spacing with MudBlazor's `mt-4` ([record 0128](0128-goods-result-tables-share-fixed-column-widths.md),
[`web-goods.md`](../areas/web-goods.md), *Layout*). The deletion, its dialog and the host rule
([record 0085](0085-deletion-only-from-pages-opened-by-a-trusted-host.md)) stay as they are.

## Options considered

1. **A block of its own below the table (or below the status text while the page shows no table), the button first and
   the hint as a paragraph below it** (chosen) — the figures come first and the destructive action last, also in the tab
   order; the block is rendered in the same states as before, so nothing about when the deletion is offered changes.
2. **The page's footer area** — the frame has no per-page footer; adding one is a change of the frame for every page,
   out of this issue's scope.
3. **Keep the place under the as-of line and only add gaps and break the hint onto its own line** — the action stays
   the first thing after the header, which is what the issue reports.
4. **The hint as a tooltip of the button** — a disabled button takes no focus and shows no tooltip reliably, so the
   reason it is disabled would be hidden.

## Decision

Option 1: on `/profiles/{profile}/regions` the button and the refusal text form one block after the table or the status
text, separated by MudBlazor's `mt-4`, with the refusal text a paragraph below the button; the table stands `mt-4` below
the as-of line. The layout is stated in [`web-pages.md`](../areas/web-pages.md).

## Consequences

- A profile with many regions puts the button below the fold; the user scrolls to it, which suits a rarely used action.
- Keyboard users reach the button after the table's region links instead of before them.
- The spacing uses MudBlazor's utility classes, as the goods page does; no rule is added to `censio.css`.
