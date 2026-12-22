# Spec: Goods list as tiles with a right-sized search field

Source: Issue #317
Status: Approved by Lead

## Problem

A user who opens the goods page to find a good sees a search field as wide as the page (about 1,230 px for at most 100
characters) above a bare bullet list: one narrow column of up to 500 small links on the left, empty space on the right.
The list is hard to scan, the page does not say how many goods there are or match, and a text can only be deleted by hand.

## Scenarios

- S1: Given a profile with goods in its latest tick, when the user opens `/goods` or `/profiles/{profile}/goods`, then a
  search field at most 480 px wide with a search icon stands above a grid of tiles, one per good, with its icon and
  shown name. The tiles run left to right, row by row, in today's order, without bullet markers.
- S2: While tiles are shown, the number of goods stands next to the field: `<n> goods` / `<n> Waren`, `1 good` /
  `1 Ware`. With an empty field it counts all goods of the latest tick, with a text the matches; it follows typing, a
  new tick and a language switch as the list does.
- S3: While the field holds a text it shows a clear button, named `Clear search` / `Suche leeren` for assistive
  technology. Using it, by mouse or keyboard, empties the field and shows what emptying it by hand shows: all goods, or
  the result when a good is addressed. The keyboard focus is then in the field.
- S4: The user selects a tile anywhere on its area, or focuses it with Tab and presses Enter: the good's result opens at
  the same address as today and the field is empty. Each tile is one link and one tab stop, named by the good.
- S5: A tile under the mouse pointer looks different from the others; the tile, the field or the clear button that has
  the keyboard focus shows it visibly.

## Errors and edge cases

- E1: No good matches: `No good matches the search.` / `Keine Ware passt zur Suche.` as today, no tile and no count; the
  field and its clear button stay.
- E2: The latest tick has no goods: `No goods in the latest tick.` / `Keine Waren im letzten Tick.` as today, no tile and
  no count.
- E3: More than 500 goods match: 500 tiles, then `Showing 500 of <n> goods.` / `500 von <n> Waren angezeigt.` as today.
  The count next to the field gives all matches, not 500.
- E4: The field holds only white space: it counts as empty, so all goods and their count are shown, or the result when a
  good is addressed. The clear button is offered in both cases.
- E5: The user clears the field, selects a tile or otherwise changes the good in the address within the 300 ms before a
  typed text takes effect, also when no text took effect before: the field is empty, the list or the result of that
  action stays, and the typed text never takes effect afterwards. A mouse press on a tile already drops the typed text, so
  the list does not change under the pointer. Leaving the field with Tab makes a typed text take effect at once, as
  today: the tiles reached that way are the matching ones.
- E6: A good without an icon keeps the icon's place empty, so its name lines up with the others.
- E7: A long name, also one without spaces, wraps inside its tile; it neither widens the tile nor overlaps another.
- E8: A narrow window: the grid has fewer columns, down to one, and the count moves below the field when it no longer
  fits beside it. With 320 px of content width nothing on the list view scrolls sideways.
- E9: While a result is shown (a good addressed, the field empty) there is no count and no tile.

## Non-functional requirements

- N1: Up to 500 tiles are rendered without virtualization. Per good a tile has no more elements than today's entry plus
  one, and it is plain markup, not a component. Reasons under *Open questions*.
- N2: The goods are matched at most once per change of the trimmed text, of the shown view or of the language, and not at
  all on a theme switch or any other render. Typing, clearing and switching read nothing from the server's state.
- N3: Text on a tile, hovered or not, and the count reach 4.5:1 in both themes; the search icon, the clear button's icon
  and every focus indicator reach 3:1 (*Contrast* in `docs/areas/web-ui.md`).
- N4: No new package, endpoint, setting, log line or external request. The typed text stays out of addresses, links and
  logs, and names are shown as text, never as markup.
- N5: While the user searches, a screen reader hears the new count, or the no-match text, as a polite status message:
  it interrupts nothing, moves no focus and is spoken once per change of that text. The goods themselves are not read out.

## Acceptance criteria

- AC1: The search field is at most 480 px wide, narrower where the content is, and shows a search icon; its label, the
  300 ms delay and the limit of 100 characters are unchanged (S1).
- AC2: The clear button is present exactly while the field holds a text, has its accessible name in the shown language,
  is reachable with Tab, and empties the field with the outcome, focus and pending-text behavior of S3 and E5. A field
  with only white space shows what an empty one shows, with and without a good addressed (S3, E4, E5).
- AC3: The list shows one tile per listed good with its icon, or the empty icon place, and its shown name. The whole tile
  is a single link to the good's result address of the shown profile. Selecting it empties the field and shows the
  result of the good the user pressed, which stays when a typed text was still pending, whether or not a text took
  effect before. The tiles are the items of one list for assistive technology and show no markers (S1, S4, E5, E6).
- AC4: The count next to the field is right for the full list, a search and more than 500 matches, in both languages,
  singular and plural, with grouped thousands (`1,204 goods` / `1.204 Waren`). It is absent without a tile and over a
  result (S2, E1, E2, E3, E9).
- AC5: The order, the matching rules, the cap with its text, the no-match and no-goods texts, the switching between list
  and result and the live updates are as before (E1, E2, E3).
- AC6: The tiles fill the width in equal columns of at least 220 px, or one column where less is available. Long names
  wrap, and at 320 px of content width nothing on the list view scrolls sideways (S1, E7, E8).
- AC7: A hovered tile is marked; a focused tile, field and clear button show a visible focus indicator; the contrast of
  N3 holds in both themes (S5, N3).
- AC8: The search block, the list, the line of the cap, the no-match and no-goods texts and the result's heading each
  stand 16 px below the element before them, with the spacing class of the other data pages. The distance is the one
  rendered in a browser, for the search block from and to the field's frame while the count is beside it (S1).
- AC9: One change of the text or of the language causes one match, a theme switch or a further render none, and none of
  them a read (N2).
- AC10: A list of 500 goods is rendered completely, within the markup bound of N1 (N1).
- AC11: With a search text holding markup and pattern characters, no address, link or log line carries the text, and a
  name holding markup shows as text; the page loads nothing from another site (N4).
- AC12: The changed count and the no-match text reach assistive technology as N5 says, in the shown language (N5).

## Out of scope

- The result view of a selected good (#313) and the icon in its heading (#325; the tiles centre their own icon).
- The phone and tablet layout (#53) beyond the reflow of E8.
- Sorting, grouping or filtering the goods, figures on a tile, and any change of the cap or the matching rules.
- Grouped thousands in the text of the cap, which the issue keeps unchanged: above 999 goods it reads `1204` beside a
  count of `1,204`.

## Open questions

- Are 500 tiles acceptable, or is virtualization needed? Answered: acceptable. The measured cost in
  `docs/areas/web-goods.md` covers building the view and searching (0.3 ms for 2,048 goods), not rendering, so it cannot
  settle the question alone; the cap bounds the render, and N1 keeps the work per good near today's. Virtualization
  would take the tiles outside the window from the browser's page search, the tab order and screen readers.
- How large is the icon? Answered: 24 px as today, the size used on every page.
- Is there a count beside the no-match and no-goods texts? Answered: no. They already say it, and the trade routes page
  shows no summary without a table either.
- Are the thousands grouped? Answered: yes, as the issue asks and as the trade routes summary does. *Number formats* of
  `docs/areas/web-pages.md` states no grouping for counts, so `web-goods.md` states it for this one.
- Do the existing tests cover everything the issue says stays unchanged? Answered: no. The test of typing expects a page
  without any button, which the clear button contradicts, and the tests with `GoodsSearchProbe` check that no earlier
  view is kept, not how often the goods are matched; AC9 needs a test of its own.
- Does the focus outline of `censio.css` reach the search field? Answered: no. MudBlazor's more specific rule removes the
  outline from the input and draws the field's frame 2 px wide in the primary colour instead. That frame is the
  field's focus indicator (AC7), and `web-ui.md`, which claims the outline for every control, is corrected.

## Area documents

- `docs/areas/web-goods.md`: *Layout* (field width, search icon, clear button, count, tile grid, spacing), *List and
  matching* (tiles instead of the list, when the count shows, its format and its status message, a pending text dropped),
  *Limits and errors* (500 tiles without virtualization).
- `docs/areas/web-ui.md`: *Texts* (count and clear button, or the pointer to `web-goods.md`), *Focus ring* (the field's
  frame).
- Beside the area documents: the *Goods search* entry of `docs/USER_GUIDE.md`, in English and German, gets the count and
  the clear button. `README.md` mentions the search only in general terms and stays.

## Challenge

- M1 (major), a tile selected while a typed text is pending: accepted. E5 covers clearing, selecting a tile and any other
  change of the good in the address; AC3 names the tile, also when no text took effect before. This corrects a defect of
  today's page, where the pending text replaces the result with the list.
- m1, white space on a result's address: accepted. E4 states both cases, and AC2 covers the clear button in both.
- m2, list semantics and markers in no criterion: accepted, in AC3.
- m3, 16 px wrong through MudBlazor's own margins: accepted. AC8 is about the rendered distance, not only the class, and
  includes the result's heading, which follows the same search block.
- m4, user guide missing: accepted, named under *Area documents*.
- m5, the changing count and assistive technology: accepted, decided as a polite status message (N5, AC12). The result of
  typing appears away from the focus, so without a message a screen reader user would not learn that the list changed.

## Amendments

| Criterion | Change | Reason | Step | Decided by |
| --------- | ------ | ------ | ---- | ---------- |
| AC3 (with E5) | The result is that of the pressed good; a press on a tile drops a typed text; Tab applies it at once | MudBlazor applies a waiting text when the field loses the focus, so a press changed the list before the click | 2b | Lead |
