# Tasks: Overview chart of the island page below the goods table

Plan: [plan.md](plan.md)

G1 has no new API.

| # | Group | Task | Files | Criteria | Depends on | Owner | Done |
| - | ----- | ---- | ----- | -------- | ---------- | ----- | ---- |
| 1 | G1 | Write the tests of *Tests per criterion* | `tests/Censio.Server.Tests/IslandDetailTests.cs`, `tests/Censio.Server.Tests/GoodTrendTests.cs` | AC1, AC2, AC3 | — | Tester | [x] |
| 2 | G1 | Move the chart block to the end of the page, in its wrapper; `mt-4` on the goods table | `src/Censio.Server/Components/Pages/IslandDetail.razor` | AC1, AC2, AC3 | 1 | Dev | [x] |
| 3 | G1 | Update the area documents and the user guide | `docs/areas/web-pages.md`, `docs/areas/web-charts.md`, `docs/areas/web-trade-routes.md`, `docs/USER_GUIDE.md` | AC1, AC2 | 2 | Dev | [x] |
| 4 | G1 | Generate the picture, measure fact 6 and the gap above the goods table | `docs/images/web-island-goods.png` | AC1 | 2 | Orchestrator | [x] |
