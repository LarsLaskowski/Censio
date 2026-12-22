# 0137: The island list and the island page show the trade routes, a good in deficit names those that deliver it

- **Status:** Accepted
- **Date:** 2026-12-22
- **Area:** web-trade-routes
- **Source:** Issue #319
- **Supersedes:** 0097 — amends only that the pages other than the trade routes page ignore its notice and show no routes: the island list and the island page now do both.

## Context

A good in deficit is usually supplied by a trade route, but the pages showed deficits and routes apart. Record
[0097](0097-latest-trade-routes-per-profile-stored-as-rows-on-a-page-of-their-own.md) put the routes on a page of their own
because a route spans islands of several regions. In the recorded data 95 of 165 goods in deficit have no route that
delivers them, so a missing route is no error.

## Options considered

1. **A count on the island list; on the island page the delivering routes beside the good and the island's routes below**
   (chosen) — answers the question where it arises; the trade routes page stays the whole list.
2. **The island level only, without the goods** — no contract change, but it leaves the user to guess which route carries
   the good.
3. **A warning for a good without a route** — would colour more than half of the deficits of a healthy economy.
4. **An empty cell for a good without a route** — hides the case the user looks for.
5. **An address segment for one route** — a new route of the server for what a fragment does; the fragment with the
   route's ID also never reaches the server's request.

## Decision

The island list counts the routes per island, the island page lists its routes and names beside each good in deficit the
routes that unload it there, or says `No route` without a warning. The rules are in
[web-trade-routes](../areas/web-trade-routes.md).

## Consequences

- Both pages read their profile again at each trade-routes message, about every two minutes, but no trends.
- The view of the island page holds the routes of its island only; every page's view holds one number per island.
- A cell names every island that loads the good, so an open island page grows with the loaded goods of the set; the names are
  shared, never joined. The number of open tabs stays unbounded, the risk record 0097 accepts.
- The link says that a route is set up to unload the good, never that it brings enough.
