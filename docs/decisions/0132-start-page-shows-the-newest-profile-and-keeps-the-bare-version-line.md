# 0132: The start page shows the newest profile's state and keeps the bare version line

- **Status:** Accepted
- **Date:** 2026-12-21
- **Area:** server
- **Source:** Issue #315
- **Supersedes:** 0006 — amends its consequence that the start page shows only the version, for the newest profile's
  name and figures.

## Context

`GET /` showed the heading `Censio` and the version line, nothing else. A new user learned neither what the application
does, nor whether data arrives, nor where to go next. The release check of the Docker image reads the version from that page
([`server.md`](../areas/server.md), *Start page*), so its HTTP surface has to stay.

[Record 0006](0006-server-plain-http-and-open-health.md) accepted that a DNS-rebinding page can read the start page because
"it shows only the version", and asked to revisit this with the first game data on a page. The data pages were that change;
[record 0085](0085-deletion-only-from-pages-opened-by-a-trusted-host.md) kept reading open and guards only the deletion.

## Options considered

1. **The start page as a further live page over the newest profile, with a welcome sentence, its state, four figures and
   links to the three main pages** (chosen) — it answers the user's three questions with the view the region overview
   already builds, and adds no read path, setting or endpoint.
2. **Welcome text and links only** — shows no game data on `/`, but hides whether data arrives. The same data is one click
   away without a login, so nothing is protected by leaving it out.
3. **Redirect `/` to the region overview** — one page less, but the title, heading and version line the release check and
   operators read would be gone, and a new user would land on an empty table.
4. **Links that carry the newest profile's identity** — an open page would keep pointing at a profile that is no longer the
   newest, and differ from the navigation entries beside it.
5. **Version shown in the design of the page (a chip, a footer, a translated label)** — looks better, but the image check
   of the release reads the bare paragraph, and a release would fail on a matter of style.
6. **The setup hint as plain text instead of a link** — no link to another site, but a hint that names a guide without
   saying where it is does not help a new user.

## Decision

Option 1: `/` shows and follows the newest profile without a login, links to `/regions`, `/goods` and `/trade-routes` by the
addresses of the navigation, and keeps the version as a bare, untranslated paragraph. Without data it links to the user guide
on GitHub. The content and states are in [`server.md`](../areas/server.md), the texts in [`web-ui.md`](../areas/web-ui.md).

## Consequences

- Whoever reaches the port, a DNS-rebinding page included, reads the newest profile's name and figures on `/`, not only the version
  as record 0006 says. Accepted: `/regions` shows the same, and access stays the deployment's decision (records 0006 and 0085).
- The guide link is the first link of the web UI to another site. It names the branch `main`, so an older server links to a newer
  guide, and the guide's two headings `Companion` must keep their number and order; a test pins them.
- The Companion banner is the data pages' own, with warning colours no contrast test covers; a follow-up issue checks them.
- A profile can be named like the version line, so on `/` a text from outside never stands in a bare paragraph: its element
  carries a class, which the release check's expression does not match.
- Restyling the version line needs a change of the release check first.
