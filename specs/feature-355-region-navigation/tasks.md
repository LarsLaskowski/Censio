# Tasks: List the regions and their pages in the navigation

Plan: [plan.md](plan.md)

| # | Group | Task | Files | Criteria | Depends on | Owner | Done |
| - | ----- | ---- | ----- | -------- | ---------- | ----- | ---- |
| 1 | G1 | Skeleton, nothing wired into the layout: `INamedRegion` (`RegionGuid`, `Name`), `NavigationRegion` (`SessionGuids`, `ShownName`), `RegionView`, `RegionGroups` (`Changed`, `ProfileId`, `Regions`, `Open`, `Show`, `Clear`, `Fail`, `Toggle`, `IsOpen`, `IsMarked`), `PageNames` (`IReadOnlyList` of `OrderRegions`, `RegionText`), `RegionNavigation` (`Groups`, `Language`, `Texts`, `Dispose`), `DataPageBase` (`PageKey`, `AddressKey`, `NavigationSession`, `NavigationPage`, `SessionOf`) | `src/Censio.Server/` | AC1, AC2, AC3, AC4, AC5, AC6, AC7, AC8, AC9, AC10, AC11, AC12 | — | Dev | [ ] |
| 2 | G1 | Failing tests of *Tests per criterion*; the adapted balance test; the option `BlocksCaller` of `FakeProfileStateSource` | `tests/Censio.Server.Tests/RegionGroupsTests.cs`, `tests/Censio.Server.Tests/RegionNavigationTests.cs`, `tests/Censio.Server.Tests/RegionBalanceTests.cs`, `tests/Censio.Server.Tests/FakeProfileStateSource.cs` | AC1, AC2, AC3, AC4, AC5, AC6, AC7, AC8, AC9, AC10, AC11, AC12 | 1 | Tester | [ ] |
| 3 | G1 | `RegionGroups`, the hand-over in the pages, `RegionNavigation`, the layout and the style sheet; *Image build check* | `src/Censio.Server/` | AC1, AC2, AC3, AC4, AC5, AC6, AC7, AC8, AC9, AC10, AC11, AC12, AC13 | 2 | Dev | [ ] |
| 4 | G1 | Area documents | `docs/areas/web-ui.md`, `docs/areas/web-pages.md`, `docs/areas/web-balance.md`, `docs/areas/web-efficiency.md`, `docs/areas/web-economics.md`, `docs/areas/web-workforce.md` | AC1, AC2, AC3, AC6, AC10, AC12 | 3 | Dev | [ ] |
| 5 | G1 | User guide, English and German | `docs/USER_GUIDE.md` | AC1, AC5 | 3 | Dev | [ ] |
| 6 | G1 | Entries of *Security areas* and *A new page or UI text*, from the Dev's text | `.squad/project.md` | AC1 | 3 | Orchestrator | [ ] |
