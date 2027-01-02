# Decision records

Why the code is the way it is. Each file records one decision — its context, the options considered, what
was chosen and the consequences — so that months later the reasoning is still available without the
pull request, the issue thread or the session that produced it.

A record explains the *why*. What holds today — formats, limits, error behavior, guarantees — is written down
once in the [area document](../areas/README.md) of the record's area, and the record links to it.
`docs/ARCHITECTURE.md` describes how the parts fit together. When a decision changes the architecture,
`ARCHITECTURE.md` is updated as well and links the record.

## Rules

- One decision per file: `NNNN-short-title.md` (four digits, next free number), created from
  [`_template.md`](_template.md). In the index row and in a `Superseded by NNNN` status the number may be
  written as a link, `[NNNN](NNNN-short-title.md)`.
- **The record states the decision in one to three sentences and does not restate behavior.** Context,
  *Options considered* and *Consequences* carry the reasoning; the rules of the resulting behavior (values,
  formats, limits, error texts) belong in the area document and are linked from the record.
- The `Area:` field names the record's area as listed in [`docs/areas/README.md`](../areas/README.md), or `—`
  for a record about the process or about no area. Once areas are defined, every record needs the field. For a
  released record it is part of the content: it changes only through a new record. A released record without
  the field gets its area from an `## Area assignment` table (`| Record | Area |`) in a new record; the
  released record itself stays unedited.
- Written by the squad Lead (see [`.claude/agents/squad-lead.md`](../../.claude/agents/squad-lead.md));
  anyone may add one for a change made outside the squad.
- The squad's own process decisions are no records: they stand in [`process.md`](process.md), whose introduction
  says how they change.
- Committed together with the change it explains.
- **Released or not decides how a record changes.** A record is *released* once the commit that added it is
  contained in a release tag (`v*`; check with `git tag --contains <commit>`, the commit is
  `git log --diff-filter=A --format=%H -- <file>`). Until the first release nothing is released.
- A record that is **not yet released** is edited in place, in the pull request that changes the decision
  (status stays `Proposed` or `Accepted`). Its history is Git and the pull request; there is no
  `Superseded by` chain for it. A record that no longer applies is deleted (numbers are never reused, gaps are
  fine) together with its index row and every link to it.
- A **released** record is **append-only**: it is never rewritten. A changed decision gets a new record that
  names the old one under *Supersedes*, and the old record's status becomes `Superseded by NNNN` (the only
  edit allowed). `Superseded by` is therefore only ever set on a released record.
- A **wording-only edit** of a released record (an internal host name or path taken out) needs the Product
  Manager's approval and changes words inside lines only, no line added or removed; every commit that makes it
  carries a `Wording-only edit: <reason>` line in its message, and so does the pull request's description, which
  becomes the squash commit on `main` (without it every later check of the record fails there); `decision-check.py`
  reports it.
- A new record that **amends** a released record without superseding it names the older one under
  *Supersedes* and says there, in one sentence, what it amends. The older record is **not edited** — not even
  with a pointer; a reader of the older record finds the amendment through the index and the new record.
- **One record per decision that has lasting weight — not one per pull request, and not one per topic.** Not for
  routine changes: a record is needed when a choice between real alternatives was made that shapes the
  architecture or behavior, a trade-off or limitation was accepted, or a documented guarantee was touched.
  Before adding a record, look for an unreleased record of the same decision and extend it instead (a changed
  option, a new consequence); another decision on a topic that already has a record gets a record of its own,
  which links the other. A review finding that was deliberately not fixed, a follow-up split, or a dependency
  change gets its own record only if it touches a guarantee or the architecture; otherwise it belongs in the pull
  request description or the follow-up issue, or as a sentence in the record of the decision it concerns.
- **Size.** A record that an extension would take past `RECORD_MAX_WORDS` words or `RECORD_MAX_OPTIONS` options
  (`.squad/tools/squad_settings.py`) holds more than one decision and is split instead: one record per decision,
  each with its own context, options and consequences. An unreleased record keeps its number for one of them, the
  others take the next free numbers with their index rows, and every link to it points at the record of its
  decision; a released record is never split.
- `.squad/tools/decision-check.py` (also run by `config-check.py` and the CI job `decision-records`) checks the
  index, the links between records and that no released record was changed, and warns about an unreleased record past
  the size limits and an area document past `AREA_MAX_WORDS`, naming the split.

## Index

<!-- project:begin index -->
| #    | Title | Status | Date |
| ---- | ----- | ------ | ---- |
| [0001](0001-quality-gates-before-the-pull-request.md) | Quality gates before the pull request | Superseded by 0057 | 2026-10-30 |
| [0002](0002-squad-working-records-off-main.md) | Squad working records stay off main, and product PRs never change the squad | Superseded by 0040 | 2026-10-30 |
| [0003](0003-squash-merge-pull-requests.md) | Squash-merge pull requests | Superseded by 0040 | 2026-10-30 |
| [0004](0004-companion-shell-and-linux-build.md) | Companion logic in a platform-neutral project; the Windows shell builds on Linux | Accepted | 2026-10-30 |
| [0005](0005-product-version-from-one-build-property.md) | The product version comes from one build property; the first release is 0.1.0, without edge builds | Accepted | 2026-10-30 |
| [0006](0006-server-plain-http-and-open-health.md) | The server serves plain HTTP; the web UI and the health check need no login | Accepted | 2026-10-30 |
| [0007](0007-server-web-assets-independent-of-restore-inputs.md) | The server project requests the Blazor web assets itself | Accepted | 2026-10-30 |
| [0008](0008-ci-secrets-scoped-to-the-steps-that-use-them.md) | CI secrets are scoped to the steps that use them | Accepted | 2026-10-31 |
| [0009](0009-server-image-runs-as-a-fixed-non-root-user.md) | The server image runs as a fixed non-root user; other UIDs come from `--user` | Accepted | 2026-10-31 |
| [0010](0010-server-image-base-pinned-by-amd64-manifest-digest.md) | The image bases are full-version amd64 tags pinned by digest; the `base.digest` label is checked in CI | Accepted | 2026-10-31 |
| [0011](0011-data-protection-key-ring-in-the-data-directory.md) | The data-protection key ring lies in the configured data directory; the server stops when it cannot write it | Accepted | 2026-10-31 |
| [0012](0012-release-pre-release-first-and-secret-free-builds.md) | Releases run as pre-release first; artifacts are built without secrets and promoted by digest | Accepted | 2026-10-31 |
| [0013](0013-readme-quick-start-user-guide-reference.md) | The README is the quick start, the user guide the reference; unreleased states are built from source | Accepted | 2026-10-31 |
| [0014](0014-product-name-censio.md) | The product is named Censio | Accepted | 2026-11-01 |
| [0015](0015-two-deliverables-and-local-mode.md) | Two deliverables, the Companion ZIP and the server image; the Companion hosts the server for local use | Accepted | 2026-11-01 |
| [0016](0016-csharp-dotnet-10-blazor-server-only.md) | C#, .NET 10 and Blazor Server only | Accepted | 2026-11-01 |
| [0017](0017-companion-tray-app-autostart-and-connect.md) | The Companion is a WPF tray application with optional autostart and an automatic connection | Accepted | 2026-11-01 |
| [0018](0018-pipe-parsed-in-companion-versioned-json-contract.md) | The Companion parses the pipe; the server receives only a versioned JSON contract | Accepted | 2026-11-01 |
| [0019](0019-websocket-transport-with-shared-token.md) | Companion and server talk over a WebSocket with a shared token, enabled by default | Accepted | 2026-11-01 |
| [0020](0020-one-companion-per-server-with-savegame-profiles.md) | One Companion per server; savegames are kept apart as profiles | Accepted | 2026-11-01 |
| [0021](0021-sqlite-history-with-retention.md) | SQLite from the start; full resolution for 7 days, then hourly averages without limit; deletion per profile | Accepted | 2026-11-01 |
| [0022](0022-chart-time-axis-real-or-game-time.md) | The chart time axis switches between real time and game time | Accepted | 2026-11-01 |
| [0023](0023-game-names-and-icons-extracted-locally.md) | Names and icons are extracted from the local installation, cached, re-extracted after updates and never distributed; German and English | Accepted | 2026-11-01 |
| [0024](0024-rda-reading-with-an-existing-nuget-library.md) | RDA archives are read with an existing NuGet library where one fits | Accepted | 2026-11-01 |
| [0025](0025-mudblazor-and-blazor-apexcharts-light-theme.md) | The web UI uses MudBlazor and Blazor-ApexCharts; the light theme is the default | Accepted | 2026-11-01 |
| [0026](0026-server-image-linux-amd64-on-docker-hub-no-compose.md) | The server image is published for linux/amd64 on Docker Hub; no compose file is shipped | Accepted | 2026-11-01 |
| [0027](0027-companion-zip-self-contained-single-file-unsigned.md) | The Companion ships as a self-contained single-file exe in a ZIP, without code signing | Accepted | 2026-11-01 |
| [0028](0028-mit-licence.md) | Censio is released under the MIT licence | Accepted | 2026-11-01 |
| [0029](0029-anonymised-test-fixtures-only.md) | Test fixtures from recordings and game files are anonymised | Accepted | 2026-11-01 |
| [0030](0030-documentation-language-rules.md) | Code and project records are in English; README and user guides hold English, then German, in one file | Accepted | 2026-11-01 |
| [0031](0031-bounded-local-tick-buffer-gaps-accepted.md) | The Companion buffers unsent ticks within a bound; beyond it gaps are accepted | Accepted | 2026-11-01 |
| [0032](0032-telegram-alerts-and-mobile-layout-later.md) | Telegram alerts and a mobile layout come later | Accepted | 2026-11-01 |
| [0033](0033-pipe-reader-strict-from-the-reference-source.md) | The pipe reader is strict, fails closed and is built from the reference source with synthetic frames | Accepted | 2026-11-01 |
| [0034](0034-ticks-assembled-by-close-rules-on-an-injected-clock.md) | Ticks are assembled by close rules and a quiet period on an injected clock, in a pure core with an async driver | Accepted | 2026-11-01 |
| [0035](0035-pipe-connection-states-retry-and-identification-level.md) | The pipe connection is a platform-neutral state machine over a Windows connector that checks the pipe exists first and connects at identification level | Accepted | 2026-11-01 |
| [0036](0036-pipe-recording-raw-frames-and-replay-on-a-recorded-clock.md) | Recordings hold the raw frames as JSON lines, written off the read path; replay feeds them back as a byte stream on a recorded clock | Accepted | 2026-11-01 |
| [0037](0037-companion-log-through-the-logging-abstraction-to-own-rotating-file.md) | The Companion logs through .NET's logging abstraction into its own rotating text file | Accepted | 2026-11-02 |
| [0038](0038-diagnostics-window-flat-table-of-rows-made-on-demand.md) | The diagnostics window is a flat table whose rows are made on demand from the latest tick, kept whole | Accepted | 2026-11-03 |
| [0039](0039-first-release-keeps-not-yet-tried-notes-until-tried.md) | The "Not yet tried" notes about the published image and ZIP stay until someone has tried them | Accepted | 2026-11-06 |
| [0040](0040-the-squads-process-decisions-live-in-process-md.md) | The squad's process decisions live in process.md | Accepted | 2026-11-06 |
| [0041](0041-profile-selected-in-the-companion-figure-name-only-a-hint.md) | The profile is selected in the Companion; the figure name of a session start is only a hint | Accepted | 2026-11-07 |
| [0042](0042-recordings-anonymised-by-a-contributor-tool-rewriting-frames.md) | Recordings are anonymised by a contributor console tool that rewrites each frame at wire level, with fresh randomness per run | Accepted | 2026-11-07 |
| [0043](0043-rda-archives-read-by-an-own-bounded-reader.md) | RDA archives are read by an own bounded reader for format V2.2 | Accepted | 2026-11-08 |
| [0044](0044-game-installation-found-through-ubisoft-connect-or-the-settings-file.md) | The game installation is found through Ubisoft Connect's records or the settings file; Steam is not searched | Accepted | 2026-11-09 |
| [0045](0045-companion-settings-in-a-json-file-under-local-app-data.md) | The Companion's settings are a hand-edited JSON file under the local app data folder | Superseded by [0110](0110-settings-window-writes-the-settings-file-keeping-unknown-keys.md) | 2026-11-09 |
| [0046](0046-game-build-is-the-program-files-version.md) | The game build is identified by the program file's version, not the main-menu version | Accepted | 2026-11-09 |
| [0047](0047-game-catalog-read-forward-only-from-config-rda-kinds-and-regions-from-the-data.md) | The game catalog is read forward-only from `config.rda`; kinds and regions come from the data, and the reader fails closed | Accepted | 2026-11-09 |
| [0048](0048-catalog-names-shown-in-the-diagnostics-window-unresolved-guids-logged-once.md) | Catalog names are shown in the diagnostics window; GUIDs the catalog cannot name are logged once per run | Accepted | 2026-11-09 |
| [0049](0049-region-type-of-a-region-asset-from-its-template-and-the-property-defaults.md) | An asset's missing catalog facts come from its template and the property defaults | Accepted | 2026-11-10 |
| [0050](0050-icons-found-by-a-path-rule-in-the-ui-and-patch-archives-newest-copy-wins.md) | Icons are found by a path rule in `ui.rda` and the patch archives; the newest copy wins, and an unreadable icon archive withholds every icon | Accepted | 2026-11-10 |
| [0051](0051-dds-icons-decoded-by-own-bc7-and-png-code.md) | DDS icons are decoded by own BC7 and PNG code, without an image library | Accepted | 2026-11-10 |
| [0052](0052-catalog-cache-keyed-by-file-properties-and-companion-identity.md) | The catalog cache is keyed by the archives' file properties, the build and the Companion's module identity, and checked at start and at each new pipe connection | Accepted | 2026-11-10 |
| [0053](0053-catalog-cache-one-binary-file-validated-whole-before-use.md) | The catalog cache is one own binary file with a checksum, validated whole before any of it is used | Accepted | 2026-11-10 |
| [0054](0054-censio-moves-to-every-current-dotnet-major.md) | Censio moves to every current .NET major, STS and LTS alike | Accepted | 2026-11-11 |
| [0055](0055-catalog-document-refers-to-icons-by-content-hash.md) | The catalog document refers to each icon by the SHA-256 of its PNG and carries no image data | Accepted | 2026-11-11 |
| [0056](0056-catalog-document-read-strictly-by-exact-schema-version.md) | The catalog document is read strictly, by exactly the schema versions a reader lists | Accepted | 2026-11-11 |
| [0057](0057-ci-format-check-and-pinned-tools.md) | CI checks the format, and the formatter and the scanner are pinned in the tool manifest | Accepted | 2026-11-12 |
| [0058](0058-contract-read-strictly-by-exact-version-with-a-frozen-hello.md) | The contract is read strictly by exact version; the hello and its refusal keep one form for every version | Accepted | 2026-11-12 |
| [0059](0059-contract-messages-carry-a-companion-assigned-identity-and-their-profile.md) | Contract messages carry an identity the Companion assigns and the profile they were taken under | Accepted | 2026-11-12 |
| [0060](0060-contract-message-bound-caps-ticks-below-the-pipes-limits.md) | One byte bound per contract message caps a tick below the pipe's limits; images and catalog travel as Base64 | Accepted | 2026-11-12 |
| [0061](0061-ingest-token-generated-into-a-file-of-the-data-directory.md) | The ingest token is generated into a file of the data directory or read from a configured file, and compared by its hash | Accepted | 2026-11-12 |
| [0062](0062-one-companion-second-refused-silence-found-by-websocket-pings.md) | A second Companion is refused; a silent connection is found by WebSocket pings | Accepted | 2026-11-12 |
| [0063](0063-refused-contract-messages-acknowledged-by-id-or-the-connection-closed.md) | A refused contract message is acknowledged by its id when the reader yields one, else the connection closes | Accepted | 2026-11-12 |
| [0064](0064-ingest-refuses-browser-upgrades-and-bounds-pending-hellos.md) | The ingest endpoint refuses browser upgrades and bounds connections waiting for their hello | Accepted | 2026-11-12 |
| [0065](0065-database-schema-kept-by-migrations-applied-at-start.md) | The database schema is kept by EF Core migrations applied at start in one transaction; a foreign, newer or failed database stops the start | Accepted | 2026-11-13 |
| [0066](0066-database-file-setting-and-in-memory-without-data-directory.md) | The database lies in the data directory unless `Censio:Database:File` names a file; without either it is kept in memory with a warning | Accepted | 2026-11-13 |
| [0067](0067-ticks-stored-as-rows-with-float-bit-patterns.md) | A tick is stored as rows per island, entry and map pair in one transaction; floats keep their 32-bit pattern | Accepted | 2026-11-13 |
| [0068](0068-ingest-acknowledges-a-message-only-after-it-is-stored.md) | The ingest acknowledges a message only after it is stored; a failed write closes the connection unacknowledged | Accepted | 2026-11-13 |
| [0069](0069-current-state-of-the-newest-profiles-held-in-memory-and-restored-at-start.md) | The current state of the two profiles with the newest ticks is held in memory, restored at start and announced off the ingest's path | Accepted | 2026-11-13 |
| [0070](0070-hello-names-the-stored-catalog-only-when-all-its-icons-are-stored.md) | The hello reply names the stored catalog only when all its icons are stored | Accepted | 2026-11-13 |
| [0071](0071-web-ui-choices-kept-in-browser-cookies-written-by-a-script.md) | The web UI's theme and language are kept in two browser cookies written by a script and read when the page is rendered | Accepted | 2026-11-13 |
| [0072](0072-web-ui-texts-from-an-own-table-without-culture-data.md) | The web UI's texts come from an own table per language, without .NET culture data | Accepted | 2026-11-13 |
| [0073](0073-islands-grouped-by-the-catalog-region-of-their-session.md) | Islands are grouped by the catalog region of their session, a session without one forms its own region | Accepted | 2026-11-13 |
| [0074](0074-pages-keep-derived-views-and-read-unheld-profiles-one-at-a-time.md) | The pages keep only derived views and read profiles that are not held one at a time | Accepted | 2026-11-13 |
| [0075](0075-companion-connection-and-game-state-held-in-the-server-state.md) | The Companion's connection and game state are held in memory in the server state and announced to its followers | Accepted | 2026-11-13 |
| [0076](0076-icons-served-by-content-hash-after-a-png-header-check.md) | Icons are served by their content hash after a PNG header check | Accepted | 2026-11-13 |
| [0077](0077-page-address-carries-the-shown-profile.md) | The page address carries the shown profile | Accepted | 2026-11-13 |
| [0078](0078-times-shown-at-the-browsers-utc-offset.md) | Times are shown at the browser's UTC offset for the instant | Accepted | 2026-11-13 |
| [0079](0079-recordings-sent-to-a-server-by-companion-replay-switches.md) | Recordings are sent to a server by switches of the Companion's replay, one message at a time, without reconnect | Accepted | 2026-11-14 |
| [0080](0080-replay-token-read-from-a-file-named-on-the-command-line.md) | The replay's ingest token is read from a file named on the command line, with byte order marks accepted | Accepted | 2026-11-14 |
| [0081](0081-pages-resolve-resources-against-a-fixed-document-base.md) | Pages resolve their resources against a fixed document base of `/` | Accepted | 2026-11-14 |
| [0082](0082-ingest-limits-connections-per-host-and-blocks-failing-hosts.md) | The ingest endpoint limits connections per host and blocks a host whose hellos keep failing | Accepted | 2026-11-15 |
| [0083](0083-history-folded-tick-by-tick-into-hourly-sums-and-counts.md) | The history is folded tick by tick into hourly sums and counts; the latest hour and the tick identities are kept | Accepted | 2026-11-16 |
| [0084](0084-profile-deleted-in-steps-and-cleared-from-the-file.md) | A profile is deleted at once for its readers, its rows are removed in steps, and the file is cleared of them | Accepted | 2026-11-16 |
| [0085](0085-deletion-only-from-pages-opened-by-a-trusted-host.md) | A profile's history can be deleted only from a page opened by IP address, as localhost or by a listed host name | Accepted | 2026-11-16 |
| [0086](0086-charts-drawn-with-mudblazors-own-time-series-chart.md) | Charts are drawn with MudBlazor's own time-series chart, not Blazor-ApexCharts | Accepted | 2026-11-16 |
| [0087](0087-chart-reads-aggregate-per-point-bounded-in-parts-with-a-product-index.md) | Chart reads aggregate per point, read the newest 2,880 points in parts, and use an index of tick entries by good | Accepted | 2026-11-16 |
| [0088](0088-charts-show-the-day-up-to-the-latest-tick-with-gaps-after-15-minutes.md) | Charts show the day up to a profile's latest tick and break a line after 15 minutes without a point | Accepted | 2026-11-16 |
| [0089](0089-chart-ranges-wide-ones-as-hourly-means-read-at-request.md) | Charts offer four ranges kept in the browser, and the wide ones show hourly means computed when read | Accepted | 2026-11-17 |
| [0090](0090-game-time-axis-places-points-without-time-labels.md) | The game-time axis places the range's points at their game time, without time labels | Accepted | 2026-11-17 |
| [0091](0091-row-trends-show-delta-and-buildings-over-a-fixed-four-hours.md) | Row trends show delta and buildings over a fixed four hours, at every point | Accepted | 2026-11-18 |
| [0092](0092-row-trends-read-once-per-table-in-island-point-parts.md) | Row trends are read once per table, in parts of 240 island points | Accepted | 2026-11-18 |
| [0093](0093-sparklines-drawn-as-one-svg-path-of-our-own.md) | Sparklines are drawn as one SVG path of our own | Accepted | 2026-11-18 |
| [0094](0094-pipe-reader-accepts-protocol-versions-2-and-3.md) | The pipe reader accepts protocol versions 2 and 3 | Accepted | 2026-11-18 |
| [0095](0095-trade-routes-and-item-offers-decoded-strictly-and-anonymised-with-invented-names.md) | Trade routes and item offers are decoded strictly with caps and anonymised with invented names | Accepted | 2026-11-20 |
| [0096](0096-contract-version-2-adds-trade-routes-read-exactly.md) | Contract version 2 adds the trade routes and is read exactly | Accepted | 2026-11-20 |
| [0097](0097-latest-trade-routes-per-profile-stored-as-rows-on-a-page-of-their-own.md) | The latest trade routes of a profile are stored as rows and shown on a page of their own | Accepted | 2026-11-20 |
| [0098](0098-companion-hosts-the-server-from-a-reference-with-bundled-web-assets.md) | The Companion hosts the server through a project reference, with the server's web assets bundled into its exe | Accepted | 2026-11-21 |
| [0099](0099-local-mode-switched-on-in-the-settings-file-off-by-default.md) | Local mode is switched on in the settings file and is off by default; its port defaults to 5000 | Accepted | 2026-11-21 |
| [0100](0100-local-server-on-loopback-only-with-host-filtering.md) | The local server listens on the loopback addresses only and answers only loopback host names | Accepted | 2026-11-21 |
| [0101](0101-local-replay-sent-to-the-hosted-server-with-the-token-in-memory.md) | In local mode a replay without `--server` waits for the hosted server and sends to it with the token held in the process | Accepted | 2026-11-21 |
| [0103](0103-forward-server-address-and-token-are-keys-of-the-settings-file.md) | Forward mode's server address and ingest token are keys of the settings file | Accepted | 2026-11-22 |
| [0104](0104-live-sending-reconnects-holds-messages-in-memory-and-pings.md) | Live sending reconnects with growing delays, holds waiting messages in memory and finds a dead connection by its own pings | Accepted | 2026-11-22 |
| [0105](0105-unsent-live-messages-kept-one-file-each-in-a-fixed-buffer-folder.md) | Unsent live messages are kept one file each in a fixed buffer folder | Accepted | 2026-11-23 |
| [0106](0106-buffer-limits-are-settings-keys-in-hours-and-megabytes.md) | The buffer's limits are keys of the settings file, in whole hours and megabytes | Accepted | 2026-11-23 |
| [0107](0107-catalog-uploaded-first-on-each-live-connection-deferred-after-a-failure.md) | The catalog is uploaded first on each live connection, deferred after a failed upload and given up after three | Accepted | 2026-11-24 |
| [0108](0108-companion-reads-a-larger-reply-only-for-a-catalog-acknowledgement.md) | The Companion reads a larger reply only for the acknowledgement of a catalog upload | Accepted | 2026-11-24 |
| [0109](0109-a-stored-icon-tells-a-notice-of-its-own-that-reads-no-trends.md) | A stored icon tells a notice of its own, which re-renders the pages without reading their trends | Accepted | 2026-11-24 |
| [0110](0110-settings-window-writes-the-settings-file-keeping-unknown-keys.md) | The settings window writes the settings file, keeping unknown keys and dropping comments | Accepted | 2026-11-25 |
| [0111](0111-profiles-kept-by-the-companion-each-hello-names-the-next-messages-profile.md) | Profiles are a list the Companion keeps; each live connection's hello names the profile of its messages | Accepted | 2026-11-25 |
| [0112](0112-connection-settings-applied-by-a-restart-that-waits-for-the-old-companion.md) | Connection and game settings are applied by a restart that waits for the old Companion | Accepted | 2026-11-25 |
| [0113](0113-companion-texts-in-english-and-german-from-one-table.md) | The Companion's own texts come in English and German from one table, chosen by the key `language` | Accepted | 2026-11-25 |
| [0114](0114-start-with-windows-switched-only-in-the-settings-window.md) | Start with Windows is switched only in the settings window | Accepted | 2026-11-25 |
| [0115](0115-profile-deleted-in-the-companion-history-on-the-server-by-the-players-choice.md) | A profile is deleted in the Companion, its history on the server only by the player's choice, and its identity filters the buffer | Accepted | 2026-11-26 |
| [0116](0116-history-deleted-through-the-ingest-connection-with-the-token.md) | A profile's history is also deleted through the ingest connection, after a hello with the token | Accepted | 2026-11-26 |
| [0117](0117-profile-renamed-in-a-dialog-at-once-the-connection-reopened-with-the-new-name.md) | A profile is renamed in a dialog of the settings window at once, and a live connection under it is reopened with the new name | Accepted | 2026-11-27 |
| [0118](0118-profile-merged-in-the-companion-one-ordered-queue-with-the-deletions.md) | A profile is merged into another in the Companion, the merge waits in one ordered queue with the deletions, and buffered messages follow it | Accepted | 2026-11-28 |
| [0119](0119-history-merged-through-the-ingest-connection-in-one-transaction.md) | A profile's history is merged into another through the ingest connection, in one write transaction | Accepted | 2026-11-28 |
| [0120](0120-release-text-gets-checksum-digest-and-upgrading-from-a-secret-free-job.md) | The release text gets the ZIP's checksum, the image digest and upgrading notes from a job without Docker Hub secrets, before the promotion | Accepted | 2026-12-01 |
| [0121](0121-web-screenshots-generated-from-the-checkout-with-synthetic-data.md) | Web screenshots generated from the checkout with synthetic data, the Companion in text only | Accepted | 2026-12-01 |
| [0122](0122-region-goods-balance-on-a-page-of-its-own-from-raw-sums-of-the-latest-tick.md) | Region goods balance on a page of its own, from raw sums of the latest tick | Accepted | 2026-12-02 |
| [0123](0123-goods-search-page-keeps-the-latest-ticks-goods-and-matches-both-shown-names.md) | Goods search on a page of its own that keeps the latest tick's goods and matches both shown names | Accepted | 2026-12-07 |
| [0124](0124-region-efficiency-on-a-page-of-its-own-from-the-latest-ticks-first-entries.md) | Region efficiency on a page of its own, from the latest tick's first entries | Accepted | 2026-12-17 |
| [0125](0125-region-economics-on-a-page-of-its-own-with-the-games-profit-summed.md) | Region economics on a page of its own, with the game's profit summed | Accepted | 2026-12-18 |
| [0126](0126-region-workforce-on-a-page-of-its-own-drill-down-built-per-selection.md) | Region workforce on a page of its own, the drill-down built per selection | Accepted | 2026-12-18 |
| [0127](0127-goods-result-shows-the-total-table-only-for-two-or-more-regions.md) | The goods result shows the total table only for two or more regions | Accepted | 2026-12-20 |
| [0128](0128-goods-result-tables-share-fixed-column-widths.md) | The goods result tables share fixed column widths | Accepted | 2026-12-20 |
| [0129](0129-delete-history-button-below-the-regions-table.md) | The delete-history button stands below the regions table, its hint below the button | Accepted | 2026-12-20 |
| [0130](0130-trade-routes-summary-as-two-figures-with-a-hidden-sentence.md) | The trade routes summary shows two figures, its sentence kept as hidden text for assistive technology | Accepted | 2026-12-21 |
| [0131](0131-entry-with-product-guid-0-is-no-good-on-the-pages-the-history-keeps-it.md) | An entry with product GUID 0 is no good on the pages, and the history keeps it | Accepted | 2026-12-21 |
| [0132](0132-start-page-shows-the-newest-profile-and-keeps-the-bare-version-line.md) | The start page shows the newest profile's state and keeps the bare version line | Accepted | 2026-12-21 |
| [0133](0133-goods-list-as-plain-tiles-without-virtualization.md) | The goods list is a grid of plain tiles without virtualization | Accepted | 2026-12-22 |
| [0134](0134-goods-search-field-as-an-own-component-with-its-own-clear-button.md) | The goods search field is a component of its own with its own clear button | Accepted | 2026-12-22 |
| [0135](0135-contract-version-4-adds-the-goods-of-a-trade-route-station.md) | Contract version 4 adds the goods a trade route loads and unloads at a station | Accepted | 2026-12-22 |
| [0136](0136-buffered-messages-of-contract-version-3-raised-when-sent.md) | Buffered messages of contract version 3 are raised to version 4 when they are sent | Accepted | 2026-12-22 |
| [0137](0137-island-pages-name-the-routes-that-deliver-a-good-in-deficit.md) | The island list and the island page show the trade routes, a good in deficit names those that deliver it | Accepted | 2026-12-22 |
| [0138](0138-goods-of-a-station-stored-as-two-packed-columns.md) | The goods of a trade route station are stored as two packed columns of its row | Accepted | 2026-12-22 |
| [0139](0139-trade-routes-filtered-in-the-open-page-by-exact-folder-and-all-chosen-stations-and-goods.md) | The trade routes are filtered in the open page, by the exact folder and by all chosen stations and goods | Accepted | 2026-12-22 |
| [0140](0140-filter-fields-on-mudblazors-autocomplete-with-100-options-and-own-chosen-values.md) | The filter fields use MudBlazor's autocomplete with at most 100 options and show the chosen values themselves | Accepted | 2026-12-22 |
| [0141](0141-refused-contract-version-retried-every-30-seconds.md) | A refused contract version is retried every 30 seconds, a refused token stays final | Accepted | 2026-12-24 |
| [0142](0142-station-links-as-plain-anchors-sharing-one-address-per-island.md) | Station links are plain anchors that share one address text per island | Accepted | 2026-12-24 |
| [0143](0143-goods-of-a-route-as-a-column-of-links-to-the-goods-search.md) | The goods of a trade route are a column of links to the goods search | Accepted | 2026-12-24 |
| [0144](0144-goods-table-names-taking-routes-in-a-second-column-whatever-the-balance.md) | The goods table names the routes that take a good away in a second column, whatever the balance | Accepted | 2026-12-24 |
| [0145](0145-chart-legend-drawn-by-the-page-in-every-loading-state.md) | The chart legend is the page's own, shown while the chart loads too | Accepted | 2026-12-24 |
| [0146](0146-charts-start-on-the-game-time-axis-without-time-labels.md) | The charts start on the game-time axis, without time labels | Accepted | 2026-12-25 |
| [0147](0147-island-overview-chart-last-on-the-page.md) | The overview chart of the island page stands last, after the trade routes | Accepted | 2026-12-25 |
| [0148](0148-region-groups-of-the-navigation-fed-by-the-pages-read.md) | The region groups of the navigation are fed by the page's own read | Accepted | 2026-12-25 |
| [0149](0149-region-pages-filtered-by-a-read-before-the-row-limit.md) | The region pages are filtered by a read, before the row limit | Accepted | 2026-12-26 |
| [0150](0150-game-time-axis-draws-points-in-received-order-with-a-fixed-gap.md) | The game-time axis draws the points in the order received, with a fixed gap at every jump | Accepted | 2026-12-27 |
| [0151](0151-deficit-covered-when-every-best-split-of-the-suppliers-surplus-meets-it.md) | A deficit is covered when every best split of its suppliers' surplus meets it | Accepted | 2027-01-02 |
| [0152](0152-deficit-met-at-full-production-is-marked-and-still-counts.md) | A deficit that full production would meet is marked and still counts | Accepted | 2027-01-02 |
<!-- project:end index -->
