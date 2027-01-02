# 0151: A deficit is covered when every best split of its suppliers' surplus meets it

- **Status:** Proposed
- **Date:** 2027-01-02
- **Area:** web-trade-routes
- **Source:** Issue #346
- **Supersedes:** 0137 — amends only that a good in deficit is shown as one whatever its routes bring: a covered deficit is now marked and not counted, and the start page, the region overview and the goods search follow the trade routes too.

## Context

Record [0137](0137-island-pages-name-the-routes-that-deliver-a-good-in-deficit.md) names the routes that deliver a good in
deficit, not whether the supply suffices. The contract carries which goods a station loads and unloads, no amounts, ships'
capacity or travel time (record [0135](0135-contract-version-4-adds-the-goods-of-a-trade-route-station.md)). One surplus
often feeds several islands, also over stopovers. In the recorded sample 70 of 165 deficits have a delivering route.

## Options considered

1. **Maximum flow per good; covered only when every distribution that delivers the most meets the need** (chosen) — spends a
   surplus once, sees relief by a second supplier, does not depend on the order; 40 of the 165 are covered.
2. **Covered when some such distribution meets the need** — 51 covered, but of two islands that share too little both would
   be called covered.
3. **Sums over all islands connected by routes** — simple, but one short island makes its neighbours short, also those with a
   supplier of their own. Dividing a surplus by need among the consumers misses relief by a second supplier.
4. **A state "partly covered"** — no data says which of several islands gets how much of a short surplus.
5. **Keep counting covered deficits in `Goods in deficit`** — figure and chart stay comparable, but the overviews go on
   showing problems that are none; rejected by the Product Manager.
6. **Mark the goods balance too** — it compares a region's islands without regard to routes; rejected by the Product Manager.
7. **Store the coverage in the history** — a schema change that leaves past ticks without a value.
8. **Derive for a profile that is not held outside the reader's gate** — other reads would not wait, but any number of page
   loads could derive at once, each holding its state (record [0074](0074-pages-keep-derived-views-and-read-unheld-profiles-one-at-a-time.md)).

## Decision

A deficit is covered when every distribution of its suppliers' surplus that delivers the most meets it in full. A covered
deficit has a marker instead of the error colour and is left out of `Goods in deficit`. The coverage is derived once per
held state, and at each read of a profile that is not held, for the pages that show it. The rules are in [web-coverage](../areas/web-coverage.md).

## Consequences

- The marker compares production and consumption only; the ships may still carry too little. What the link of record 0137
  says stays true.
- Islands that share a surplus too small for all stay in deficit, also one whose own need is small.
- Anyone who reaches the port can cause one derivation with each load of a profile that is not held, and other such reads wait
  for it: accepted, as one runs at a time and its cost is bounded whatever the amounts are.
- The trade routes last stored decide, whatever their age, now also for the counts.
- The island's chart knows no past routes and counts every negative delta, so its line has a name of its own and can lie
  above the figure of the island list.
- A route with problems counts, and `ships` is assumed to include the lost ships; the sample holds neither case. Amounts
  (#349) would allow a stricter rule.
