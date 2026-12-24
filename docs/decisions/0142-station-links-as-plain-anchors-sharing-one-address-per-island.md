# 0142: Station links are plain anchors that share one address text per island

- **Status:** Proposed
- **Date:** 2026-12-24
- **Area:** web-trade-routes
- **Source:** Issue #347
- **Supersedes:** —

## Context

The trade routes page lists up to 52,428 stations without a limit, and each becomes a link to its island's page. Every
other link of the pages in a table is MudBlazor's link component. At the bounds of the contract a table of 1,024 routes
over 256 islands retained 30.1 MiB with plain station names. The number of open tabs is not limited (record
[0097](0097-latest-trade-routes-per-profile-stored-as-rows-on-a-page-of-their-own.md)), so the cost of a link counts.

## Options considered

1. **A plain anchor without attributes but its address, styled by a rule on its cell, one address text per island shared by
   the whole page** (chosen) — 30.1 MiB for the same table, more on the island page (*Consequences*); the look of the link component is repeated in the style sheet.
2. **MudBlazor's link component, as elsewhere** — one look from one place, but a component per station: 250.3 MiB.
3. **A plain anchor with the component's classes and an address text of its own** — no style rule, but 67.5 MiB.
4. **A limit on the linked or listed stations** — bounds any variant, but hides stations the page shows today.
5. **The address in the derived view** — no lookup when rendering, but the view of every tab and read grows, and the view
   would know addresses.

## Decision

A station or loading island is a plain anchor whose look comes from its cell. The open page holds one address text per
known island and shares it among all links; the view holds none. The rules are in
[web-trade-routes](../areas/web-trade-routes.md).

## Consequences

- A change of the link component's look in MudBlazor or the theme's link style has to be repeated in the one style rule.
- The links are not free everywhere: at the bounds, an island page whose goods each name hundreds of loading islands
  retained about 90 MiB instead of 50 in a prototype; the measured values are in the area document.
- A page keeps an address for each known island it has shown until it shows another profile or island: at most the
  islands its profile has had while the page was open, those from before a deletion of its history included.
- A new link in these cells follows this pattern, not the link component.
