# Tasks: Deficits and surpluses per region

Plan: [plan.md](plan.md)

| # | Group | Task | Files | Criteria | Depends on | Owner | Done |
| - | ----- | ---- | ----- | -------- | ---------- | ----- | ---- |
| 1 | G1 | Skeleton: `BalanceStatus`, `BalanceIsland` (`Key`, `Name`, `Delta`), `BalanceRow` (`ProductGuid`, `Name`, `IconReference`, `Production`, `Consumption`, `Delta`, `Status`, `Deficits`, `DeficitCount`, `Surpluses`, `SurplusCount`), `RegionBalanceView` (`Region`, `HasValues`, `Rows`, `RowCount`), `RegionBalanceBuilder` (`MaxRows`, `MaxIslands`, `Build`), `ProfileView.Balance`, the six-parameter `ProfileViewBuilder.Build`, the five-parameter `PageReader.ReadAsync`, `PageAddress.BalanceLink`, `DataPageBase.BalanceSession` | `src/Censio.Server/RegionBalanceBuilder.cs`, `RegionBalanceView.cs`, `BalanceRow.cs`, `BalanceIsland.cs`, `BalanceStatus.cs`, `ProfileView.cs`, `ProfileViewBuilder.cs`, `PageReader.cs`, `PageAddress.cs`, `Components/Pages/DataPageBase.cs` | AC2, AC3, AC4, AC5, AC8 | — | Dev | [ ] |
| 2 | G1 | Tests first: builder, view builder, reader, address | `tests/Censio.Server.Tests/RegionBalanceBuilderTests.cs`, `ProfileViewBuilderTests.cs`, `PageReaderTests.cs`, `PageAddressTests.cs` | AC1, AC2, AC3, AC4, AC5, AC8 | 1 | Tester | [ ] |
| 3 | G1 | Implement the builder and the plumbing | as row 1 | AC2, AC3, AC4, AC5, AC8 | 2 | Dev | [ ] |
| 4 | G1 | Measure `RegionBalanceBuilder.Build` once on the largest tick of the contract's bounds (plan, *Cost of the build*): median time and allocated bytes, commands and output in the report | throwaway test outside the repository | AC8 | 3 | Dev | [ ] |
| 5 | G2 | Skeleton: page `RegionBalance` (`Profile`, `Session`), the island list's link, `IslandDetail.DeltaClass` and `IslandDetail.IconAddress` made internal static, the `UiTexts` `GoodsBalance`, `ColumnStatus`, `ColumnIslandsInDeficit`, `ColumnIslandsInSurplus`, `StatusDeficit`, `StatusCoverable`, `StatusSurplus`, `NoRegionValues`, `NoBalance`, `MoreIslandsFormat` | `src/Censio.Server/Components/Pages/RegionBalance.razor`, `RegionBalance.razor.cs`, `RegionIslands.razor`, `IslandDetail.razor.cs`, `src/Censio.Server/UiTexts.cs` | AC1, AC3, AC4, AC5, AC6, AC7 | 4 | Dev | [ ] |
| 6 | G2 | Tests first: page, link, texts | `tests/Censio.Server.Tests/RegionBalanceTests.cs`, `RegionIslandsTests.cs`, `UiTextsTests.cs` | AC1, AC3, AC4, AC5, AC6, AC7 | 5 | Tester | [ ] |
| 7 | G2 | Implement the page | as row 5 | AC1, AC3, AC4, AC5, AC6, AC7 | 6 | Dev | [ ] |
| 8 | G3 | No new API. Area documents: new `web-balance.md` and `web-trade-routes.md` (moved from `web-pages.md`), `web-pages.md`, `web-ui.md`, `web-charts.md`, index rows | `docs/areas/` | AC8 | 7 | Dev | [ ] |
| 9 | G3 | `docs/ARCHITECTURE.md`, `README.md`, `docs/USER_GUIDE.md` (English and German) | `docs/ARCHITECTURE.md`, `README.md`, `docs/USER_GUIDE.md` | AC9 | 7 | Dev | [ ] |
| 10 | G3 | `.squad/project.md` text of the plan's *Documentation updates* | `.squad/project.md` | — | 7 | Orchestrator | [ ] |
