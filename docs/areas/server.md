# Server

## Scope

The server's HTTP surface: the address it listens on, the start page, the health check, the ingest route and what is open
without login, how unknown paths and plain HTTP are treated, the version it shows, the data directory with its
data-protection key ring, ingest token file and database file, the order of the start checks, and the Docker image it ships in. Operators who run the server and
the Docker health probe rely on it. The server also runs inside the Companion ([`local-mode.md`](local-mode.md)).

## Behavior

### Listen address

- Outside the Docker image, without address configuration the server listens on `http://localhost:5000` (loopback
  only) and logs the line
  `Now listening on: http://localhost:5000`. The image listens on all interfaces of the container on port 8080
  (*Docker image*). No launch profile is committed, so `dotnet run` and `dotnet
  Censio.Server.dll` both start in the `Production` environment on that address.
- The Companion can host this server in its own process for local use; it then listens on the loopback addresses
  `127.0.0.1` and `[::1]` at the port of the Companion's settings (default 5000) and answers only the host names
  `localhost`, `127.0.0.1` and `[::1]`; its rules are in [`local-mode.md`](local-mode.md) and do not apply to the
  standalone server.
- Another address is set with the standard ASP.NET Core settings (`--urls`, `ASPNETCORE_URLS`,
  `ASPNETCORE_HTTP_PORTS`); the server has no setting of its own for it.

### Start page

- `GET /` answers `200` with an HTML page titled `Censio`, with the heading `Censio` and the line
  `Version <version>`, shown in the frame of [`web-ui.md`](web-ui.md), in the interactive server render mode. The
  version line stays a bare `<p>` of its own line, which the release check reads. The page loads the Blazor script under
  `_framework/blazor.web` (a fingerprinted name is possible), which the server serves.
- Top to bottom the page holds the heading, a welcome sentence, the section `Latest data`, three cards and the version
  line. Its own texts are in [`web-ui.md`](web-ui.md) (*Texts*).
- `Latest data` shows the newest profile, the one with the newest latest tick, and follows it without a reload: its
  shown name, the Companion banner, the as-of line and four figures of the latest tick, `Regions`, `Islands`,
  `Buildings` and `Goods in deficit`. Each is the total of the region overview: the number of its rows and the sums of
  its columns; `Buildings` and `Goods in deficit` show `–` when no region has figures. Names, the as-of line, the
  banner and the live updates, on a new trade-routes message too, are those of [`web-pages.md`](web-pages.md).
- Without data (no profile, a profile without a tick, or one none of whose ticks carried an island) the section shows
  the banner, the no-data text of the data pages and the link `How to set up the Companion`, also while a Companion is
  connected. A profile that is being read with nothing shown yet, or that vanished before its read, shows the banner
  and the loading text, never `Not found.`; the notice of the deletion then brings the next newest profile or the
  no-data state. A failed read shows the banner and the reload text, without figures or link, until the page is loaded
  again; a later tick or deletion does not change it, the banner still follows. The rest of the page stays.
- Each card (icon, name, description) is one link to `/regions`, `/goods` or `/trade-routes`, the addresses of the
  navigation entries on `/`.
- The link without data leads to the user guide on the repository's branch `main`,
  `https://github.com/LarsLaskowski/Censio/blob/main/docs/USER_GUIDE.md`, in English with `#companion`, in German with
  `#companion-1` (the guide's second heading `Companion`); [`web-ui.md`](web-ui.md) (*Resources*) says how it opens.
- The page reads the profile view the region overview reads, no history, trend or route list, and it logs nothing.
- The element of the profile's name is not a bare `<p>`: the release check reads the first bare version paragraph, and
  a profile can be named like one. Any further text from outside on `/` stands in an element with a class as well.
- `<version>` is the informational version the server was built with: `0.0.0` without a version, otherwise the
  build property `Version` exactly as passed (`-p:Version=<v>`), without a source-revision suffix.

### Health check

- `GET /health` answers `200`, content type `text/plain`, body exactly `Healthy`, in every environment. It checks
  no dependency and reveals nothing else (no version, no check results, no exception text).

### Plain HTTP and unknown paths

- The server speaks plain HTTP only. It adds no redirect to HTTPS and no `Strict-Transport-Security` header;
  TLS is the job of a reverse proxy in front of it (`SECURITY.md`).
- A request for an unknown path answers `404` with an empty body. In `Production` an unhandled error answers
  `500` with an empty body; the server has no exception page, status-code page or error handler of its own.
- `/`, `/health`, the data pages (`/regions`, `/goods`, `/trade-routes` and the routes under `/profiles/`), `/icons/{reference}` and the Blazor hub
  need no login: anyone who reaches the port reads every stored profile ([`web-pages.md`](web-pages.md),
  `SECURITY.md`). Antiforgery protection is on.
- `/ingest` is a WebSocket route for the Companion that needs no web login either: it authenticates a connection by the
  token of the first message, unless the setting `Censio:Ingest:RequireToken` is `false` ([`ingest-token.md`](ingest-token.md)).
  Its limits count the TCP peer's address: `ASPNETCORE_FORWARDEDHEADERS_ENABLED` `true` takes the scheme from
  `X-Forwarded-Proto` only, and `X-Forwarded-For` never replaces the client address (record 0082).
  It speaks plain HTTP and WebSocket like the rest.
- Host filtering is off by default (`AllowedHosts` is `*`), a deliberate choice (record 0006). The setting `AllowedHosts`
  (environment variable `ALLOWEDHOSTS`) is ASP.NET Core's own: a list of host names separated by `;` (the port of a
  request is ignored), `*.<domain>` for every host of a domain. Listing names turns host filtering on for every request, the health
  check and the ingest included: a request whose `Host` is not listed answers `400`, so the list must hold every name and
  address the server is reached by, `127.0.0.1` for the image's health check among them. The same list decides which
  host names may delete a profile's history ([`web-pages.md`](web-pages.md), *Deleting a profile's history*). Behind a
  reverse proxy the server sees the `Host` the proxy sends: the proxy must pass the client's host (nginx:
  `proxy_set_header Host $host;`, not its default `$proxy_host`) and answer only its own names, which `AllowedHosts`
  lists (record 0085).

### Data directory and key ring

- The setting `Censio:DataDirectory` (environment variable `CENSIO__DATADIRECTORY`) names the data directory. It must
  be an absolute path. Unset, the server sets no key repository of its own: ASP.NET Core's default applies
  (outside the image, the user's home directory) and the server creates nothing and logs nothing about it.
- With the setting, ASP.NET Core's data-protection key ring lies in `<data directory>/data-protection-keys`. The
  server creates the key directory and the first key at start, before it serves a request. A second start on the
  same directory reads the existing ring and creates no further key.
- When the server creates the key directory on Linux, its mode is `0700`; an existing directory keeps its mode.
  ASP.NET Core creates the key files owner-only itself. The keys lie unencrypted; ASP.NET Core logs its warning
  `No XML encryptor configured` when it creates the first key.
- With the token required (the default), a data directory set and `Censio:Ingest:TokenFile` unset, the server also
  keeps the ingest token in the file `<data directory>/ingest-token`, created at the first start and read at every
  later one; its rules, its mode and the start failures are in [`ingest-token.md`](ingest-token.md). The server creates it after
  the key ring, so a key ring failure stops the start first. With `Censio:Ingest:TokenFile` set, the token comes from
  that file instead, `ingest-token` is neither read nor created, and a data directory is not needed for the token.
- A value that is not an absolute path (including the empty string) stops the start: the server logs one `Critical`
  entry `The data directory (Censio:DataDirectory) must be an absolute path, not '<value>'; the server stops.`,
  creates no directory and exits with code 1 before it listens.
- A data directory where the key directory cannot be created or written stops the start: the server logs one
  `Critical` entry `The data-protection key ring cannot be stored in '<key directory>'; the server stops. Make the data directory writable for the user the server runs as.`
  with the exception and exits with code 1 before it listens. ASP.NET Core logs its own `Error` entry about the
  refused write before the `Critical` one. A failure of another kind is not handled by the server.

- Hosted by the Companion, the data directory is `%LOCALAPPDATA%\Censio\Server` and is not set by a setting
  ([`local-mode.md`](local-mode.md), *Hosted server and its data*); the key ring, the token file and the database lie in
  it as above.

### Database file and start order

- The data directory also holds the database file `<data directory>/censio.db`, unless `Censio:Database:File` names
  another absolute path (or, without a data directory, the database is kept in memory); its rules and start failures
  are in [`server-data.md`](server-data.md).
- The start checks run in this order, each failure stopping the start with exit code 1 before the server listens: the
  key ring, the ingest token, the database. The database is held until the server stops.

### Docker image

- The image `networlddev/censio` is built from `src/Censio.Server/Dockerfile`, for linux/amd64 only. The publish targets `linux-musl-x64` and is framework-dependent, so the image carries the one native SQLite library of that runtime and no application host. Build stage:
  `mcr.microsoft.com/dotnet/sdk:11.0.101-alpine3.24-amd64`; runtime stage:
  `mcr.microsoft.com/dotnet/aspnet:11.0.1-alpine3.24-amd64`; both are pinned by their amd64 manifest digest. It
  contains only the published server.
- The image sets `ASPNETCORE_HTTP_PORTS=8080` and exposes 8080: the server listens on all interfaces of the
  container, on plain HTTP. Which host addresses can reach it is decided by the `-p` mapping
  (`-p 127.0.0.1:8080:8080` for the host alone). The port is changed only through `ASPNETCORE_HTTP_PORTS`;
  `ASPNETCORE_URLS` is not supported for the image.
- The container runs as user `1654:1654` and never starts as root. `--user <uid>:<gid>` runs it as another
  non-root user; the application files are readable by every UID.
- `/config` exists in the image, owned by 1654, and is the data directory: the image sets
  `CENSIO__DATADIRECTORY=/config`, so the key ring lies in `/config/data-protection-keys` (*Data directory and key
  ring*) the database in `/config/censio.db` and the ingest token in `/config/ingest-token` unless `Censio:Ingest:TokenFile` names another file ([`ingest-token.md`](ingest-token.md)). The image declares no `VOLUME`. The setting can be pointed to another absolute path but not disabled
  (`docker run -e` cannot unset an image `ENV`, and an empty value stops the start). A directory the runtime user
  cannot write (a bind mount owned by another UID, a named volume combined with another `--user`) stops the
  container at start with exit code 1; it is made writable by starting with `--user <uid>:<gid>` of the
  directory's owner or by `chown -R 1654:1654 <dir>` on the host.
- The key ring, the ingest token file and the database survive a recreation of a container that keeps `/config`; on a volume the image `0.2.0` used, which holds only the key ring, a newer image creates the token file and the database at its first start.
- Health check: the image probes `http://127.0.0.1:<port>/health` with BusyBox `wget`, where `<port>` is the first
  entry of `ASPNETCORE_HTTP_PORTS` (`8080;8081` probes 8080). Interval 10 s, timeout 3 s, start period 30 s,
  3 retries; the container reads `healthy` within 60 s of the start.
- The build argument `VERSION` (default `0.0.0`) sets the product version shown on the start page. A value that
  is not a semantic version (`MAJOR.MINOR.PATCH`, optional pre-release and build parts) fails the build with
  `VERSION is not a semantic version: <value>`; no image is produced.
- The build fails, with a message naming `wwwroot/_framework/blazor.web*.js`, when the published output lacks the
  Blazor script.
- The runtime base runs with invariant globalization (no ICU) and has no time zone data: `TZ` has no effect and
  log times are UTC.
- Labels: `org.opencontainers.image.base.name` (the runtime tag), `…base.digest` (its manifest digest),
  `…description` and `…licenses` (`MIT`). The two base labels are literal copies of the runtime `FROM` line; the
  CI job `image` fails when they differ, so a base-image pull request from Dependabot needs the `base.digest`
  label (and `base.name`) set by hand to the new `FROM` line.
- The server logs to the console (`docker logs`).
- Published on Docker Hub as `networlddev/censio:<version>` for every release and as `latest`, which points to the
  promoted release of the highest version: a release whose tag is not the highest `vMAJOR.MINOR.PATCH` tag is
  refused and leaves `latest` where it was, and a re-run of only the publish jobs of such a run re-pushes its own
  `<version>`. GitHub's *Latest* mark is not protected: anyone with write access can set it by hand or by publishing
  an old tag's release as a full release. `<version>` and `latest` resolve to the same single linux/amd64 image manifest (no attestation index), the
  image that passed the release checks (the start page shows `Version <version>`, `/health` answers `Healthy`). A
  release creates no other tag, and an earlier release's tag stays unchanged unless its run is re-run.
- From `v1.0.0` on, the text of every release names the image digest and the pull-by-digest command
  (`docker pull networlddev/censio@<digest>`), written before the promotion; `<version>` and `latest` resolve to that
  digest once the release is promoted ([`decisions/0120`](../decisions/0120-release-text-gets-checksum-digest-and-upgrading-from-a-secret-free-job.md)).

## Limits and errors

- The server reads no request body and takes no input on `/health`; on `/` it reads the four preference cookies and the
  `Accept-Language` header and handles unknown values as [`web-ui.md`](web-ui.md) says, and for its as-of line it asks
  for the browser's UTC offset, bounded as on the data pages; what `/ingest` reads is in
  [`ingest.md`](ingest.md).
- The data pages read the segments of their address, and `/icons/{reference}` its reference, parsed whole and
  checked before any read as [`web-pages.md`](web-pages.md) says (a profile in its 36-character form, numbers of at most
  ten digits, a reference of 64 lowercase hex characters); a segment that does not match shows `Not found.` on a page
  route and answers `404` on the icon route, and neither is logged. The browser's UTC offset that a page asks for is
  bounded there (-840 to 840 minutes, else UTC).
- If the port is taken, the server ends with the ASP.NET Core startup error in the console; it has no handling of
  its own.
- A data directory that is not an absolute path, or a key directory the server cannot create or write, stops the
  start with exit code 1 and a `Critical` log line (*Data directory and key ring*); the database's start failures do the
  same ([`server-data.md`](server-data.md)).
- Request paths and hosts are not logged at the default levels (`Microsoft.AspNetCore` logs warnings only).

## Related decisions

- [`decisions/0005-product-version-from-one-build-property.md`](../decisions/0005-product-version-from-one-build-property.md) — the version comes from the build property `Version`.
- [`decisions/0006-server-plain-http-and-open-health.md`](../decisions/0006-server-plain-http-and-open-health.md) — plain HTTP, no web login, open `/health`, host filtering off.
- [`decisions/0085-deletion-only-from-pages-opened-by-a-trusted-host.md`](../decisions/0085-deletion-only-from-pages-opened-by-a-trusted-host.md) — the deletion of a profile's history needs a trusted host; `AllowedHosts` and the reverse proxy rule.
- [`decisions/0007-server-web-assets-independent-of-restore-inputs.md`](../decisions/0007-server-web-assets-independent-of-restore-inputs.md) — the project requests the Blazor scripts itself, so the image contains them.
- [`decisions/0009-server-image-runs-as-a-fixed-non-root-user.md`](../decisions/0009-server-image-runs-as-a-fixed-non-root-user.md) — user 1654, other UIDs through `--user`, no `VOLUME`.
- [`decisions/0010-server-image-base-pinned-by-amd64-manifest-digest.md`](../decisions/0010-server-image-base-pinned-by-amd64-manifest-digest.md) — full-version amd64 base tags pinned by digest, the `base.digest` label checked in CI.
- [`decisions/0011-data-protection-key-ring-in-the-data-directory.md`](../decisions/0011-data-protection-key-ring-in-the-data-directory.md) — the key ring lies in `<data directory>/data-protection-keys`; the server stops when it cannot write it.
- [`decisions/0012-release-pre-release-first-and-secret-free-builds.md`](../decisions/0012-release-pre-release-first-and-secret-free-builds.md) — releases run as pre-release first, artifacts are built without secrets and `latest` is set by digest at the promotion.
- [`decisions/0120-release-text-gets-checksum-digest-and-upgrading-from-a-secret-free-job.md`](../decisions/0120-release-text-gets-checksum-digest-and-upgrading-from-a-secret-free-job.md) — the release text names the image digest, written by a job without secrets.
- [`decisions/0026-server-image-linux-amd64-on-docker-hub-no-compose.md`](../decisions/0026-server-image-linux-amd64-on-docker-hub-no-compose.md) — linux/amd64 only, on Docker Hub, no compose file.
- [`decisions/0061-ingest-token-generated-into-a-file-of-the-data-directory.md`](../decisions/0061-ingest-token-generated-into-a-file-of-the-data-directory.md) — the ingest token lives in a file of the data directory or in a file named by `Censio:Ingest:TokenFile`.
- [`decisions/0098-companion-hosts-the-server-from-a-reference-with-bundled-web-assets.md`](../decisions/0098-companion-hosts-the-server-from-a-reference-with-bundled-web-assets.md), [`0100`](../decisions/0100-local-server-on-loopback-only-with-host-filtering.md) — the Companion hosts the server on the loopback addresses only.
- [`decisions/0065-database-schema-kept-by-migrations-applied-at-start.md`](../decisions/0065-database-schema-kept-by-migrations-applied-at-start.md), [`0066`](../decisions/0066-database-file-setting-and-in-memory-without-data-directory.md) — the database file in the data directory, set by `Censio:Database:File`, in memory without either.
- [`decisions/0132-start-page-shows-the-newest-profile-and-keeps-the-bare-version-line.md`](../decisions/0132-start-page-shows-the-newest-profile-and-keeps-the-bare-version-line.md) — the start page shows the newest profile's state and keeps the version as a bare paragraph.

## Not here

- The server inside the Companion (settings, menu, failures): [`local-mode.md`](local-mode.md).
- The Companion's WebSocket ingest: [`ingest.md`](ingest.md); its token and the `Censio:Ingest:RequireToken` switch: [`ingest-token.md`](ingest-token.md).
- The data pages and the icon route: [`web-pages.md`](web-pages.md).
- The database: its file, schema, start failures and storing rules: [`server-data.md`](server-data.md).
- The web UI's frame, themes and languages: [`web-ui.md`](web-ui.md).
