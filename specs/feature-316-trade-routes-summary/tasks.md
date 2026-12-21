# Tasks: Spacing and a prominent route count on the trade routes page

Plan: [plan.md](plan.md)

| # | Group | Task | Files | Criteria | Depends on | Owner | Done |
| - | ----- | ---- | ----- | -------- | ---------- | ----- | ---- |
| 1 | G1 | Skeleton: `TradeRoutesSummaryView` (Sentence, RouteCount, RouteLabel, ProblemCount, ProblemLabel, HasProblems), `PageNames.TradeRoutesSummary` returning it, the labels TradeRoutesFigureLabel, TradeRoutesFigureOneLabel, TradeRoutesProblemsFigureLabel in `UiTexts` with their strings, the page reading `.Sentence` (*Signatures*) | `src/Censio.Server/TradeRoutesSummaryView.cs`, `src/Censio.Server/PageNames.cs`, `src/Censio.Server/UiTexts.cs`, `src/Censio.Server/Components/Pages/TradeRoutes.razor` | AC2, AC4 | — | Dev | [ ] |
| 2 | G1 | Failing tests of *Tests per criterion*, adapting the two existing call sites | `tests/Censio.Server.Tests/TradeRoutesTests.cs`, `tests/Censio.Server.Tests/PageNamesTests.cs`, `tests/Censio.Server.Tests/UiTextsTests.cs` | AC1, AC2, AC3, AC4, AC5, AC6 | 1 | Tester | [ ] |
| 3 | G1 | The summary block and `mt-4` on the table, the view's figures and labels, the three CSS rules (*Approach*) | `src/Censio.Server/Components/Pages/TradeRoutes.razor`, `src/Censio.Server/PageNames.cs`, `src/Censio.Server/wwwroot/css/censio.css` | AC1, AC2, AC3, AC4, AC5, AC6 | 2 | Dev | [ ] |
| 4 | G1 | Documentation of *Areas* and *Documentation updates* | `docs/areas/web-trade-routes.md`, `docs/areas/web-ui.md`, `docs/areas/README.md`, `docs/USER_GUIDE.md` | AC1, AC2, AC3, AC4, AC6 | 3 | Dev | [ ] |
