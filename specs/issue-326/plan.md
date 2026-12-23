# Plan: Readable warning colours for the Companion banner

Source: Issue #326
Tier: trivial — two colour literals of the theme change and no logic or control flow does; as an edit it would be a `patch`, but the contrast test and the documentation take the diff past the 30 lines of `PATCH_MAX_LINES`
Security areas touched: none

## Problem / root cause

`CensioTheme.CreateLightPalette` and `CreateDarkPalette` (`src/Censio.Server/CensioTheme.cs`) set no `Warning`, so the
banner of `DataStatus.razor` (`MudAlert`, `Severity.Warning`, default text variant) takes MudBlazor's defaults. On the light
page its text reaches 2.67:1 (4.5:1 needed) and its icon 1.81:1 (3:1 needed). The dark theme passes with the defaults.

## Verified facts

Measured with MudBlazor 9.16.0: `MudThemeProvider` with the theme and a warning `MudAlert`, rendered with MudBlazor's own
stylesheet in headless Chrome, colours read by `getComputedStyle`, ratios by the WCAG 2.1 formula of `CensioThemeTests`.

| # | Claim | Evidence | Status |
| - | ----- | -------- | ------ |
| 1 | The theme sets no `Warning`; the contrast tests do not cover it | `CensioTheme.cs`, `CensioThemeTests.cs` read | confirmed |
| 2 | The banner's text is `WarningDarken`, its background `Warning` at `HoverOpacity` (0.06), its icon `Warning` at opacity 0.9 | `MudBlazor.min.css`: `.mud-alert-text-warning`, `.mud-alert-text-warning .mud-alert-icon`, `.mud-alert-icon`; computed styles agree | confirmed |
| 3 | What lies behind the banner is the palette's `Background` | `body` has that colour; `MudLayout`, `MudMainContent` and `MudContainer` set none; `censio.css` and the pages put no surface around `DataStatus` | confirmed |
| 4 | Light default: text `rgb(214,129,0)` 2.67:1, icon 1.81:1, both too low | measurement | confirmed |
| 5 | Dark default: text `rgb(214,143,0)` 6.04:1, icon 7.07:1, both enough | measurement | confirmed |
| 6 | Light `#8A4B00`: text `rgb(102,56,0)` 8.40:1, icon 4.74:1 | measurement | confirmed |
| 7 | Dark `#FFB74D`: text `rgb(255,169,41)` 8.42:1, icon 7.81:1 | measurement | confirmed |
| 8 | `WarningDarken` is a `string` that MudBlazor derives from `Warning` when unset, and `new MudColor(...)` reads it | probe | confirmed |
| 9 | Nothing else in `src/` uses the warning colour | search for `Severity.`, `Color.Warning`, `color-warning`, `MudAlert`: only `DataStatus.razor` | confirmed |

## Acceptance criteria

- AC1: In both themes the banner's text (`WarningDarken`) reaches at least 4.5:1 and its icon (`Warning` at opacity 0.9)
  at least 3:1 against the rendered background (`Warning` at `HoverOpacity` over `Background`).
- AC2: `Warning` is `#8A4B00` in the light and `#FFB74D` in the dark palette.
- AC3: The banner is rendered as MudBlazor's warning alert in the text variant (class `mud-alert-text-warning`), the
  variant whose colours AC1 computes.

## Tests per criterion

| AC | Test(s) | Test file |
| -- | ------- | --------- |
| AC1 | `CensioThemeWarningBannerMeetsContrast` (light, dark) | `tests/Censio.Server.Tests/CensioThemeTests.cs` |
| AC2 | `CensioThemeWarningBannerMeetsContrast` (expected colour per row, as in `CensioThemeDeltaColoursMeetTextContrast`) | `tests/Censio.Server.Tests/CensioThemeTests.cs` |
| AC3 | `DataStatusBannerUsesWarningTextVariant` | `tests/Censio.Server.Tests/DataStatusTests.cs` |

## Approach

- Dev: `Warning = "#8A4B00"` in the light and `Warning = "#FFB74D"` in the dark palette, each between `Error` and
  `Success`. `WarningDarken` stays derived.
- Tester: the test composes the two translucent layers with a private helper in `CensioThemeTests` (source over an opaque
  background, per channel, rounded to a byte) and passes the results to the existing `ContrastRatio`. The opacity 0.9 is a
  named constant whose comment names `.mud-alert-icon` of MudBlazor's stylesheet; `HoverOpacity` is read from the palette.
- The issue asks for both palettes once one value fails. The dark default would pass, but setting it keeps the pair the
  project's own, so a MudBlazor update cannot change it.
- `WarningContrastText` stays at the default: only a filled warning uses it, and there is none.

Early draft PR: no

## Affected projects and types

| Project | Type / file | Change |
| ------- | ----------- | ------ |
| `Censio.Server` | `CensioTheme` | `Warning` in both palettes |
| `Censio.Server.Tests` | `CensioThemeTests`, `DataStatusTests` | one new test each |

## Signatures (for the Dev's skeleton)

none

## Test files

`tests/Censio.Server.Tests/CensioThemeTests.cs` and `tests/Censio.Server.Tests/DataStatusTests.cs`, both existing.
Existing call sites of a changed signature: none. Files no unit test can cover: none.

## Areas

`docs/areas/web-ui.md` (+35 words): the palette table and *Contrast*.

## Documentation updates

- `docs/areas/web-ui.md` (Dev): in the palette table a row `Warning (the Companion banner)` with both colours, between
  Error and Success; in *Contrast* the bullet that ends with the link to issue 326 is replaced by the pair: the banner's
  text (the darkened warning colour) 4.5:1 and its icon 3:1 on the banner's tinted background over the page background.
- `docs/decisions/0132-start-page-shows-the-newest-profile-and-keeps-the-bare-version-line.md`: done by the Lead with this
  plan; its consequence said no test covers the banner's colours.

## Architecture check

No guarantee of `docs/ARCHITECTURE.md` is touched.

## Security considerations

- [x] Limits on parsed input: no limits.
- [x] Exceptions that reach a user-visible text: none.

## Decision records

- none: no decision beyond the obvious fix. Record 0132 (unreleased) gets its outdated consequence corrected.

## Out of scope / follow-ups

none
