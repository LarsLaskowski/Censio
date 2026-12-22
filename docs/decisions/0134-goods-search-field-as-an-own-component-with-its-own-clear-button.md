# 0134: The goods search field is a component of its own with its own clear button

- **Status:** Accepted
- **Date:** 2026-12-22
- **Area:** web-goods
- **Source:** Issue #317
- **Supersedes:** —

## Context

The search field applies a typed text after 300 ms. Issue #317 asks for a clear button named in the page's language. The
page also has to drop a text that is still waiting when the user clears the field, selects a good or changes the
address: before, that text replaced the opened result with the list. MudBlazor applies a waiting text at the end of the
delay or as soon as the field loses the focus, so a mouse press on a good filters the list before the click arrives, and
the click hits another good or none. MudBlazor 9.16.0's own clear button is out of
the tab order, takes its name from MudBlazor's culture-based texts, which the web UI does not use
([record 0072](0072-web-ui-texts-from-an-own-table-without-culture-data.md)), and is missing for a text of white space.

## Options considered

1. **A component that keeps the text in the field, with an own clear button, and hands the page only the applied text**
   (chosen) — the button follows every keystroke while the page with its up to 500 tiles is not rendered for it. The
   component hands a text on only while the field still holds it, so an emptied or reset field drops a waiting text. For a
   mouse press the page sets the field back to the applied text on `mousedown`, before the focus leaves the field.
2. **MudBlazor's `Clearable`** — no code; but it fails the keyboard, the language and the white-space case above.
3. **The same markup inside the page** — no new type; but every keystroke renders the whole list again, before the delay.
4. **A new field through a changed `@key` whenever it is emptied** — ends the delay with the old field; but the
   browser's input is replaced and loses the focus.
5. **The field's end adornment as the button** — named and reachable; but a field has one adornment, and the search icon
   takes it.

For the mouse press on a good, three alternatives to going back to the applied text on `mousedown`:

- **Emptying the field only in the click handler** — less code; but too late, in a browser the wrong good or none opened.
- **Emptying the field on `mousedown`** — one method less; but with an applied text the full list appears under the pointer.
- **Preventing the default of `mousedown`, so the field keeps the focus** — no blur; but the delay can still end during the
  press.

## Decision

Option 1: `GoodsSearchField` owns the text in the field, the delay and the clear button; the page owns the applied text and
tells the component to drop a waiting text when a good is pressed and to empty itself when a good is selected or the good
of the address changes. The behavior is stated in [`web-goods.md`](../areas/web-goods.md), *Layout* and *List and matching*.

## Consequences

- MudBlazor can apply a text that was already dropped: it learns of a drop only with the next render, which can come
  after the field lost the focus, and on losing the focus it reads the text first and then waits for its delay to be
  cancelled, so a clear or a drop can also run during that wait. The component therefore compares every text MudBlazor
  applies with the one in the field and does not hand on another. MudBlazor has by then taken the rejected text as its
  value, and takes a parameter only when it differs from the one before; so the component renders the field once with
  the rejected text and once with its state from before. Without that, the same text typed again would have no effect.
- One test calls MudBlazor's non-public `SetValueCoreAsync` by reflection, because only the field's own value change shows
  whether its state is restored; a MudBlazor update that renames the method fails the test with a message.
- That the list stays under the pointer rests on `mousedown` arriving before the blur, which only a browser shows.
- Leaving the field with Tab applies the typed text at once, so the keyboard reaches the filtered list.
- A press on the list that does not end in a click drops a waiting text; the field then shows the applied one.
- The button lies over the field by rules in `censio.css`, which a MudBlazor update can shift.
- Another page that needs a search field can take the component once its label becomes a parameter.
