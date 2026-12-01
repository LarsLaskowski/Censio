# Plan: Final security review and Sonar quality gate before 1.0

Source: Issue #46 | [spec.md](spec.md)
Tier: standard — the review found no finding that creates, changes or removes a security control. The change
restructures production code in security areas without changing behavior and corrects `SECURITY.md`; in doubt
between `trivial` and `standard`, the higher one.
Security areas touched: Server database (`HistoryStore`, `CensioDbContext`: private method splits); Logging and
showing external data (`DiagnosticsWindow`: a private method split); Local pipe connection (`PipeConnection`, the
session loop that reads the pipe: a private method split); `SECURITY.md` (*Scope*). Step 3 also confirms the review
table (R1–R13) for every security area of `.squad/project.md`.

## Problem / root cause

See [spec.md](spec.md), *Problem*. The Lead's review pass (R1–R13 below) found no E1 finding and no E2 finding to
track. It found statements missing from `SECURITY.md` *Scope* (F1–F3) and the 7 open Sonar issues on `main`.

## Verified facts

| # | Claim | Evidence | Status |
| - | ----- | -------- | ------ |
| 1 | `main`'s analysis (`eca41e8`) passes its quality gate: 0 vulnerabilities, 0 bugs, 0 hotspots, new coverage 97.3 %, 7 open INFO issues | SonarQube Cloud API `qualitygates/project_status`, `issues/search`, `hotspots/search` for `networlddev_censio`; `project_analyses/search` names revision `eca41e8a…` = `origin/main` | confirmed |
| 2 | The 7 issues: `RH2009` at `HistoryStore.AccumulateGoodAsync` (`:1264`, 19) and `AccumulateFiguresAsync` (`:1313`, 23); `RH2008` at `CensioTheme.Create` (74 lines), `CensioDbContext.OnModelCreating` (157), `DiagnosticsWindow.CreateIconColumn` (70), `TrayIconImages.Draw` (61), `PipeConnection.RunSessionAsync` (64) | the same API; the files at those lines | confirmed |
| 3 | `RH2008`/`RH2009` are `suggestion`, and the *Analyzer gate* reports every severity in a changed file | `.editorconfig:270,272`; `.squad/stack.md` *Analyzer gate* | confirmed |
| 4 | No package of the 15 projects has a known vulnerability, direct or transitive | `dotnet list Censio.slnx package --vulnerable --include-transitive` at `eca41e8`: "has no vulnerable packages" 15 times | confirmed |
| 5 | Both bases are the newest GA patch tags of .NET 11 (`sdk:11.0.100-alpine3.24-amd64`, `aspnet:11.0.0-alpine3.24-amd64`), and the pinned digests are the current ones of those tags | `mcr.microsoft.com/v2/dotnet/{sdk,aspnet}/tags/list` (later tags are previews/RCs only); `HEAD …/manifests/<tag>` `docker-content-digest` = the Dockerfile's digests | confirmed |
| 6 | The model test pins the EF model to the migrations' snapshot | `CensioDbContextFactoryTests.CensioDbContextFactoryCreateDbContextHasNoPendingModelChanges` | confirmed |
| 7 | `src/Censio.Companion/**` has no test project and is excluded from coverage | record 0004; `.squad/stack.md` *Coverage exclusions* | confirmed |
| 8 | The built image runs as `1654:1654` and its layers beyond the base are only the publish output, `/config` and metadata | `docker image inspect -f '{{.Config.User}}' censio` prints `1654:1654`; `docker history` shows above the aspnet base only `WORKDIR /app`, `COPY /app/publish`, `RUN install -d -o 1654 -g 1654 … /config`, `EXPOSE`, `USER`, `HEALTHCHECK`, `ENTRYPOINT`; `id` in the container prints `uid=1654(app) gid=1654(app)`, `/config` is empty and owned by `app`, `/usr/share/dotnet` holds no `sdk` | confirmed |

**Review table (spec AC1).** One row per line of *Security areas* in `.squad/project.md`, in order, then the image
and the dependencies. The properties come from `SECURITY.md` and the linked area document. A row is
`confirmed` when every property holds by the evidence named; a `refuted` row is a finding. Security confirms or extends the table in step 3.

| # | Claim (area: properties) | Evidence | Status |
| - | ------------------------ | -------- | ------ |
| R1 | Ingest token: token compared as SHA-256 hashes with `FixedTimeEquals`; refused without a token; generated file `0600`; configured file 32–1,024 chars, bounded read; neither the token nor the configured path is logged | `IngestAccess.IsTokenAccepted`; `IngestTokenSetup` (`ReadBounded`, `UnixCreateMode`, log messages `:363–455`); `IngestAccessTests`, `IngestTokenSetupTests` | confirmed |
| R2 | Network exposure: `/ingest`: non-WebSocket 400, `Origin` 403, 4 pending hellos per host, 16 overall, block of 60 s after 10 failures in 60 s, `X-Forwarded-For` ignored, hello ≤ 32 KiB within 10 s, send 30 s; routes as `SECURITY.md` lists; deletion only from trusted hosts, `frame-ancestors 'self'`; local mode on loopback only with host filtering and no empty host | `IngestEndpoint.HandleAsync`, `IngestHosts`, `IngestConnections`, `IngestSession`; `CensioServer.MapEndpoints`, `BuildLocalApp`; `DeletionHostRule`; `IngestEndpointTests`, `IngestHostsTests`, `IngestSessionTests`, `DeletionHostRuleTests`, `CensioServerTests`, `LocalServerSessionTests` | confirmed |
| R2b | Network exposure: the preference cookies and `Accept-Language` compared whole against fixed values, nothing stored | `UiPreferences`; `UiPreferencesTests` | confirmed |
| R3 | Key ring: key folder created `0700` in the data directory; start fails when it cannot be written | `DataProtectionSetup:111`; `DataProtectionSetupTests` | confirmed |
| R4 | Server database: file `0600`, folder `0700`; EF sensitive-data logging off; statements parameterised | `ServerDatabaseOpener:131,153`; no `EnableSensitiveDataLogging` in `src`; `StoreAccess.CreateCommand`; `DatabaseSetupTests`, `HistoryStoreTests` | confirmed |
| R5 | Local pipe connection: read-only (`PipeDirection.In`), identification level | `PipeEndpoint:26,36`; `NamedPipeConnector:43`; `PipeEndpointTests` | confirmed |
| R6 | Parsing of external input: bounded reads before parsing (settings 1 MiB, profiles 1 MiB, token file); XML with DTD prohibited and no resolver; RDA under `RdaLimits`; pipe frames ≤ 1 MiB; contract messages ≤ `ContractReader.MaxMessageBytes`; typed results | `CompanionSettings.ReadBytes`, `CompanionProfiles:295–316`, `GameCatalogXml:16–19`; `RdaArchiveTests`, `PipeFrameReaderTests`, `ContractReaderTests`, `CatalogDocumentReaderTests`, `CompanionSettingsTests`, `CompanionProfilesTests`, `LiveBufferFileTests`, `PngHeaderTests`, `PageAddressTests` | confirmed |
| R7 | File paths: every path is a fixed folder under `%LOCALAPPDATA%\Censio` or the installation joined with a fixed or generated name (date, sequence, GUID); no external name becomes a path; default games folder entries reduced to `Path.GetFileName` | `CompanionFolders`, `LogFileLoggerProvider:259–312`, `LiveBuffer:513,864`, `PipeRecordingFiles:91`, `GameCatalogCacheStore`, `GameInstallationSearch:267`; processes only `explorer.exe`, the local server's address and the own exe (`App.xaml.cs:204–253`) | confirmed |
| R8 | Windows autostart: the Run value is the quoted own exe path | `CompanionAutostart:88`; `CompanionAutostartTests` | confirmed |
| R9 | Logging and showing external data: no token in a log line; a server address with user info refused; external text through `LogLine`; pages encode by Razor, no `MarkupString`; the cookie script writes fixed preference values | `CompanionLog` messages (no token field), `CompanionCommandLine:97–99` (used by `CompanionSettings:366`); `LogLineTests`, `CompanionLogTests`; `src/Censio.Server` holds no `MarkupString` | confirmed |
| R10 | Release publishing: workflows default to no or read permissions, write only in the publishing jobs; actions pinned by SHA; the release secrets (Docker Hub, website dispatch) only in environment `release`; `pull_request_target` never checks out the fork | `.github/workflows/*.yml` (`permissions`, `uses: …@<sha>`, `environment: release`); `fork-scope.yml` | confirmed |
| R11 | Outbound calls: no proxy, no redirect, system TLS validation (no certificate callback); `ws://`/`wss://` only, no user info | `ClientWebSocketConnector.cs:75–76`; `CompanionCommandLine.TryParseServerAddress`; `ClientWebSocketConnectorTests`, `CompanionCommandLineTests` | confirmed |
| R11b | Outbound calls: `--replay` and `--token-file` accepted as UNC paths, read over SMB, read-only | `CompanionCommandLine` (`IsPath`, `:130–133`); `ReplayTokenFile:43` (`FileAccess.Read`); `App.xaml.cs:580` (`File.OpenRead`); `docs/areas/replay-sending.md` *Accepted risks*; `CompanionCommandLineTests` | confirmed |
| R12 | Docker image: `USER 1654:1654`; runtime stage = aspnet base, publish output, `/config`; both `FROM` pinned by digest | facts 5 and 8; `src/Censio.Server/Dockerfile:1,30,39,41` | confirmed |
| R13 | Dependencies: no advisory with a fixed version | facts 4, 5 | confirmed |
| F1 | `SECURITY.md` *Scope* names the server image (user, bases, `/config`), part of *Network exposure* | *Scope* lists no image; fixed by the change (AC8) | refuted |
| F2 | `SECURITY.md` *Scope* names showing external data (pages, diagnostics window) and keeping the token out of logs, pages and windows (*Logging and showing external data*) | *Scope* says only "Logging of external data"; fixed by the change (AC8) | refuted |
| F3 | `SECURITY.md` *Scope* names the server's reading of outside input (contract messages and catalog documents on `/ingest`, page addresses, PNG headers, preference cookies, `Accept-Language`) and the Companion's reading of a `--replay` recording and of UNC paths for `--replay` and `--token-file` | *Scope* names only the Companion's parsed inputs and UNC only for the game folder (no "cookie" or "Accept-Language" in `SECURITY.md`); fixed by the change (AC8) | refuted |

## Tests per criterion

No new test: the change adds no behavior. The existing tests named here must pass unchanged.

| AC | Test(s) | Test file |
| -- | ------- | --------- |
| AC1 | check: Security confirms the review table in step 3; the Reviewer checks it in step 8 | — |
| AC2 | check: there is no E1 finding. A finding Security or the Reviewer adds becomes a task group with its failing test (mode `decide`) | — |
| AC3 | check: there is no E2 finding to file. A later one is filed by the orchestrator as *Non-blocking findings* says, without exploit steps | — |
| AC4 | check: Dev, step 6, before step 8. Build the image as `.squad/stack.md` *Known pitfalls* says (tag `censio`). `docker image inspect -f '{{.Config.User}}' censio` prints `1654:1654`. `docker history --no-trunc censio` shows, above the aspnet base, only `WORKDIR /app`, `COPY /app/publish`, `RUN install -d … /config` and metadata. `docker run --rm --entrypoint sh censio -c 'id; ls -ld /config; ls /app; ls /usr/share/dotnet'` shows uid 1654, `/config` owned by 1654 and empty, and no `sdk` folder. The Dev quotes the output | — |
| AC5 | check: Dev, at the stamped head. Fact 4's command prints "has no vulnerable packages" for all 15 projects, and fact 5's digest query matches | — |
| AC6 | CI: `python3 .squad/tools/sonar-check.py pr <n>` in step 11 | — |
| AC7 | `HistoryStoreTests` (all), `CensioThemeTests` (all), `CensioDbContextFactoryTests.CensioDbContextFactoryCreateDbContextHasNoPendingModelChanges`, `PipeConnectionTests` (all); check: the *Analyzer gate* stamp reports no `RH2008`/`RH2009` in the 7 files; the Reviewer confirms that the two `src/Censio.Companion` splits move statements unchanged | `tests/Censio.Server.Data.Tests/`, `tests/Censio.Server.Tests/`, `tests/Censio.Companion.Core.Tests/` |
| AC8 | check: the Reviewer compares *Scope* line by line with all 11 lines of *Security areas* (rows R1–R11, R2b, R11b) | — |
| AC9 | check: the diff does not touch `README.md` or `docs/USER_GUIDE.md` | — |
| AC10 | check: the diff changes no guarantee, migration, settings key, contract type or Dockerfile (Reviewer) | — |

## Approach

Every split moves existing statements into new **private** methods of the same type. It changes no order, no
condition and no value, and each new method stays under 60 lines and a cognitive complexity of 15:

- `HistoryStore`: the loop body of `AccumulateGoodAsync` becomes `private static void AddGoodRow(SqliteDataReader
  reader, bool isHourly, HourTotals totals)`. The loop body of `AccumulateFiguresAsync`, after the `seen` check,
  becomes `private static void AddFiguresRow(SqliteDataReader reader, bool isHourly, HourTotals totals, int product)`.
  The reader's type is the one `ExecuteReaderAsync` returns there; the Dev keeps the exact type the code uses.
- `CensioTheme.Create`: the two palettes become `private static PaletteLight CreateLightPalette()` and
  `private static PaletteDark CreateDarkPalette()`. If needed, the typography becomes
  `private static Typography CreateTypography()`.
- `CensioDbContext.OnModelCreating` calls four private static methods taking `ModelBuilder modelBuilder`, which hold
  today's `Entity<…>` calls in today's order, split at table boundaries (each under 60 lines):
  - `ConfigureTickTables`: Profiles, Ticks, Islands, TickIslands
  - `ConfigureEntryTables`: TickEntries, TickMapPairs, HourlyPoints, HourlyIslands
  - `ConfigureHourlyTables`: HourlyEntries, HourlyMapPairs, FoldedTicks, DeletedProfiles
  - `ConfigureRouteAndCatalogTables`: TradeRouteSets, TradeRoutes, TradeRouteStations, Catalog, Icons

  Fact 6's test pins the model.
- `PipeConnection.RunSessionAsync`: the item handling after the end-of-stream check (`PublishItem` and
  `PublishTick`) becomes `private void PublishRead(PipeTickResult item, DateTimeOffset readStamp)`, called with the
  `readStamp` read at the same point as today.
- `DiagnosticsWindow.CreateIconColumn`: only the icon part (the `Image` factory and the region or non-region branch
  that wraps or styles it, `DiagnosticsWindow.xaml.cs:110–167`) becomes `private static FrameworkElementFactory
  CreateIcon(bool isRegion)`, which returns the factory the panel appends today; the text factory, which binds
  `Cells[{index}]`, stays in `CreateIconColumn`.
- `TrayIconImages.Draw`: it keeps computing `margin` and `area` once; each `case` body becomes a private static method:
  `DrawReceiving(Graphics graphics, RectangleF area)`, `DrawProblem(Graphics graphics, RectangleF area)`,
  `DrawNotice(Graphics graphics, RectangleF area, int width)` and `DrawIdle(Graphics graphics, RectangleF area, int
  width)` (the `default` ring). `area` is a value parameter, so the ring's `Inflate` stays on a copy as today.

`SECURITY.md` *Scope* gets the items F1–F3 (*Documentation updates*). No other document changes.

New user-visible output: none.

Early draft PR: no

## Options considered

- **Mark the 7 Sonar issues as accepted in SonarQube instead of fixing them.** Rejected: the spec decided to fix
  them (*Open questions*). Accepting them is a manual action in SonarQube, and the issues would stay on `main`.
- **Switch off or suppress `RH2008`/`RH2009`.** Rejected: the rules are the template's and are never set outside
  the managed blocks (`AGENTS.md`).
- **`IEntityTypeConfiguration<T>` classes for the EF model.** Rejected: one top-level type per file would add 18
  files for a length rule. Private methods keep the model in one file, unchanged.
- **Scan the image with a downloaded scanner (Trivy, Grype) for Alpine package advisories.** Rejected: running a
  downloaded vendor binary is the orchestrator's alone, and a fix it found would need `apk upgrade` in the runtime
  stage, which breaks the reproducible digest pin of record 0010. Dependabot moves the digest when Microsoft
  rebuilds the image, and fact 5 shows the pin is current (spec *Challenge* 1).
- **A permanent CI dependency-audit job.** Rejected: out of scope in the spec, and no finding needs it.

## Affected projects and types

| Project | Type / file | Change |
| ------- | ----------- | ------ |
| Censio.Server.Data | `HistoryStore.cs`, `CensioDbContext.cs` | private method splits |
| Censio.Server | `CensioTheme.cs` | private method split |
| Censio.Companion.Core | `PipeConnection.cs` | private method split |
| Censio.Companion | `DiagnosticsWindow.xaml.cs`, `TrayIconImages.cs` | private method splits |
| — | `SECURITY.md` | *Scope*: F1–F3 |

## Signatures (for the Dev's skeleton)

None: there is no new or changed API, every new method is private (*Approach*), and step 4 does not apply.

## Test files

No new test file. The existing tests of *Tests per criterion* AC7 run unchanged.

Existing test code that calls a changed signature: none.

Files of the change no unit test can cover: `src/Censio.Companion/DiagnosticsWindow.xaml.cs` and
`src/Censio.Companion/TrayIconImages.cs`, part of the WPF shell, which has no test project. They are already
excluded from the coverage measure (record 0004), so nothing is added.

## Areas

None: no behavior changes.

## Documentation updates

- `SECURITY.md` (Dev), *Scope*:
  - F1: a new item after the HTTP endpoints item for the server's Docker image: its non-root user `1654`, its bases
    pinned by digest and the data directory `/config`.
  - F3: after the HTTP endpoints item, the two items of *Security notes* finding 1, verbatim.
  - F2: "Logging of external data" becomes logging and showing external data (the Companion's log and diagnostics
    window, the server's log and pages), including keeping the ingest token out of all of them.
- `.squad/stack.md` *Analyzer gate*: only if the Sonar gate reports a rule no local analyzer reports (spec E7). The
  Code Officer reports the exact text, and the orchestrator writes it in.

## Architecture check

No guarantee of `docs/ARCHITECTURE.md` or `.squad/project.md` is touched. The splits keep behavior, and the model
test keeps the database schema. `docs/ARCHITECTURE.md` does not change.

## Security considerations

- [x] Limits: no limits; no parsed input changes.
- [x] Exceptions: none; no exception path changes.

## Decision records

None: no decision beyond the fixes. The rejected image scan is a review finding not acted on that touches no
guarantee (`docs/decisions/README.md`), so it stays in this plan and in the PR description.

## Out of scope / follow-ups

- Alpine package advisories in Microsoft's current base image, before Microsoft rebuilds it (*Options considered*).
- No follow-up issue so far. One Security adds in step 3 is decided in the revision.

## Challenge notes

Devil's Advocate, mode `plan`: feature 46. I checked these files: /home/user/Censio/specs/feature-46-final-security-review/plan.md, spec.md and tasks.md.

**What holds up.** I checked these claims against the code and SonarCloud and found them correct:
- **Sonar on `main`:** the 7 open issues are exactly the ones in fact 2, with the same files, lines and counts (RH2009 19 and 23; RH2008 74, 157, 70, 61 and 64 lines). Hotspots: 0.
- **Project count:** the solution has 15 projects.
- **EF model split:** `CensioDbContext.OnModelCreating` has 17 `Entity<…>` calls in the order the plan's four groups give (lines 28–198). Each group comes to about 40–50 lines.
- **`PipeConnection.PublishRead`:** passing `readStamp` at the call point gives the same value as today's captured local (`PipeConnection.cs:322–368`).
- **`HistoryStore` row methods:** `AddGoodRow` and `AddFiguresRow` fit the loop bodies (`HistoryStore.cs:1278–1300` and `1334–1362`).
- **Review table, spot checks:**
  - R1: `IngestAccess.cs:91` `FixedTimeEquals`, `IngestTokenSetup.cs:317` mode 0600.
  - R2: limits 4, 16, 60 s, 10 s and 30 s (`IngestHosts.cs:15,83,88`, `IngestConnections.cs:13`, `IngestSession.cs:181,191`). `frame-ancestors` is the framework's own header, pinned by `ProgramTests.cs:371`.
  - R4: no `EnableSensitiveDataLogging`; `ServerDatabaseOpener.cs:153`.
  - R5: `PipeEndpoint.cs:26,36`.
  - R6: `GameCatalogXml.cs:18–19`, and no other XML reader in `src`.
  - R9: no `MarkupString`; `CompanionCommandLine.cs:99`.
  - R11: `UseProxy = false`, `AllowAutoRedirect = false`.
  - The token travels in the hello body, never in a URL or query string, and the server has no HTTP request logging.
- **Need and tier:** the issue cannot be closed as NO CHANGE, because the Sonar issues are real. `standard` is right for a change that touches security areas.

**Objections**

1. **minor (AC8): F1 and F2 do not close every gap in *Scope*.** As planned, the Dev adds only F1 and F2, so `SECURITY.md` *Scope* would still miss parts of two *Security areas* lines in `.squad/project.md`. The Reviewer's line-by-line check would catch it, which costs a round.
   - **Network exposure** includes "the preference cookies and `Accept-Language` (`UiPreferences`, `App.razor`)". No *Scope* item names cookies or `Accept-Language` (grep of `SECURITY.md`: no "cookie").
   - **Outbound calls** includes UNC paths read over SMB for `--replay`, `--token-file`, `SettingsWindowSession` and `CompanionSettingsValidator`. *Scope* names only "a UNC game folder the player names in the settings file is probed over the network".
   - Instruction for the Dev: in the same *Scope* edit, add the preference cookies and `Accept-Language` to the HTTP endpoints item, and add UNC paths read over SMB (`--replay`, `--token-file`, the installation folder) to the outbound item. Record both as F3 and F4 in the review table.

2. **minor: `DiagnosticsWindow.CreateIconCell(bool isRegion)` cannot build the text factory the plan puts in it.** The `TextBlock` binding is `new Binding($"Cells[{index}]")` (`DiagnosticsWindow.xaml.cs:175–179`), so it needs `index`.
   - Instruction for the Dev: either move only the icon part (`image` plus the region or non-region branch, lines 110–167) into a method that returns the icon factory, or pass `int index` as well. Keep the statements unchanged in both cases.

3. **minor: the `TrayIconImages` look methods need the computed `area`.** The plan's per-look methods take `(Graphics graphics, int width, int height)`, but every look draws into `area` (a `RectangleF` built from `margin`), and the ring inflates its own copy (`TrayIconImages.cs:79–123`).
   - Instruction for the Dev: add `RectangleF area` to each signature and keep computing it once in `Draw`. Leaving it a value parameter keeps the ring's `Inflate` on a local copy, as today.

4. **minor: R11's evidence names the wrong lines.** It cites `ClientWebSocketConnector:49–50`, but `UseProxy = false` and `AllowAutoRedirect = false` are at `ClientWebSocketConnector.cs:75–76`; lines 49–50 are in the constructor.
   - Instruction for the Lead and Security: correct the line numbers when the table is confirmed in step 3, because the table is posted as the review's record (AC1).

## Security notes

Security review, mode plan, of specs/feature-46-final-security-review/spec.md and plan.md (repo /home/user/Censio, HEAD 25d776d)

**Tier and the areas the plan lists.** The `standard` tier is correct. The change adds, changes and removes no security control: it splits private methods without changing behavior and edits `SECURITY.md` *Scope*. *Security areas touched* is complete:
- HistoryStore and CensioDbContext are under Server database.
- DiagnosticsWindow is under Logging and showing external data.
- PipeConnection is listed under Local pipe connection, which is conservative.
- CensioTheme and TrayIconImages are in no area.

I read `PipeConnection.RunSessionAsync` (`src/Censio.Companion.Core/PipeConnection.cs:305-370`). The planned `PublishRead(item, readStamp)` receives `readStamp` by value at the point where it is read today, so the read order and the observer callback stay the same.

**Measurements I ran**
1. Fact 4, `dotnet list Censio.slnx package --vulnerable --include-transitive`, run at the HEAD above: all 15 projects reported "The given project `<name>` has no vulnerable packages given the current sources." (Censio.Server, Censio.Companion, Censio.Companion.Core, Censio.Contracts, Censio.GameData, Censio.Pipe, Censio.Server.Data, Censio.Anonymiser and their test projects). Confirmed.
2. Fact 5, `curl -sSI -H 'Accept: <OCI index / manifest list types>' https://mcr.microsoft.com/v2/dotnet/{sdk,aspnet}/manifests/<tag>`:
   - sdk `11.0.100-alpine3.24-amd64` returned `docker-content-digest: sha256:8234f4b51a16ff4416c013729616bd5df1211ced20e746067ddc66be7f526063`.
   - aspnet `11.0.0-alpine3.24-amd64` returned `docker-content-digest: sha256:c25d33205f2064b811c82770635314433c758eac35d364c1f2b6f3711da75bfd`.
   - Both match `src/Censio.Server/Dockerfile`.
   - `tags/list` for aspnet shows only `11.0.0` as a GA 11.0.x tag; everything else is preview or rc.
   - Confirmed.
3. Not run: the image build behind fact 8 / R12. Reading the Dockerfile confirms `USER 1654:1654`, the runtime stage holding only the aspnet base, `COPY --from=build /app/publish` and `install -d -o 1654 -g 1654 -m 0755 /config`, and both `FROM` lines pinned by digest. The plan's AC4 check by the Dev in step 6 is sufficient. I accept it as planned.

**What I checked by reading**
- R2 constants: `IngestHosts.MaxPendingHellosPerHost = 4`, `MaxFailedHellos = 10`, `IngestConnections.MaxPendingHellos = 16`.
- R4: no `EnableSensitiveDataLogging` in `src`. The only interpolated SQL is `HourlyPointMerge.cs:144`, built from constant column names, with no external input.
- R9: no `MarkupString` in `src`.
- R11: no certificate validation callback in `src`.
- R7: every `Path.Combine` in `src` joins a fixed folder with a fixed, generated or directory-enumerated name. `GameInstallationSearch:267` uses `Path.GetFileName`. The archive names come from `RdaInstallationSurvey.FindArchives` (a directory listing) and are only read.
- R10: `permissions: {}` at the top of `release.yml` and `notify-website.yml`, write only in the publishing jobs. `pull_request_target` in `fork-scope.yml` never checks out the fork.

**Findings**

1. [BLOCKING] AC8 fails with F1 and F2 alone: *Scope* would still leave out parts of three security areas, and the review table never checked them.

   Evidence: `SECURITY.md` *Scope* (lines 44-57) set against `.squad/project.md` *Security areas*. `grep -i "cookie\|accept-language" SECURITY.md` finds nothing. The gaps:
   - **Network exposure:** "the preference cookies and `Accept-Language` (`UiPreferences`, `App.razor`)". `docs/areas/web-ui.md:47-74` covers them. *Scope* and R2 do not.
   - **Parsing of external input:** the server-side readers, which are `ContractReader` and `CatalogDocumentReader` on `/ingest`, `PageAddress`, `PngHeader` and `BrowserOffset`. The *Scope* parsing item names only the Companion's inputs. The `/ingest` item names the endpoint and its token, not the messages it parses.
   - **Outbound calls:** "A UNC path (`--replay`, `--token-file`, …) is read over SMB" (`docs/areas/replay-sending.md:179`). *Scope* names UNC only for the settings file's game folder. A recording given to `--replay` is external input, and *Scope* does not name it as parsed input either.

   Required change:
   - Add to the review table, R2: `the preference cookies and Accept-Language compared whole against fixed values, nothing stored | UiPreferences; UiPreferencesTests`.
   - Add to R11: `--replay and --token-file accepted as UNC paths, read over SMB, read-only | CompanionCommandLine; CompanionCommandLineTests`.
   - Have the Lead confirm both rows with this evidence.
   - Add a finding F3 to *Documentation updates* with these two *Scope* items, verbatim, after the HTTP endpoints item:

     ```
     - The server's reading of what reaches it from outside: the contract messages and catalog documents received
       through `/ingest`, the page addresses, the PNG headers of the icons it serves, and the preference cookies and
       `Accept-Language` of a page request
     - The Companion's reading of a recording given with `--replay`, and the files named by `--replay` and
       `--token-file` read over SMB when they are UNC paths
     ```

   AC8's check, where the Reviewer compares *Scope* line by line with *Security areas*, should then cover all 11 areas.

2. [NON-BLOCKING] R10's wording "secrets only in environment `release`" is not true of the repository. `ci.yml:64,93` passes `secrets.SONAR_TOKEN`, a repository secret, not one in an environment. Smallest fix, R10 Claim verbatim:

   ```
   Release publishing: workflows default to no or read permissions, write only in the publishing jobs; actions pinned
   by SHA; the release secrets (Docker Hub, website dispatch) only in environment `release`; `pull_request_target`
   never checks out the fork
   ```

   Recommendation: fix now

**Plan points that stand**
- Rejecting a downloaded image scanner (*Options considered*) is consistent with record 0010 and the spec's out-of-scope list.
- Tracking Alpine package advisories in Microsoft's base image as out of scope is acceptable. No resource-bound claim or test double depends on a measurement this change adds.

## Challenge

1. minor (AC8: cookies, `Accept-Language`, UNC for `--replay`/`--token-file`): accepted. Both are in F3 (Security's
   verbatim items), with rows R2b and R11b. F4 is not needed: F3's second item names UNC for `--replay` and
   `--token-file`, and *Scope* already names the UNC game folder.
2. minor (`CreateIconCell` needs `index`): accepted. Only the icon part moves, into `CreateIcon(bool isRegion)`, and
   the text factory stays (*Approach*).
3. minor (`TrayIconImages` look methods need `area`): accepted. Each method takes `RectangleF area` (and `int width`
   where its look uses it), and `area` is computed once in `Draw` (*Approach*).
4. minor (R11 line numbers): accepted. R11 cites `ClientWebSocketConnector.cs:75–76`.

## Security review

1. BLOCKING (AC8 incomplete: cookies and `Accept-Language`, the server-side readers, the `--replay` recording, UNC
   over SMB): resolved. Rows R2b and R11b are added, confirmed with the evidence named, and F3 carries the two
   *Scope* items verbatim (*Security notes*, finding 1) into *Documentation updates* (task 11). AC8's check now
   names all 11 areas.
2. NON-BLOCKING, fix now (R10 secrets wording): fixed. R10's claim is Security's text verbatim; `SONAR_TOKEN` is a
   repository secret of `ci.yml` and outside environment `release`.
3. NON-BLOCKING, fix now (the *Approach* sentence still naming only F1 and F2): fixed. *Approach* reads "`SECURITY.md`
   *Scope* gets the items F1–F3 (*Documentation updates*)", consistent with *Documentation updates*, *Affected
   projects and types* and task 11.
