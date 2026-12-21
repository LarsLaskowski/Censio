# Tasks: Start page as a landing page

Plan: [plan.md](plan.md)

| # | Group | Task | Files | Criteria | Depends on | Owner | Done |
| - | ----- | ---- | ----- | -------- | ---------- | ----- | ---- |
| 1 | G1 | Skeleton: `StartWelcome`, `StartLatestData`, `StartCompanionSetup`, `StartRegionsText`, `StartGoodsText`, `StartTradeRoutesText`, `UserGuideCompanionLink`, `StartCard` with `Icon`, `Href`, `Name`, `Description` | `src/Censio.Server/UiTexts.cs`, `src/Censio.Server/PageAddress.cs`, `src/Censio.Server/Components/StartCard.razor`, `src/Censio.Server/Components/StartCard.razor.cs` | AC2, AC5, AC14 | — | Dev | [x] |
| 2 | G1 | Tests first, as *Tests per criterion* and *Signatures* say | `tests/Censio.Server.Tests/HomeTests.cs`, `tests/Censio.Server.Tests/ProgramTests.cs`, `tests/Censio.Server.Tests/PageAddressTests.cs` | AC1–AC11, AC13, AC14 | 1 | Tester | [x] |
| 3 | G1 | The page, the card, the guide address and the style rules; *Image build check* | `src/Censio.Server/Components/Pages/Home.razor`, `src/Censio.Server/Components/Pages/Home.razor.cs`, `src/Censio.Server/Components/StartCard.razor`, `src/Censio.Server/PageAddress.cs`, `src/Censio.Server/wwwroot/css/censio.css` | AC1–AC14 | 2 | Dev | [x] |
| 4 | G1 | Deferred tests and coverage | `tests/Censio.Server.Tests/UiTextsTests.cs`, `tests/Censio.Server.Tests/RepositoryDocument.cs`, `tests/Censio.Server.Tests/RepositoryDocumentTests.cs`, `tests/Censio.Server.Tests/*.cs` | AC1, AC2, AC9, AC14 | 3 | Tester | [x] |
| 5 | G2 | Area documents and the user guide in both languages (no new API) | `docs/areas/server.md`, `docs/areas/web-ui.md`, `docs/areas/web-pages.md`, `docs/areas/server-state.md`, `docs/areas/README.md`, `docs/USER_GUIDE.md` | AC1–AC8, AC10–AC14 | 4 | Dev | [x] |
| 6 | G2 | The helper `RepositoryDocument` in the test documentation | `docs/UNIT_TESTS.md` | AC14 | 4 | Tester | [x] |
| 7 | G2 | The type `Home` in *Security areas*, the exact text of the plan | `.squad/project.md` | AC9 | 5 | Orchestrator | [x] |
