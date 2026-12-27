# Tasks: Keep the game-time axis readable after loading an older savegame

Plan: [plan.md](plan.md)

One group. `UserGuideDescribesTimeAxesInBothLanguages` stays red until task 5.

| # | Group | Task | Files | Criteria | Depends on | Owner | Done |
| - | ----- | ---- | ----- | -------- | ---------- | ----- | ---- |
| 1 | G1 | Skeleton: `PlacedTrendPoint` and `PlaceOnGameAxis` | `src/Censio.Server/PlacedTrendPoint.cs`, `src/Censio.Server/TrendSeriesBuilder.cs` | AC1–AC8 | — | Dev | [x] |
| 2 | G1 | Tests of the plan's table and the adapted existing tests | `tests/Censio.Server.Tests/TrendSeriesBuilderTests.cs`, `tests/Censio.Server.Tests/TrendChartTests.cs`, `tests/Censio.Server.Tests/RepositoryDocumentTests.cs` | AC1–AC9 | 1 | Tester | [x] |
| 3 | G1 | Placement, interruption and lines | `src/Censio.Server/TrendSeriesBuilder.cs` | AC1–AC6, AC8 | 2 | Dev | [x] |
| 4 | G1 | Tooltip lookup from the same placement | `src/Censio.Server/Components/TrendChart.razor.cs` | AC1, AC7, AC8 | 3 | Dev | [x] |
| 5 | G1 | User guide and area document | `docs/USER_GUIDE.md`, `docs/areas/web-charts.md` | AC9 | 4 | Dev | [x] |
