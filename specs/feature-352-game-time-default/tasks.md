# Tasks: Game time as the default time axis of the charts

Plan: [plan.md](plan.md)

One group, no new API.

| # | Group | Task | Files | Criteria | Depends on | Owner | Done |
| - | ----- | ---- | ----- | -------- | ---------- | ----- | ---- |
| 1 | G1 | Give the trend test data game times; adapt the tests the new default affects | `tests/Censio.Server.Tests/FakeHistoryTrends.cs`, `tests/Censio.Server.Tests/GoodTrendTests.cs`, `tests/Censio.Server.Tests/IslandDetailTests.cs` | AC3 | — | Tester | [ ] |
| 2 | G1 | Write the new tests and rows | `tests/Censio.Server.Tests/UiPreferencesTests.cs`, `tests/Censio.Server.Tests/AppTests.cs`, `tests/Censio.Server.Tests/TrendControlsTests.cs`, `tests/Censio.Server.Tests/GoodTrendTests.cs`, `tests/Censio.Server.Tests/IslandDetailTests.cs`, `tests/Censio.Server.Tests/RepositoryDocumentTests.cs` | AC1, AC2, AC3, AC4, AC5 | 1 | Tester | [ ] |
| 3 | G1 | Change the default axis and the fallback of the stored axis | `src/Censio.Server/ChartChoice.cs`, `src/Censio.Server/UiPreferences.cs` | AC1, AC2, AC3, AC4 | 2 | Dev | [ ] |
| 4 | G1 | Update the user guide in both languages | `docs/USER_GUIDE.md` | AC5 | 3 | Dev | [ ] |
| 5 | G1 | Update the area documents and their index | `docs/areas/web-charts.md`, `docs/areas/web-ui.md`, `docs/areas/README.md` | AC1, AC3, AC4 | 3 | Dev | [ ] |
