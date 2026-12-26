# 0148: The region groups of the navigation are fed by the page's own read

- **Status:** Accepted
- **Date:** 2026-12-25
- **Area:** web-ui
- **Source:** Issue #355
- **Supersedes:** —

## Context

The navigation lists the regions of the shown profile with their pages. The layout that draws it is the parent of the
page, and a profile the server does not hold is read one at a time across the server (record
[0074](0074-pages-keep-derived-views-and-read-unheld-profiles-one-at-a-time.md)). A read by the layout would queue before
the page's own and delay its content. Every page's read already yields all regions of its profile.

## Options considered

1. **The layout reads the profile itself, after the page's read** — independent of what a page reads, but it needs a
   signal from the page anyway and reads a profile that is not held twice.
2. **The page hands the regions of its read to the layout** — one read and no order between two readers; every page must
   take part, and an address with a malformed segment, for which the page reads nothing, needs a read of its own.
3. **The layout derives everything from the address** — the pages stay as they are, but every address form is parsed a
   second time, and the regions still have to be read.

## Decision

Option 2: the layout cascades one object to which the base class of the pages hands the opened address and the regions of
each read; the base class reads for the navigation only where the page itself reads nothing
([`areas/web-ui.md`](../areas/web-ui.md), *Frame*).

## Consequences

The navigation shows its groups together with the page's content and fails with it. A page that does not derive from the
common base class would leave the groups of the page before it standing. The open groups live in the layout, so a reload
forgets them.
