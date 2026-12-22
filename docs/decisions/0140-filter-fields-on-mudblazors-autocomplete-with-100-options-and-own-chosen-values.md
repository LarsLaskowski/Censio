# 0140: The filter fields use MudBlazor's autocomplete with at most 100 options and show the chosen values themselves

- **Status:** Proposed
- **Date:** 2026-12-22
- **Area:** web-trade-routes
- **Source:** Issue #320
- **Supersedes:** —

## Context

A filter field offers up to 1,024 folders, 52,428 stations or 116,508 goods, and several stations and goods can be chosen.
It has to work with the keyboard and carry names in the page's language.

## Options considered

1. **One component over `MudAutocomplete`, emptied after each choice, with the chosen values as a list of its own below**
   (chosen) — the list box roles and keys are MudBlazor's (checked by a rendered probe of 9.16.0); the options are searched
   on the server, so only the shown ones are rendered.
2. **`MudSelect` with multi-selection** — shows the chosen values itself; but it renders every option and has no search.
3. **An own list box** — full control; but its keyboard and focus rules and its placement would be ours to keep.
4. **`MudChip` for the chosen values** — ready made; but the name of its close button comes from MudBlazor's culture-based
   texts, which the web UI does not use ([0072](0072-web-ui-texts-from-an-own-table-without-culture-data.md)).
5. **MudBlazor's `FocusAsync()` after a reset or a removed value** — no script; but it scrolls to the field, and the keyup of
   the Enter that pressed the button then opens the list (`MudAutocomplete.razor.cs` of 9.16.0).

## Decision

Option 1 for all three fields, the single folder included, which a new choice replaces. The focus moves to a
field by a function of `wwwroot/js/censio.js` that prevents the scroll and swallows that keyup. The cap, the matching and the texts
are in [web-trade-routes](../areas/web-trade-routes.md).

## Consequences

- No unit test covers the script (its coverage exclusion: [0071](0071-web-ui-choices-kept-in-browser-cookies-written-by-a-script.md));
  a change of `focusField` is checked in a browser.
- An option past the first 100 is reached by typing only.
- An open list keeps the options it shows until the user types or opens it again, also when a new set arrives.
- A MudBlazor update can change the markup of the field; the tests of the component open it and choose from it.
