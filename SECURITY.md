# Security Policy

## Supported Versions

Only the latest release receives security fixes.

| Version | Supported |
| ------- | --------- |
| latest  | Yes       |
| older   | No        |

## Reporting a Vulnerability

Please **do not** open a public GitHub issue for security vulnerabilities.

Report vulnerabilities privately:

Use GitHub's private vulnerability reporting: the **Security** tab of this repository, *Report a vulnerability*.

Include in your report:

- A clear description of the vulnerability
- Steps to reproduce
- Potential impact
- Any suggested fix (optional)

You will receive an acknowledgement within **5 business days**. We aim to release a fix or mitigation
within **30 days** for confirmed vulnerabilities. We will keep you informed of progress throughout the
process.

## Deployment Security Considerations

The server is meant to run in a trusted network (home network or behind a reverse proxy with TLS). Before
exposing it: keep the ingest token private (the server generates it at its first start into the file `ingest-token` of its data directory, mode `0600` on Linux, or reads a token of at least 32 characters from the file that `Censio:Ingest:TokenFile` names, whose permissions are yours to set (readable for the server's user only); it never logs the token or that path; rotate it by deleting the generated file or changing the configured one and restarting; never put it in a file in the repository or in an issue), give
the process write access only to its cache and recording directories and its data directory (whose `data-protection-keys` holds the unencrypted data-protection key ring and which holds the token file and the database file `censio.db`: it holds the profile, island, trade route and folder names, so keep the file, the `-wal` and `-shm` files beside it and every copy of it readable for the server's user only, `chmod 600` on a restored backup, and on a local disk), and restrict the WebSocket port to the
hosts that run a Companion. A Companion replaying a recording with `--server` sends it, with the token from the file named by `--token-file`, to the server it is told: keep that token file private (outside a source checkout, readable for you only) and delete it when the testing ends, use `wss://` where the path is not trusted (over `ws://` the token and the data cross the network unencrypted), and replay a raw recording, which holds the figure name, island names and economy, only into your own server (`docs/areas/replay-sending.md`). Forward mode (live sending) puts the ingest token as `serverToken` into the Companion's `%LOCALAPPDATA%\Censio\settings.json`, in plain text in your private folder: do not share that file, attach it to an issue or post its content, and delete the token from it when you stop using forward mode. The settings window writes the same file; %LOCALAPPDATA%\Censio\profiles.json beside it holds your profile names and a hash of the name of each figure you played them with, so do not share that file either. Over `ws://` the Companion sends the ingest token unencrypted at every start and every retry, unattended, to whatever host answers `serverAddress`; a name without a domain (such as `nas`) may be answered by any device of the network the PC is on, so use `wss://`, or an address on a network you trust, when the PC leaves your home network. Forward mode also sends island names, the economy, trade routes and the names of your profiles to that server, never the figure name or the catalog (`docs/areas/live-sending.md`, `docs/areas/companion-profiles.md`). Messages that wait for the server are kept with the same content, never the token, in `%LOCALAPPDATA%\Censio\Buffer`, up to the limits `bufferHours` and `bufferMegabytes`; removing the Companion keeps that folder, and its messages go to the server the next start names, also after `serverAddress` changed. The ingest endpoint `/ingest` requires the token by default and refuses browser upgrades; a Companion with the token can also delete the history of any profile by its identity, as the settings window does when a profile is deleted with its history, and merge the history of any profile into any identity, as the settings window does when a profile is merged (`docs/areas/history-deletion.md`). The setting `Censio:Ingest:RequireToken` set to `false` switches the token off: anyone who reaches the server can then send data, which the server stores, fill its database file, delete the history of any profile and merge it into another, so switch it off only on a network where every host is trusted. The endpoint limits each client address to 4 connections that have not completed their hello and blocks an address for 60 seconds after 10 failed hellos within 60 seconds, without trusting `X-Forwarded-For`; a send that does not finish within 30 seconds ends the connection. What remains: many hosts or IPv6 addresses can still refuse the real Companion and grow the log (Docker's default log driver does not rotate: use `--log-opt max-size`), behind a reverse proxy all clients are one address, on Docker Engine with `-p` a client on the Docker host itself arrives as the bridge gateway (IPv6 and Docker Desktop for Windows are not measured), and a Companion with the token that keeps sending pings or `status` messages without reading keeps the one place until the token is rotated; restricting who reaches the port is the remedy (`docs/areas/ingest.md`). The server speaks plain HTTP only: terminate TLS at a reverse proxy in front of it; the token and the data cross the network unencrypted without one. Its pages, among them the data pages that show every profile's regions, islands, figures and names, the icons under `/icons/`, and `/health` need no login: anyone who reaches the port reads all stored data, so restrict who reaches it. Without address configuration it listens on loopback only, outside the Docker image. The image listens on all interfaces of the container on port 8080, and the `-p` mapping decides who can reach it (`-p 127.0.0.1:8080:8080` for the host alone). On Linux a published port bypasses host firewalls such as ufw and firewalld, so restrict it with the mapping, not with the firewall. Anyone who reaches the server by its address can also delete the history of any profile (the button `Delete history` on a profile's region overview, which removes the profile with its regions, islands, goods and history), so restrict who reaches the port for that as well. A page of another site (DNS rebinding) cannot start a deletion: the page offers it only when it was opened by an IP address, as `localhost` or by a host name that the setting `AllowedHosts` lists. Behind a reverse proxy this holds only when the proxy passes the client's host (nginx: `proxy_set_header Host $host;`, not its default `$proxy_host`) and answers only its own names, which `AllowedHosts` lists; a proxy that replaces the host by an address or a listed name makes every page it serves trusted. Listing names in `AllowedHosts` also turns host filtering on for every request, so list every name and address the server is reached by, `127.0.0.1` for the image's health check included (`docs/areas/web-pages.md`, `docs/areas/server.md`, record 0085).

**Local mode.** With `"mode": "local"` in `%LOCALAPPDATA%\Censio\settings.json` the Companion hosts the server in its own process (`docs/areas/local-mode.md`). The hosted server listens on the loopback addresses `127.0.0.1` and `[::1]` only, on plain HTTP, so no other device of the network reaches it, and it answers a request only when its `Host` is `localhost`, `127.0.0.1` or `[::1]` (any other, and none, with `400`), which keeps a page of another site in your browser from reading it. It reads no environment variable and no configuration file. The ingest token is still required and lies in `%LOCALAPPDATA%\Censio\Server\ingest-token`, in your private folder. Accepted risk: every program and every other signed-in Windows user of the same PC can reach the port, read every profile and delete history, because the pages need no login; without the token none of them can send data. Local mode needs no firewall rule; run it only on a PC whose other users and programs you trust. A replay without `--server` in local mode connects to `ws://127.0.0.1:<port>/ingest` only, with that token held in memory, and so does the Companion's live sending in local mode.

## Scope

The following are considered in scope for vulnerability reports:

- Parsing of the Anno 117 statistics pipe and of game files (Companion), of the Companion's catalog cache `%LOCALAPPDATA%\Censio\Cache\catalog.bin` (read back and checked as a whole, each icon written again by the Companion's own PNG writer), of the Companion's settings file `%LOCALAPPDATA%\Censio\settings.json`, including `serverAddress`, `serverToken`, `bufferHours` and `bufferMegabytes`, and of Ubisoft Connect's install records in the registry (the install records read only, the settings file also written by the settings window; a UNC game folder the player names in the settings file is probed over the network)
- The Companion's settings window: writing %LOCALAPPDATA%\Censio\settings.json (with serverToken) and %LOCALAPPDATA%\Censio\profiles.json (the profile names and a hash of each figure name linked to them) through a .tmp file in the same folder, reading profiles.json back, and the restart that starts the Companion's own exe with --restarted
- The Companion's local connection to the statistics pipe `\\.\pipe\anno117` (read-only, impersonation level identification)
- The Companion's local mode: the server it hosts in its own process (the loopback listener on `127.0.0.1` and `[::1]`, its host filtering, the settings `mode` and `localPort` and the data folder `%LOCALAPPDATA%\Censio\Server`) and the bundling of its web assets into the release ZIP
- The WebSocket ingest `/ingest` and its token, the token file `ingest-token` in the data directory and the file named by `Censio:Ingest:TokenFile` (server)
- The Companion's outbound connection of a replay (`--server`, the WebSocket to the server named there, its TLS checks, no proxy, no redirect) and the token file named by `--token-file` (Companion), and in local mode its connection to `127.0.0.1` with the token held in memory
- The Companion's live sending (forward mode): the WebSocket to the `serverAddress` of the settings file with the `serverToken` of the same file, its TLS checks, no proxy, no redirect, its reconnects, the buffer of waiting messages in `%LOCALAPPDATA%\Censio\Buffer` (its files written, read back, checked and deleted, and the settings `bufferHours` and `bufferMegabytes`), and in local mode the live connection to `127.0.0.1`
- The server's HTTP endpoints (the start page, the data pages under `/regions`, `/goods`, `/trade-routes` and `/profiles/`, `/icons/{reference}`, `/health`, the Blazor hub, the static assets), the deletion of a profile's history from a data page and its host rule (`AllowedHosts`), and through `/ingest` with the token, and the merge of a profile's history into another through `/ingest` with the token
- The server's Docker image: its non-root user `1654`, its base images pinned by digest and the data directory `/config`
- The server's reading of what reaches it from outside: the contract messages and catalog documents received through `/ingest`, the page addresses, the PNG headers of the icons it serves, the UTC offset a page's browser reports, and the preference cookies and `Accept-Language` of a page request
- The Companion's reading of a recording given with `--replay`, and the files named by `--replay` and `--token-file` read over SMB when they are UNC paths
- File paths for the cache, for recordings, for the live buffer and for the Companion's log folder (including the pruning of old log files and opening these folders in Explorer)
- The Windows autostart: the per-user Run value `Censio Companion` under `HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run`, which the Companion writes and deletes
- The data-protection key ring in the data directory
- The server's SQLite database file in the data directory or named by `Censio:Database:File`, its owner-only modes, the statements that read and write it, secure delete and the removal of a deleted profile's rows
- Logging and showing external data: the Companion's log and diagnostics window and the server's log and pages, and keeping the ingest token out of all of them
- Release publishing: the release workflows (`release.yml`, `notify-website.yml`), their secrets in the GitHub environment `release`, and moving the Docker Hub tag `latest`
- Dependency vulnerabilities in packages consumed by the project

The following are **out of scope**:

- Attacks that require local system access or physical access to the host
- Issues arising from misconfiguration of the deployment environment
