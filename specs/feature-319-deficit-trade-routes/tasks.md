# Tasks: Link goods in deficit with the trade routes on the region and island views

Plan: [plan.md](plan.md)

| # | Group | Task | Files | Criteria | Depends on | Owner | Done |
| - | ----- | ---- | ----- | -------- | ---------- | ----- | ---- |
| 1 | G1 | Skeleton: `Loads`, `Unloads` (contract station and row), `MaxGoodsPerStation`, `MaxRouteGoods`, `LiveBufferUpgrade` (`Read`), `TradeRouteGoodsColumn` (`Pack`, `Unpack`); empty lists at the nine test call sites | `src/Censio.Contracts/`, `src/Censio.Companion.Core/`, `src/Censio.Server.Data/`, `tests/` | AC9, AC11, AC12 | — | Dev | [ ] |
| 2 | G1 | Tests first for contract, converter, storage and buffer; version literals to 4 | `tests/Censio.Contracts.Tests/`, `tests/Censio.Companion.Core.Tests/`, `tests/Censio.Server.Data.Tests/`, `tests/Censio.Server.Tests/IngestSessionTests.cs` | AC9, AC10, AC11, AC12 | 1 | Tester | [ ] |
| 3 | G1 | Contract version 4, converter, migration, store, raised buffer messages, version texts | `src/Censio.Contracts/`, `src/Censio.Companion.Core/`, `src/Censio.Server.Data/` | AC9, AC10, AC11, AC12 | 2 | Dev | [ ] |
| 4 | G1 | Coverage pass, the fixture test of the loading direction and its facts | `tests/`, `tests/Censio.Pipe.Tests/Fixtures/README.md` | AC9, AC11, AC12, AC13 | 3 | Tester | [ ] |
| 5 | G2 | Skeleton: `TradeRouteCount`, `IsInDeficit`, `RouteDelivery` (`Route`, `Sources`), `Deliveries`, `OrderDeliveries`, `TradeRoutesSection`, `TradeRouteTarget`, `TradeRouteLink`, `IslandRoutesLink`, `TryParseTradeRoute`, `IsTradeRoutesSection`, `FollowsTradeRoutes`, `TradeRoutesTable` (`Routes`, `LinkProfile`, `HighlightedRoute`, `Language`, `Texts`; the page's table moved), `DeliveryCell` (`ProfileId`), `AddressScroll` (`Target`), the texts `ColumnTradeRoutes`, `ColumnDeliveredBy`, `NoDeliveringRoute`, `DeliverySourcesFormat`, `MoreRoutesFormat`, `NoIslandTradeRoutes` | `src/Censio.Server/` | AC1, AC2, AC3, AC6, AC8, AC14 | 4 | Dev | [ ] |
| 6 | G2 | Tests first for views, pages, highlight, scroll, texts and contrast | `tests/Censio.Server.Tests/` | AC1, AC2, AC3, AC4, AC5, AC6, AC7, AC14 | 5 | Tester | [ ] |
| 7 | G2 | Views, island list, island page, highlight and scroll; the browser check of fact 12 | `src/Censio.Server/` | AC1, AC2, AC3, AC4, AC5, AC6, AC7, AC8, AC14 | 6 | Dev | [ ] |
| 8 | G2 | Coverage pass | `tests/Censio.Server.Tests/` | AC1, AC2, AC3, AC4, AC5, AC6, AC7, AC8, AC14 | 7 | Tester | [ ] |
| 9 | G3 | No new API. Measure at the bounds with throwaway tests outside the repository, by the method the area documents state: held set, store call, replacing a set, view and open tab of the trade routes page, the island page (every route stops there) and the island list | `docs/areas/web-trade-routes.md`, `docs/areas/server-state.md`, `docs/areas/history.md` | AC15 | 8 | Dev | [ ] |
| 10 | G3 | The other documentation updates of the plan | `docs/protocol.md`, `docs/ARCHITECTURE.md`, `docs/USER_GUIDE.md`, `README.md`, `docs/areas/*.md` | AC13, AC16 | 9 | Dev | [ ] |
| 11 | G3 | The entries of the plan, from the text the Dev reports | `.squad/project.md` | AC16 | 10 | Orchestrator | [ ] |
