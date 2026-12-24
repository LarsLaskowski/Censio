# Tasks: Show on the island page where trade routes deliver its goods to

Plan: [plan.md](plan.md)

| # | Group | Task | Files | Criteria | Depends on | Owner | Done |
| - | ----- | ---- | ----- | -------- | ---------- | ----- | ---- |
| 1 | G1 | Skeleton: `OutgoingDeliveries`, `Islands` (rename of `Sources` with its test call sites), `IsOutgoing`, `ColumnDeliveredTo`, `DeliveryDestinationsPrefix` | `src/Censio.Server/TradeRoutesView.cs`, `src/Censio.Server/RouteDelivery.cs`, `src/Censio.Server/ProfileViewBuilder.cs`, `src/Censio.Server/Components/DeliveryCell.razor`, `src/Censio.Server/Components/DeliveryCell.razor.cs`, `src/Censio.Server/UiTexts.cs`, `tests/Censio.Server.Tests/DeliveryCellTests.cs`, `tests/Censio.Server.Tests/ProfileViewBuilderTests.cs`, `tests/Censio.Server.Tests/TradeRoutesTableTests.cs` | AC1, AC3 | — | Dev | [x] |
| 2 | G1 | Tests first, and the existing tests that read `Delivered by` as the last column | `tests/Censio.Server.Tests/DeliveryCellTests.cs`, `tests/Censio.Server.Tests/IslandDetailTests.cs`, `tests/Censio.Server.Tests/ProfileViewBuilderTests.cs`, `tests/Censio.Server.Tests/UiTextsTests.cs` | AC1, AC2, AC3, AC4, AC5, AC6, AC7, AC8, AC9, AC10 | 1 | Tester | [ ] |
| 3 | G1 | View: both directions from one search | `src/Censio.Server/ProfileViewBuilder.cs` | AC2, AC3, AC4, AC9, AC10 | 2 | Dev | [ ] |
| 4 | G1 | Cell and column | `src/Censio.Server/Components/DeliveryCell.razor`, `src/Censio.Server/Components/DeliveryCell.razor.cs`, `src/Censio.Server/Components/Pages/IslandDetail.razor` | AC1, AC2, AC3, AC4, AC5, AC6, AC7, AC8, AC9 | 3 | Dev | [ ] |
| 5 | G1 | Measurement (*Approach*), then the area documents | `docs/areas/web-trade-routes.md`, `docs/areas/web-pages.md` | AC11 | 4 | Dev | [ ] |
| 6 | G1 | User guide and README, English and German | `docs/USER_GUIDE.md`, `README.md` | AC1, AC2 | 4 | Dev | [ ] |
