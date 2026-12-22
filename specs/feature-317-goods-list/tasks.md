# Tasks: Goods list as tiles with a right-sized search field

Plan: [plan.md](plan.md)

| # | Group | Task | Files | Criteria | Depends on | Owner | Done |
| - | ----- | ---- | ----- | -------- | ---------- | ----- | ---- |
| 1 | G1 | Skeleton: `GoodsSearchField` with `Value` (`string`), `ValueChanged` (`EventCallback<string>`), `Texts`, `Empty` and `DropPendingText`; `FindMatch`; `GoodsCount`; `GoodsCountFormat`, `GoodsCountOneFormat`, `ClearSearch` | `src/Censio.Server/Components/GoodsSearchField.razor`, `src/Censio.Server/Components/GoodsSearchField.razor.cs`, `src/Censio.Server/Components/Pages/GoodsSearch.razor.cs`, `src/Censio.Server/PageNames.cs`, `src/Censio.Server/UiTexts.cs` | AC2, AC4, AC9 | — | Dev | [x] |
| 2 | G1 | Tests of the plan's table, the probe's count, the adapted test, the criterion ids and the test double's line | `tests/Censio.Server.Tests/GoodsSearchFieldTests.cs`, `tests/Censio.Server.Tests/GoodsSearchTests.cs`, `tests/Censio.Server.Tests/GoodsSearchProbe.cs`, `tests/Censio.Server.Tests/PageNamesTests.cs`, `tests/Censio.Server.Tests/UiTextsTests.cs`, `tests/Censio.Server.Tests/CensioThemeTests.cs`, `tests/Censio.Server.Tests/ProgramTests.cs`, `docs/UNIT_TESTS.md` | AC1, AC2, AC3, AC4, AC5, AC7, AC8, AC9, AC10, AC11, AC12 | 1 | Tester | [x] |
| 3 | G1 | Search field, search block with count and status, tiles, dropped pending text | `src/Censio.Server/Components/GoodsSearchField.razor`, `src/Censio.Server/Components/GoodsSearchField.razor.cs`, `src/Censio.Server/Components/Pages/GoodsSearch.razor`, `src/Censio.Server/Components/Pages/GoodsSearch.razor.cs`, `src/Censio.Server/PageNames.cs` | AC1, AC2, AC3, AC4, AC5, AC9, AC10, AC11, AC12 | 2 | Dev | [x] |
| 4 | G1 | Styles; the plan's browser check, the tile presses included, before handing back | `src/Censio.Server/wwwroot/css/censio.css` | AC1, AC3, AC6, AC7, AC8 | 3 | Dev | [x] |
| 5 | G1 | Area documents and user guide; the text for `.squad/project.md` reported | `docs/areas/web-goods.md`, `docs/areas/web-ui.md`, `docs/USER_GUIDE.md` | AC1, AC2, AC3, AC4, AC7, AC12 | 4 | Dev | [x] |
| 6 | G1 | The reported entry written | `.squad/project.md` | AC11 | 5 | Orchestrator | [x] |
