# Tasks: Show a deficit as covered when trade routes supply enough of the good

Plan: [plan.md](plan.md)

| # | Group | Task | Files | Criteria | Depends on | Owner | Done |
| - | ----- | ---- | ----- | -------- | ---------- | ----- | ---- |
| 1 | G1 | Skeleton: `DeficitCoverage`, `DeficitCoverageBuilder`, `DeficitCoverageCache` (`None`, `IsCovered`, `Build`, `Get`) | `src/Censio.Server/DeficitCoverage.cs`, `src/Censio.Server/DeficitCoverageBuilder.cs`, `src/Censio.Server/DeficitCoverageCache.cs` | AC2–AC9, AC15 | — | Dev | [ ] |
| 2 | G1 | Tests of the rule and the cache | `tests/Censio.Server.Tests/DeficitCoverageBuilderTests.cs`, `tests/Censio.Server.Tests/DeficitCoverageCacheTests.cs` | AC2–AC9, AC15 | 1 | Tester | [ ] |
| 3 | G1 | Implement the rule, the flow and the cache | `src/Censio.Server/DeficitCoverage*.cs`, `src/Censio.Server/DeficitFlow.cs` | AC2–AC9, AC15 | 2 | Dev | [ ] |
| 4 | G1 | Measure the derivation on the sets (a) to (f) against the ceiling (throwaway test) | none in the repository | AC15 | 3 | Tester | [ ] |
| 5 | G2 | Skeleton: `ProfileViewRequest` (`Island`, `HasTradeRoutes`, `HasCoverage`, `Region`, `Goods`), `Build` of `ProfileViewBuilder` and `GoodsViewBuilder`, `ReadAsync` of `PageReader`, `IsCovered` of `GoodRow` and `GoodIslandRow`, `ReadsDeficitCoverage`, `CoveredByTradeRoute`, `LineNegativeDelta` in `UiTexts`, `DeltaCell` (`Delta`, `IsCovered`, `Language`, `Texts`); the calls in `GoodsViewBuilderTests` | `src/Censio.Server/*.cs`, `src/Censio.Server/Components/DeltaCell.razor`, `src/Censio.Server/Components/DeltaCell.razor.cs`, `src/Censio.Server/Components/Pages/DataPageBase.cs`, `tests/Censio.Server.Tests/GoodsViewBuilderTests.cs` | AC1, AC7, AC9–AC15 | 3 | Dev | [ ] |
| 6 | G2 | Tests of the views, pages, texts and the sample; adapt the tests the plan names | `tests/Censio.Server.Tests/*.cs` | AC1, AC7, AC9–AC15 | 5 | Tester | [ ] |
| 7 | G2 | Carry the coverage into the views; read, follow and show it on the five pages; the line name; the style | `src/Censio.Server/*.cs`, `src/Censio.Server/Components/**`, `src/Censio.Server/wwwroot/css/censio.css` | AC1, AC7, AC9–AC16 | 6 | Dev | [ ] |
| 8 | G2 | Measure one read of each page of AC12 on set (a), held and not held | none in the repository | AC15 | 7 | Tester | [ ] |
| 9 | G2 | Documentation as the plan lists it, with the measured figures | `docs/areas/*.md`, `docs/USER_GUIDE.md`, `README.md` | AC1, AC10, AC13, AC15 | 8 | Dev | [ ] |
| 10 | G2 | Security area entry | `.squad/project.md` | AC1 | 7 | Orchestrator | [ ] |
