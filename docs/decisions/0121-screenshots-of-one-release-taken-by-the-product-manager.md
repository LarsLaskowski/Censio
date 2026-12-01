# 0121: Screenshots of one release, in English, taken by the Product Manager

- **Status:** Proposed
- **Date:** 2026-12-01
- **Area:** —
- **Source:** Issue #45
- **Supersedes:** —

## Context

Issue #45 asks for screenshots in the README and the user guide for 1.0. Neither file has an image yet. The pages
and the Companion's windows show what the game sends — island, trade-route and profile names — and a browser or a
Windows desktop can show host names, addresses and the Windows user name. The Companion runs only on Windows with
Anno 117 installed, which the squad's session lacks, and a replay into a server carries no catalog, so pages filled
from the repository's fixture show `Region <number>` and `Good <number>` without icons. Every UI change can make an
image outdated; the text, not the image, states what holds ([0013](0013-readme-quick-start-user-guide-reference.md)).

## Options considered

1. **No screenshots** — nothing goes stale and nothing private can leak; fails the issue's scope, and a first-time
   reader has no picture of what the setup leads to.
2. **Screenshots generated in the session or in CI** (a headless browser over a server filled by a replay) —
   repeatable; shows no names or icons (a replay sends no catalog), cannot show the tray menu or the settings
   window, and adds a tool the repository does not have.
3. **A small set taken once by the Product Manager from a published release, with the English UI, used in both
   language parts, cropped to the window and checked for private data before the commit** — shows the real result
   of both setups; goes stale with the UI and needs a person to renew it.
4. Option 3 with a **second, German set** — each part shows its own UI language; doubles the images to take, check
   and renew.

## Decision

Option 3: the README and the user guide show a fixed set of PNG files under `docs/images/`, taken by the Product
Manager from one published release with the English UI, each captioned with that release, and used in both language
parts with alt text in the part's language.

## Consequences

- An image shows a release, not `main`: a UI change does not require a new image; a release-preparation pull request
  replaces an image whose caption it finds misleading.
- Before an image is committed, a reviewer looks at it for a Windows user name, a host name or address other than
  `localhost` or the README's `nas` example, a token, and a player figure or profile name that is personal; the
  image is cropped to the window, without browser chrome or taskbar.
- Revisit with option 2 when the repository gains a browser test runner and a catalog fixture, or option 4 when
  German readers ask for their UI language.
