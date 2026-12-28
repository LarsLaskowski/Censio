# 0149: The region pages are filtered by a read, before the row limit

- **Status:** Accepted
- **Date:** 2026-12-26
- **Area:** web-filters
- **Source:** Issue #356
- **Supersedes:** —

## Context

Issue #356 asks for filters by status, good and island on the goods balance, efficiency and economics pages. Each page shows
at most 500 rows of a region that can have up to 524,288, and a page keeps only a view derived from the profile's state
([0074](0074-pages-keep-derived-views-and-read-unheld-profiles-one-at-a-time.md)). The trade routes page filters the
routes it already holds, all of them, and rejected a filter through the page reader, because every choice would wait
behind the gate of the reads
([0139](0139-trade-routes-filtered-in-the-open-page-by-exact-folder-and-all-chosen-stations-and-goods.md)). The workforce
page already reads once per selection
([0126](0126-region-workforce-on-a-page-of-its-own-drill-down-built-per-selection.md)).

## Options considered

1. **The filter travels in the page's read and applies before the limit** (chosen) — finds every row and keeps the bound of
   500; each change costs a build of the region, and for a profile the server does not hold a gated database read.
2. **The page filters the 500 rows it holds** — no read; but a good past the limit would seem to be missing, which is the
   problem the issue describes.
3. **The view keeps every row and the page cuts on rendering** — no read per change; but breaks the bound of 0074.
4. **Offered values read only when a field is first used** — idle tabs keep less; but the first use needs a read before the
   list can open, and a used field costs the full amount on every tick anyway.
5. **Several values of a field must all match**, as on the trade routes page — one rule for all pages; but a row has one
   good, one island and one status, so two values would never list anything.
6. **Sums over the listed rows** — the island figures would follow the good filter; but they would no longer be the
   island's productivity or profit.

## Decision

Option 1: the page's region request carries the chosen statuses, goods and islands; the builder sums and offers values
over all rows, then keeps the rows that match any value of each field and cuts them to 500. The view also keeps every
offered value, one per distinct good and island of the region. The island filter narrows the table of islands; no filter
changes a sum. The rules are in [web-filters](../areas/web-filters.md).

## Consequences

- The reason of 0139 weighs less here: the profile being played is normally held, so a change normally reads no database.
- Accepted risks, beyond those of the pages so far: near the contract's bound a load and a live update cost more, because
  every offered good is named, counted and ordered; each open tab keeps the offered values; each typed text searches all
  of them; and each filter change costs a build of the region, ungated for a held profile and behind the gate for any
  other, one read at a time per page. The numbers of tabs, changes and searches are not limited; restricting who reaches
  the port is the remedy. The measured cost is in the area document.
- The read of a filter change runs off the circuit's thread as a whole, the build from a held state included: the page shows
  the choice and answers input meanwhile. A load or live update leaves that thread only for a profile the server does not
  hold, because a database read blocks its thread (issue #376); a held profile is built on it, so its page shows no
  `Loading…` in between.
- A read that fails after a filter change loses the filter with the reload.
- Revisit if a region of normal size makes a filter change noticeably slow.
