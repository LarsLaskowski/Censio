# Issue #325: Lead plan (mode `plan`)

**Tier: `patch/security`.** Three small, exactly named edits (one class attribute, one CSS rule, one documentation bullet) plus two test assertions, with no change to logic or control flow. It is `/security` only because `GoodsSearch` and the `/goods` pages are listed in `.squad/project.md` (*Logging and showing external data*, *Network exposure*). The edits change no encoding, route, input or header, and create no security control.

No `plan.md`, no decision record. One option: the issue itself asks for one shared style, and nothing else on the site needs a change.

## What the code does today (claims checked)

| # | Claim | Evidence | Status |
| - | ----- | -------- | ------ |
| 1 | The icon in the heading of a selected good is off-centre | `GoodsSearch.razor` line 71 to 77: a plain `<img>` in an `<h2>`. Headless Chrome with MudBlazor 9.16.0 CSS and `censio.css`: icon centre 3.5 px above the text's line-box centre, gap 6.7 px (a white-space character) | confirmed |
| 2 | The icon in the search result list is off-centre | Outdated since PR 329: `.censio-tile` is a grid with `align-items: center` and `column-gap: 8px`. Measured: 0 px off, gap 8 px | refuted on current `main` |
| 3 | Icons in tables are handled by `.censio-icon` | Island detail, balance, efficiency, economics and workforce drill-down all use `<td class="censio-icon">`. One representative row measured: 0.02 px off. The icon has a column of its own, so its gap is the table's cell padding (32 px measured), the same on all these tables | confirmed |
| 4 | Other icons before text | Navigation drawer, measured on the running server's start page: 0.5 px off, 12 px gap on all four entries. Start cards: the icon stands above the heading by design (`docs/areas/server.md`), not in front of it. App bar menu, alert and search field use MudBlazor's own layout (read, not measured) | no change needed |
| 5 | The planned rule centres the heading | Same probe with the rule: 0.01 px off, gap 8 px. Also centred when the name wraps to several lines; without an icon the text starts at the left edge | confirmed |

The remaining defect is therefore the result heading alone.

## Acceptance criteria

- AC1: The heading (`h2`) of a selected good on the goods page shows the good's icon vertically centered with its name, 8 pixels apart, through the shared style `.censio-icon-label` in `wwwroot/css/censio.css`. A good without an icon shows its name at the heading's start.
- AC2: `docs/areas/web-goods.md` states this layout of the result heading.

## Exact edits

**1. `src/Censio.Server/Components/Pages/GoodsSearch.razor`** (owner: orchestrator; covered by the test in edit 4)

Replace
```razor
        <h2 class="mud-typography mud-typography-h5 mt-4">
```
with
```razor
        <h2 class="censio-icon-label mud-typography mud-typography-h5 mt-4">
```

**2. `src/Censio.Server/wwwroot/css/censio.css`** (owner: orchestrator; covered by the test in edit 4)

Insert after the rule `.censio-frame .censio-icon img { … }`, with one blank line before and after:
```css
.censio-frame .censio-icon-label {
    display: flex;
    align-items: center;
    gap: 8px;
}
```

**3. `docs/areas/web-goods.md`** (+about 40 words, now 2511 of 5000; owner: orchestrator; check: read by Security in the review round, plus `decision-check.py` in the stamp)

In *Layout*, insert as a new bullet between the bullet that ends "Keyboard focus is shown as [`web-ui.md`](web-ui.md), *Focus ring*, states." and the bullet that starts "Only the field shows the typed text":
```markdown
- The result heading (`h2`) is the good's icon (24 pixels), when it has one, and its shown name, vertically centered with
  each other and 8 pixels apart: the shared style `.censio-icon-label` of `wwwroot/css/censio.css` for an icon in front of
  text outside a table and a tile.
```

**4. `tests/Censio.Server.Tests/GoodsSearchTests.cs`** (owner: `squad-tester`, before edits 1 to 3)

Extend the existing test `GoodsSearchResultAddressShowsGoodWithEmptyField`; a separate test would push the diff past the 30-line budget.

- Add `[TestCategory("AC1")]` above its `[TestCategory("AC7")]`.
- Insert directly after the assertion "The result heading should show the good's icon":
```csharp
        Assert.IsTrue(page.Find("h2").ClassList.Contains("censio-icon-label"), "The result heading should use the shared style of an icon before text");
        Assert.MatchesRegex(@"\.censio-icon-label\s*\{\s*display:\s*flex;\s*align-items:\s*center;\s*gap:\s*8px;\s*\}", RepositoryDocument.Read("src/Censio.Server/wwwroot/css/censio.css"), "The shared style should centre the icon with the text, 8 pixels apart");
```

On the unfixed head the test must fail at the first new assertion (class missing). The pattern contains `\.`, `\s` and `\{`: check on disk after writing and after *Format* that the backslashes are still there.

## Tests per criterion

| AC | Test / check |
| -- | ------------ |
| AC1 | `GoodsSearchTests.GoodsSearchResultAddressShowsGoodWithEmptyField` (class and rule). bUnit cannot measure pixels; the centring was measured in the browser probe above |
| AC2 | Security reads the bullet against the CSS in the review round |

## Gates and budget

- **Size:** about 14 changed lines outside `specs/` (razor 2, CSS 6, documentation 3, test 3); the limit is 30.
- **Existing diagnostics:** none. I ran the *Analyzer gate* in a scratch worktree with the razor and CSS edits and the two assertions: 0 diagnostics, PASS. It did not include the extra `TestCategory` line. No suppression or forced fix is needed. I did not run the test itself; that is the Tester's and the gates' job.
- **Stamp:** the diff touches production code, so *Format check*, *Analyzer gate*, *Test with coverage* and *Coverage gate* run. If the stamp asks for a check for the stylesheet, use:
  `--check "dotnet test tests/Censio.Server.Tests/Censio.Server.Tests.csproj -c Release --no-build --filter FullyQualifiedName~GoodsSearchTests.GoodsSearchResultAddressShowsGoodWithEmptyField"`
- **Image build check** (`.squad/stack.md`): it applies because a `.razor` file and a static web asset change. The orchestrator runs it before the review.
- **Not needed:** `README.md`, the user guide, `docs/ARCHITECTURE.md`, `.squad/project.md` and `docs/UNIT_TESTS.md` stay unchanged. No statement in them becomes untrue.

## For the pull request text

Say that the result list was already centered by the tile layout of #329, and that this change fixes the remaining heading with a shared style. Otherwise a reader of the issue will look for a list change that is not in the diff.

No follow-up issues. The scratch worktree is removed and the working tree is clean.

RESULT: DONE
