# Tasks: Island names in the trade route views link to the island page

Plan: [plan.md](plan.md)

| # | Group | Task | Files | Criteria | Depends on | Owner | Done |
| - | ----- | ---- | ----- | -------- | ---------- | ----- | ---- |
| 1 | G1 | Skeleton: `IslandAddresses` with `Find` and `IsFor`, `AddressesFor`, the parameter `Addresses` of both components | `src/Censio.Server/IslandAddresses.cs`, `src/Censio.Server/Components/Pages/DataPageBase.cs`, `src/Censio.Server/Components/TradeRoutesTable.razor.cs`, `src/Censio.Server/Components/DeliveryCell.razor.cs` | AC1, AC2, AC3, AC4 | — | Dev | [ ] |
| 2 | G1 | Failing tests of *Tests per criterion*, the two existing tests adapted | `tests/Censio.Server.Tests/IslandAddressesTests.cs`, `tests/Censio.Server.Tests/TradeRoutesTableTests.cs`, `tests/Censio.Server.Tests/DeliveryCellTests.cs`, `tests/Censio.Server.Tests/TradeRoutesTests.cs`, `tests/Censio.Server.Tests/IslandDetailTests.cs`, `tests/Censio.Server.Tests/TradeRoutesFilterTests.cs` | AC1, AC2, AC3, AC4, AC5, AC6 | 1 | Tester | [ ] |
| 3 | G1 | The addresses and the page's instance | `src/Censio.Server/IslandAddresses.cs`, `src/Censio.Server/Components/Pages/DataPageBase.cs` | AC3, AC4 | 2 | Dev | [ ] |
| 4 | G1 | Links in both components, passed by both pages | `src/Censio.Server/Components/TradeRoutesTable.razor`, `src/Censio.Server/Components/DeliveryCell.razor`, `src/Censio.Server/Components/Pages/TradeRoutes.razor`, `src/Censio.Server/Components/Pages/IslandDetail.razor` | AC1, AC2, AC3, AC4, AC5 | 3 | Dev | [ ] |
| 5 | G1 | The look of the links | `src/Censio.Server/wwwroot/css/censio.css` | AC2 | 4 | Dev | [ ] |
| 6 | G1 | *Measurement* outside the repository (*two routes* first), then the area document with its values | `docs/areas/web-trade-routes.md` | AC6 | 5 | Dev | [ ] |
| 7 | G1 | User guide, English and German | `docs/USER_GUIDE.md` | AC1, AC2, AC3 | 5 | Dev | [ ] |
