# Tasks: Mark a deficit that the island's own production would meet at full output

Plan: [plan.md](plan.md)

| # | Group | Task | Files | Criteria | Depends on | Owner | Done |
| - | ----- | ---- | ----- | -------- | ---------- | ----- | ---- |
| 1 | G1 | Skeleton: `FullProductionRule` with `IsSufficient` (throws), the `bool` flag `IsSufficientAtFullProduction` on `GoodRow`, `GoodIslandRow` and `DeltaCell`, the `required` text `SufficientAtFullProduction` for real | `src/Censio.Server/FullProductionRule.cs`, `src/Censio.Server/GoodRow.cs`, `src/Censio.Server/GoodIslandRow.cs`, `src/Censio.Server/Components/DeltaCell.razor.cs`, `src/Censio.Server/UiTexts.cs` | AC1, AC2, AC3, AC4, AC7 | — | Dev | [ ] |
| 2 | G1 | The tests of *Tests per criterion* and the shared entry factory | `tests/Censio.Server.Tests/FullProductionRuleTests.cs`, `tests/Censio.Server.Tests/DeltaCellTests.cs`, `tests/Censio.Server.Tests/IslandDetailTests.cs`, `tests/Censio.Server.Tests/GoodsSearchTests.cs`, `tests/Censio.Server.Tests/ProfileViewBuilderTests.cs`, `tests/Censio.Server.Tests/UiTextsTests.cs`, `tests/Censio.Server.Tests/PageTestHost.cs` | AC1, AC2, AC3, AC4, AC5, AC6, AC7, AC8, AC9, AC10 | 1 | Tester | [ ] |
| 3 | G1 | Rule, flag in both builders, cell, pages | `src/Censio.Server/FullProductionRule.cs`, `src/Censio.Server/ProfileViewBuilder.cs`, `src/Censio.Server/GoodsViewBuilder.cs`, `src/Censio.Server/Components/DeltaCell.razor`, `src/Censio.Server/Components/DeltaCell.razor.cs`, `src/Censio.Server/Components/Pages/IslandDetail.razor`, `src/Censio.Server/Components/Pages/GoodsSearch.razor` | AC1, AC2, AC3, AC4, AC5, AC6, AC7, AC8, AC9, AC10, AC11 | 2 | Dev | [ ] |
| 4 | G1 | *Documentation updates* of the plan, against the code as built | `docs/areas/web-coverage.md`, `docs/areas/web-pages.md`, `docs/areas/web-goods.md`, `docs/areas/web-trade-routes.md`, `docs/areas/README.md`, `docs/USER_GUIDE.md`, `README.md`, `docs/protocol.md` | AC1, AC5, AC6, AC7, AC8 | 3 | Dev | [ ] |
