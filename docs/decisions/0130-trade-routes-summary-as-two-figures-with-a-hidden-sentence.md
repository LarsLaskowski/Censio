# 0130: The trade routes summary shows two figures, its sentence kept as hidden text for assistive technology

- **Status:** Accepted
- **Date:** 2026-12-21
- **Area:** web-trade-routes
- **Source:** Issue #316
- **Supersedes:** —

## Context

The trade routes page showed its summary as one plain paragraph, `<n> trade routes, <p> with problems or lost ships.`,
directly under the as-of line and directly above the table. Readers overlooked it as part of the header metadata
(issue #316, 62 routes on v1.1.0). The issue asks for the route count and the problem count as prominent figures, the
problem figure in the palette's `Error` colour above 0, and the sentence still read in one piece by a screen reader.
The goods and regions pages space their content with MudBlazor's `mt-4`
([record 0128](0128-goods-result-tables-share-fixed-column-widths.md),
[record 0129](0129-delete-history-button-below-the-regions-table.md)). The palette's contrast test covers text primary
and `Error` on the page background in both themes ([`web-ui.md`](../areas/web-ui.md), *Contrast*). The figures, the
ordering and the reads stay as they are.

## Options considered

1. **Two figures as plain text on the page background, each a large number with its label, in a wrapping row; the
   sentence in a visually hidden paragraph and the figures `aria-hidden`** (chosen) — a screen reader reads the
   sentence of today once, and sighted readers see the counts first. The colour pairs are ones the contrast test
   already checks. It needs a visually-hidden class, a row class and a figure class in `censio.css`.
2. **MudBlazor chips or papers with a fill, the problem chip filled with `Color.Error`** — they look like key figures,
   but the fill adds pairs the test does not cover. A filled `Error` chip in the dark theme (`#FF8A80`) with white
   contrast text stays below 4.5:1. A chip also reads as a control.
3. **The sentence as the `aria-label` of the block** — ARIA 1.2 does not allow a name on a generic `div`, and screen
   readers do not read it reliably. A role that allows a name (`group`, `img`) changes how the block is announced.
4. **Keep the sentence visible and only enlarge and space it** — the counts stay inside a sentence, which is what the
   issue reports as easy to overlook.
5. **The sentence visible next to the figures** — the same numbers shown twice on screen.

## Decision

Option 1. The page shows the two summary figures in a row `mt-4` below the as-of line, with the table `mt-4` below
them. A visually hidden paragraph holds the summary sentence, and the visible figures are hidden from assistive
technology. One helper in `PageNames` gives the sentence and both figures from the one set of routes. The layout and
texts are stated in [`web-trade-routes.md`](../areas/web-trade-routes.md).

## Consequences

- The sentence and the figures cannot disagree, because one call counts them.
- Copying the page text copies the hidden sentence as well as the figures.
- `censio.css` gains a general visually-hidden class that other pages can reuse for screen-reader-only text.
- A later wish for filled "key figure" cards would need new contrast pairs in the theme test.
