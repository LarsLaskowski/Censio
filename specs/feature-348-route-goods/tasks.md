# Tasks: Goods of each trade route in the trade route tables

Plan: [plan.md](plan.md)

One group: the view, the links and the column are one small change, and only the pages show it.

| # | Group | Task | Files | Criteria | Depends on | Owner | Done |
| - | ----- | ---- | ----- | -------- | ---------- | ----- | ---- |
| 1 | G1 | Skeleton: `RouteGoodLink` with its three `required` properties, `RouteGoodLinks` with the `int` constant `MaxNameLength`, the `UiLanguage` property `Language` and `LinksOf`, the `bool` `TradeRoutesView.HasGoods`, `TradeRoutesTable.GoodLinks`, `DataPageBase.HeldGoodLinks` and `GoodLinksFor` | `src/Censio.Server/RouteGoodLink.cs`, `src/Censio.Server/RouteGoodLinks.cs`, `src/Censio.Server/TradeRoutesView.cs`, `src/Censio.Server/Components/TradeRoutesTable.razor.cs`, `src/Censio.Server/Components/Pages/DataPageBase.cs` | AC1, AC2, AC3, AC4, AC5, AC6, AC7, AC8, AC9, AC10 | — | Dev | [ ] |
| 2 | G1 | Write the tests of *Tests per criterion* and adapt the existing ones *Test files* names | `tests/Censio.Server.Tests/RouteGoodLinksTests.cs`, `tests/Censio.Server.Tests/TradeRoutesTableTests.cs`, `tests/Censio.Server.Tests/TradeRoutesTests.cs`, `tests/Censio.Server.Tests/TradeRoutesFilterTests.cs`, `tests/Censio.Server.Tests/IslandDetailTests.cs`, `tests/Censio.Server.Tests/ProfileViewBuilderTests.cs`, `tests/Censio.Server.Tests/TradeRoutesProbe.cs`, `docs/UNIT_TESTS.md` | AC1, AC2, AC3, AC4, AC5, AC6, AC7, AC8, AC9, AC10 | 1 | Tester | [ ] |
| 3 | G1 | Implement the view, the links and the column | `src/Censio.Server/RouteGoodLinks.cs`, `src/Censio.Server/ProfileViewBuilder.cs`, `src/Censio.Server/TradeRoutesView.cs`, `src/Censio.Server/Components/TradeRoutesTable.razor`, `src/Censio.Server/Components/Pages/DataPageBase.cs`, `src/Censio.Server/Components/Pages/TradeRoutes.razor`, `src/Censio.Server/Components/Pages/IslandDetail.razor` | AC1, AC2, AC3, AC4, AC5, AC6, AC7, AC8, AC9, AC10 | 2 | Dev | [ ] |
| 4 | G1 | Measure the memory, the render batch and the filter change with the green code and update the documentation | `docs/areas/web-trade-routes.md`, `docs/areas/web-pages.md`, `docs/USER_GUIDE.md` | AC10 | 3 | Dev | [ ] |
