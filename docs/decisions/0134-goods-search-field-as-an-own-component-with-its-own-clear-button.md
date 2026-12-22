# 0134: The goods search field is a component of its own with its own clear button

- **Status:** Proposed
- **Date:** 2026-12-22
- **Area:** web-goods
- **Source:** Issue #317
- **Supersedes:** —

## Context

The search field applies a typed text after 300 ms. Issue #317 asks for a clear button named in the page's language. The
page also has to drop a text that is still waiting when the user clears the field, selects a good or changes the
address: before, that text replaced the opened result with the list. MudBlazor 9.16.0's own clear button is out of
the tab order, takes its name from MudBlazor's culture-based texts, which the web UI does not use
([record 0072](0072-web-ui-texts-from-an-own-table-without-culture-data.md)), and is missing for a text of white space.

## Options considered

1. **A component that keeps the text in the field, with an own clear button, and hands the page only the applied text**
   (chosen) — the button follows every keystroke while the page with its up to 500 tiles is not rendered for it. An
   emptied field also disarms a waiting text, because MudBlazor reads the field's text when its delay ends.
2. **MudBlazor's `Clearable`** — no code; but it fails the keyboard, the language and the white-space case above.
3. **The same markup inside the page** — no new type; but every keystroke renders the whole list again, before the delay.
4. **A new field through a changed `@key` whenever it is emptied** — ends the delay with the old field; but the
   browser's input is replaced and loses the focus.
5. **The field's end adornment as the button** — named and reachable; but a field has one adornment, and the search icon
   takes it.

## Decision

Option 1: `GoodsSearchField` owns the text in the field, the delay and the clear button; the page owns the applied text and
tells the component to empty itself when a good is selected or the good of the address changes. The behavior is stated in
[`web-goods.md`](../areas/web-goods.md), *Layout* and *List and matching*.

## Consequences

- Dropping a waiting text rests on MudBlazor reading the text at the end of the delay; tests with a controlled clock hold
  it, so an update that changes this fails them.
- The button lies over the field by rules in `censio.css`, which a MudBlazor update can shift.
- Another page that needs a search field can take the component once its label becomes a parameter.
