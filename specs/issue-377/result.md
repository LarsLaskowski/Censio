# Plan result: issue #377

**Tier: `patch`.** This is one CSS rule that changes one literal (the outline offset) for the navigation's entries, plus its area-document bullet and one test. It changes no logic, control flow, dependency, permission or schema.
**Security areas touched:** none.
**Size:** exactly 30 added lines against `PATCH_MAX_LINES` 30 (CSS 4, document 2, test 24). `scope-check.py --tier patch` passed on these edits. There is no spare line, so a later fix must replace lines, not add them.
**Decision record:** none. This is a small styling correction that contradicts no record.
**Plan challenge:** none (tier `patch`). Alternatives:
- Padding or a margin around the entries: lost, because it moves the layout and narrows the entries' background.
- `overflow: visible` on the drawer: lost, because a long navigation needs its scrolling.
- A negative offset for every control in the frame: lost, because it changes controls that are not clipped.

## Root cause and verified facts

- `.censio-frame :focus-visible` in `censio.css` sets `outline: 2px solid` and `outline-offset: 2px`, so the ring lies up to 4 px outside the control. **Verified** (read).
- MudBlazor 9.17.0 gives `.mud-nav-link` `width: 100%` and `.mud-drawer` `overflow-y: auto`. The entries reach both drawer edges and the drawer clips what lies beyond. **Verified** (read in `MudBlazor.min.css`).
- All entries the issue names carry `mud-nav-link`: the four `MudNavLink`s of `MainLayout.razor`, and the group button and its links in `RegionNavigation.razor`. One selector covers them, including the entries inside an open group, which the issue does not name but which have the same defect. **Verified** (read, and by the test below).
- The new selector has a higher specificity than the general rule, so its position in the file does not matter. Colour and width stay inherited from the general rule. **Verified** (read).
- **Verified by rendering** in headless Chrome with a static page: the real MudBlazor and Censio style sheets, hand-written drawer markup, real keyboard-style focus. I tested `Home`, a region group and a marked group entry in both themes. This was not the running application.
  - Before: the drawer's outermost pixel columns hold only 2 to 4 ring pixels, from the top and bottom lines.
  - After: they hold all 44 pixels of the entry's height, left and right.
- The ring now lies on the entry's focus tint. Calculated contrast of the primary colour there is about 7.0:1 (light) and 6.3:1 (dark) at an assumed 6 % tint, and 6.6:1 and 5.8:1 at 10 %. The required level is 3:1.
- MudBlazor uses the same `2px` / `-2px` ring for its own `.mud-nav-bar-item`.

## Acceptance criteria

- **AC1:** A navigation entry (`Home`, `Regions`, `Goods`, `Trade routes`, a region group's name, an entry inside an open group) that has the keyboard focus shows its 2 px ring completely inside its own edge, so the drawer clips no side. This holds in both themes, because the rule does not depend on the theme.
- **AC2:** Every other control keeps its ring as it is (2 px offset; app bar text colour in the app bar).

| Criterion | Check |
| --- | --- |
| AC1 | New test `RegionNavigationFocusRingLiesInsideEveryEntry` (edit 1) |
| AC2 | Reviewer reads the diff: the first two rules of `censio.css` are unchanged and the new selector names only `.mud-nav-link` |

## Exact edits

All three files use CRLF. No existing test needs adapting.

**1. `tests/Censio.Server.Tests/RegionNavigationTests.cs`** (owner: Tester, first, on the unfixed head). Insert directly after the method `RegionNavigationGroupHoldsFiveEntriesWithTextsAndLinks`, with a blank line between:

```csharp
    /// <summary>
    /// Every link and button of the navigation takes the focus ring inside its own edge, where the drawer does not clip it.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC1")]
    public async Task RegionNavigationFocusRingLiesInsideEveryEntry()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await StoreCatalogKindAsync(host, "regions");
        await StoreProfileDataAsync(host);

        // Act
        var routes = Open(host, $"{Base}/sessions/{SecondLatium}/balance");

        // Assert
        await routes.WaitForAssertionAsync(() => Assert.HasCount(5, routes.FindAll(".censio-nav-region a"), "The open group should show its entries"), PageTestHost.WaitBound);

        Assert.IsEmpty(routes.FindAll(".mud-drawer a:not(.mud-nav-link), .mud-drawer button:not(.mud-nav-link)"), "Every control of the navigation should carry the class the ring's rule selects");
        Assert.MatchesRegex(@"\.censio-frame \.mud-nav-link:focus-visible\s*\{\s*outline-offset:\s*-2px;\s*\}", RepositoryDocument.Read("src/Censio.Server/wwwroot/css/censio.css"), "The ring should lie inside the entry's edge");
    }
```

On the unfixed head it must fail at the last assertion (no such rule in the style sheet). The orchestrator confirms that; I did not run it unfixed.

**2. `src/Censio.Server/wwwroot/css/censio.css`** (owner: orchestrator). Insert between the `.mud-appbar :focus-visible` rule and `.censio-frame .censio-island-links a {`, with a blank line after it:

```css
.censio-frame .mud-nav-link:focus-visible {
    outline-offset: -2px;
}
```

**3. `docs/areas/web-ui.md`** (+32 words, now 3024 of 5000), section *Focus ring* (owner: orchestrator). Insert after the line "It is defined in `wwwroot/css/censio.css` for everything inside the frame.":

```markdown
- The entries and region groups of the navigation draw the same outline just inside their own edge (offset -2 px), because
  the drawer cuts off what lies beyond its left and right edge.
```

Covered by *Format check*, `decision-check.py` and the Reviewer. No other document needs a change: `web-goods.md` and `web-workforce.md` only link to *Focus ring* for controls outside the navigation, and the repository has no changelog file.

## Gates

- `gate-stamp.py` counts the style sheet as a data file, so it needs a named check, which is the test project: `python3 .squad/tools/gate-stamp.py specs/issue-377 --project Project=Censio.Server.Tests`
- *Image build check* (`.squad/stack.md`): a changed static web asset requires it before the review. Owner: orchestrator. I did not run it.
- With all three edits applied in a scratch worktree (since removed), the *Analyzer gate* passed with 0 diagnostics in the changed files, so no older diagnostics need clearing. *Format check* passed, and the new test passed. The full test project was not run.

**Pull request:** title `[UI] Show the full focus ring on the navigation's entries`, label `bug`, `Closes #377`.

RESULT: DONE
