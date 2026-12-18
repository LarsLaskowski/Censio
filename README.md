# Censio

Censio reads the statistics of a running Anno 117 game on Windows and shows them live and over time in a web application: a Windows Companion extracts the data, a Blazor Server application stores and displays it.

![The page of the example good Example Planks: two charts of its production, consumption and delta, one for the island Example Island and one for all islands of its region, with the pickers for the period and the time axis, in the English light theme.](docs/images/web-good-charts.png)

*Example data, current development version.*

Deutsche Version: [Censio (Deutsch)](#censio-deutsch)

## Status

The release `v1.1.0` completes the milestone *v1.1.0 - Analysis features* (after `v1.0.0`, M7; `v0.5.0`, M6; `v0.4.0`, M5; `v0.3.0`, M4; `v0.2.0`, M3; `v0.1.0`, M1); it is on the [release page](https://github.com/LarsLaskowski/Censio/releases/tag/v1.1.0) with the Companion ZIP, and the server image is `networlddev/censio:1.1.0`. The state of `main` carries the version `0.0.0`.

What `v1.1.0` can do, each with its place in the [user guide](docs/USER_GUIDE.md):

- **Companion:** a Windows tray icon whose tooltip and menu show the connection to the game's statistics pipe, which needs the launch argument `/pipe` ([connecting to the game](docs/USER_GUIDE.md#connecting-to-the-game)).
- **Names and icons:** regions and goods with their English and German names and icons, read from your own game installation, cached in `%LOCALAPPDATA%\Censio\Cache` and sent only to a server of your own by live sending ([game catalog](docs/USER_GUIDE.md#game-catalog)).
- **Recording and replay:** the Companion records what the game sends to a local file and plays it back, also into a server ([recording and replay](docs/USER_GUIDE.md#recording-and-replay), [sending a recording to a server](docs/USER_GUIDE.md#sending-a-recording-to-a-server)); contributors anonymise a recording with a console tool of the repository ([anonymising a recording](docs/USER_GUIDE.md#anonymising-a-recording-contributors)).
- **Server:** a Docker image that takes the Companion's data on `ws://<host>:8080/ingest` with an ingest token, stores profiles, ticks, catalog and icons in a SQLite database and answers `GET /health` with `Healthy` ([ingest endpoint and token](docs/USER_GUIDE.md#ingest-endpoint-and-token)).
- **History:** a tick is kept for 7 days, then folded into hourly sums that are kept without limit, and a profile's history can be deleted ([history and deleting a profile](docs/USER_GUIDE.md#history-and-deleting-a-profile)).
- **Web pages:** regions, islands, goods with production, consumption and delta, the goods balance of a region (the link `Goods balance` on its island list: a good the region as a whole lacks is `Deficit`, one whose island deficits the other islands' surplus covers is `Coverable`, one without an island in deficit is `Surplus`, each with its islands in deficit and in surplus; it counts each good once per region, so its rows can differ from the `Goods in deficit` counts), the efficiency of a region (the link `Efficiency` on its island list: for each good on each island the generation against the perfect generation, lowest ratio first, and the productivity of each island and of the region), the economics of a region (the link `Economics` on its island list: for each good on each island the maintenance, income and profit, the largest loss first, and their sums per island and region), the workforce of a region (the link `Workforce` on its island list: for each island the workforce amounts the game reports per production entry, one column per workforce type, and the goods an amount comes from), a search for a good across all islands, trade routes, and trend charts with a period and a time axis of your choice, in a light and a dark theme, in English and German, without a login, following new data without a reload ([web interface](docs/USER_GUIDE.md#web-interface)).
- **Local mode:** the Companion hosts the server itself, so the pages and the history need no Docker; Windows 11 x64 only, with an accepted risk ([local mode](docs/USER_GUIDE.md#local-mode)).
- **Forward mode:** the Companion sends live data to a server that runs elsewhere and reconnects by itself, keeping a bounded buffer meanwhile ([forward mode](docs/USER_GUIDE.md#forward-mode)).
- **Settings window:** `Settings…` sets the mode, address, token, buffer limits and game folder, creates, renames, merges and deletes profiles, and switches the Companion's texts between English and German ([settings window](docs/USER_GUIDE.md#settings-window), [profiles](docs/USER_GUIDE.md#profiles), [language](docs/USER_GUIDE.md#language)).
- **Start with Windows** (off by default) and a log in `%LOCALAPPDATA%\Censio\Logs` ([start with Windows](docs/USER_GUIDE.md#start-with-windows), [data and logs](docs/USER_GUIDE.md#data-and-logs)).

What `v1.1.0` cannot do:

- The Companion's diagnostics window shows the names and icons of regions and goods and none for buildings and workforce. The server gets names and icons only from live sending (forward and local mode), never from a replay.
- The charts show at most the newest 2,880 points and only a good's production, consumption and delta and an island's buildings, produced goods and goods in deficit: there is no period of your own choosing (dates, zoom), the game-time axis has no time labels, and the trend column of the goods table and the island list shows a fixed last 4 hours (the newest 240 points at most, so a replay faster than about one tick per 75 seconds shows less) and no other window.

## Getting Censio

- Releases: once a release exists, it is listed on `https://github.com/LarsLaskowski/Censio/releases` with the Companion ZIP `Censio-<version>-win-x64.zip` under *Assets*; the Docker image of the same version is published on Docker Hub as `networlddev/censio:<version>`. The text of a release that has the section *Downloads and upgrading* names the SHA-256 of the ZIP and the digest of the image; the text of `v0.5.0` and of earlier releases has none, so there is nothing to compare with for them. Compare in Windows PowerShell (prints `True` when equal; `-eq` ignores case) and in Docker (shows the digest to compare with `networlddev/censio@sha256:…`). Not yet tried: both commands against a published release:

```text
(Get-FileHash .\Censio-<version>-win-x64.zip -Algorithm SHA256).Hash -eq '<SHA-256 from the release text>'
```

```text
docker image inspect --format '{{index .RepoDigests 0}}' networlddev/censio:<version>
```

- Edge builds: none are offered.
- The current state of `main`, or any state without a release, is built from source (*Build from source*). Get the source with `git clone`, then change into the folder:

```text
git clone https://github.com/LarsLaskowski/Censio.git
```

```text
cd Censio
```

Alternatively use *Code*, *Download ZIP* on the GitHub page of the repository and extract it. Run the commands of the source builds in that folder, one at a time.

Supported: Windows 10 22H2 or Windows 11 (x64) for the Companion (local mode: Windows 11 only), Docker 23 or later with linux/amd64 for the server. Not supported: arm64 hosts, Windows containers and other Windows versions.

The Companion is not signed, so Windows SmartScreen may show "Windows protected your PC" the first time. Choose "More info", then "Run anyway" (on a German Windows: "Weitere Informationen", then "Trotzdem ausführen"). Tip reported by the Product Manager from a German Windows and tried by the Product Manager on an English Windows: open the properties of the ZIP or of the extracted `Censio.Companion.exe`, tick *Unblock* (*Zulassen* on a German Windows) and apply; SmartScreen then does not ask.

## Choose a setup

| Setup | You need | Where the data lives |
| ----- | -------- | -------------------- |
| [Setup 1](#setup-1-windows-local-mode): the Companion hosts the server | Windows 11 x64 with the game; no Docker | `%LOCALAPPDATA%\Censio\Server` on that PC |
| [Setup 2](#setup-2-docker-server-and-companion-in-forward-mode): a Docker server, the Companion sends to it | Docker 23 or later on a PC, NAS or home server, and the Companion on the PC with the game (Windows 10 22H2 or Windows 11 x64) | the Docker volume `censio-config`, mounted as `/config` |

## Setup 1: Windows, local mode

The Companion hosts the server in its own process, so the pages and the history need no Docker, no installed .NET, no installer, no administrator rights and no firewall permission.

1. Download `Censio-1.1.0-win-x64.zip` from the [release page](https://github.com/LarsLaskowski/Censio/releases/tag/v1.1.0), under *Assets*.
2. Extract it to a folder in your own profile that stays where it is, for example `%LOCALAPPDATA%\Programs\Censio`, not from inside the ZIP. It holds one file, `Censio.Companion.exe`. Tried by the Product Manager on a machine without .NET: the ZIP of `v0.5.0` works.
3. Start `Censio.Companion.exe` (for SmartScreen see *Getting Censio*). No window opens; a tray icon appears, which Windows may hide behind the arrow `^` next to the clock. Its tooltip reads `Censio Companion: Waiting for game`.
4. Right-click the icon. The menu lists `Status:`, `Last tick:`, `Game: …`, `Catalog: …`, in local and forward mode `Server: …` and `Buffer: <n> waiting`, then `Open Censio` (local mode only), `Settings…`, `Open diagnostics`, `Start recording`, `Open recordings folder`, `Open log folder`, `Version <version>` and `Exit`. `Game:` should read `Game: build <build> (Ubisoft Connect)`; for `Game: not found` see *Troubleshooting*. The texts are English, or German when you choose it; the German forms are in the [user guide](docs/USER_GUIDE.md#sprache).
5. Choose `Settings…`, `Local` under `Mode` (the port is 5000; another one goes under `Local port`) and `Save`. The Companion restarts by itself; the menu then shows `Server: running at http://localhost:5000/ (profile Live)` and `Open Censio` becomes enabled.
6. Add `/pipe` to the launch arguments of the game (*Adding `/pipe`*).
7. Start the game and load a save. The tooltip changes to `Receiving`.
8. Choose `Open Censio`. The browser opens the pages: they show `No data yet.` until the game sends, then the regions and goods with their names and icons, which the Companion uploads first.

**Accepted risk.** The server listens on `127.0.0.1` and `[::1]` only and answers only the host names `localhost`, `127.0.0.1` and `[::1]`, so no other device of your network and no page of another site reaches it. But the pages need no login: every program and every other signed-in Windows user on the same PC can reach the port, read every profile and delete history. Without the ingest token in your private folder none of them can send data. Use local mode only on a PC whose users and programs you trust. `Exit` stops the server; its data stays in `%LOCALAPPDATA%\Censio\Server`. Windows 10 22H2 runs the Companion but is not supported for local mode. Details: [local mode](docs/USER_GUIDE.md#local-mode).

## Setup 2: Docker server and Companion in forward mode

The server runs in Docker on a PC, a NAS or a home server, and the Companion on the PC with the game sends its live data to it. Run the commands one at a time: a command that fails makes the next one fail too. Replace `1.1.0` by the version you want.

1. Pull the image. Tried by the Product Manager: pulling and running the published image `0.5.0`.

```text
docker pull networlddev/censio:1.1.0
```

2. Start it with a volume for its data:

```text
docker run -d --name censio -p 8080:8080 -v censio-config:/config networlddev/censio:1.1.0
```

   The server speaks plain HTTP without a login, and `-p 8080:8080` publishes it on every interface of the host. If the Companion runs on the same PC, publish it on the loopback address instead with `-p 127.0.0.1:8080:8080` (on Linux a published port bypasses host firewalls such as ufw and firewalld). Without `-v` the data is lost with the container.
3. Check that it answers `Healthy` (tried by the Product Manager in Windows PowerShell 5.1, where `curl` is an alias of `Invoke-WebRequest`: it shows `StatusCode` `200` and `Content` `Healthy`):

```text
curl http://localhost:8080/health
```

   `http://localhost:8080/` shows the start page with `Version 1.1.0`; `docker logs censio` shows the log.
4. Read the ingest token the server generated (tried by the Product Manager: this command in a container). Keep it private:

```text
docker exec censio cat /config/ingest-token
```

5. On the PC with the game do steps 1 to 4 of setup 1: download, extract, start, look at the menu.
6. Choose `Settings…`, `Forward` under `Mode`, the server's ingest address under `Server address` (`ws://<host>:8080/ingest`, `ws://localhost:8080/ingest` on the same PC), the token under `Server token` and `Save`. The Companion restarts by itself; the menu shows `Server: connecting (profile Live)`, then `Server: connected (profile Live)`.
7. Add `/pipe` (*Adding `/pipe`*), start the game and load a save: the tooltip reads `Receiving`.
8. Open `http://<host>:8080/` in a browser: the pages show the live game with names and icons, which the Companion uploads after it connects.

**Warnings.** Over `ws://` the token and the data cross the network unencrypted, at every start and every retry, to whatever host answers the address; a name without a domain (such as `nas`) may be answered by any device of the network, so use `wss://` behind a reverse proxy with TLS, or a network you trust, when the PC leaves your home network. The server has no login: anyone who reaches the port reads every profile and deletes its history, so restrict who reaches it with the `-p` mapping or a reverse proxy. `settings.json` holds the token in plain text: do not share it. Details: [forward mode](docs/USER_GUIDE.md#forward-mode), [network and TLS](docs/USER_GUIDE.md#network-and-tls).

**Updating.** Pull the new tag, run `docker stop censio` and `docker rm censio`, then the same `docker run` command with the new tag on the same volume, and extract the new ZIP into the Companion's folder ([recreate and update](docs/USER_GUIDE.md#recreate-and-update)).

## Adding `/pipe`

The game creates its statistics pipe only with the launch argument `/pipe`, and the argument takes effect at the next game start: quit a running game first.

- *Ubisoft Connect (every copy, also one bought on Steam):* *Library*, the three dots on Anno 117, *Manage*, *Properties*, type `/pipe` into the field *Add launch arguments*, then *Close*.
- *Steam (alternative for a Steam copy):* in the *Library* right-click Anno 117, choose *Properties...*, then under *General* type `/pipe` into the field *Launch Options*. Tried by the Product Manager: `/pipe` set in Steam's *Launch Options* reaches the game through Ubisoft Connect. If the tooltip stays at `Waiting for game` all the same, add it in Ubisoft Connect.

## Troubleshooting

The menu texts are shown in English; with the German interface they read as the [user guide](docs/USER_GUIDE.md#sprache) lists.

| Symptom | Cause | What to do |
| ------- | ----- | ---------- |
| The tooltip stays at `Waiting for game` | The game is not running, or it was started without `/pipe` (the argument counts from the next start) | Add `/pipe` (*Adding `/pipe`*) and restart the game |
| `Game: not found` | The game is not where Ubisoft Connect records it, for example a Steam copy | Name the folder under `Game folder` in `Settings…` |
| `Server: port <port> in use` | Another program, a `Censio.Server` or another Windows user's Companion holds the port | Close it, or set another `Local port` in `Settings…` |
| `Server: failed` | The data folder or the database cannot be used, or the server stopped | Choose `Open log folder` and read the log of the day; try another `Local port` |
| `Server: settings invalid` | A value of the settings is wrong; no server starts | Correct it in `Settings…` |
| `Server: token refused` | The token differs from the server's | Enter the server's token in `Settings…` (`docker exec censio cat /config/ingest-token`) |
| `Server: does not support contract version 3` | The server is of another release than the Companion | Run a server and a Companion of the same release |
| `Server: unreachable, retrying` | Nothing answers at the address: wrong host, port or path, the server is down, or the network is not up | Check the address (`ws://<host>:8080/ingest`) and `curl http://<host>:8080/health`; the Companion keeps trying |
| The pages show `No data yet.` | No Companion has sent data to this server yet | Check that the menu shows `Server: running …` or `Server: connected` and the tooltip `Receiving`, then reload |
| `Region <number>` and `Good <number>` without icons | The server holds no catalog: it comes only from a live connection of a Companion with the game installed, never from a replay | Start the game with the Companion connected; if `Catalog: no game` or `Catalog: failed` shows, see `Game: not found` above |
| Docker reports "port is already allocated" | Port 8080 is taken on the host | Map another host port, for example `-p 9000:8080`, and use it in the address |
| Docker reports that the container name is in use | An earlier run left the container `censio` | Run `docker rm -f censio` and start again |
| `Delete history` is disabled or refused | The page was not opened by IP address, as `localhost` or by a host name listed in `AllowedHosts` | Open the page by one of these |

More causes and the full lists of texts are in the [user guide](docs/USER_GUIDE.md#troubleshooting).

## Buffer and history retention

- **The Companion's buffer.** While the server cannot be reached, the live messages wait in files in `%LOCALAPPDATA%\Censio\Buffer`, survive `Exit` and a restart, and are sent oldest first once the server answers. The buffer holds at most 24 hours and 100 MB by default (`bufferHours` 1 to 168, `bufferMegabytes` 1 to 10240); beyond that the oldest messages are dropped and counted (`Buffer: <n> waiting, <d> dropped`), and the pages show a gap, never zeros.
- **The server's retention.** A tick is kept as received for 7 days; older ticks are folded into hourly sums and counts, which are kept without limit, except the hour of a profile's latest tick. The database file never shrinks: the space that folding frees is reused.

## Configuration

| Setting | Environment variable | Default | Meaning |
| ------- | -------------------- | ------- | ------- |
| `Censio:DataDirectory` | `CENSIO__DATADIRECTORY` | unset outside the Docker image, `/config` in the image | Absolute path of the server's data directory; it holds the data-protection keys in `data-protection-keys` and, only while `Censio:Ingest:TokenFile` is unset, the ingest token in the file `ingest-token`, and the database `censio.db`. |
| `Censio:Database:File` | `CENSIO__DATABASE__FILE` | unset: `censio.db` in the data directory (`/config/censio.db` in the image) | Absolute path of the server's SQLite database file; its folder is created when missing, and no data directory is needed for it. Without this setting and without a data directory the database is kept in memory and lost when the server stops (the server logs a warning). A path that is not absolute (the empty string included), a file that cannot be written, a file that is not a Censio database, a database written by a newer version and a failed update to the current schema stop the start. Keep the file on a local disk, not on a network share. |
| `ASPNETCORE_HTTP_PORTS` | `ASPNETCORE_HTTP_PORTS` | `8080` in the Docker image; outside it the server listens on `http://localhost:5000` | Port the server listens on inside the Docker image. |
| `AllowedHosts` | `ALLOWEDHOSTS` | `*` (host filtering off) | The host names the server answers, separated by `;` (`*.<domain>` for a domain). With names listed, a request for any other host answers `400`, so list every name and address the server is reached by, `127.0.0.1` for the image's health check included. The list also decides which pages may delete a profile's history: IP addresses and `localhost` always may, a name only when listed. Behind a reverse proxy the proxy must pass the client's host (nginx: `proxy_set_header Host $host;`) and answer only its own names ([user guide](docs/USER_GUIDE.md#history-and-deleting-a-profile)). |
| `Censio:Ingest:RequireToken` | `CENSIO__INGEST__REQUIRETOKEN` | `true` | Whether the endpoint `/ingest` requires the ingest token (`true`, the default) or accepts any Companion (`false`, any case). With `false` the server logs a warning and anyone who reaches it can send data: use it only on a network where every host is trusted. Any other value, the empty string included, stops the start. |
| `Censio:Ingest:TokenFile` | `CENSIO__INGEST__TOKENFILE` | unset | Absolute path of a file that holds the ingest token (32 to 1,024 visible ASCII characters), read at start instead of `ingest-token`. The server never creates, changes or logs the file or its path. A path that is not absolute (the empty string included), a file that cannot be read or holds no valid token, and the combination with `Censio:Ingest:RequireToken` `false` stop the start. |

The Companion has optional settings, in the file `%LOCALAPPDATA%\Censio\settings.json`. The settings window writes it (*Setup 1*, [settings window](docs/USER_GUIDE.md#settings-window)), keeping the keys it does not know and dropping comments; you can also create or edit it by hand, with the Companion closed. It is read once at start, so a change made by hand counts after a restart:

```json
{
  "gameFolder": "C:\\Games\\Anno 117"
}
```

| Setting | Meaning |
| ------- | ------- |
| `gameFolder` | The folder of your Anno 117 installation: the one that holds `maindata\config.rda` and `bin\win64\anno117.exe`. Write a full path and double every backslash (`C:\\Games\\Anno 117`), or use forward slashes. Variables such as `%USERPROFILE%` are not expanded. Without the setting the Companion looks in Ubisoft Connect's records and its default games folder. |
| `mode` | `"local"` makes the Companion host the server in its own process (*Setup 1*), `"forward"` makes it send live data to the server of `serverAddress` (*Setup 2*); without the key, or with a blank text, both are off. Any other value is invalid and shows `Server: settings invalid`. |
| `localPort` | With `mode` `local`: the port of the hosted server, an integer from 1 to 65535 without quotes; default `5000`. Not read without `mode` `local`. The data lies in `%LOCALAPPDATA%\Censio\Server`. |
| `serverAddress` | With `mode` `forward`: the server's ingest address, an absolute `ws://` or `wss://` address with a host and its path (`ws://nas:8080/ingest`), without user name, password, fragment or white space; required. Not read without `mode` `forward`. |
| `serverToken` | With `mode` `forward`: the server's ingest token, 32 to 1,024 visible ASCII characters (surrounding space and line breaks are trimmed; write `"` and `\` in JSON as `\"` and `\\`); leave it out when the server has the token switched off. The file then holds a credential: do not share it. |
| `bufferHours` | With `mode` `forward` or `local`: how long unsent live messages are kept, a whole number of hours from 1 to 168 without quotes; default `24`. Older messages are dropped. |
| `bufferMegabytes` | With `mode` `forward` or `local`: how much unsent live messages may take, a whole number of megabytes (1,048,576 bytes) from 1 to 10240 without quotes; default `100`. The oldest messages are dropped first. |
| `language` | The language of the Companion's menu, tooltip, window and notifications: `"en"` or `"de"`, any case; without the key, or with another value (which logs a warning), the Windows display language decides: German when it is German, otherwise English. The settings window writes it when you choose a language. |

The keys are read ignoring case, comments and trailing commas are accepted. The Companion's switches (`--record`, `--replay <file>`, `--speed`, `--server`, `--token-file`) are in the [user guide](docs/USER_GUIDE.md#recording-and-replay). The menu line `Game: …` shows the result of the game search, and a wrong folder or a file that cannot be read shows its reason there and in the log ([game installation](docs/USER_GUIDE.md#game-installation)):

- `Game: searching`: wait, it ends by itself.
- `Game: build <build> (Ubisoft Connect)` or `Game: build <build> (settings file)`: found, nothing to do.
- `Game: build unknown (<source>)`: found, but the program file has no readable version; the game is still used.
- `Game: not found`: name the folder in `gameFolder`.
- `Game: folder in settings not found`: correct the path.
- `Game: folder in settings is not a full path`: write the full path starting with the drive letter.
- `Game: folder in settings is not an Anno 117 installation`: name the folder that holds `maindata` and `bin`.
- `Game: settings file invalid`: correct the file; the log names the reason.

A wrong `mode`, `localPort`, `serverAddress`, `serverToken`, `bufferHours` or `bufferMegabytes` shows `Server: settings invalid` and does not affect the game folder.

## Build from source

Both builds need the source (*Getting Censio*) and run in the root folder of the checkout, one command at a time.

**The server** needs Docker 23 or later with BuildKit and access to `mcr.microsoft.com`. The build stamps the version `0.0.0`; pass another one as a semantic version with `--build-arg VERSION=<MAJOR.MINOR.PATCH>`, anything else fails with `VERSION is not a semantic version`:

```text
docker build -f src/Censio.Server/Dockerfile -t censio .
```

`--pull never` makes Docker refuse to start when the build failed, instead of pulling a foreign image named `censio`:

```text
docker run -d --name censio --pull never -p 8080:8080 -v censio-config:/config censio
```

`http://localhost:8080/health` then answers `Healthy`, and the start page shows `Version 0.0.0`.

**The Companion** needs the .NET 11 SDK (version 11.0.100 or a later patch or feature band) and access to `nuget.org`, on any operating system the SDK supports; only running it needs Windows 10 22H2 or Windows 11, x64. The command uses the flags of the release build, except the version, and writes `Censio.Companion.exe` to the folder `publish`; the tray menu then shows `Version 0.0.0`:

```text
dotnet publish src/Censio.Companion/Censio.Companion.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=embedded -p:PublishDocumentationFile=false -p:PublishReferencesDocumentationFiles=false -o publish
```

More, with what was tried: [build from source](docs/USER_GUIDE.md#build-from-source).

## User guide

The [user guide](docs/USER_GUIDE.md) covers installation, the first start, [recording and replay](docs/USER_GUIDE.md#recording-and-replay), [profiles](docs/USER_GUIDE.md#profiles), [starting with Windows](docs/USER_GUIDE.md#start-with-windows), [anonymising a recording](docs/USER_GUIDE.md#anonymising-a-recording-contributors), [data and logs](docs/USER_GUIDE.md#data-and-logs), [troubleshooting](docs/USER_GUIDE.md#troubleshooting) and how to report a problem. Report a security vulnerability privately as [SECURITY.md](SECURITY.md) describes, never in a public issue.

## Licence

Censio is released under the MIT licence; see [LICENSE](LICENSE).

# Censio (Deutsch)

Censio liest die Statistik eines laufenden Anno-117-Spiels unter Windows und zeigt sie live und im Verlauf in einer Webanwendung: Ein Windows-Companion extrahiert die Daten, eine Blazor-Server-Anwendung speichert und zeigt sie an.

![Die Seite der Beispielware Example Planks: zwei Diagramme ihrer Produktion, ihres Verbrauchs und ihres Deltas, eines für die Insel Example Island und eines für alle Inseln ihrer Region, mit den Auswahlen für Zeitraum und Zeitachse, im hellen Design mit englischen Texten.](docs/images/web-good-charts.png)

*Beispieldaten, aktuelle Entwicklungsversion.*

English version: [Censio](#censio)

## Status

Das Release `v1.1.0` schließt den Meilenstein *v1.1.0 - Analysis features* ab (nach `v1.0.0`, M7; `v0.5.0`, M6; `v0.4.0`, M5; `v0.3.0`, M4; `v0.2.0`, M3; `v0.1.0`, M1); es steht mit dem Companion-ZIP auf der [Release-Seite](https://github.com/LarsLaskowski/Censio/releases/tag/v1.1.0), und das Server-Image ist `networlddev/censio:1.1.0`. Der Stand von `main` trägt die Version `0.0.0`.

Das kann `v1.1.0`, jeweils mit seinem Platz im [Benutzerhandbuch](docs/USER_GUIDE.md#censio-benutzerhandbuch):

- **Companion:** ein Windows-Tray-Symbol, dessen Tooltip und Menü die Verbindung zur Statistik-Pipe des Spiels zeigen, die das Startargument `/pipe` braucht ([Verbindung zum Spiel](docs/USER_GUIDE.md#verbindung-zum-spiel)).
- **Namen und Symbole:** Regionen und Waren mit ihren englischen und deutschen Namen und Symbolen, gelesen aus Ihrer eigenen Spielinstallation, zwischengespeichert in `%LOCALAPPDATA%\Censio\Cache` und nur durch Live-Senden an einen eigenen Server gesendet ([Spielkatalog](docs/USER_GUIDE.md#spielkatalog)).
- **Aufzeichnen und Abspielen:** Der Companion zeichnet auf, was das Spiel sendet, in eine lokale Datei und spielt sie ab, auch in einen Server ([Aufzeichnen und Abspielen](docs/USER_GUIDE.md#aufzeichnen-und-abspielen), [Eine Aufzeichnung an einen Server senden](docs/USER_GUIDE.md#eine-aufzeichnung-an-einen-server-senden)); Mitwirkende anonymisieren eine Aufzeichnung mit einem Konsolenwerkzeug des Repositorys ([Aufzeichnung anonymisieren](docs/USER_GUIDE.md#eine-aufzeichnung-anonymisieren-für-mitwirkende)).
- **Server:** ein Docker-Image, das die Daten des Companions auf `ws://<Host>:8080/ingest` mit einem Ingest-Token entgegennimmt, Profile, Ticks, Katalog und Symbole in einer SQLite-Datenbank speichert und `GET /health` mit `Healthy` beantwortet ([Ingest-Endpunkt und Token](docs/USER_GUIDE.md#ingest-endpunkt-und-token)).
- **Verlauf:** Ein Tick wird 7 Tage behalten, dann zu Stundensummen zusammengefasst, die ohne Begrenzung bleiben, und der Verlauf eines Profils lässt sich löschen ([Verlauf und Löschen eines Profils](docs/USER_GUIDE.md#verlauf-und-löschen-eines-profils)).
- **Webseiten:** Regionen, Inseln, Waren mit Produktion, Verbrauch und Delta, die Warenbilanz einer Region (der Link `Warenbilanz` auf ihrer Inselliste: eine Ware, die der Region insgesamt fehlt, ist `Defizit`, eine, deren Defizite einzelner Inseln der Überschuss der anderen deckt, `Ausgleichbar`, eine ohne Insel im Defizit `Überschuss`, jeweils mit ihren Inseln im Defizit und im Überschuss; sie zählt jede Ware einmal je Region, daher können ihre Zeilen von den Zahlen `Waren im Defizit` abweichen), die Effizienz einer Region (der Link `Effizienz` auf ihrer Inselliste: je Ware und Insel die Produktion gegen die optimale Produktion, das niedrigste Verhältnis zuerst, und die Produktivität jeder Insel und der Region), die Wirtschaft einer Region (der Link `Wirtschaft` auf ihrer Inselliste: je Ware und Insel Unterhalt, Einkommen und Gewinn, der größte Verlust zuerst, und ihre Summen je Insel und Region), die Arbeitskräfte einer Region (der Link `Arbeitskräfte` auf ihrer Inselliste: je Insel die Arbeitskraft-Mengen, die das Spiel je Produktionseintrag meldet, eine Spalte je Arbeitskraftart, und die Waren, aus denen eine Menge stammt), eine Suche nach einer Ware über alle Inseln, Handelsrouten und Trenddiagramme mit frei wählbarem Zeitraum und wählbarer Zeitachse, in einem hellen und einem dunklen Design, auf Englisch und Deutsch, ohne Anmeldung, neuen Daten ohne Neuladen folgend ([Weboberfläche](docs/USER_GUIDE.md#weboberfläche)).
- **Lokaler Modus:** Der Companion betreibt den Server selbst, sodass die Seiten und der Verlauf kein Docker brauchen; nur Windows 11 x64, mit einem akzeptierten Risiko ([Lokaler Modus](docs/USER_GUIDE.md#lokaler-modus)).
- **Weiterleitungsmodus:** Der Companion sendet Live-Daten an einen Server, der anderswo läuft, und verbindet sich von selbst neu, mit einem begrenzten Puffer dazwischen ([Weiterleitungsmodus](docs/USER_GUIDE.md#weiterleitungsmodus)).
- **Einstellungsfenster:** `Einstellungen…` stellt Modus, Adresse, Token, Puffergrenzen und Spielordner ein, legt Profile an, benennt sie um, führt sie zusammen und löscht sie, und schaltet die Texte des Companions zwischen Englisch und Deutsch um ([Einstellungsfenster](docs/USER_GUIDE.md#einstellungsfenster), [Profile](docs/USER_GUIDE.md#profile), [Sprache](docs/USER_GUIDE.md#sprache)).
- **Start mit Windows** (standardmäßig aus) und ein Log in `%LOCALAPPDATA%\Censio\Logs` ([Start mit Windows](docs/USER_GUIDE.md#start-mit-windows), [Daten und Logs](docs/USER_GUIDE.md#daten-und-logs)).

Das kann `v1.1.0` nicht:

- Das Diagnosefenster des Companions zeigt die Namen und Symbole von Regionen und Waren und keine für Gebäude und Arbeitskräfte. Der Server bekommt Namen und Symbole nur vom Live-Senden (Weiterleitungsmodus und lokaler Modus), nie von einem Abspielen.
- Die Diagramme zeigen höchstens die neuesten 2.880 Punkte und nur Produktion, Verbrauch und Delta einer Ware sowie Gebäude, produzierte Waren und Waren im Defizit einer Insel: Es gibt keinen frei gewählten Zeitraum (Datum, Zoom), die Spielzeitachse hat keine Zeitbeschriftungen, die Trendspalte der Warentabelle und der Inselliste zeigt ein festes Fenster der letzten 4 Stunden (höchstens die neuesten 240 Punkte, daher zeigt ein Abspielen, das schneller als etwa ein Tick je 75 Sekunden ist, weniger) und kein anderes.

## Censio beziehen

- Releases: Sobald ein Release existiert, steht es auf `https://github.com/LarsLaskowski/Censio/releases`, mit dem Companion-ZIP `Censio-<version>-win-x64.zip` unter *Assets*; das Docker-Image derselben Version wird auf Docker Hub als `networlddev/censio:<version>` veröffentlicht. Der Text eines Releases mit dem Abschnitt *Downloads and upgrading* nennt die SHA-256 des ZIP und den Digest des Images; der Text von `v0.5.0` und früherer Releases hat ihn nicht, für sie gibt es also nichts zu vergleichen. Verglichen wird in Windows PowerShell (gibt `True` aus, wenn beide gleich sind; `-eq` ignoriert die Groß- und Kleinschreibung) und in Docker (zeigt den Digest, der mit `networlddev/censio@sha256:…` zu vergleichen ist). Noch nicht ausprobiert: beide Befehle an einem veröffentlichten Release:

```text
(Get-FileHash .\Censio-<version>-win-x64.zip -Algorithm SHA256).Hash -eq '<SHA-256 aus dem Release-Text>'
```

```text
docker image inspect --format '{{index .RepoDigests 0}}' networlddev/censio:<version>
```

- Edge-Builds: Es werden keine angeboten.
- Der aktuelle Stand von `main` oder jeder Stand ohne Release wird aus dem Quellcode gebaut (*Aus dem Quellcode bauen*). Den Quellcode mit `git clone` holen und dann in den Ordner wechseln:

```text
git clone https://github.com/LarsLaskowski/Censio.git
```

```text
cd Censio
```

Alternativ auf der GitHub-Seite des Repositorys *Code*, *Download ZIP* wählen und das ZIP entpacken. Die Befehle der Quellcode-Builds in diesem Ordner ausführen, einzeln nacheinander.

Unterstützt: Windows 10 22H2 oder Windows 11 (x64) für den Companion (lokaler Modus: nur Windows 11), Docker 23 oder neuer mit linux/amd64 für den Server. Nicht unterstützt: arm64-Hosts, Windows-Container und andere Windows-Versionen.

Der Companion ist nicht signiert, deshalb zeigt Windows SmartScreen beim ersten Start unter Umständen „Der Computer wurde durch Windows geschützt“. „Weitere Informationen“ wählen, dann „Trotzdem ausführen“ (unter englischem Windows: "More info", "Run anyway"). Tipp, vom Product Manager unter deutschem Windows gemeldet und vom Product Manager unter englischem Windows ausprobiert: die Eigenschaften des ZIP oder der entpackten `Censio.Companion.exe` öffnen, *Zulassen* ankreuzen (unter englischem Windows *Unblock*) und übernehmen; SmartScreen fragt dann nicht.

## Einrichtung wählen

| Einrichtung | Sie brauchen | Wo die Daten liegen |
| ----------- | ------------ | ------------------- |
| [Einrichtung 1](#einrichtung-1-windows-lokaler-modus): Der Companion betreibt den Server | Windows 11 x64 mit dem Spiel; kein Docker | `%LOCALAPPDATA%\Censio\Server` auf diesem PC |
| [Einrichtung 2](#einrichtung-2-docker-server-und-companion-im-weiterleitungsmodus): ein Docker-Server, an den der Companion sendet | Docker 23 oder neuer auf einem PC, NAS oder Heimserver, und den Companion auf dem PC mit dem Spiel (Windows 10 22H2 oder Windows 11 x64) | das Docker-Volume `censio-config`, eingebunden als `/config` |

## Einrichtung 1: Windows, lokaler Modus

Der Companion betreibt den Server im eigenen Prozess, sodass die Seiten und der Verlauf weder Docker noch ein installiertes .NET, noch einen Installer, Administratorrechte oder eine Firewall-Freigabe brauchen.

1. `Censio-1.1.0-win-x64.zip` von der [Release-Seite](https://github.com/LarsLaskowski/Censio/releases/tag/v1.1.0) herunterladen, unter *Assets*.
2. Es in einen Ordner im eigenen Profil entpacken, der an seinem Platz bleibt, zum Beispiel `%LOCALAPPDATA%\Programs\Censio`, nicht aus dem ZIP heraus. Es enthält eine Datei, `Censio.Companion.exe`. Vom Product Manager auf einem Rechner ohne .NET ausprobiert: das ZIP von `v0.5.0` funktioniert.
3. `Censio.Companion.exe` starten (zu SmartScreen siehe *Censio beziehen*). Es öffnet sich kein Fenster; ein Tray-Symbol erscheint, das Windows hinter dem Pfeil `^` neben der Uhr verbergen kann. Sein Tooltip lautet `Censio Companion: Waiting for game`.
4. Mit der rechten Maustaste auf das Symbol klicken. Das Menü zeigt `Status:`, `Last tick:`, `Game: …`, `Catalog: …`, im lokalen und im Weiterleitungsmodus `Server: …` und `Buffer: <n> waiting`, dann `Open Censio` (nur im lokalen Modus), `Settings…`, `Open diagnostics`, `Start recording`, `Open recordings folder`, `Open log folder`, `Version <version>` und `Exit`. `Game:` sollte `Game: build <build> (Ubisoft Connect)` lauten; bei `Game: not found` siehe *Fehlerbehebung*. Die Texte sind englisch, auf Wunsch deutsch; die deutschen Formen stehen im [Benutzerhandbuch](docs/USER_GUIDE.md#sprache).
5. `Settings…` (deutsch `Einstellungen…`) wählen, unter `Modus` `Lokal` (der Port ist 5000; ein anderer kommt unter `Lokaler Port`) und `Speichern`. Der Companion startet von selbst neu; das Menü zeigt dann `Server: running at http://localhost:5000/ (profile Live)`, und `Open Censio` wird aktiv.
6. `/pipe` zu den Startargumenten des Spiels hinzufügen (*`/pipe` hinzufügen*).
7. Das Spiel starten und einen Spielstand laden. Der Tooltip wechselt zu `Receiving`.
8. `Open Censio` wählen. Der Browser öffnet die Seiten: Sie zeigen `Noch keine Daten.`, bis das Spiel sendet, danach die Regionen und Waren mit Namen und Symbolen, die der Companion zuerst hochlädt.

**Akzeptiertes Risiko.** Der Server lauscht nur auf `127.0.0.1` und `[::1]` und beantwortet nur die Hostnamen `localhost`, `127.0.0.1` und `[::1]`, sodass ihn kein anderes Gerät Ihres Netzes und keine Seite einer anderen Website erreicht. Die Seiten brauchen aber keine Anmeldung: Jedes Programm und jeder andere angemeldete Windows-Benutzer auf demselben PC kann den Port erreichen, jedes Profil lesen und den Verlauf löschen. Ohne das Ingest-Token in Ihrem privaten Ordner kann keiner von ihnen Daten senden. Den lokalen Modus nur auf einem PC verwenden, dessen Benutzern und Programmen Sie vertrauen. `Exit` stoppt den Server; seine Daten bleiben in `%LOCALAPPDATA%\Censio\Server`. Unter Windows 10 22H2 läuft der Companion, der lokale Modus wird dort aber nicht unterstützt. Einzelheiten: [Lokaler Modus](docs/USER_GUIDE.md#lokaler-modus).

## Einrichtung 2: Docker-Server und Companion im Weiterleitungsmodus

Der Server läuft in Docker auf einem PC, einem NAS oder einem Heimserver, und der Companion auf dem PC mit dem Spiel sendet seine Live-Daten an ihn. Die Befehle werden einzeln ausgeführt: Schlägt ein Befehl fehl, schlägt auch der nächste fehl. `1.1.0` durch die gewünschte Version ersetzen.

1. Das Image laden. Vom Product Manager ausprobiert: das Laden und Starten des veröffentlichten Images `0.5.0`.

```text
docker pull networlddev/censio:1.1.0
```

2. Es mit einem Volume für seine Daten starten:

```text
docker run -d --name censio -p 8080:8080 -v censio-config:/config networlddev/censio:1.1.0
```

   Der Server spricht reines HTTP ohne Login, und `-p 8080:8080` veröffentlicht ihn auf jeder Schnittstelle des Hosts. Läuft der Companion auf demselben PC, ihn stattdessen mit `-p 127.0.0.1:8080:8080` auf der Loopback-Adresse veröffentlichen (unter Linux umgeht ein veröffentlichter Port Host-Firewalls wie ufw und firewalld). Ohne `-v` gehen die Daten mit dem Container verloren.
3. Prüfen, ob er mit `Healthy` antwortet (vom Product Manager in Windows PowerShell 5.1 ausprobiert, wo `curl` ein Alias für `Invoke-WebRequest` ist: es zeigt `StatusCode` `200` und `Content` `Healthy`):

```text
curl http://localhost:8080/health
```

   `http://localhost:8080/` zeigt die Startseite mit `Version 1.1.0`; `docker logs censio` zeigt das Log.
4. Das Ingest-Token lesen, das der Server erzeugt hat (vom Product Manager ausprobiert: dieser Befehl in einem Container). Es privat halten:

```text
docker exec censio cat /config/ingest-token
```

5. Auf dem PC mit dem Spiel die Schritte 1 bis 4 von Einrichtung 1 ausführen: herunterladen, entpacken, starten, das Menü ansehen.
6. `Settings…` (deutsch `Einstellungen…`) wählen, unter `Modus` `Weiterleiten`, unter `Serveradresse` die Ingest-Adresse des Servers (`ws://<Host>:8080/ingest`, `ws://localhost:8080/ingest` auf demselben PC), unter `Server-Token` das Token und `Speichern`. Der Companion startet von selbst neu; das Menü zeigt `Server: connecting (profile Live)`, dann `Server: connected (profile Live)`.
7. `/pipe` hinzufügen (*`/pipe` hinzufügen*), das Spiel starten und einen Spielstand laden: Der Tooltip lautet `Receiving`.
8. `http://<Host>:8080/` im Browser öffnen: Die Seiten zeigen das Live-Spiel mit Namen und Symbolen, die der Companion nach dem Verbinden hochlädt.

**Warnungen.** Über `ws://` laufen das Token und die Daten unverschlüsselt durch das Netz, bei jedem Start und jedem erneuten Versuch, zu jedem Host, der die Adresse beantwortet; ein Name ohne Domain (etwa `nas`) kann von jedem Gerät des Netzes beantwortet werden, verwenden Sie also `wss://` hinter einem Reverse-Proxy mit TLS oder ein Netz, dem Sie vertrauen, wenn der PC Ihr Heimnetz verlässt. Der Server hat keinen Login: Wer den Port erreicht, liest jedes Profil und löscht dessen Verlauf; beschränken Sie also, wer ihn erreicht, mit der `-p`-Abbildung oder einem Reverse-Proxy. `settings.json` enthält das Token im Klartext: nicht weitergeben. Einzelheiten: [Weiterleitungsmodus](docs/USER_GUIDE.md#weiterleitungsmodus), [Netzwerk und TLS](docs/USER_GUIDE.md#netzwerk-und-tls).

**Aktualisieren.** Das neue Tag laden, `docker stop censio` und `docker rm censio` ausführen, dann denselben `docker run`-Befehl mit dem neuen Tag auf demselben Volume, und das neue ZIP in den Ordner des Companions entpacken ([Neu erstellen und aktualisieren](docs/USER_GUIDE.md#neu-erstellen-und-aktualisieren)).

## `/pipe` hinzufügen

Das Spiel erzeugt seine Statistik-Pipe nur mit dem Startargument `/pipe`, und das Argument wirkt beim nächsten Start des Spiels: ein laufendes Spiel zuerst beenden.

- *Ubisoft Connect (jede Kopie, auch eine bei Steam gekaufte):* *Bibliothek*, die drei Punkte bei Anno 117, *Verwalten*, *Eigenschaften*, `/pipe` in das Feld *Startargumente hinzufügen* eintragen, dann *Schließen*.
- *Steam (Alternative für eine Steam-Kopie):* in der *Bibliothek* mit der rechten Maustaste auf Anno 117 klicken, *Eigenschaften...* wählen, dann unter *Allgemein* `/pipe` in das Feld *Startoptionen* eintragen. Vom Product Manager ausprobiert: Ein in den *Startoptionen* von Steam gesetztes `/pipe` erreicht das Spiel über Ubisoft Connect. Bleibt der Tooltip trotzdem bei `Waiting for game`, es in Ubisoft Connect hinzufügen.

## Fehlerbehebung

Die Menütexte stehen hier englisch; in der deutschen Oberfläche lauten sie, wie das [Benutzerhandbuch](docs/USER_GUIDE.md#sprache) sie auflistet.

| Symptom | Ursache | Was zu tun ist |
| ------- | ------- | -------------- |
| Der Tooltip bleibt bei `Waiting for game` | Das Spiel läuft nicht, oder es wurde ohne `/pipe` gestartet (das Argument gilt ab dem nächsten Start) | `/pipe` hinzufügen (*`/pipe` hinzufügen*) und das Spiel neu starten |
| `Game: not found` | Das Spiel liegt nicht dort, wo Ubisoft Connect es einträgt, zum Beispiel eine Steam-Kopie | Den Ordner unter `Spielordner` in `Settings…` nennen |
| `Server: port <port> in use` | Ein anderes Programm, ein `Censio.Server` oder der Companion eines anderen Windows-Benutzers belegt den Port | Es schließen oder in `Settings…` unter `Lokaler Port` einen anderen Port setzen |
| `Server: failed` | Der Datenordner oder die Datenbank sind nicht nutzbar, oder der Server wurde beendet | `Open log folder` wählen und das Log des Tages lesen; unter `Lokaler Port` einen anderen Port versuchen |
| `Server: settings invalid` | Ein Wert der Einstellungen ist falsch; kein Server startet | In `Settings…` korrigieren |
| `Server: token refused` | Das Token weicht von dem des Servers ab | In `Settings…` das Token des Servers eintragen (`docker exec censio cat /config/ingest-token`) |
| `Server: does not support contract version 3` | Der Server ist von einem anderen Release als der Companion | Einen Server und einen Companion desselben Releases verwenden |
| `Server: unreachable, retrying` | Unter der Adresse antwortet nichts: falscher Host, Port oder Pfad, der Server ist aus, oder das Netz steht nicht | Die Adresse (`ws://<Host>:8080/ingest`) und `curl http://<Host>:8080/health` prüfen; der Companion versucht es weiter |
| Die Seiten zeigen `Noch keine Daten.` | Noch kein Companion hat diesem Server Daten gesendet | Prüfen, ob das Menü `Server: running …` oder `Server: connected` und der Tooltip `Receiving` zeigt, dann neu laden |
| `Region <Nummer>` und `Ware <Nummer>` ohne Symbole | Der Server hat keinen Katalog: Er kommt nur von einer Live-Verbindung eines Companions mit installiertem Spiel, nie von einem Abspielen | Das Spiel mit verbundenem Companion starten; zeigt das Menü `Catalog: no game` oder `Catalog: failed`, siehe `Game: not found` oben |
| Docker meldet „port is already allocated“ | Port 8080 ist auf dem Host belegt | Einen anderen Host-Port abbilden, zum Beispiel `-p 9000:8080`, und ihn in der Adresse verwenden |
| Docker meldet, dass der Containername belegt ist | Ein früherer Lauf hat den Container `censio` hinterlassen | `docker rm -f censio` ausführen und neu starten |
| `Verlauf löschen` ist deaktiviert oder wird abgelehnt | Die Seite wurde nicht über die IP-Adresse, als `localhost` oder über einen in `AllowedHosts` genannten Hostnamen geöffnet | Die Seite auf einem dieser Wege öffnen |

Weitere Ursachen und die vollständigen Textlisten stehen im [Benutzerhandbuch](docs/USER_GUIDE.md#fehlerbehebung).

## Puffer und Aufbewahrung des Verlaufs

- **Der Puffer des Companions.** Solange der Server nicht erreichbar ist, warten die Live-Nachrichten in Dateien in `%LOCALAPPDATA%\Censio\Buffer`, überstehen `Exit` und einen Neustart und werden, sobald der Server antwortet, die älteste zuerst gesendet. Der Puffer hält standardmäßig höchstens 24 Stunden und 100 MB (`bufferHours` 1 bis 168, `bufferMegabytes` 1 bis 10240); darüber hinaus werden die ältesten Nachrichten verworfen und gezählt (`Buffer: <n> waiting, <d> dropped`), und die Seiten zeigen eine Lücke, nie Nullen.
- **Die Aufbewahrung des Servers.** Ein Tick wird 7 Tage so behalten, wie er empfangen wurde; ältere Ticks werden zu Stundensummen und -anzahlen zusammengefasst, die ohne Begrenzung bleiben, außer der Stunde des letzten Ticks eines Profils. Die Datenbankdatei schrumpft nie: Der Platz, den das Zusammenfassen freigibt, wird wiederverwendet.

## Konfiguration

| Einstellung | Umgebungsvariable | Standard | Bedeutung |
| ----------- | ----------------- | -------- | --------- |
| `Censio:DataDirectory` | `CENSIO__DATADIRECTORY` | außerhalb des Docker-Images nicht gesetzt, im Image `/config` | Absoluter Pfad des Datenverzeichnisses des Servers; es enthält die Data-Protection-Schlüssel in `data-protection-keys` und, nur solange `Censio:Ingest:TokenFile` nicht gesetzt ist, das Ingest-Token in der Datei `ingest-token`, sowie die Datenbank `censio.db`. |
| `Censio:Database:File` | `CENSIO__DATABASE__FILE` | nicht gesetzt: `censio.db` im Datenverzeichnis (im Image `/config/censio.db`) | Absoluter Pfad der SQLite-Datenbankdatei des Servers; ihr Ordner wird angelegt, wenn er fehlt, und ein Datenverzeichnis ist dafür nicht nötig. Ohne diese Einstellung und ohne Datenverzeichnis liegt die Datenbank im Arbeitsspeicher und geht beim Stoppen des Servers verloren (der Server schreibt eine Warnung ins Log). Ein Pfad, der nicht absolut ist (auch die leere Zeichenkette), eine Datei, die nicht beschrieben werden kann, eine Datei, die keine Censio-Datenbank ist, eine Datenbank einer neueren Version und eine gescheiterte Aktualisierung auf das aktuelle Schema stoppen den Start. Die Datei auf einem lokalen Datenträger halten, nicht auf einer Netzwerkfreigabe. |
| `ASPNETCORE_HTTP_PORTS` | `ASPNETCORE_HTTP_PORTS` | `8080` im Docker-Image; außerhalb lauscht der Server auf `http://localhost:5000` | Port, auf dem der Server im Docker-Image lauscht. |
| `AllowedHosts` | `ALLOWEDHOSTS` | `*` (Hostfilterung aus) | Die Hostnamen, die der Server beantwortet, durch `;` getrennt (`*.<Domain>` für eine Domain). Sind Namen eingetragen, wird eine Anfrage für jeden anderen Host mit `400` beantwortet, tragen Sie also jeden Namen und jede Adresse ein, über die der Server erreicht wird, auch `127.0.0.1` für den Health-Check des Images. Die Liste entscheidet außerdem, welche Seiten den Verlauf eines Profils löschen dürfen: IP-Adressen und `localhost` immer, ein Name nur, wenn er eingetragen ist. Hinter einem Reverse-Proxy muss der Proxy den Host des Clients weitergeben (nginx: `proxy_set_header Host $host;`) und nur seine eigenen Namen beantworten ([Benutzerhandbuch](docs/USER_GUIDE.md#verlauf-und-löschen-eines-profils)). |
| `Censio:Ingest:RequireToken` | `CENSIO__INGEST__REQUIRETOKEN` | `true` | Ob der Endpunkt `/ingest` das Ingest-Token verlangt (`true`, der Standard) oder jeden Companion annimmt (`false`, in beliebiger Schreibweise). Mit `false` schreibt der Server eine Warnung ins Log, und jeder, der ihn erreicht, kann Daten senden: nur in einem Netz verwenden, in dem jedem Host vertraut wird. Jeder andere Wert, auch die leere Zeichenkette, stoppt den Start. |
| `Censio:Ingest:TokenFile` | `CENSIO__INGEST__TOKENFILE` | nicht gesetzt | Absoluter Pfad einer Datei mit dem Ingest-Token (32 bis 1.024 sichtbare ASCII-Zeichen), die beim Start statt `ingest-token` gelesen wird. Der Server legt die Datei oder ihren Pfad nie an, ändert oder protokolliert sie nie. Ein Pfad, der nicht absolut ist (auch die leere Zeichenkette), eine Datei, die nicht gelesen werden kann oder kein gültiges Token enthält, und die Kombination mit `Censio:Ingest:RequireToken` `false` stoppen den Start. |

Der Companion hat optionale Einstellungen, in der Datei `%LOCALAPPDATA%\Censio\settings.json`. Das Einstellungsfenster schreibt sie (*Einrichtung 1*, [Einstellungsfenster](docs/USER_GUIDE.md#einstellungsfenster)), behält die Schlüssel, die es nicht kennt, und verwirft Kommentare; Sie können sie bei geschlossenem Companion auch von Hand anlegen oder bearbeiten. Sie wird einmal beim Start gelesen, eine von Hand vorgenommene Änderung gilt also nach einem Neustart:

```json
{
  "gameFolder": "C:\\Games\\Anno 117"
}
```

| Einstellung | Bedeutung |
| ----------- | --------- |
| `gameFolder` | Der Ordner Ihrer Anno-117-Installation: der, der `maindata\config.rda` und `bin\win64\anno117.exe` enthält. Einen vollständigen Pfad schreiben und jeden Backslash verdoppeln (`C:\\Games\\Anno 117`) oder Schrägstriche verwenden. Variablen wie `%USERPROFILE%` werden nicht aufgelöst. Ohne die Einstellung sucht der Companion in den Einträgen von Ubisoft Connect und in dessen Standard-Spieleordner. |
| `mode` | `"local"` lässt den Companion den Server im eigenen Prozess betreiben (*Einrichtung 1*), `"forward"` lässt ihn Live-Daten an den Server von `serverAddress` senden (*Einrichtung 2*); ohne den Schlüssel oder mit einem leeren Text sind beide aus. Jeder andere Wert ist ungültig und zeigt `Server: settings invalid`. |
| `localPort` | Mit `mode` `local`: der Port des betriebenen Servers, eine ganze Zahl von 1 bis 65535 ohne Anführungszeichen; Standard `5000`. Ohne `mode` `local` wird er nicht gelesen. Die Daten liegen in `%LOCALAPPDATA%\Censio\Server`. |
| `serverAddress` | Mit `mode` `forward`: die Ingest-Adresse des Servers, eine absolute `ws://`- oder `wss://`-Adresse mit Host und ihrem Pfad (`ws://nas:8080/ingest`), ohne Benutzername, Passwort, Fragment und Leerraum; erforderlich. Ohne `mode` `forward` wird sie nicht gelesen. |
| `serverToken` | Mit `mode` `forward`: das Ingest-Token des Servers, 32 bis 1.024 sichtbare ASCII-Zeichen (umgebender Leerraum und Zeilenumbrüche werden abgeschnitten; `"` und `\` in JSON als `\"` und `\\` schreiben); weglassen, wenn beim Server das Token abgeschaltet ist. Die Datei enthält dann eine Zugangsinformation: nicht weitergeben. |
| `bufferHours` | Mit `mode` `forward` oder `local`: wie lange ungesendete Live-Nachrichten behalten werden, eine ganze Zahl von Stunden von 1 bis 168 ohne Anführungszeichen; Standard `24`. Ältere Nachrichten werden verworfen. |
| `bufferMegabytes` | Mit `mode` `forward` oder `local`: wie viel Platz ungesendete Live-Nachrichten belegen dürfen, eine ganze Zahl von Megabyte (1.048.576 Byte) von 1 bis 10240 ohne Anführungszeichen; Standard `100`. Die ältesten Nachrichten werden zuerst verworfen. |
| `language` | Die Sprache von Menü, Tooltip, Fenster und Benachrichtigungen des Companions: `"en"` oder `"de"`, in beliebiger Schreibweise; ohne den Schlüssel oder mit einem anderen Wert (der eine Warnung ins Log schreibt) entscheidet die Anzeigesprache von Windows: Deutsch, wenn sie Deutsch ist, sonst Englisch. Das Einstellungsfenster schreibt ihn, wenn Sie eine Sprache wählen. |

Die Schlüssel werden ohne Beachtung der Groß- und Kleinschreibung gelesen, Kommentare und nachgestellte Kommas sind erlaubt. Die Schalter des Companions (`--record`, `--replay <Datei>`, `--speed`, `--server`, `--token-file`) stehen im [Benutzerhandbuch](docs/USER_GUIDE.md#aufzeichnen-und-abspielen). Die Menüzeile `Game: …` zeigt das Ergebnis der Spielsuche, und ein falscher Ordner oder eine nicht lesbare Datei zeigt dort und im Log ihren Grund ([Spielinstallation](docs/USER_GUIDE.md#spielinstallation)):

- `Game: searching`: warten, es endet von selbst.
- `Game: build <build> (Ubisoft Connect)` oder `Game: build <build> (settings file)`: gefunden, nichts zu tun.
- `Game: build unknown (<source>)`: gefunden, aber die Programmdatei hat keine lesbare Version; das Spiel wird trotzdem verwendet.
- `Game: not found`: den Ordner in `gameFolder` nennen.
- `Game: folder in settings not found`: den Pfad korrigieren.
- `Game: folder in settings is not a full path`: den vollständigen Pfad mit Laufwerksbuchstaben schreiben.
- `Game: folder in settings is not an Anno 117 installation`: den Ordner nennen, der `maindata` und `bin` enthält.
- `Game: settings file invalid`: die Datei korrigieren; das Log nennt den Grund.

Ein falsches `mode`, `localPort`, `serverAddress`, `serverToken`, `bufferHours` oder `bufferMegabytes` zeigt `Server: settings invalid` und berührt den Spielordner nicht.

## Aus dem Quellcode bauen

Beide Builds brauchen den Quellcode (*Censio beziehen*) und laufen im Hauptordner des Checkouts, ein Befehl nach dem anderen.

**Der Server** braucht Docker 23 oder neuer mit BuildKit und Zugriff auf `mcr.microsoft.com`. Der Build setzt die Version `0.0.0`; eine andere wird als Semantic Version mit `--build-arg VERSION=<MAJOR.MINOR.PATCH>` übergeben, alles andere lässt den Build mit `VERSION is not a semantic version` scheitern:

```text
docker build -f src/Censio.Server/Dockerfile -t censio .
```

`--pull never` lässt Docker den Start verweigern, wenn der Build fehlgeschlagen ist, statt ein fremdes Image namens `censio` zu laden:

```text
docker run -d --name censio --pull never -p 8080:8080 -v censio-config:/config censio
```

`http://localhost:8080/health` antwortet dann mit `Healthy`, und die Startseite zeigt `Version 0.0.0`.

**Der Companion** braucht das .NET-11-SDK (Version 11.0.100 oder ein späterer Patch oder ein späteres Feature Band) und Zugriff auf `nuget.org`, auf jedem Betriebssystem, das das SDK unterstützt; nur das Ausführen braucht Windows 10 22H2 oder Windows 11, x64. Der Befehl verwendet die Flags des Release-Builds, außer der Version, und schreibt `Censio.Companion.exe` in den Ordner `publish`; das Tray-Menü zeigt dann `Version 0.0.0`:

```text
dotnet publish src/Censio.Companion/Censio.Companion.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=embedded -p:PublishDocumentationFile=false -p:PublishReferencesDocumentationFiles=false -o publish
```

Mehr, mit dem, was ausprobiert wurde: [Aus dem Quellcode bauen](docs/USER_GUIDE.md#aus-dem-quellcode-bauen).

## Benutzerhandbuch

Das [Benutzerhandbuch](docs/USER_GUIDE.md#censio-benutzerhandbuch) behandelt Installation, den ersten Start, [Aufzeichnen und Abspielen](docs/USER_GUIDE.md#aufzeichnen-und-abspielen), [Profile](docs/USER_GUIDE.md#profile), den [Start mit Windows](docs/USER_GUIDE.md#start-mit-windows), das [Anonymisieren einer Aufzeichnung](docs/USER_GUIDE.md#eine-aufzeichnung-anonymisieren-für-mitwirkende), [Daten und Logs](docs/USER_GUIDE.md#daten-und-logs), die [Fehlerbehebung](docs/USER_GUIDE.md#fehlerbehebung) und das Melden eines Problems. Eine Sicherheitslücke privat melden, wie [SECURITY.md](SECURITY.md) es beschreibt, nie in einem öffentlichen Issue.

## Lizenz

Censio steht unter der MIT-Lizenz; siehe [LICENSE](LICENSE).
