# Censio user guide

Censio reads the statistics of a running Anno 117 game on Windows and shows them live and over time in a web application: a Windows Companion extracts the data, a Blazor Server application stores and displays it. The quick start is in the [README](../README.md).

Deutsche Version: [Censio-Benutzerhandbuch](#censio-benutzerhandbuch)

## Installation

### Server (Docker)

The server runs as the Docker image `networlddev/censio` (linux/amd64) on Docker Hub. Every release publishes the tag `<version>`, and `latest` is the newest release. You need Docker 23 or later (Linux Docker Engine, or Docker Desktop for Windows with Linux containers). Run the commands one at a time. The examples use `latest`; use a version tag to stay on one release.

#### Run

Start the container with a named volume for the data directory `/config`:

```text
docker run -d --name censio -p 8080:8080 -v censio-config:/config networlddev/censio:latest
```

Check that it answers `Healthy`, and read its log:

```text
curl http://localhost:8080/health
```

```text
docker logs censio
```

`http://localhost:8080/` shows the start page with the state of the latest data and the version. The image probes `/health` itself, so `docker ps` shows `(healthy)` after a few seconds. If a run failed, remove the container before starting again (`docker rm -f censio`).

To check an image against the release text, compare the digest with the one in the section *Downloads and upgrading* of the release:

```text
docker image inspect --format '{{index .RepoDigests 0}}' networlddev/censio:latest
```

#### Port

The server listens on port 8080 inside the container. If the host port is taken, Docker reports "port is already allocated"; map another one, for example `-p 9000:8080`. To change the port the server itself listens on, set `ASPNETCORE_HTTP_PORTS`, for example `-e ASPNETCORE_HTTP_PORTS=9090 -p 9090:9090`.

#### Data directory and NAS hosts

`/config` holds the data-protection key ring, the ingest token (`ingest-token`) and the database `censio.db`. The image declares no `VOLUME`, so always pass `-v`. A named volume is the default. The container runs as user `1654`, never as root.

On a NAS whose shares belong to another user (Unraid `99:100`, a Synology user such as `1026:100`), start the container with that user and group:

```text
docker run -d --name censio --user 99:100 -p 8080:8080 -v /mnt/user/appdata/censio:/config networlddev/censio:latest
```

Or hand the directory to the image's user: `chown -R 1654:1654 /mnt/user/appdata/censio`.

SQLite's file locking is unreliable on network file systems: keep `/config` on a local disk, not on a share the NAS mounts from another machine. A directory the container user cannot write stops the container at start with exit code 1 and a line about the data-protection key ring in `docker logs censio`.

#### Recreate and update

The data lives in the volume, not in the container, so recreate the container to change a setting or move to a newer image. Pull the new tag first (with `latest`, the pull is what fetches the newer image):

```text
docker pull networlddev/censio:latest
```

```text
docker stop censio
```

```text
docker rm censio
```

Then start the container with the same command as under *Run* (and every `-e`, `-p`, `--user` and `--mount` you used before):

```text
docker run -d --name censio -p 8080:8080 -v censio-config:/config networlddev/censio:latest
```

- The volume keeps the key ring, the token, the database and everything stored in it. The Companion's token keeps working.
- A newer server brings an older database to its schema at start; an older image refuses a database a newer one wrote, so going back on the same volume is not supported.
- Update the Companion to the same release: a Companion and a server of different contract versions refuse each other (`Server: does not support contract version <n>, retrying`). Ticks and session events waiting in the buffer are kept and sent by the updated Companion. A Companion updated before the server keeps trying and connects by itself once the server is updated. Extract the new ZIP into the same folder, so *Start with Windows* keeps pointing to it; `%LOCALAPPDATA%\Censio` keeps your settings, profiles, buffer and local data.
- If you started with `CENSIO__INGEST__TOKENFILE`, pass the same `-e` and `--mount` again.
- Without `-v`, or with a deleted volume, the next start is a first start: the server generates a new token, and the Companion needs it.
- If `docker run` fails after `docker rm`, run it with the old tag: the volume is untouched.

#### Network and TLS

The server listens on all interfaces of the container, on plain HTTP, with no login on the pages and `/health`. The `-p` mapping decides who can reach it: `-p 8080:8080` publishes it on every interface of the host; to reach it from the host alone use `-p 127.0.0.1:8080:8080`. On Linux a published port bypasses host firewalls such as ufw and firewalld, so restrict access with the mapping. TLS is the job of a reverse proxy in front of the server; see [SECURITY.md](../SECURITY.md).

#### Ingest endpoint and token

A Companion sends its data to the WebSocket endpoint `ws://<host>:8080/ingest`; there is no TLS on it (*Network and TLS*). The server stores what it receives before it acknowledges it and restores each profile's last state at start; the pages show data once a Companion has sent it.

- **The token.** It is required by default. At its first start the server generates a token and stores it in `/config/ingest-token`; later starts read the same file. The log never holds the token. Read it in the container (the file belongs to the container user and has mode `0600`):

```text
docker exec censio cat /config/ingest-token
```

- **Rotating it.** Delete the file (`docker exec censio rm /config/ingest-token`) and restart the container (`docker restart censio`). The server generates a new token, and a Companion that still presents the old one is refused.
- **Your own token from a file.** Set `CENSIO__INGEST__TOKENFILE` to the absolute path of a file inside the container that holds your token (32 to 1,024 visible ASCII characters, for example from `openssl rand -base64 32`). The server reads it at start and ignores `/config/ingest-token`. Make the host file readable for the container user only and mount it read-only with `--mount type=bind,source=<host file>,target=<path>,readonly` (`--mount` refuses to start when the file is missing; `-v` would create a directory). Rotate by changing the file and restarting.
- **Switching it off.** `-e CENSIO__INGEST__REQUIRETOKEN=false` makes the server accept any Companion and log a warning. Anyone who reaches the server can then send data: use it only on a network where every host is trusted. It cannot be combined with `CENSIO__INGEST__TOKENFILE`.
- **One Companion.** The server accepts one Companion at a time; a second one is refused until the first has closed its connection or the server has found it silent (it pings every 15 seconds and closes a connection that does not answer).
- **Limits.** The server limits connections per client address (at most 4 waiting for their hello, 10 failed hellos per minute block an address for a minute) and a message to 24 MiB. Behind a reverse proxy all clients share one address. Docker's default log driver does not rotate logs, so set a limit, for example `--log-opt max-size=10m --log-opt max-file=3`.

The server stops at start with exit code 1 and a `Critical` line in `docker logs censio` when a setting is invalid (a `TokenFile` that is not absolute, unreadable or holds no valid token, a `RequireToken` other than `true` or `false`, or both `TokenFile` and `RequireToken` `false`), or when `/config/ingest-token` cannot be read, created or holds no valid token (delete it for a new one). The rules in full are in [`docs/areas/ingest-token.md`](areas/ingest-token.md).

#### Limits

- Only linux/amd64; arm64 hosts and Windows containers are not supported.
- The image has no time zone data: log times are UTC.
- The data-protection keys lie unencrypted in `/config/data-protection-keys`: keep the directory and its backups private.
- The server logs to the console: `docker logs censio`.

### Companion

The Companion is the Windows program that reads the statistics of the running game. Download `Censio-<version>-win-x64.zip` from the [releases page](https://github.com/LarsLaskowski/Censio/releases/latest) (under *Assets*). It needs Windows 10 22H2 or Windows 11, 64-bit (local mode: Windows 11 only), and no installed .NET, no installer and no administrator rights.

1. Extract the ZIP to a folder in your own profile that stays where it is, for example `%LOCALAPPDATA%\Programs\Censio`, not from inside the ZIP. It holds one file, `Censio.Companion.exe`. Do not use a folder other users can write to.
2. Start `Censio.Companion.exe`. No window opens; a tray icon appears (Windows may hide it behind the arrow `^` next to the clock). A second start ends at once without a message.

To check the download, compare the ZIP's SHA-256 with the one in the release text; the command prints `True` when they are equal:

```text
(Get-FileHash .\Censio-<version>-win-x64.zip -Algorithm SHA256).Hash -eq '<SHA-256 from the release text>'
```

To update, choose `Exit`, then extract the new ZIP into the same folder. The program is not signed, so SmartScreen may show "Windows protected your PC": choose "More info", then "Run anyway", or tick *Unblock* in the properties of the ZIP or the exe.

The tray menu shows the status, the last tick, `Game: …` (*Game installation*), `Catalog: …` (*Game catalog*), in local and forward mode `Server: …` (and `Buffer: …`), `Open Censio` (local mode), `Settings…`, `Open diagnostics`, `Start recording`, `Open recordings folder`, `Open log folder`, `Version <version>` and `Exit`. The texts are English, or German when you choose it (*Language*).

#### Start with Windows

The Companion starts with Windows only if you tick `Start with Windows` in the settings window and choose `Save`; clearing the box turns it off. This writes the value `Censio Companion` under `HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run`: your account only, no administrator rights. The value is the full path of the running exe.

- Keep the exe where it is. If you move it, the old entry points to the old file and the box shows cleared: tick the box and save from the new copy to replace it, or delete the value in the Registry Editor. Turn the entry off before you delete the folder.
- A folder path that contains `%` or is longer than 200 characters cannot be used.
- Switching the Companion off in Windows' startup apps list does not change the box; switch it on again there.

#### Settings window

`Settings…` (enabled in every mode) opens the window `Censio Companion settings`, one at a time. It shows the values of `%LOCALAPPDATA%\Censio\settings.json`; the file can also be edited by hand with the Companion closed (the keys are in the [README](../README.md#configuration)).

| Field | What it sets | Default |
| ----- | ------------ | ------- |
| `Mode` | `Off`, `Local` (*Local mode*) or `Forward` (*Forward mode*) | `Off` |
| `Local port` | The hosted server's port, 1 to 65535; with `Local` | 5000 |
| `Server address` | The server's ingest address, such as `ws://nas:8080/ingest`; with `Forward` | empty |
| `Server token` | The server's ingest token, shown masked; with `Forward`; empty means none | empty |
| `Buffer hours`, `Buffer megabytes` | How long (1 to 168) and how much (1 to 10240) unsent live messages are kept; with `Local` and `Forward` | 24 and 100 |
| `Game folder` | The folder of your Anno 117 installation; `Browse…` picks it | empty: find automatically |
| `Profile` | The profile the data goes to, with `New profile…`, `Rename profile…`, `Delete profile…` and `Merge profile…` (*Profiles*) | `Live` |
| `Start with Windows` | *Start with Windows* | the state Windows shows |
| `Language` | `English` or `Deutsch` | the saved choice, else the Windows display language |

`Save` checks every field first; a value that does not fit shows its message below the field and nothing is written until all are correct (a port from 1 to 65535, a `ws://` or `wss://` address with a host and no user name, password or fragment, a token of 32 to 1,024 visible ASCII characters, buffer limits within their ranges, an existing game folder that holds `maindata\config.rda` and `bin\win64\anno117.exe`).

**What applies when.** The profile, `Start with Windows` and the language apply at once. A changed mode, port, address, token, buffer limit or game folder makes the Companion restart itself (`Saved. The Companion restarts to apply the changes.`); a running replay or recording ends, and messages that waited only in memory are lost (the window warns before you save). If the exe cannot be restarted, the window says so; choose `Exit` and start it again.

**The file.** `Save` writes the file through a temporary file, so a crash leaves the old or the new one. It keeps keys it does not know and drops comments. The token is stored in plain text: do not share `settings.json`. A file that cannot be read shows the defaults and `Save` replaces it; a key with a wrong value shows its field with a message and blocks `Save` until corrected. If another program changed the file while the window was open, `Save` writes nothing; close and reopen the window.

#### Profiles

A profile is a name under which the server stores and shows what the Companion sends. The Companion keeps its list in `%LOCALAPPDATA%\Censio\profiles.json`: `Live` first, then the profiles you create. Create a profile per playthrough: data of another savegame sent to the same profile mixes into its history.

- **Create.** `New profile…`, a name of up to 64 characters (different from the others ignoring case), `Save`. The new profile becomes the selected one.
- **Select.** Choose another profile and `Save`: the data from then on goes to it, at once, without a restart.
- **Rename.** `Rename profile…` renames the selected profile at once (not `Live`). History and figures stay; the pages show the new name after the Companion's next connection under that profile, which it makes by itself within seconds.
- **Delete.** `Delete profile…` removes the profile from the Companion (not `Live` or the active profile). With the box `Also delete its history on the server` ticked, the Companion asks the server to delete the history the next time it is connected, and keeps the request until the server has answered. Without the box the history stays on the server.
- **Merge.** `Merge profile…` moves a profile (not `Live` or the active one) into another: the Companion's figures and, once connected, the server's whole history move to the chosen profile; where both hold the same hour, island or good the figures are added up. It cannot be undone.
- **The notice.** When a session starts in a live run, the Companion may show a Windows notification (also as a tray menu entry and a blue tray icon) if the figure you play was last played with another profile or is new to the active one; a click opens the settings window. It is only a hint: you choose the profile. The figure's name never leaves the Companion; `profiles.json` holds only a hash of it, with your profile names. Do not share the file.

#### Language

The Companion's own texts (tray menu, tooltip, settings window, notifications) are English or German. Choose `English` or `Deutsch` under `Language` and `Save`: everything switches at once. Without a saved choice, German shows when the Windows display language is German. The diagnostics window, the log and the web pages keep their own language (the pages have their own switch). The German part of this guide lists the German form of each menu text.

#### Connecting to the game

The game creates its statistics pipe only when started with the launch argument `/pipe` (*Adding `/pipe`* in the [README](../README.md#adding-pipe)). Without it the Companion cannot connect, which looks like a game that is not running: the tooltip stays at `Waiting for game`. Start the Companion before or after the game; it reconnects by itself when the game is quit and started again. It only reads from the pipe.

The tooltip reads `Censio Companion: <state>`; after the first complete tick a second line shows `Last tick: <time>, <n> islands`. The icon shows the state too: a grey ring while waiting, a green circle while `Receiving`, a red triangle for `Protocol mismatch`, `Error` and an invalid command line, and a blue square with a white `i` while a profile notice is pending.

| Tooltip | Meaning | What to do |
| ------- | ------- | ---------- |
| `Waiting for game` | The pipe does not exist: the game is not running or was started without `/pipe`. The Companion keeps looking | Start the game; check that `/pipe` is saved in the launcher and restart the game (the argument counts from the next start) |
| `Connected` | The pipe is open; the first message is yet to come | Nothing |
| `Receiving` | The game is sending data | Nothing |
| `Pipe busy` | Another program holds the pipe; the game serves one client at a time. It can also show after a Companion restart while the game is in the main menu | Close the other pipe tool, or load a save |
| `Protocol mismatch` | The pipe speaks a protocol version other than 2 or 3 (for example after a game update) | Wait; if it stays, report it (*Reporting problems*) |
| `Error` | Connecting failed or the connection broke off; it can show briefly when you quit the game | If it stays, report it |
| ` (recording)` | A recording is on | Choose `Stop recording` when done |
| ` (recording failed)` | Writing the recording failed (for example the disk is full) | Free space, then `Start recording` |

`Open diagnostics` opens a window with the last tick: one row per good of each island, with the names and icons of regions and goods once the catalog is ready, otherwise their numbers (GUIDs). It follows each new tick and keeps the last one when the connection ends; closing it leaves the Companion running. The game sends island, route and folder names with `_` in place of an apostrophe or a letter such as ä, ö, ü or ß; Censio shows them as sent. `Exit` works in every state and ends the program within 2 seconds (5 seconds in local mode, which stops its server).

#### Game installation

At every start the Companion looks for your Anno 117 installation in the background; the result is the menu line `Game: …`. It only reads: it writes nothing to the game or the registry. The search order:

1. The folder named in `gameFolder` (settings window or file). If set, it is used and nothing else is searched.
2. Ubisoft Connect's records of installed games (the registry key `HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Ubisoft\Launcher\Installs`, read only).
3. Ubisoft Connect's default games folder, `C:\Program Files (x86)\Ubisoft\Ubisoft Game Launcher\games`.

An installation is a folder that holds `maindata\config.rda` and `bin\win64\anno117.exe`. Steam is not searched: for a Steam copy or a game in another folder, name the folder under `Game folder`. In the file, write a full path with doubled backslashes or forward slashes (`"C:/Games/Anno 117"`); variables such as `%USERPROFILE%` are not expanded. A wrong folder in the settings is never replaced by a searched one, so that you see the mistake.

| Menu text | What to do |
| --------- | ---------- |
| `Game: searching` | Wait |
| `Game: build <build> (Ubisoft Connect)` or `(settings file)` | Nothing; found. The build is the file version of `anno117.exe` |
| `Game: build unknown (…)` | Found, but the program file has no readable version; nothing to do |
| `Game: not found` | Name the folder in the settings |
| `Game: folder in settings not found` | Correct the path |
| `Game: folder in settings is not a full path` | Write the full path, starting with the drive letter |
| `Game: folder in settings is not an Anno 117 installation` | Name the folder that holds `maindata` and `bin` |
| `Game: settings file invalid` | Correct the file; the log names the reason |

#### Game catalog

After the game search, the Companion reads the names of regions, goods, workforce and buildings in English and German, and the icons of goods and regions, from your own game files (`maindata\config.rda`, `ui.rda`) in the background, and caches them in `%LOCALAPPDATA%\Censio\Cache\catalog.bin`. The next start loads the cache in a moment while the game, its build and the Companion are unchanged; otherwise it extracts again. The cache holds your game's names and icons, so it is private: the file is never sent (live sending uploads the catalog to your own server, *Forward mode*), and it stays when you remove the Companion, so delete the folder by hand. The tray line `Catalog: …` shows the state:

| Menu line | What to do |
| --------- | ---------- |
| `Catalog: reading`, `checking`, `extracting names`, `extracting icons, <n> entries` | Wait |
| `Catalog: <n> entries` | Nothing; names and icons are ready |
| `Catalog: <n> entries, icons failed` | The names work; the icons could not be read; the next start tries again |
| `Catalog: <n> entries, not cached` | Works, but the cache could not be written (disk full, no access); the next start extracts again |
| `Catalog: no game` | No installation was found (*Game installation*); numbers stay numbers |
| `Catalog: failed` | A game file could not be read, for example after a game update; the log names the kind; report it with the game build |

A number the catalog cannot name stays a number; the log lists such GUIDs, never a name.

#### Recording and replay

For tests and bug reports the Companion can keep what the game sends and play it back. A recording can be started from the tray menu (`Start recording`, `Stop recording`) or with `Censio.Companion.exe --record`; a replay only with a switch. Close a running Companion first (`Exit`): a second start ends at once without a message.

- **Record.** The Companion writes every connection to its own file `recording-<yyyyMMdd-HHmmss>Z.jsonl` in `%LOCALAPPDATA%\Censio\Recordings` (`Open recordings folder`), created when the game's first data arrives. While recording, the tooltip ends with `(recording)`. A session can span several files. `Stop recording` and `Exit` write what still waits.
- **Replay.** `Censio.Companion.exe --replay <file> [--speed <factor>|max] [--server <address> [--token-file <file>]]` plays a recording back as the game sent it, without opening the pipe. `--speed` is `max` or a number from `0.1` to `1000` (default: real speed). The tooltip shows `Replay: Receiving`, then `Replay finished`; a problem with the file shows `Replay error: <reason>` (`file not found`, `not a recording`, `unsupported version`, `invalid line <n>`, `read failed`). Without a console, press the Windows key + R and enter the line with the full, quoted paths of the exe and the recording. In local mode a replay without `--server` sends into the local server.
- **Invalid command line.** An unknown argument or a combination that is not allowed shows `Invalid command line`; the Companion then neither records nor replays.

**A recording is private.** It holds the name of the player figure (which can be your real name), island names, trade route names and your economic data as the game sent them. It stays on your computer, is never deleted by the program and is sent only when you replay it into a server with `--server`. Do not attach or post a raw recording publicly.

**Anonymising (contributors).** A contributor who wants to commit a recording as a test fixture anonymises it first with the console tool of the repository (it needs a checkout and the .NET SDK; stop the recording first): `dotnet run --project src/Censio.Anonymiser -c Release -- <recording> <output>`. The output must not exist. Island and figure names become `Island <n>` and `Player <n>`, amounts change by 1 % to 20 %, and times move earlier by 30 to 365 days; the structure, game times and GUIDs stay, so a replay shows the same ticks. Errors are one line `Error: <reason>` with exit code 1. Check the output for any name or number you know from the game before you commit it.

**Sending a recording to a server.** To try the server without the game, replay a recording into it with `--server`. The recording becomes a new profile `Replay <yyyy-MM-dd HH:mm:ss>` (each run adds one; delete it in *History and deleting a profile*); a replay sends no catalog, so names and icons need a live connection. You need a server of the same release, and a recording (your own, replayed only into your own server, or an anonymised fixture such as `tests/Censio.Pipe.Tests/Fixtures/long-session.jsonl`). With the token required, `--token-file` names a file that holds the server's token and nothing else (copy it with `docker cp censio:/config/ingest-token <file>`; keep it private):

```text
"C:\Users\<you>\Censio\Censio.Companion.exe" --replay "C:\Users\<you>\long-session.jsonl" --server ws://localhost:8080/ingest --token-file "C:\Users\<you>\censio-token.txt" --speed 10
```

`--server` takes a `ws://` or `wss://` address; `--token-file` needs `--server`, and both need `--replay`. The tooltip reads `Replay: Connecting to server`, `Replay: Receiving` and at the end `Replay finished: <n> ticks sent, <r> refused`; the pages fill with each tick, and you pick `Replay <time>` in the profile switch. Over `ws://` the token and data are unencrypted: use `wss://` outside your own network. Each error ends the replay with `Replay error: <reason>`:

| Reason | Meaning |
| ------ | ------- |
| `token file cannot be read` / `holds no valid token` | The file is missing or not accessible, or holds no token of 32 to 1,024 visible ASCII characters |
| `server unreachable` | Nothing answers as a WebSocket at the address, or the TLS certificate is not trusted |
| `token refused` | The server's token differs or the file holds none |
| `another Companion is connected` | The server has one Companion connected; close it and run again |
| `server does not support contract version 4` | Server and Companion are of different releases |
| `server does not answer`, `server connection lost`, `invalid server reply` | The server did not answer within 30 seconds, stopped, or sent something it must not |

#### Local mode

Local mode lets the Companion host the server in its own process, so the pages and the history need no Docker. It is for **Windows 11, 64-bit** only (neither supported nor refused on Windows 10), needs no installed .NET, administrator rights or firewall permission, and is off by default. The exe is large (about 230 MB) because it holds the server.

**Steps.** `Settings…`, `Local` under `Mode`, optionally another `Local port`, `Save`. Or edit `%LOCALAPPDATA%\Censio\settings.json` with the Companion closed: `{ "mode": "local", "localPort": 5117 }`. Below `Catalog: …` the menu shows `Server: starting`, then `Server: running at http://localhost:<port>/ (profile Live)`; `Open Censio` then opens the pages. The Companion sends its live data to its own server under the active profile.

| Menu line | Meaning | What to do |
| --------- | ------- | ---------- |
| `Server: starting` | The server is starting | Wait |
| `Server: running at http://localhost:<port>/` | It runs | Nothing |
| `Server: port <port> in use` | Another program, a standalone `Censio.Server` or another Windows user's Companion holds the port | Close it, or set another `Local port` |
| `Server: failed` | The data folder or database cannot be used, or the server stopped | `Open log folder`, read the log of the day; try another port |
| `Server: settings invalid` | A setting is wrong (the log names it); no server starts | Correct it in the settings window |

**The server.** It listens on `127.0.0.1` and `[::1]` only, plain HTTP, and answers only requests for the host names `localhost`, `127.0.0.1` and `[::1]`; any other host gets `400`, so a page of another site cannot read your pages through your browser. The ingest token is required (it is taken inside the process); the pages need no login. Its warnings and errors go to the Companion's log, never the token.

**The data folder** is `%LOCALAPPDATA%\Censio\Server` (database, key ring, token), private to your Windows account. It stays when you remove the Companion: delete it by hand to remove your data or start empty.

**Accepted risk.** The pages need no login: every program and every other signed-in Windows user on the same PC can reach the port, read every profile and delete history. No other device of your network reaches the server, and without the token in your private folder nothing can send data. Use local mode only on a PC whose users and programs you trust.

#### Forward mode

Forward mode lets the Companion send what the game reports, live, to a server that runs elsewhere, typically the Docker image on a NAS or home server, and reconnect by itself after a server restart or a network loss. It is off by default, needs a server of the same release, and works on Windows 10 22H2 and Windows 11.

**Steps.** Get the server's token (*Ingest endpoint and token*). In the settings window choose `Forward`, enter the address (`ws://<host>:8080/ingest`, or `wss://…` behind a TLS reverse proxy) and the token, and `Save`. By hand, in `settings.json`:

```json
{
  "mode": "forward",
  "serverAddress": "ws://nas:8080/ingest",
  "serverToken": "<the server's ingest token>"
}
```

Leave `serverToken` out when the server has the token switched off. Below `Catalog: …` the menu shows `Server: connecting`, then `Server: connected (profile Live)` (also while the game is not running) and `Buffer: <n> waiting`. Start the game with `/pipe` and load a save: ticks, trade routes and session events reach the server in order, and the pages show them live under the active profile.

| Menu line | Meaning | What to do |
| --------- | ------- | ---------- |
| `Server: connecting` / `connected` | Connecting / the server accepted the Companion | Nothing |
| `Server: unreachable, retrying` | No WebSocket at the address: wrong host, port or path, the server is down, or an untrusted `wss://` certificate | Check the address and the server; the Companion keeps trying |
| `Server: not answering, retrying` | No answer within 30 seconds | Check the server |
| `Server: connection lost, retrying` | A server restart or network loss | Nothing; it reconnects and sends what waited |
| `Server: invalid reply, retrying` | The server is not a Censio server of this release | Check the server |
| `Server: another Companion is connected, retrying` | The server holds an earlier connection of this Companion for up to a minute, or another Companion uses it | Wait; close the other Companion |
| `Server: token refused` (not retried) | The server does not accept `serverToken` | Correct the token and restart |
| `Server: does not support contract version 4, retrying` | The server is of another release | Update the older of the two; after a server update the Companion connects by itself, nothing to restart |
| `Server: settings invalid` | A setting is wrong; the log names it | Correct it |

The Companion retries after 1, 2, 4, 8 and 16 seconds and then every 30 seconds; after a refused contract version it waits 30 seconds from the first refusal on. In a live run every line ends with ` (profile <name>)`.

**What is sent.** Every tick with at least one island, trade routes, session events and the pipe state, in the order read, plus the game catalog and icons (below). No figure name is sent; island names, the economy and trade routes are, the routes with the goods each loads and unloads at a station (the product and the direction, never amounts). A replay without `--server` stays offline.

**The buffer.** While the server cannot be reached, messages wait in files in `%LOCALAPPDATA%\Censio\Buffer`, survive `Exit` and a restart, and are sent oldest first after the reconnect. Ticks and session events that waited when you updated the Companion are sent too; a waiting trade-routes message is dropped and counted, the game sends the routes again about every two minutes. The buffer holds at most `bufferHours` hours (24) and `bufferMegabytes` megabytes (100); beyond that the oldest are dropped and counted (`Buffer: <n> waiting, <d> dropped`), and the history shows a gap, never zeros. If the folder cannot be written the line ends in `, not saved to disk` and waiting messages are lost at `Exit`. The buffer goes to the server of the start that sends it: after you change `serverAddress`, delete the folder first if the new server should not get the old messages. The folder stays when you remove the Companion.

**The catalog and the icons.** Once the catalog is ready, the Companion sends it to the server (forward and local mode), so the pages show names and icons instead of `Region <number>` and `Good <number>`. It sends only what the server lacks (identified by a hash) and logs `Catalog sent to the server` or `Catalog already on the server`. A replay sends no catalog: names and icons come only from a live connection of a Companion with the game installed. The catalog and icons never wait in the buffer.

**The file holds a credential.** `settings.json` holds the token in plain text and `profiles.json` your profile names: keep both private, never share or attach them. The Companion never logs the token, the address or a profile name.

**Accepted risk.** Over `ws://` the Companion sends the token unencrypted at every start and retry, unattended, to whatever host answers `serverAddress`; a name without a domain (such as `nas`) may be answered by any device of the network. Use `wss://`, or a network you trust, when the PC leaves your home network. The data crosses the network unencrypted as well.

### Build from source

To run a state of the repository that has not been released, build it from a checkout, with the commands run in its root folder. In the `docker run` commands of this guide add `--pull never` and use the local name `censio` instead of `networlddev/censio:latest`.

**The server image** needs Docker 23 or later with BuildKit and access to `mcr.microsoft.com`:

```text
docker build -f src/Censio.Server/Dockerfile -t censio .
```

The build stamps the version `0.0.0`; pass another as a semantic version with `--build-arg VERSION=1.2.3` (anything else fails with `VERSION is not a semantic version`). Start it; `--pull never` makes Docker refuse to start when the build failed, instead of pulling a foreign image named `censio`:

```text
docker run -d --name censio --pull never -p 8080:8080 -v censio-config:/config censio
```

`/health` then answers `Healthy`, and the start page shows `Version 0.0.0`.

**The Companion** needs the .NET 11 SDK (11.0.100 or a later patch or feature band) and access to `nuget.org`, on any operating system the SDK supports; only running it needs Windows 10 22H2 or Windows 11, x64. The command uses the flags of the release build and writes `Censio.Companion.exe` to `publish`:

```text
dotnet publish src/Censio.Companion/Censio.Companion.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=embedded -p:PublishDocumentationFile=false -p:PublishReferencesDocumentationFiles=false -o publish
```

## Web interface

The pages sit in a frame: an app bar with the navigation button, the name `Censio`, the profile switch, the language switch and the theme switch, and a navigation on the left with `Regions`, `Goods` and `Trade routes`. Between `Regions` and `Goods` the navigation lists each region of the shown profile; a click on a region's name opens or closes its entries `Islands`, `Goods balance`, `Efficiency`, `Economics` and `Workforce`, and the group of the region shown is open. Desktop browsers only; the pages load everything from the server itself.

![The page of the example island Example Island: the goods table with production, consumption, delta, trend, buildings and productivity above the overview chart of its buildings, produced goods and goods in deficit, in the English light theme.](images/web-island-goods.png)

*Example data, current development version.*

- **Start page.** `Home` says what Censio shows and leads by three cards to `Regions`, `Goods` and `Trade routes`. Under `Latest data` it shows the profile with the newest data: its name, `As of <time>` and the totals of its `Regions`, `Islands`, `Buildings` and `Goods in deficit`, updated without a reload. Until a Companion has sent data it shows `No data yet.` and the link `How to set up the Companion` to this guide. `Goods in deficit` counts a good once for each island that lacks it, summed over all islands and regions, so one good can count several times. A deficit that trade routes cover (see *Regions and islands*) is not counted.
- **Theme and language.** The page starts light; the theme button switches at once. The page is German when your browser ranks a German variant above English, otherwise English; the language button changes it. Your choices (theme, language, chart period and time axis) are kept in the cookies `censio-theme`, `censio-language`, `censio-chart-range` and `censio-chart-axis` for a year; they hold no personal data.
- **Regions and islands.** The region overview shows the regions of the profile with the newest data. A region opens its island list, an island its goods table with production, consumption, delta (red for a deficit without a marker, green for a surplus), trend, buildings and productivity. With trade routes, the island list has a last column `Trade routes` with the number of routes that stop at each island, linked to the island's list of them; the goods table has a column `Delivered by` that names, for a good in deficit, the routes that unload it at the island and the islands where they load it, each island the server knows a link to its page (`No route` when none does), and a column `Delivered to` that names, whatever the balance, the routes that load the good at the island and the islands where they unload it (an empty cell means that no route loads it there); and a section `Trade routes` below the table lists the routes that stop there, each with all the goods it carries, also those handled only at other islands. A route name opens the `Trade routes` page with that route highlighted. A route that delivers a good is not a promise that it brings enough, and one that takes a good away is not a promise that it takes the whole surplus. A deficit is covered when the surplus of the islands that routes can bring the good from, directly or over further islands, meets it in full; each unit of surplus counts once, and where several islands share a surplus, one is covered only if it gets its full need however the surplus is split to deliver as much as possible. A covered deficit keeps its number in the normal text colour, with `Covered by trade route` below it, and the `Goods in deficit` counts leave it out. The marker compares production and consumption only: the game sends no amounts, so the ships may still carry too little. The latest trade routes count, however old they are. A deficit that is not covered shows `Sufficient at full production` below its number, also in the normal text colour, when the island's production at full output is at least both its consumption now and its consumption at full output. Full production is the figure the `Efficiency` page shows as `Perfect production`. This marker needs no trade routes. It names no cause, such as a full storage or missing input or workforce (the game sends none), does not promise that the deficit ends, and can come and go from one update of the statistics to the next. Such a deficit still counts in `Goods in deficit`, so a count can be higher than the number of red rows, and `Delivered by` still shows `No route` when no route delivers the good. Names come from the game's catalog in your language; without a catalog a region is `Region <number>` and a good `Good <number>`. Every page shows `As of <time>` and a banner while the Companion is not connected, the game is not running or the statistics cannot be read. The pages update without a reload, and show `No data yet.` until a Companion has sent data.
- **Goods balance.** The link `Goods balance` on a region's island list, or the entry in the region's group of the navigation, lists each good that an island is short of or has in surplus, with the region's production, consumption and delta, a status and the islands in deficit and surplus. `Deficit`: the region as a whole lacks the good. `Coverable`: some island is in deficit but the region's delta is not below zero. `Surplus`: no island is in deficit. It counts each good once per region and ignores trade routes, so its rows can differ from the `Goods in deficit` counts, which add up per island and leave covered deficits out. The fields `Status` and `Goods` narrow the list; several values of one field list the goods of any of them (unlike on `Trade routes`, where a route must match all), and the filters search all goods, not only the 500 shown. `Reset filters` removes them, and so does reloading the page.
- **Efficiency.** The link `Efficiency` on the island list, or the navigation entry, shows the productivity of the region and each island (weighted by building count) and, per good and island, the production against the perfect production the game reports, in percent, the lowest first. It can exceed 100 %. The fields `Goods` and `Islands` narrow the table of goods; several values of one field list the rows of any of them (unlike on `Trade routes`), and the filters search all rows, not only the 500 shown. `Islands` also narrows the table of islands; no filter changes a figure or the productivity of the region. `Reset filters` removes them, and so does reloading the page.
- **Economics.** The link `Economics` on the island list, or the navigation entry, shows maintenance, income and profit of the region and each island, and per good and island, the largest loss first. `Profit` is the value the game reports. The fields `Goods` and `Islands` work as on `Efficiency`: several values of one field list the rows of any of them (unlike on `Trade routes`), all rows are searched, `Islands` also narrows the table of islands, the region total stays, and `Reset filters` or reloading the page removes them.
- **Workforce.** The link `Workforce` on the island list, or the navigation entry, shows per island and workforce type the amounts the game reports per production entry; select a cell to see the goods it comes from.
- **Goods search.** `Goods` shows every good of the latest tick (at most 500 at once) as a tile with its icon; type into `Search goods` to filter by English or German name. The number of matching goods stands next to the field, and the button in the field (`Clear search`) empties it. Select a tile to open the good's page. A good's page shows each region's islands that carry it, with production, consumption, delta and buildings, and, for a good in two or more regions, a `Total`. An island's covered deficit, or one that is sufficient at full production, is marked as on the island's page.
- **Trade routes.** `Trade routes` lists the profile's routes with ships, lost ships, problems, stations and goods; routes with problems come first. The page opens with the number of routes and of routes with problems, the latter in red when above 0. The game sends the whole set about every two minutes; the page shows the latest set under its own `As of` time. Three fields narrow the list: `Folder`, `Stations` and `Goods`. A folder lists exactly its own routes (`Albion` does not list `Albion > Latium`), and a route is listed only when it stops at all chosen stations and loads or unloads all chosen goods. The column `Goods` names every good a route loads or unloads at any station, also while a filter is set; a good opens its result in the goods search. In the stations, an island name opens that island's page; an island the server does not know stays plain text, and on an island page so does the island shown. Each field takes typed text, and `Reset filters` removes all filters. Filters stay while the data updates; reloading the page shows all routes. The island pages show which routes deliver a good (above).
- **Latest data only.** Figures and goods tables come from the latest tick of the profile. An island without values shows `–`, never zero. After a savegame is loaded the game first sends a tick without values; the figures return with the next tick that has some.
- **Trend column.** The goods table and the island list have a `Trend` column: a small line and an arrow (`↑` rising, `↓` falling, `→` stable) of the last 4 hours up to the latest tick, at most the newest 240 points. A row with fewer than two values shows `–`.
- **Charts.** A good's name in the goods table opens its page with two charts, `This island` and `All islands of the region`, each with `Production`, `Consumption` and `Delta`; an island's page shows at its end a chart of `Buildings`, `Produced goods` and `Goods with negative delta` (every negative delta, covered or not). Choose the period (`Last hour`, `Last 24 hours`, `Last 7 days`, `All`) and the time axis (`Real time` or `Game time`). The time axis is `Game time` by default: it leaves no gap for a pause of the game and has no time labels. The period counts real time on both axes. A chart shows at most the newest 2,880 points. A line is interrupted, never drawn to zero, where a value is missing or more than 15 minutes of the time of the chosen axis pass. `Last 7 days` and `All` show one point per hour (`Hourly average`). Hovering a point shows its time and values, on `Game time` also its game time, which is not the play time the game shows for a savegame. After you load an older savegame, `Game time` shows the runs one after the other with a short gap between them and the current one at the right end; the width of a gap on this axis does not tell how much game time is missing.
- **Profile switch.** It lists up to 100 profiles by name and opens the profile's region overview; a page's address carries its profile.
- **No login.** Anyone who reaches the server reads every stored profile, including island, route and folder names, and the icons under `/icons/`. Restrict who reaches the port (*Network and TLS*).

## History and deleting a profile

- **Retention.** A tick is kept as received for 7 days. Then the server folds the ticks of each whole UTC hour into one hourly point of the profile (the sums and counts per island and good, so means can be shown) and removes them; hourly points are kept without limit. The hour of a profile's latest tick is never folded. The job runs once at start and then every hour, without blocking the Companion's data. A replay keeps the times of the recording, so an old recording is folded at the next run. The database file never shrinks: freed space is reused. A folded hour of the repository's fixture recording takes about 5 % of the space of its ticks.
- **Deleting.** The region overview of a profile (`/profiles/<profile>/regions`, reached from the profile switch) has the button `Delete history` below its table. The dialog `Delete history?` removes the profile with everything the server holds of it (regions, islands, goods, trade routes and history) without a backup; the catalog, the icons and the other profiles stay. A Companion that still sends under the deleted profile creates it again. A Companion with the ingest token can delete a profile's history too, when you delete the profile in its settings window with `Also delete its history on the server` ticked; the token alone guards that way.
- **Who may delete.** There is no login, so the button works only on a page you opened by IP address (for example `http://192.168.1.10:8080/`), as `localhost`, or by a host name that `AllowedHosts` lists (`-e ALLOWEDHOSTS="nas;censio.example.com;127.0.0.1"`); otherwise it is disabled. This keeps a page of another site (DNS rebinding) from deleting. Listing names also turns on host filtering for every request (any other host gets `400`), so list every name and address the server is reached by, `127.0.0.1` for the image's health check included. Behind a reverse proxy pass the client's host (`proxy_set_header Host $host;` in nginx) and let the proxy answer only its own names. Anyone who reaches the server by its address can still delete every profile's history, so restrict who reaches the port.
- **Clean-up.** After a profile is gone the server removes its rows and clears them from the database file; the log says `The history of a profile was deleted.` and `The deleted history was cleared from the database file.`, never a profile name.

## Data and logs

**Server.** The data directory is `/config` in the Docker image: data-protection keys (unencrypted), the ingest token (unless `CENSIO__INGEST__TOKENFILE` is set) and the SQLite database `censio.db` (another path: `CENSIO__DATABASE__FILE`). The database holds profile, island, trade route and folder names, which are private; the server creates it readable by its owner only. It stores every tick, trade-routes message, catalog and icon before it acknowledges it, and grows by about 77 KB per real tick (about 55 MB a day at one tick every two minutes) until old ticks are folded (*History and deleting a profile*). At start it restores the last state of each profile (`Profiles restored from the database: <n>.`). If the database cannot be used, the server stops with exit code 1 and a line naming the reason (written by a newer version, not a Censio database, cannot be opened, written or updated). A backup is a copy of `censio.db` taken while the server is stopped, kept private and on a local disk. The server logs to the console (`docker logs censio`), in UTC, and never logs a token or a name.

**Companion.** It keeps its data under `%LOCALAPPDATA%\Censio`, all private to your Windows account and kept when you remove the Companion, so delete what you no longer want by hand:

- `settings.json` (holds the ingest token in plain text) and `profiles.json`.
- `Cache\catalog.bin`: the catalog cache (*Game catalog*).
- `Recordings`: recordings, only while one runs (*Recording and replay*).
- `Buffer`: live messages waiting for the server, with island names and economy, never the token (*Forward mode*).
- `Server`: the local server's database, key ring and token (*Local mode*).
- `Logs`: one file per day, `companion-<yyyyMMdd>.log` (continued in `-2.log` past 10 MiB); the 10 newest are kept. `Open log folder` opens it.

The log holds the start, connection state changes, recording and replay events, the game search and catalog results, settings problems, live-sending events and local-server events, and no game data, token, address or name. The game folder and an error text can contain a file path and so your Windows user name: check a log before you share it. Only if you turn `Start with Windows` on does the Companion write the registry value described there; it never writes to the game.

## Troubleshooting

The [README](../README.md#troubleshooting) has a table of the most frequent problems. For the rest:

- The tooltip (`Waiting for game`, `Pipe busy`, …): *Connecting to the game*. `Game: …`: *Game installation*. `Catalog: …`: *Game catalog*.
- `Server: …`: the tables of *Local mode* and *Forward mode*. `Replay error: <reason>`: *Recording and replay*.
- The pages show `No data yet.`, or `Region <number>` and `Good <number>` without icons: *Web interface* and *The catalog and the icons*. `Delete history` disabled: *History and deleting a profile*.
- The server stops at start with exit code 1: read `docker logs censio`; *Data directory and NAS hosts*, *Ingest endpoint and token* and *Data and logs* list the causes.
- The Companion shows `Server: token refused` after you recreated the container: the container ran without `-v` or the volume was deleted, so the server generated a new token. Read it (`docker exec censio cat /config/ingest-token`) and enter it in the settings window.

## Reporting problems

Open a GitHub issue with the [Bug report](../.github/ISSUE_TEMPLATE/bug_report.md) template on `https://github.com/LarsLaskowski/Censio/issues/new/choose`. Include:

- the version: the start page (`Version <version>`) or the Companion's tray menu;
- how you run it: your `docker run` command (without secrets and private paths) or how you started the Companion, and your host operating system;
- the log: an excerpt of `docker logs censio` (redact tokens and secrets); for the Companion, the log file of the day (`Open log folder`). **Check the log for your Windows user name before you share it.**

Never attach a raw recording, the catalog cache or the settings file to an issue: they hold private names, game data or the token. Describe the problem and the tooltip instead, and keep the file until a maintainer asks how to hand it in. A screenshot of the diagnostics window shows your island names: hide them first.

Report a security vulnerability privately as [SECURITY.md](../SECURITY.md) describes, never in a public issue.

# Censio-Benutzerhandbuch

Censio liest die Statistik eines laufenden Anno-117-Spiels unter Windows und zeigt sie live und im Verlauf in einer Webanwendung: Ein Windows-Companion extrahiert die Daten, eine Blazor-Server-Anwendung speichert und zeigt sie an. Die Schnellstart-Anleitung steht in der [README](../README.md#censio-deutsch).

English version: [Censio user guide](#censio-user-guide)

## Installation

### Server (Docker)

Der Server läuft als Docker-Image `networlddev/censio` (linux/amd64) auf Docker Hub. Jedes Release veröffentlicht den Tag `<version>`, und `latest` ist das neueste Release. Sie brauchen Docker 23 oder neuer (Linux Docker Engine oder Docker Desktop für Windows mit Linux-Containern). Die Befehle einzeln nacheinander ausführen. Die Beispiele verwenden `latest`; mit einem Versions-Tag bleiben Sie bei einem Release.

#### Starten

Den Container mit einem benannten Volume für das Datenverzeichnis `/config` starten:

```text
docker run -d --name censio -p 8080:8080 -v censio-config:/config networlddev/censio:latest
```

Prüfen, dass er `Healthy` antwortet, und sein Log lesen:

```text
curl http://localhost:8080/health
```

```text
docker logs censio
```

`http://localhost:8080/` zeigt die Startseite mit dem Stand der neuesten Daten und der Version. Das Image prüft `/health` selbst, daher zeigt `docker ps` nach einigen Sekunden `(healthy)`. Ist ein Lauf fehlgeschlagen, den Container vor dem erneuten Start entfernen (`docker rm -f censio`).

Um ein Image gegen den Release-Text zu prüfen, den Digest mit dem im Abschnitt *Downloads and upgrading* des Releases vergleichen:

```text
docker image inspect --format '{{index .RepoDigests 0}}' networlddev/censio:latest
```

#### Port

Der Server lauscht im Container auf Port 8080. Ist der Host-Port belegt, meldet Docker „port is already allocated“; einen anderen abbilden, zum Beispiel `-p 9000:8080`. Um den Port zu ändern, auf dem der Server selbst lauscht, `ASPNETCORE_HTTP_PORTS` setzen, zum Beispiel `-e ASPNETCORE_HTTP_PORTS=9090 -p 9090:9090`.

#### Datenverzeichnis und NAS-Hosts

`/config` enthält den Data-Protection-Schlüsselring, das Ingest-Token (`ingest-token`) und die Datenbank `censio.db`. Das Image deklariert kein `VOLUME`, also immer `-v` angeben. Ein benanntes Volume ist der Standard. Der Container läuft als Benutzer `1654`, nie als root.

Auf einem NAS, dessen Freigaben einem anderen Benutzer gehören (Unraid `99:100`, ein Synology-Benutzer wie `1026:100`), den Container mit diesem Benutzer und dieser Gruppe starten:

```text
docker run -d --name censio --user 99:100 -p 8080:8080 -v /mnt/user/appdata/censio:/config networlddev/censio:latest
```

Oder das Verzeichnis dem Benutzer des Images übergeben: `chown -R 1654:1654 /mnt/user/appdata/censio`.

Das Dateisperren von SQLite ist auf Netzwerk-Dateisystemen unzuverlässig: `/config` auf einem lokalen Datenträger halten, nicht auf einer Freigabe, die das NAS von einer anderen Maschine einbindet. Ein Verzeichnis, das der Container-Benutzer nicht beschreiben kann, stoppt den Container beim Start mit Exit-Code 1 und einer Zeile über den Data-Protection-Schlüsselring in `docker logs censio`.

#### Neu erstellen und aktualisieren

Die Daten liegen im Volume, nicht im Container; den Container also neu erstellen, um eine Einstellung zu ändern oder auf ein neueres Image zu wechseln. Zuerst den neuen Tag laden (bei `latest` holt erst das Laden das neuere Image):

```text
docker pull networlddev/censio:latest
```

```text
docker stop censio
```

```text
docker rm censio
```

Dann den Container mit demselben Befehl wie unter *Starten* starten (und mit jedem `-e`, `-p`, `--user` und `--mount`, das Sie vorher verwendet haben):

```text
docker run -d --name censio -p 8080:8080 -v censio-config:/config networlddev/censio:latest
```

- Das Volume behält Schlüsselring, Token, Datenbank und alles darin Gespeicherte. Das Token des Companions funktioniert weiter.
- Ein neuerer Server bringt eine ältere Datenbank beim Start auf sein Schema; ein älteres Image lehnt eine Datenbank ab, die ein neueres geschrieben hat, daher wird ein Zurückgehen auf demselben Volume nicht unterstützt.
- Den Companion auf dasselbe Release aktualisieren: Ein Companion und ein Server verschiedener Vertragsversionen lehnen einander ab (`Server: unterstützt Vertragsversion <n> nicht, neuer Versuch`). Im Puffer wartende Ticks und Sitzungsereignisse bleiben erhalten und werden vom aktualisierten Companion gesendet. Ein vor dem Server aktualisierter Companion versucht es weiter und verbindet sich von selbst, sobald der Server aktualisiert ist. Das neue ZIP in denselben Ordner entpacken, damit *Start mit Windows* darauf zeigt; `%LOCALAPPDATA%\Censio` behält Einstellungen, Profile, Puffer und lokale Daten.
- Haben Sie mit `CENSIO__INGEST__TOKENFILE` gestartet, dasselbe `-e` und `--mount` erneut angeben.
- Ohne `-v` oder mit einem gelöschten Volume ist der nächste Start ein Erststart: Der Server erzeugt ein neues Token, das der Companion braucht.
- Schlägt `docker run` nach `docker rm` fehl, es mit dem alten Tag ausführen: Das Volume ist unberührt.

#### Netzwerk und TLS

Der Server lauscht auf allen Schnittstellen des Containers, über reines HTTP, ohne Anmeldung auf den Seiten und `/health`. Die `-p`-Zuordnung bestimmt, wer ihn erreicht: `-p 8080:8080` veröffentlicht ihn auf jeder Schnittstelle des Hosts; um ihn nur vom Host aus zu erreichen, `-p 127.0.0.1:8080:8080` verwenden. Unter Linux umgeht ein veröffentlichter Port Host-Firewalls wie ufw und firewalld, also den Zugriff mit der Zuordnung einschränken. TLS ist Aufgabe eines Reverse-Proxys vor dem Server; siehe [SECURITY.md](../SECURITY.md).

#### Ingest-Endpunkt und Token

Ein Companion sendet seine Daten an den WebSocket-Endpunkt `ws://<Host>:8080/ingest`; er hat kein TLS (*Netzwerk und TLS*). Der Server speichert, was er empfängt, bevor er es bestätigt, und stellt beim Start den letzten Stand jedes Profils wieder her; die Seiten zeigen Daten, sobald ein Companion sie gesendet hat.

- **Das Token.** Es ist standardmäßig erforderlich. Beim ersten Start erzeugt der Server ein Token und speichert es in `/config/ingest-token`; spätere Starts lesen dieselbe Datei. Das Log enthält das Token nie. Im Container lesen (die Datei gehört dem Container-Benutzer und hat den Modus `0600`):

```text
docker exec censio cat /config/ingest-token
```

- **Erneuern.** Die Datei löschen (`docker exec censio rm /config/ingest-token`) und den Container neu starten (`docker restart censio`). Der Server erzeugt ein neues Token, und ein Companion, der noch das alte vorlegt, wird abgelehnt.
- **Ein eigenes Token aus einer Datei.** `CENSIO__INGEST__TOKENFILE` auf den absoluten Pfad einer Datei im Container setzen, die Ihr Token enthält (32 bis 1.024 sichtbare ASCII-Zeichen, zum Beispiel aus `openssl rand -base64 32`). Der Server liest sie beim Start und ignoriert `/config/ingest-token`. Die Host-Datei nur für den Container-Benutzer lesbar machen und mit `--mount type=bind,source=<Host-Datei>,target=<Pfad>,readonly` schreibgeschützt einbinden (`--mount` verweigert den Start, wenn die Datei fehlt; `-v` würde ein Verzeichnis anlegen). Erneuern: die Datei ändern und neu starten.
- **Abschalten.** `-e CENSIO__INGEST__REQUIRETOKEN=false` lässt den Server jeden Companion akzeptieren und eine Warnung loggen. Jeder, der den Server erreicht, kann dann Daten senden: nur in einem Netz verwenden, in dem jedem Host vertraut wird. Nicht mit `CENSIO__INGEST__TOKENFILE` kombinierbar.
- **Ein Companion.** Der Server akzeptiert einen Companion gleichzeitig; ein zweiter wird abgelehnt, bis der erste seine Verbindung geschlossen hat oder der Server ihn stumm gefunden hat (er pingt alle 15 Sekunden und schließt eine Verbindung, die nicht antwortet).
- **Grenzen.** Der Server begrenzt Verbindungen je Client-Adresse (höchstens 4 warten auf ihr Hello, 10 fehlgeschlagene Hellos je Minute sperren eine Adresse für eine Minute) und eine Nachricht auf 24 MiB. Hinter einem Reverse-Proxy teilen alle Clients eine Adresse. Der Standard-Log-Treiber von Docker rotiert Logs nicht, also eine Grenze setzen, zum Beispiel `--log-opt max-size=10m --log-opt max-file=3`.

Der Server stoppt beim Start mit Exit-Code 1 und einer `Critical`-Zeile in `docker logs censio`, wenn eine Einstellung ungültig ist (ein `TokenFile`, das nicht absolut, nicht lesbar ist oder kein gültiges Token enthält, ein `RequireToken` außer `true` oder `false`, oder `TokenFile` zusammen mit `RequireToken` `false`) oder wenn `/config/ingest-token` nicht gelesen oder angelegt werden kann oder kein gültiges Token enthält (für ein neues löschen). Die Regeln vollständig stehen in [`docs/areas/ingest-token.md`](areas/ingest-token.md).

#### Einschränkungen

- Nur linux/amd64; arm64-Hosts und Windows-Container werden nicht unterstützt.
- Das Image hat keine Zeitzonendaten: Log-Zeiten sind UTC.
- Die Data-Protection-Schlüssel liegen unverschlüsselt in `/config/data-protection-keys`: das Verzeichnis und seine Sicherungen privat halten.
- Der Server loggt auf die Konsole: `docker logs censio`.

### Companion

Der Companion ist das Windows-Programm, das die Statistik des laufenden Spiels liest. `Censio-<version>-win-x64.zip` von der [Release-Seite](https://github.com/LarsLaskowski/Censio/releases/latest) laden (unter *Assets*). Er braucht Windows 10 22H2 oder Windows 11, 64 Bit (lokaler Modus: nur Windows 11), und kein installiertes .NET, keinen Installer und keine Administratorrechte.

1. Das ZIP in einen Ordner im eigenen Profil entpacken, der an seinem Platz bleibt, zum Beispiel `%LOCALAPPDATA%\Programs\Censio`, nicht aus dem ZIP heraus. Es enthält eine Datei, `Censio.Companion.exe`. Keinen Ordner verwenden, den andere Benutzer beschreiben können.
2. `Censio.Companion.exe` starten. Es öffnet sich kein Fenster; ein Tray-Symbol erscheint (Windows versteckt es unter Umständen hinter dem Pfeil `^` neben der Uhr). Ein zweiter Start endet sofort ohne Meldung.

Um den Download zu prüfen, die SHA-256 des ZIP mit der im Release-Text vergleichen; der Befehl gibt `True` aus, wenn beide gleich sind:

```text
(Get-FileHash .\Censio-<version>-win-x64.zip -Algorithm SHA256).Hash -eq '<SHA-256 aus dem Release-Text>'
```

Zum Aktualisieren `Beenden` wählen und das neue ZIP in denselben Ordner entpacken. Das Programm ist nicht signiert, daher zeigt SmartScreen unter Umständen „Der Computer wurde durch Windows geschützt“: „Weitere Informationen“, dann „Trotzdem ausführen“ wählen, oder *Zulassen* in den Eigenschaften des ZIP oder der exe ankreuzen.

Das Tray-Menü zeigt den Status, den letzten Tick, `Spiel: …` (*Spielinstallation*), `Katalog: …` (*Spielkatalog*), im lokalen und im Weiterleitungsmodus `Server: …` (und `Puffer: …`), `Censio öffnen` (lokaler Modus), `Einstellungen…`, `Diagnose öffnen`, `Aufnahme starten`, `Aufnahmeordner öffnen`, `Protokollordner öffnen`, `Version <version>` und `Beenden`. Die Texte sind englisch oder, wenn Sie es wählen, deutsch (*Sprache*).

#### Start mit Windows

Der Companion startet nur mit Windows, wenn Sie `Mit Windows starten` im Einstellungsfenster ankreuzen und `Speichern` wählen; das Kästchen zu leeren schaltet es ab. Das schreibt den Wert `Censio Companion` unter `HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run`: nur Ihr Konto, keine Administratorrechte. Der Wert ist der vollständige Pfad der laufenden exe.

- Die exe an ihrem Platz lassen. Verschieben Sie sie, zeigt der alte Eintrag auf die alte Datei und das Kästchen erscheint geleert: von der neuen Kopie aus ankreuzen und speichern, um ihn zu ersetzen, oder den Wert im Registrierungs-Editor löschen. Den Eintrag ausschalten, bevor Sie den Ordner löschen.
- Ein Ordnerpfad mit `%` oder länger als 200 Zeichen kann nicht verwendet werden.
- Den Companion in der Liste der Autostart-Apps von Windows auszuschalten ändert das Kästchen nicht; dort wieder einschalten.

#### Einstellungsfenster

`Einstellungen…` (in jedem Modus aktiv) öffnet das Fenster `Censio Companion Einstellungen`, immer nur eines. Es zeigt die Werte von `%LOCALAPPDATA%\Censio\settings.json`; die Datei lässt sich bei geschlossenem Companion auch von Hand bearbeiten (die Schlüssel stehen in der [README](../README.md#konfiguration)).

| Feld | Was es einstellt | Standard |
| ---- | ---------------- | -------- |
| `Modus` | `Aus`, `Lokal` (*Lokaler Modus*) oder `Weiterleiten` (*Weiterleitungsmodus*) | `Aus` |
| `Lokaler Port` | Der Port des betriebenen Servers, 1 bis 65535; bei `Lokal` | 5000 |
| `Serveradresse` | Die Ingest-Adresse des Servers, etwa `ws://nas:8080/ingest`; bei `Weiterleiten` | leer |
| `Server-Token` | Das Ingest-Token des Servers, verdeckt angezeigt; bei `Weiterleiten`; leer bedeutet keines | leer |
| `Pufferdauer in Stunden`, `Puffergröße in Megabyte` | Wie lange (1 bis 168) und wie viel (1 bis 10240) ungesendete Live-Nachrichten behalten werden; bei `Lokal` und `Weiterleiten` | 24 und 100 |
| `Spielordner` | Der Ordner Ihrer Anno-117-Installation; `Durchsuchen…` wählt ihn | leer: automatisch suchen |
| `Profil` | Das Profil, in das die Daten gehen, mit `Neues Profil…`, `Profil umbenennen…`, `Profil löschen…` und `Profil zusammenführen…` (*Profile*) | `Live` |
| `Mit Windows starten` | *Start mit Windows* | der Zustand, den Windows zeigt |
| `Sprache` | `English` oder `Deutsch` | die gespeicherte Wahl, sonst die Anzeigesprache von Windows |

`Speichern` prüft zuerst jedes Feld; ein Wert, der nicht passt, zeigt seine Meldung unter dem Feld, und es wird nichts geschrieben, bis alle stimmen (ein Port von 1 bis 65535, eine `ws://`- oder `wss://`-Adresse mit Host und ohne Benutzername, Passwort oder Fragment, ein Token aus 32 bis 1.024 sichtbaren ASCII-Zeichen, Puffergrenzen in ihren Bereichen, ein vorhandener Spielordner mit `maindata\config.rda` und `bin\win64\anno117.exe`).

**Was wann gilt.** Das Profil, `Mit Windows starten` und die Sprache gelten sofort. Ein geänderter Modus, Port, eine geänderte Adresse, ein geändertes Token, eine Puffergrenze oder ein Spielordner lässt den Companion sich selbst neu starten (`Gespeichert. Der Companion startet neu, um die Änderungen zu übernehmen.`); ein laufendes Abspielen oder Aufzeichnen endet, und Nachrichten, die nur im Speicher warteten, gehen verloren (das Fenster warnt vor dem Speichern). Lässt sich die exe nicht neu starten, sagt das Fenster es; `Beenden` wählen und sie neu starten.

**Die Datei.** `Speichern` schreibt die Datei über eine temporäre Datei, sodass ein Absturz die alte oder die neue hinterlässt. Unbekannte Schlüssel bleiben erhalten, Kommentare gehen verloren. Das Token wird im Klartext gespeichert: `settings.json` nicht weitergeben. Eine Datei, die nicht gelesen werden kann, zeigt die Standardwerte, und `Speichern` ersetzt sie; ein Schlüssel mit falschem Wert zeigt sein Feld mit einer Meldung und sperrt `Speichern`, bis er korrigiert ist. Hat ein anderes Programm die Datei geändert, während das Fenster offen war, schreibt `Speichern` nichts; das Fenster schließen und neu öffnen.

#### Profile

Ein Profil ist ein Name, unter dem der Server speichert und zeigt, was der Companion sendet. Der Companion führt seine Liste in `%LOCALAPPDATA%\Censio\profiles.json`: zuerst `Live`, dann die Profile, die Sie anlegen. Ein Profil je Spieldurchgang anlegen: Daten eines anderen Spielstands, die an dasselbe Profil gehen, vermischen sich mit seinem Verlauf.

- **Anlegen.** `Neues Profil…`, ein Name von höchstens 64 Zeichen (ohne Beachtung der Groß- und Kleinschreibung verschieden von den anderen), `Speichern`. Das neue Profil wird das gewählte.
- **Wählen.** Ein anderes Profil wählen und `Speichern`: Die Daten gehen ab dann dorthin, sofort, ohne Neustart.
- **Umbenennen.** `Profil umbenennen…` benennt das gewählte Profil sofort um (nicht `Live`). Verlauf und Kennzahlen bleiben; die Seiten zeigen den neuen Namen nach der nächsten Verbindung des Companions unter diesem Profil, die er innerhalb von Sekunden selbst herstellt.
- **Löschen.** `Profil löschen…` entfernt das Profil aus dem Companion (nicht `Live` und nicht das aktive Profil). Mit gesetztem Kästchen `Auch seinen Verlauf auf dem Server löschen` bittet der Companion den Server, den Verlauf beim nächsten Verbinden zu löschen, und behält die Bitte, bis der Server geantwortet hat. Ohne das Kästchen bleibt der Verlauf auf dem Server.
- **Zusammenführen.** `Profil zusammenführen…` verschiebt ein Profil (nicht `Live` und nicht das aktive) in ein anderes: Die Kennzahlen des Companions und, sobald verbunden, der ganze Verlauf auf dem Server wandern in das gewählte Profil; wo beide dieselbe Stunde, Insel oder Ware hielten, werden die Werte addiert. Es lässt sich nicht rückgängig machen.
- **Der Hinweis.** Beginnt in einem Live-Lauf eine Sitzung, kann der Companion eine Windows-Benachrichtigung zeigen (auch als Eintrag im Tray-Menü und als blaues Tray-Symbol), wenn die gespielte Figur zuletzt mit einem anderen Profil gespielt wurde oder dem aktiven neu ist; ein Klick öffnet das Einstellungsfenster. Das ist nur ein Hinweis: Sie wählen das Profil. Der Name der Figur verlässt den Companion nie; `profiles.json` enthält nur einen Hash davon, mit Ihren Profilnamen. Die Datei nicht weitergeben.

#### Sprache

Die eigenen Texte des Companions (Tray-Menü, Tooltip, Einstellungsfenster, Benachrichtigungen) sind englisch oder deutsch. `English` oder `Deutsch` unter `Sprache` wählen und `Speichern`: Alles schaltet sofort um. Ohne gespeicherte Wahl erscheint Deutsch, wenn die Anzeigesprache von Windows Deutsch ist. Das Diagnosefenster, das Log und die Webseiten behalten ihre eigene Sprache (die Seiten haben ihren eigenen Schalter). Die deutschen Formen der Menütexte:

| Englisch | Deutsch |
| -------- | ------- |
| `Settings…` | `Einstellungen…` |
| `Open Censio` | `Censio öffnen` |
| `Open diagnostics` | `Diagnose öffnen` |
| `Start recording` / `Stop recording` | `Aufnahme starten` / `Aufnahme beenden` |
| `Open recordings folder` | `Aufnahmeordner öffnen` |
| `Open log folder` | `Protokollordner öffnen` |
| `Exit` | `Beenden` |
| `Last tick: <time>, <n> islands` | `Letzter Tick: <time>, <n> Inseln` |
| `Game: searching` / `not found` | `Spiel: wird gesucht` / `nicht gefunden` |
| `Game: build <build> (<source>)` | `Spiel: Build <build> (<source>)` |
| `Catalog: <n> entries` | `Katalog: <n> Einträge` |
| `Catalog: no game` / `failed` | `Katalog: kein Spiel` / `fehlgeschlagen` |
| `Server: starting` / `running at …` | `Server: startet` / `läuft unter …` |
| `Server: port <port> in use` | `Server: Port <port> belegt` |
| `Server: failed` / `settings invalid` | `Server: fehlgeschlagen` / `Einstellungen ungültig` |
| `Server: connecting` / `connected` | `Server: verbinde` / `verbunden` |
| `Server: unreachable, retrying` | `Server: nicht erreichbar, neuer Versuch` |
| `Server: token refused` | `Server: Token abgelehnt` |
| `Server: does not support contract version 4, retrying` | `Server: unterstützt Vertragsversion 4 nicht, neuer Versuch` |
| ` (profile <name>)` | ` (Profil <name>)` |
| `Buffer: <n> waiting, <d> dropped` | `Puffer: <n> wartend, <d> verworfen` |
| `Replay: <state>` / `Replay finished` | `Wiedergabe: <state>` / `Wiedergabe beendet` |
| `Replay error: <reason>` | `Wiedergabefehler: <reason>` |

#### Verbindung zum Spiel

Das Spiel legt seine Statistik-Pipe nur an, wenn es mit dem Startargument `/pipe` gestartet wird (*`/pipe` hinzufügen* in der [README](../README.md#pipe-hinzufügen)). Ohne dieses Argument kann der Companion sich nicht verbinden; das sieht aus wie ein Spiel, das nicht läuft: Der Tooltip bleibt bei `Warte auf Spiel`. Den Companion vor oder nach dem Spiel starten; er verbindet sich von selbst neu, wenn das Spiel beendet und erneut gestartet wird. Er liest nur aus der Pipe.

Der Tooltip lautet `Censio Companion: <Zustand>`; nach dem ersten vollständigen Tick zeigt eine zweite Zeile `Letzter Tick: <Zeit>, <n> Inseln`. Auch das Symbol zeigt den Zustand: ein grauer Ring beim Warten, ein grüner Kreis bei `Empfange Daten`, ein rotes Dreieck bei `Protokollkonflikt`, `Fehler` und einer ungültigen Kommandozeile und ein blaues Quadrat mit weißem `i`, solange ein Profilhinweis ansteht.

| Tooltip (englisch / deutsch) | Bedeutung | Was tun |
| ---------------------------- | --------- | ------- |
| `Waiting for game` / `Warte auf Spiel` | Die Pipe existiert nicht: Das Spiel läuft nicht oder wurde ohne `/pipe` gestartet. Der Companion sucht weiter | Das Spiel starten; prüfen, dass `/pipe` im Launcher gespeichert ist, und das Spiel neu starten (das Argument zählt ab dem nächsten Start) |
| `Connected` / `Verbunden` | Die Pipe ist offen; die erste Nachricht steht noch aus | Nichts |
| `Receiving` / `Empfange Daten` | Das Spiel sendet Daten | Nichts |
| `Pipe busy` / `Pipe belegt` | Ein anderes Programm hält die Pipe; das Spiel bedient nur einen Client gleichzeitig. Es kann auch nach einem Neustart des Companions erscheinen, solange das Spiel im Hauptmenü ist | Das andere Pipe-Werkzeug schließen oder einen Spielstand laden |
| `Protocol mismatch` / `Protokollkonflikt` | Die Pipe spricht eine andere Protokollversion als 2 oder 3 (zum Beispiel nach einem Spiel-Update) | Warten; bleibt es, melden (*Probleme melden*) |
| `Error` / `Fehler` | Das Verbinden ist fehlgeschlagen oder die Verbindung ist abgebrochen; beim Beenden des Spiels kann es kurz erscheinen | Bleibt es, melden |
| ` (recording)` / ` (Aufnahme läuft)` | Eine Aufzeichnung läuft | Am Ende `Aufnahme beenden` wählen |
| ` (recording failed)` / ` (Aufnahme fehlgeschlagen)` | Das Schreiben der Aufzeichnung ist fehlgeschlagen (zum Beispiel Platte voll) | Speicherplatz schaffen, dann `Aufnahme starten` |

`Diagnose öffnen` öffnet ein Fenster mit dem letzten Tick: eine Zeile je Ware jeder Insel, mit den Namen und Symbolen von Regionen und Waren, sobald der Katalog bereit ist, sonst mit ihren Nummern (GUIDs). Es folgt jedem neuen Tick und behält den letzten, wenn die Verbindung endet; Schließen lässt den Companion weiterlaufen. Das Spiel sendet Insel-, Routen- und Ordnernamen mit `_` statt eines Apostrophs oder eines Buchstabens wie ä, ö, ü oder ß; Censio zeigt sie, wie sie gesendet werden. `Beenden` funktioniert in jedem Zustand und beendet das Programm innerhalb von 2 Sekunden (5 Sekunden im lokalen Modus, der seinen Server stoppt).

#### Spielinstallation

Bei jedem Start sucht der Companion im Hintergrund Ihre Anno-117-Installation; das Ergebnis ist die Menüzeile `Spiel: …`. Er liest nur: Er schreibt nichts ins Spiel oder in die Registry. Die Suchreihenfolge:

1. Der in `gameFolder` genannte Ordner (Einstellungsfenster oder -datei). Ist er gesetzt, wird er verwendet und nichts anderes gesucht.
2. Die Einträge von Ubisoft Connect zu installierten Spielen (der Registrierungsschlüssel `HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Ubisoft\Launcher\Installs`, nur gelesen).
3. Der Standard-Spieleordner von Ubisoft Connect, `C:\Program Files (x86)\Ubisoft\Ubisoft Game Launcher\games`.

Eine Installation ist ein Ordner mit `maindata\config.rda` und `bin\win64\anno117.exe`. Steam wird nicht durchsucht: Bei einer Steam-Kopie oder einem Spiel in einem anderen Ordner den Ordner unter `Spielordner` angeben. In der Datei einen vollständigen Pfad mit verdoppelten Backslashes oder Schrägstrichen schreiben (`"C:/Games/Anno 117"`); Variablen wie `%USERPROFILE%` werden nicht aufgelöst. Ein falscher Ordner in den Einstellungen wird nie durch einen gesuchten ersetzt, damit Sie den Fehler sehen.

| Menütext | Was tun |
| -------- | ------- |
| `Spiel: wird gesucht` | Warten |
| `Spiel: Build <build> (Ubisoft Connect)` oder `(Einstellungsdatei)` | Nichts; gefunden. Der Build ist die Dateiversion von `anno117.exe` |
| `Spiel: Build unbekannt (…)` | Gefunden, aber die Programmdatei hat keine lesbare Version; nichts zu tun |
| `Spiel: nicht gefunden` | Den Ordner in den Einstellungen angeben |
| `Spiel: Ordner aus den Einstellungen nicht gefunden` | Den Pfad korrigieren |
| `Spiel: Ordner aus den Einstellungen ist kein vollständiger Pfad` | Den vollständigen Pfad schreiben, beginnend mit dem Laufwerksbuchstaben |
| `Spiel: Ordner aus den Einstellungen ist keine Anno-117-Installation` | Den Ordner angeben, der `maindata` und `bin` enthält |
| `Spiel: Einstellungsdatei ungültig` | Die Datei korrigieren; das Log nennt den Grund |

#### Spielkatalog

Nach der Spielsuche liest der Companion im Hintergrund die Namen von Regionen, Waren, Arbeitskräften und Gebäuden auf Englisch und Deutsch sowie die Symbole von Waren und Regionen aus Ihren eigenen Spieldateien (`maindata\config.rda`, `ui.rda`) und legt sie in `%LOCALAPPDATA%\Censio\Cache\catalog.bin` zwischen. Der nächste Start lädt den Cache in einem Moment, solange Spiel, Build und Companion unverändert sind; sonst extrahiert er neu. Der Cache enthält die Namen und Symbole Ihres Spiels und ist daher privat: Die Datei wird nie gesendet (Live-Senden lädt den Katalog auf Ihren eigenen Server hoch, *Weiterleitungsmodus*), und sie bleibt beim Entfernen des Companions, also den Ordner von Hand löschen. Die Tray-Zeile `Katalog: …` zeigt den Zustand:

| Menüzeile | Was tun |
| --------- | ------- |
| `Katalog: wird gelesen`, `wird geprüft`, `Namen werden extrahiert`, `Symbole werden extrahiert, <n> Einträge` | Warten |
| `Katalog: <n> Einträge` | Nichts; Namen und Symbole sind bereit |
| `Katalog: <n> Einträge, Symbole fehlgeschlagen` | Die Namen funktionieren; die Symbole ließen sich nicht lesen; der nächste Start versucht es erneut |
| `Katalog: <n> Einträge, nicht zwischengespeichert` | Funktioniert, aber der Cache ließ sich nicht schreiben (Platte voll, kein Zugriff); der nächste Start extrahiert neu |
| `Katalog: kein Spiel` | Keine Installation gefunden (*Spielinstallation*); Nummern bleiben Nummern |
| `Katalog: fehlgeschlagen` | Eine Spieldatei ließ sich nicht lesen, zum Beispiel nach einem Spiel-Update; das Log nennt die Art; mit dem Spiel-Build melden |

Eine Nummer, die der Katalog nicht benennen kann, bleibt eine Nummer; das Log listet solche GUIDs, nie einen Namen.

#### Aufzeichnen und Abspielen

Für Tests und Fehlerberichte kann der Companion festhalten, was das Spiel sendet, und es wieder abspielen. Eine Aufzeichnung lässt sich im Tray-Menü (`Aufnahme starten`, `Aufnahme beenden`) oder mit `Censio.Companion.exe --record` starten; ein Abspielen nur mit einem Schalter. Einen laufenden Companion zuerst schließen (`Beenden`): Ein zweiter Start endet sofort ohne Meldung.

- **Aufzeichnen.** Der Companion schreibt jede Verbindung in eine eigene Datei `recording-<yyyyMMdd-HHmmss>Z.jsonl` in `%LOCALAPPDATA%\Censio\Recordings` (`Aufnahmeordner öffnen`), angelegt, wenn die ersten Daten des Spiels eintreffen. Beim Aufzeichnen endet der Tooltip auf `(Aufnahme läuft)`. Eine Sitzung kann mehrere Dateien umfassen. `Aufnahme beenden` und `Beenden` schreiben, was noch wartet.
- **Abspielen.** `Censio.Companion.exe --replay <Datei> [--speed <Faktor>|max] [--server <Adresse> [--token-file <Datei>]]` spielt eine Aufzeichnung so ab, wie das Spiel sie gesendet hat, ohne die Pipe zu öffnen. `--speed` ist `max` oder eine Zahl von `0.1` bis `1000` (Standard: Echtzeit). Der Tooltip zeigt `Wiedergabe: Empfange Daten`, dann `Wiedergabe beendet`; ein Problem mit der Datei zeigt `Wiedergabefehler: <Grund>` (`file not found`, `not a recording`, `unsupported version`, `invalid line <n>`, `read failed`). Ohne Konsole die Windows-Taste + R drücken und die Zeile mit den vollständigen, in Anführungszeichen gesetzten Pfaden der exe und der Aufzeichnung eingeben. Im lokalen Modus sendet ein Abspielen ohne `--server` in den lokalen Server.
- **Ungültige Kommandozeile.** Ein unbekanntes Argument oder eine nicht erlaubte Kombination zeigt `Invalid command line`; der Companion zeichnet dann weder auf noch spielt er ab.

**Eine Aufzeichnung ist privat.** Sie enthält den Namen der Spielfigur (der Ihr echter Name sein kann), Inselnamen, die Namen Ihrer Handelsrouten und Ihre Wirtschaftsdaten, wie das Spiel sie gesendet hat. Sie bleibt auf Ihrem Computer, wird vom Programm nie gelöscht und nur gesendet, wenn Sie sie mit `--server` in einen Server abspielen. Eine rohe Aufzeichnung nicht öffentlich anhängen oder posten.

**Anonymisieren (Mitwirkende).** Wer eine Aufzeichnung als Test-Fixture committen will, anonymisiert sie zuerst mit dem Konsolenwerkzeug des Repositorys (es braucht einen Checkout und das .NET-SDK; die Aufzeichnung zuerst beenden): `dotnet run --project src/Censio.Anonymiser -c Release -- <Aufzeichnung> <Ausgabe>`. Die Ausgabe darf nicht existieren. Insel- und Figurennamen werden zu `Island <n>` und `Player <n>`, Mengen ändern sich um 1 % bis 20 %, und Zeiten rücken um 30 bis 365 Tage nach vorn; Struktur, Spielzeiten und GUIDs bleiben, ein Abspielen zeigt also dieselben Ticks. Fehler sind eine Zeile `Error: <Grund>` mit Exit-Code 1. Die Ausgabe vor dem Commit auf jeden Namen und jede Zahl prüfen, die Sie aus dem Spiel kennen.

**Eine Aufzeichnung an einen Server senden.** Um den Server ohne das Spiel auszuprobieren, eine Aufzeichnung mit `--server` in ihn abspielen. Die Aufzeichnung wird ein neues Profil `Replay <yyyy-MM-dd HH:mm:ss>` (jeder Lauf fügt eines hinzu; löschen unter *Verlauf und Löschen eines Profils*); ein Abspielen sendet keinen Katalog, Namen und Symbole brauchen also eine Live-Verbindung. Sie brauchen einen Server desselben Releases und eine Aufzeichnung (Ihre eigene, nur in Ihren eigenen Server abgespielt, oder eine anonymisierte Fixture wie `tests/Censio.Pipe.Tests/Fixtures/long-session.jsonl`). Ist das Token erforderlich, nennt `--token-file` eine Datei mit dem Token des Servers und sonst nichts (kopieren mit `docker cp censio:/config/ingest-token <Datei>`; privat halten):

```text
"C:\Users\<Sie>\Censio\Censio.Companion.exe" --replay "C:\Users\<Sie>\long-session.jsonl" --server ws://localhost:8080/ingest --token-file "C:\Users\<Sie>\censio-token.txt" --speed 10
```

`--server` nimmt eine `ws://`- oder `wss://`-Adresse; `--token-file` braucht `--server`, und beide brauchen `--replay`. Der Tooltip lautet `Wiedergabe: Verbinde mit Server`, `Wiedergabe: Empfange Daten` und am Ende `Wiedergabe beendet: <n> gesendet, <r> abgelehnt`; die Seiten füllen sich mit jedem Tick, und Sie wählen `Replay <Zeit>` im Profilschalter. Über `ws://` sind Token und Daten unverschlüsselt: außerhalb des eigenen Netzes `wss://` verwenden. Jeder Fehler beendet das Abspielen mit `Wiedergabefehler: <Grund>`:

| Grund | Bedeutung |
| ----- | --------- |
| `token file cannot be read` / `holds no valid token` | Die Datei fehlt oder ist nicht zugänglich, oder sie enthält kein Token aus 32 bis 1.024 sichtbaren ASCII-Zeichen |
| `server unreachable` | An der Adresse antwortet nichts als WebSocket, oder das TLS-Zertifikat wird nicht als vertrauenswürdig eingestuft |
| `token refused` | Das Token des Servers weicht ab oder die Datei enthält keines |
| `another Companion is connected` | Am Server ist ein Companion verbunden; ihn schließen und erneut ausführen |
| `server does not support contract version 4` | Server und Companion gehören zu verschiedenen Releases |
| `server does not answer`, `server connection lost`, `invalid server reply` | Der Server antwortete nicht innerhalb von 30 Sekunden, stoppte oder sendete etwas, das er nicht senden darf |

#### Lokaler Modus

Im lokalen Modus betreibt der Companion den Server in seinem eigenen Prozess, sodass die Seiten und der Verlauf kein Docker brauchen. Er ist nur für **Windows 11, 64 Bit** (unter Windows 10 weder unterstützt noch verweigert), braucht kein installiertes .NET, keine Administratorrechte und keine Firewall-Freigabe und ist standardmäßig aus. Die exe ist groß (etwa 230 MB), weil sie den Server enthält.

**Schritte.** `Einstellungen…`, `Lokal` unter `Modus`, optional einen anderen `Lokalen Port`, `Speichern`. Oder `%LOCALAPPDATA%\Censio\settings.json` bei geschlossenem Companion bearbeiten: `{ "mode": "local", "localPort": 5117 }`. Unter `Katalog: …` zeigt das Menü `Server: startet`, dann `Server: läuft unter http://localhost:<Port>/ (Profil Live)`; `Censio öffnen` öffnet dann die Seiten. Der Companion sendet seine Live-Daten unter dem aktiven Profil an seinen eigenen Server.

| Menüzeile | Bedeutung | Was tun |
| --------- | --------- | ------- |
| `Server: startet` | Der Server startet | Warten |
| `Server: läuft unter http://localhost:<Port>/` | Er läuft | Nichts |
| `Server: Port <Port> belegt` | Ein anderes Programm, ein eigenständiger `Censio.Server` oder der Companion eines anderen Windows-Benutzers hält den Port | Es schließen oder einen anderen `Lokalen Port` setzen |
| `Server: fehlgeschlagen` | Datenordner oder Datenbank sind nicht nutzbar, oder der Server stoppte | `Protokollordner öffnen`, das Log des Tages lesen; einen anderen Port versuchen |
| `Server: Einstellungen ungültig` | Eine Einstellung ist falsch (das Log nennt sie); es startet kein Server | Im Einstellungsfenster korrigieren |

**Der Server.** Er lauscht nur auf `127.0.0.1` und `[::1]`, über reines HTTP, und beantwortet nur Anfragen für die Hostnamen `localhost`, `127.0.0.1` und `[::1]`; jeder andere Host bekommt `400`, sodass eine Seite einer anderen Website Ihre Seiten nicht über Ihren Browser lesen kann. Das Ingest-Token ist erforderlich (es wird im Prozess übernommen); die Seiten brauchen keine Anmeldung. Seine Warnungen und Fehler gehen ins Log des Companions, nie das Token.

**Der Datenordner** ist `%LOCALAPPDATA%\Censio\Server` (Datenbank, Schlüsselring, Token), privat für Ihr Windows-Konto. Er bleibt beim Entfernen des Companions: Von Hand löschen, um Ihre Daten zu entfernen oder leer zu beginnen.

**Akzeptiertes Risiko.** Die Seiten brauchen keine Anmeldung: Jedes Programm und jeder andere angemeldete Windows-Benutzer auf demselben PC erreicht den Port, liest jedes Profil und löscht den Verlauf. Kein anderes Gerät Ihres Netzes erreicht den Server, und ohne das Token in Ihrem privaten Ordner kann nichts Daten senden. Den lokalen Modus nur auf einem PC verwenden, dessen Benutzern und Programmen Sie vertrauen.

#### Weiterleitungsmodus

Im Weiterleitungsmodus sendet der Companion, was das Spiel meldet, live an einen Server, der anderswo läuft, typischerweise das Docker-Image auf einem NAS oder Heimserver, und verbindet sich nach einem Server-Neustart oder einem Netzausfall von selbst neu. Er ist standardmäßig aus, braucht einen Server desselben Releases und funktioniert unter Windows 10 22H2 und Windows 11.

**Schritte.** Das Token des Servers holen (*Ingest-Endpunkt und Token*). Im Einstellungsfenster `Weiterleiten` wählen, die Adresse (`ws://<Host>:8080/ingest` oder `wss://…` hinter einem TLS-Reverse-Proxy) und das Token eintragen und `Speichern`. Von Hand in `settings.json`:

```json
{
  "mode": "forward",
  "serverAddress": "ws://nas:8080/ingest",
  "serverToken": "<das Ingest-Token des Servers>"
}
```

`serverToken` weglassen, wenn der Server das Token abgeschaltet hat. Unter `Katalog: …` zeigt das Menü `Server: verbinde`, dann `Server: verbunden (Profil Live)` (auch, solange das Spiel nicht läuft) und `Puffer: <n> wartend`. Das Spiel mit `/pipe` starten und einen Spielstand laden: Ticks, Handelsrouten und Sitzungsereignisse erreichen den Server der Reihe nach, und die Seiten zeigen sie live unter dem aktiven Profil.

| Menüzeile | Bedeutung | Was tun |
| --------- | --------- | ------- |
| `Server: verbinde` / `verbunden` | Verbindet / der Server hat den Companion akzeptiert | Nichts |
| `Server: nicht erreichbar, neuer Versuch` | Kein WebSocket an der Adresse: falscher Host, Port oder Pfad, der Server ist aus, oder ein nicht vertrauenswürdiges `wss://`-Zertifikat | Adresse und Server prüfen; der Companion versucht es weiter |
| `Server: antwortet nicht, neuer Versuch` | Keine Antwort innerhalb von 30 Sekunden | Den Server prüfen |
| `Server: Verbindung verloren, neuer Versuch` | Ein Server-Neustart oder Netzausfall | Nichts; er verbindet sich neu und sendet, was wartete |
| `Server: ungültige Antwort, neuer Versuch` | Der Server ist kein Censio-Server dieses Releases | Den Server prüfen |
| `Server: anderer Companion verbunden, neuer Versuch` | Der Server hält eine frühere Verbindung dieses Companions bis zu einer Minute lang, oder ein anderer Companion nutzt ihn | Warten; den anderen Companion schließen |
| `Server: Token abgelehnt` (kein neuer Versuch) | Der Server akzeptiert `serverToken` nicht | Das Token korrigieren und neu starten |
| `Server: unterstützt Vertragsversion 4 nicht, neuer Versuch` | Der Server gehört zu einem anderen Release | Den älteren von beiden aktualisieren; nach einem Update des Servers verbindet sich der Companion von selbst, ohne Neustart |
| `Server: Einstellungen ungültig` | Eine Einstellung ist falsch; das Log nennt sie | Sie korrigieren |

Der Companion versucht es nach 1, 2, 4, 8 und 16 Sekunden und dann alle 30 Sekunden; nach einer abgelehnten Vertragsversion wartet er schon ab der ersten Ablehnung 30 Sekunden. In einem Live-Lauf endet jede Zeile auf ` (Profil <Name>)`.

**Was gesendet wird.** Jeder Tick mit mindestens einer Insel, Handelsrouten, Sitzungsereignisse und der Pipe-Zustand, in der gelesenen Reihenfolge, dazu der Spielkatalog und die Symbole (unten). Es wird kein Figurenname gesendet; Inselnamen, die Wirtschaft und Handelsrouten schon, die Routen mit den Waren, die sie an einer Station laden und entladen (Ware und Richtung, nie Mengen). Ein Abspielen ohne `--server` bleibt offline.

**Der Puffer.** Solange der Server nicht erreichbar ist, warten Nachrichten in Dateien in `%LOCALAPPDATA%\Censio\Buffer`, überstehen `Beenden` und einen Neustart und werden nach dem Wiederverbinden, die ältesten zuerst, gesendet. Ticks und Sitzungsereignisse, die beim Aktualisieren des Companions warteten, werden mitgesendet; eine wartende Handelsrouten-Nachricht wird verworfen und gezählt, das Spiel sendet die Routen etwa alle zwei Minuten neu. Der Puffer hält höchstens `bufferHours` Stunden (24) und `bufferMegabytes` Megabyte (100); darüber hinaus werden die ältesten verworfen und gezählt (`Puffer: <n> wartend, <d> verworfen`), und der Verlauf zeigt eine Lücke, nie Nullen. Lässt sich der Ordner nicht beschreiben, endet die Zeile auf `, nicht auf Datenträger gespeichert`, und wartende Nachrichten gehen bei `Beenden` verloren. Der Puffer geht an den Server des Starts, der ihn sendet: Nach einer Änderung von `serverAddress` den Ordner vorher löschen, wenn der neue Server die alten Nachrichten nicht bekommen soll. Der Ordner bleibt beim Entfernen des Companions.

**Der Katalog und die Symbole.** Sobald der Katalog bereit ist, sendet ihn der Companion an den Server (Weiterleitungs- und lokaler Modus), sodass die Seiten Namen und Symbole statt `Region <Nummer>` und `Ware <Nummer>` zeigen. Er sendet nur, was dem Server fehlt (erkannt an einem Hash), und loggt `Catalog sent to the server` oder `Catalog already on the server`. Ein Abspielen sendet keinen Katalog: Namen und Symbole kommen nur von einer Live-Verbindung eines Companions mit installiertem Spiel. Katalog und Symbole warten nie im Puffer.

**Die Datei enthält eine Zugangsberechtigung.** `settings.json` enthält das Token im Klartext und `profiles.json` Ihre Profilnamen: beide privat halten, nie weitergeben oder anhängen. Der Companion loggt nie das Token, die Adresse oder einen Profilnamen.

**Akzeptiertes Risiko.** Über `ws://` sendet der Companion das Token bei jedem Start und jedem neuen Versuch unbeaufsichtigt unverschlüsselt an jeden Host, der auf `serverAddress` antwortet; ein Name ohne Domain (etwa `nas`) kann von jedem Gerät des Netzes beantwortet werden. `wss://` oder ein vertrauenswürdiges Netz verwenden, wenn der PC Ihr Heimnetz verlässt. Auch die Daten laufen unverschlüsselt durch das Netz.

### Aus dem Quellcode bauen

Um einen Stand des Repositorys auszuführen, der nicht veröffentlicht ist, ihn aus einem Checkout bauen, mit den Befehlen im Wurzelordner. In den `docker run`-Befehlen dieses Handbuchs `--pull never` ergänzen und den lokalen Namen `censio` statt `networlddev/censio:latest` verwenden.

**Das Server-Image** braucht Docker 23 oder neuer mit BuildKit und Zugriff auf `mcr.microsoft.com`:

```text
docker build -f src/Censio.Server/Dockerfile -t censio .
```

Der Build stempelt die Version `0.0.0`; eine andere als semantische Version mit `--build-arg VERSION=1.2.3` übergeben (alles andere scheitert mit `VERSION is not a semantic version`). Starten; `--pull never` lässt Docker den Start verweigern, wenn der Build gescheitert ist, statt ein fremdes Image namens `censio` zu laden:

```text
docker run -d --name censio --pull never -p 8080:8080 -v censio-config:/config censio
```

`/health` antwortet dann `Healthy`, und die Startseite zeigt `Version 0.0.0`.

**Der Companion** braucht das .NET-11-SDK (11.0.100 oder ein späterer Patch- oder Feature-Band) und Zugriff auf `nuget.org`, auf jedem Betriebssystem, das das SDK unterstützt; nur das Ausführen braucht Windows 10 22H2 oder Windows 11, x64. Der Befehl verwendet die Schalter des Release-Builds und schreibt `Censio.Companion.exe` nach `publish`:

```text
dotnet publish src/Censio.Companion/Censio.Companion.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=embedded -p:PublishDocumentationFile=false -p:PublishReferencesDocumentationFiles=false -o publish
```

## Weboberfläche

Die Seiten stehen in einem Rahmen: eine Kopfleiste mit der Navigationsschaltfläche, dem Namen `Censio`, dem Profilschalter, dem Sprachschalter und dem Designschalter und links eine Navigation mit `Regionen`, `Waren` und `Handelsrouten`. Zwischen `Regionen` und `Waren` führt die Navigation jede Region des angezeigten Profils auf; ein Klick auf den Namen einer Region öffnet oder schließt ihre Einträge `Inseln`, `Warenbilanz`, `Effizienz`, `Wirtschaft` und `Arbeitskräfte`, und die Gruppe der angezeigten Region ist offen. Nur Desktop-Browser; die Seiten laden alles vom Server selbst.

![Die Seite der Beispielinsel Example Island: die Warentabelle mit Produktion, Verbrauch, Delta, Trend, Gebäuden und Produktivität über dem Übersichtsdiagramm ihrer Gebäude, produzierten Waren und Waren im Defizit, im hellen Design mit englischen Texten.](images/web-island-goods.png)

*Beispieldaten, aktuelle Entwicklungsversion.*

- **Startseite.** `Startseite` erklärt, was Censio zeigt, und führt über drei Karten zu `Regionen`, `Waren` und `Handelsrouten`. Unter `Neueste Daten` zeigt sie das Profil mit den neuesten Daten: seinen Namen, `Stand: <Zeit>` und die Summen für `Regionen`, `Inseln`, `Gebäude` und `Waren im Defizit`, aktualisiert ohne Neuladen. Bis ein Companion Daten gesendet hat, zeigt sie `Noch keine Daten.` und den Link `So richten Sie den Companion ein` zu dieser Anleitung. `Waren im Defizit` zählt eine Ware einmal für jede Insel, der sie fehlt, summiert über alle Inseln und Regionen, sodass eine Ware mehrfach zählen kann. Ein Defizit, das Handelsrouten decken (siehe *Regionen und Inseln*), zählt nicht.
- **Design und Sprache.** Die Seite startet hell; die Designschaltfläche wechselt sofort. Die Seite ist deutsch, wenn Ihr Browser eine deutsche Variante vor Englisch einordnet, sonst englisch; die Sprachschaltfläche ändert sie. Ihre Auswahlen (Design, Sprache, Diagrammzeitraum und Zeitachse) werden ein Jahr lang in den Cookies `censio-theme`, `censio-language`, `censio-chart-range` und `censio-chart-axis` gespeichert; sie enthalten keine personenbezogenen Daten.
- **Regionen und Inseln.** Die Regionsübersicht zeigt die Regionen des Profils mit den neuesten Daten. Eine Region öffnet ihre Inselliste, eine Insel ihre Warentabelle mit Produktion, Verbrauch, Delta (rot bei einem Defizit ohne Hinweis, grün bei Überschuss), Trend, Gebäuden und Produktivität. Mit Handelsrouten hat die Inselliste eine letzte Spalte `Handelsrouten` mit der Zahl der Routen, die an jeder Insel halten, verlinkt mit ihrer Liste auf der Inselseite; die Warentabelle hat eine Spalte `Geliefert von`, die zu einer Ware im Defizit die Routen nennt, die sie auf der Insel entladen, und die Inseln, auf denen sie sie laden, jede dem Server bekannte mit einem Link auf ihre Inselseite (`Keine Route`, wenn keine liefert), und eine Spalte `Geliefert an`, die unabhängig vom Saldo die Routen nennt, die die Ware auf der Insel laden, und die Inseln, auf denen sie sie entladen (eine leere Zelle heißt, dass keine Route sie dort lädt); und unter der Tabelle listet ein Abschnitt `Handelsrouten` die dort haltenden Routen, jede mit allen Waren, die sie führt, auch denen, die sie nur auf anderen Inseln lädt oder entlädt. Ein Routenname öffnet die Seite `Handelsrouten` mit dieser Route hervorgehoben. Dass eine Route eine Ware liefert, heißt nicht, dass sie genug bringt, und dass eine Route eine Ware mitnimmt, heißt nicht, dass sie den ganzen Überschuss abholt. Ein Defizit ist gedeckt, wenn der Überschuss der Inseln, von denen Routen die Ware bringen können, direkt oder über weitere Inseln, es vollständig deckt; jede Einheit Überschuss zählt einmal, und wo sich mehrere Inseln einen Überschuss teilen, ist eine nur gedeckt, wenn sie ihren ganzen Bedarf bekommt, wie auch immer der Überschuss verteilt wird, um so viel wie möglich zu liefern. Ein gedecktes Defizit behält seine Zahl in der normalen Textfarbe, mit `Durch Handelsroute gedeckt` darunter, und die Zahlen `Waren im Defizit` lassen es aus. Der Hinweis vergleicht nur Produktion und Verbrauch: Das Spiel sendet keine Mengen, die Schiffe können also trotzdem zu wenig bringen. Es zählen die zuletzt empfangenen Handelsrouten, wie alt sie auch sind. Ein ungedecktes Defizit zeigt unter seiner Zahl, ebenfalls in der normalen Textfarbe, `Bei voller Produktion ausreichend`, wenn die Produktion der Insel bei voller Leistung mindestens sowohl ihren momentanen Verbrauch als auch ihren Verbrauch bei voller Leistung erreicht. Die volle Produktion ist der Wert, den die Seite `Effizienz` als `Optimale Produktion` zeigt. Dieser Hinweis braucht keine Handelsrouten. Er nennt keine Ursache, etwa ein volles Lager oder fehlende Rohstoffe oder Arbeitskräfte (das Spiel sendet keine), verspricht nicht, dass das Defizit endet, und kann von einer Aktualisierung der Statistik zur nächsten erscheinen und verschwinden. Ein solches Defizit zählt weiter in `Waren im Defizit`, sodass eine Zahl höher sein kann als die Zahl der roten Zeilen, und `Geliefert von` zeigt weiter `Keine Route`, wenn keine Route die Ware liefert. Die Namen kommen aus dem Katalog des Spiels in Ihrer Sprache; ohne Katalog heißt eine Region `Region <Nummer>` und eine Ware `Ware <Nummer>`. Jede Seite zeigt `Stand: <Zeit>` und ein Banner, solange der Companion nicht verbunden ist, das Spiel nicht läuft oder die Statistik nicht gelesen werden kann. Die Seiten aktualisieren sich ohne Neuladen und zeigen `Noch keine Daten.`, bis ein Companion Daten gesendet hat.
- **Warenbilanz.** Der Link `Warenbilanz` auf der Inselliste einer Region oder der Eintrag in der Gruppe der Region in der Navigation listet jede Ware, an der eine Insel Mangel hat oder Überschuss, mit Produktion, Verbrauch und Delta der Region, einem Status und den Inseln im Defizit und im Überschuss. `Defizit`: Der Region als Ganzes fehlt die Ware. `Ausgleichbar`: Eine Insel hat ein Defizit, aber das Delta der Region liegt nicht unter null. `Überschuss`: Keine Insel hat ein Defizit. Sie zählt jede Ware einmal je Region und beachtet keine Handelsrouten, daher können ihre Zeilen von den Zahlen `Waren im Defizit` abweichen, die je Insel addiert werden und gedeckte Defizite auslassen. Die Felder `Status` und `Waren` grenzen die Liste ein; mehrere Werte eines Felds listen die Waren jedes von ihnen (anders als bei `Handelsrouten`, wo eine Route alle erfüllen muss), und die Filter durchsuchen alle Waren, nicht nur die 500 angezeigten. `Filter zurücksetzen` entfernt sie, ebenso ein Neuladen der Seite.
- **Effizienz.** Der Link `Effizienz` auf der Inselliste oder der Navigationseintrag zeigt die Produktivität der Region und jeder Insel (gewichtet nach Gebäudezahl) und je Ware und Insel die Produktion gegen die perfekte Produktion, die das Spiel meldet, in Prozent, die niedrigste zuerst. Sie kann 100 % übersteigen. Die Felder `Waren` und `Inseln` grenzen die Warentabelle ein; mehrere Werte eines Felds listen die Zeilen jedes von ihnen (anders als bei `Handelsrouten`), und die Filter durchsuchen alle Zeilen, nicht nur die 500 angezeigten. `Inseln` grenzt auch die Inseltabelle ein; kein Filter ändert eine Zahl oder die Produktivität der Region. `Filter zurücksetzen` entfernt sie, ebenso ein Neuladen der Seite.
- **Wirtschaft.** Der Link `Wirtschaft` auf der Inselliste oder der Navigationseintrag zeigt Unterhalt, Einkommen und Gewinn der Region und jeder Insel und je Ware und Insel, den größten Verlust zuerst. `Gewinn` ist der Wert, den das Spiel meldet. Die Felder `Waren` und `Inseln` wirken wie bei `Effizienz`: Mehrere Werte eines Felds listen die Zeilen jedes von ihnen (anders als bei `Handelsrouten`), alle Zeilen werden durchsucht, `Inseln` grenzt auch die Inseltabelle ein, die Summe der Region bleibt, und `Filter zurücksetzen` oder ein Neuladen der Seite entfernt sie.
- **Arbeitskräfte.** Der Link `Arbeitskräfte` auf der Inselliste oder der Navigationseintrag zeigt je Insel und Arbeitskraftart die Mengen, die das Spiel je Produktionseintrag meldet; eine Zelle auswählen, um die Waren zu sehen, aus denen sie stammt.
- **Warensuche.** `Waren` zeigt jede Ware des letzten Ticks (höchstens 500 auf einmal) als Kachel mit ihrem Symbol; in `Waren suchen` tippen, um nach englischem oder deutschem Namen zu filtern. Die Zahl der passenden Waren steht neben dem Feld, und die Schaltfläche im Feld (`Suche leeren`) leert es. Eine Kachel auswählen, um die Seite der Ware zu öffnen. Die Seite einer Ware zeigt je Region die Inseln, die sie führen, mit Produktion, Verbrauch, Delta und Gebäuden, und, bei einer Ware in zwei oder mehr Regionen, eine `Gesamt`-Zeile. Das gedeckte oder bei voller Produktion ausreichende Defizit einer Insel ist wie auf der Inselseite gekennzeichnet.
- **Handelsrouten.** `Handelsrouten` listet die Routen des Profils mit Schiffen, verlorenen Schiffen, Problemen, Stationen und Waren; Routen mit Problemen stehen zuerst. Oben stehen die Zahl der Routen und die Zahl der Routen mit Problemen, letztere rot, wenn sie über 0 liegt. Das Spiel sendet die ganze Menge etwa alle zwei Minuten; die Seite zeigt die neueste Menge unter ihrem eigenen `Stand:`. Drei Felder grenzen die Liste ein: `Ordner`, `Stationen` und `Waren`. Ein Ordner listet genau seine eigenen Routen (`Albion` listet nicht `Albion > Latium`), und eine Route erscheint nur, wenn sie an allen gewählten Stationen hält und alle gewählten Waren lädt oder entlädt. Die Spalte `Waren` nennt jede Ware, die eine Route an irgendeiner Station lädt oder entlädt, auch solange ein Filter gesetzt ist; eine Ware öffnet ihr Ergebnis in der Warensuche. In den Stationen öffnet ein Inselname die Seite dieser Insel; eine Insel, die der Server nicht kennt, bleibt reiner Text, auf einer Inselseite auch die angezeigte Insel. Jedes Feld nimmt Texteingaben an, und `Filter zurücksetzen` entfernt alle Filter. Die Filter bleiben, während sich die Daten aktualisieren; ein Neuladen der Seite zeigt alle Routen. Welche Routen eine Ware liefern, zeigen die Inselseiten (oben).
- **Nur die neuesten Daten.** Kennzahlen und Warentabellen stammen aus dem letzten Tick des Profils. Eine Insel ohne Werte zeigt `–`, nie null. Nach dem Laden eines Spielstands sendet das Spiel zuerst einen Tick ohne Werte; die Kennzahlen kehren mit dem nächsten Tick zurück, der welche hat.
- **Trendspalte.** Die Warentabelle und die Inselliste haben eine Spalte `Trend`: eine kleine Linie und ein Pfeil (`↑` steigend, `↓` fallend, `→` stabil) der letzten 4 Stunden bis zum letzten Tick, höchstens die neuesten 240 Punkte. Eine Zeile mit weniger als zwei Werten zeigt `–`.
- **Diagramme.** Der Name einer Ware in der Warentabelle öffnet ihre Seite mit zwei Diagrammen, `Diese Insel` und `Alle Inseln der Region`, jeweils mit `Produktion`, `Verbrauch` und `Delta`; die Seite einer Insel zeigt an ihrem Ende ein Diagramm mit `Gebäude`, `Produzierte Waren` und `Waren mit negativem Delta` (jedes negative Delta, ob gedeckt oder nicht). Zeitraum (`Letzte Stunde`, `Letzte 24 Stunden`, `Letzte 7 Tage`, `Gesamt`) und Zeitachse (`Echtzeit` oder `Spielzeit`) lassen sich wählen. Die Zeitachse ist standardmäßig `Spielzeit`: Sie lässt bei einer Spielpause keine Lücke und hat keine Zeitbeschriftung. Der Zeitraum zählt auf beiden Achsen die Echtzeit. Ein Diagramm zeigt höchstens die neuesten 2.880 Punkte. Eine Linie wird unterbrochen, nie auf null gezogen, wo ein Wert fehlt oder mehr als 15 Minuten in der Zeit der gewählten Achse vergehen. `Letzte 7 Tage` und `Gesamt` zeigen einen Punkt je Stunde (`Stundenmittel`). Über einen Punkt zu fahren zeigt seine Zeit und Werte, auf `Spielzeit` auch seine Spielzeit; sie ist nicht die gespielte Zeit, die das Spiel für einen Spielstand zeigt. Nach dem Laden eines älteren Spielstands zeigt `Spielzeit` die Durchläufe nacheinander mit einer kurzen Lücke dazwischen und den aktuellen am rechten Ende; die Breite einer Lücke auf dieser Achse sagt nicht, wie viel Spielzeit fehlt.
- **Profilschalter.** Er listet bis zu 100 Profile nach Namen und öffnet die Regionsübersicht des Profils; die Adresse einer Seite enthält ihr Profil.
- **Keine Anmeldung.** Jeder, der den Server erreicht, liest alle gespeicherten Profile samt Insel-, Routen- und Ordnernamen und die Symbole unter `/icons/`. Beschränken Sie, wer den Port erreicht (*Netzwerk und TLS*).

## Verlauf und Löschen eines Profils

- **Aufbewahrung.** Ein Tick bleibt 7 Tage so erhalten, wie er empfangen wurde. Danach fasst der Server die Ticks jeder ganzen UTC-Stunde zu einem Stundenpunkt des Profils zusammen (die Summen und Anzahlen je Insel und Ware, sodass Mittelwerte gezeigt werden können) und entfernt sie; Stundenpunkte bleiben ohne Begrenzung. Die Stunde des letzten Ticks eines Profils wird nie zusammengefasst. Der Job läuft einmal beim Start und dann jede Stunde, ohne die Daten des Companions zu blockieren. Ein Abspielen behält die Zeiten der Aufzeichnung, eine alte Aufzeichnung wird also beim nächsten Lauf zusammengefasst. Die Datenbankdatei schrumpft nie: Freigewordener Platz wird wiederverwendet. Eine zusammengefasste Stunde der Testaufzeichnung des Repositorys braucht etwa 5 % des Platzes ihrer Ticks.
- **Löschen.** Die Regionsübersicht eines Profils (`/profiles/<Profil>/regions`, über den Profilschalter erreichbar) hat unter ihrer Tabelle die Schaltfläche `Verlauf löschen`. Der Dialog `Verlauf löschen?` entfernt das Profil mit allem, was der Server davon hält (Regionen, Inseln, Waren, Handelsrouten und Verlauf), ohne Sicherung; Katalog, Symbole und die anderen Profile bleiben. Ein Companion, der noch unter dem gelöschten Profil sendet, legt es wieder an. Ein Companion mit dem Ingest-Token kann den Verlauf eines Profils auch löschen, wenn Sie das Profil in seinem Einstellungsfenster mit gesetztem Kästchen `Auch seinen Verlauf auf dem Server löschen` löschen; dann schützt allein das Token.
- **Wer löschen darf.** Es gibt keine Anmeldung, deshalb funktioniert die Schaltfläche nur auf einer Seite, die Sie über die IP-Adresse geöffnet haben (zum Beispiel `http://192.168.1.10:8080/`), als `localhost` oder über einen Hostnamen, den `AllowedHosts` auflistet (`-e ALLOWEDHOSTS="nas;censio.example.com;127.0.0.1"`); sonst ist sie deaktiviert. Das hindert die Seite einer anderen Website (DNS-Rebinding) am Löschen. Das Auflisten von Namen schaltet auch die Host-Filterung für jede Anfrage ein (jeder andere Host bekommt `400`), also jeden Namen und jede Adresse auflisten, unter der der Server erreicht wird, auch `127.0.0.1` für die Gesundheitsprüfung des Images. Hinter einem Reverse-Proxy den Host des Clients durchreichen (`proxy_set_header Host $host;` in nginx) und den Proxy nur seine eigenen Namen beantworten lassen. Wer den Server über seine Adresse erreicht, kann trotzdem den Verlauf jedes Profils löschen, also beschränken, wer den Port erreicht.
- **Aufräumen.** Ist ein Profil weg, entfernt der Server seine Zeilen und räumt sie aus der Datenbankdatei; das Log sagt `The history of a profile was deleted.` und `The deleted history was cleared from the database file.`, nie einen Profilnamen.

## Daten und Logs

**Server.** Das Datenverzeichnis ist im Docker-Image `/config`: Data-Protection-Schlüssel (unverschlüsselt), das Ingest-Token (außer `CENSIO__INGEST__TOKENFILE` ist gesetzt) und die SQLite-Datenbank `censio.db` (ein anderer Pfad: `CENSIO__DATABASE__FILE`). Die Datenbank enthält Profil-, Insel-, Handelsrouten- und Ordnernamen, die privat sind; der Server legt sie nur für ihren Besitzer lesbar an. Er speichert jeden Tick, jede Handelsrouten-Nachricht, jeden Katalog und jedes Symbol, bevor er es bestätigt, und sie wächst um etwa 77 KB je echtem Tick (etwa 55 MB am Tag bei einem Tick alle zwei Minuten), bis alte Ticks zusammengefasst werden (*Verlauf und Löschen eines Profils*). Beim Start stellt er den letzten Stand jedes Profils wieder her (`Profiles restored from the database: <n>.`). Lässt sich die Datenbank nicht verwenden, stoppt der Server mit Exit-Code 1 und einer Zeile, die den Grund nennt (von einer neueren Version geschrieben, keine Censio-Datenbank, nicht zu öffnen, zu beschreiben oder zu aktualisieren). Eine Sicherung ist eine Kopie von `censio.db`, die bei gestopptem Server gemacht wird, privat und auf einem lokalen Datenträger bleibt. Der Server loggt auf die Konsole (`docker logs censio`), in UTC, und nie ein Token oder einen Namen.

**Companion.** Er legt seine Daten unter `%LOCALAPPDATA%\Censio` ab, alle privat für Ihr Windows-Konto und beim Entfernen des Companions behalten, also löschen Sie, was Sie nicht mehr wollen, von Hand:

- `settings.json` (enthält das Ingest-Token im Klartext) und `profiles.json`.
- `Cache\catalog.bin`: der Katalog-Cache (*Spielkatalog*).
- `Recordings`: Aufzeichnungen, nur solange eine läuft (*Aufzeichnen und Abspielen*).
- `Buffer`: Live-Nachrichten, die auf den Server warten, mit Inselnamen und Wirtschaft, nie das Token (*Weiterleitungsmodus*).
- `Server`: Datenbank, Schlüsselring und Token des lokalen Servers (*Lokaler Modus*).
- `Logs`: eine Datei je Tag, `companion-<yyyyMMdd>.log` (ab 10 MiB in `-2.log` fortgesetzt); die 10 neuesten bleiben. `Protokollordner öffnen` öffnet ihn.

Das Log enthält den Start, Wechsel des Verbindungszustands, Aufzeichnungs- und Abspielereignisse, die Ergebnisse von Spielsuche und Katalog, Einstellungsprobleme, Ereignisse des Live-Sendens und des lokalen Servers, aber keine Spieldaten, kein Token, keine Adresse und keinen Namen. Der Spielordner und ein Fehlertext können einen Dateipfad und damit Ihren Windows-Benutzernamen enthalten: ein Log vor dem Weitergeben prüfen. Nur wenn Sie `Mit Windows starten` einschalten, schreibt der Companion den dort beschriebenen Registrierungswert; ins Spiel schreibt er nie.

## Fehlerbehebung

Die [README](../README.md#fehlerbehebung) hat eine Tabelle der häufigsten Probleme. Für den Rest:

- Der Tooltip (`Warte auf Spiel`, `Pipe belegt`, …): *Verbindung zum Spiel*. `Spiel: …`: *Spielinstallation*. `Katalog: …`: *Spielkatalog*.
- `Server: …`: die Tabellen von *Lokaler Modus* und *Weiterleitungsmodus*. `Wiedergabefehler: <Grund>`: *Aufzeichnen und Abspielen*.
- Die Seiten zeigen `Noch keine Daten.` oder `Region <Nummer>` und `Ware <Nummer>` ohne Symbole: *Weboberfläche* und *Der Katalog und die Symbole*. `Verlauf löschen` deaktiviert: *Verlauf und Löschen eines Profils*.
- Der Server stoppt beim Start mit Exit-Code 1: `docker logs censio` lesen; *Datenverzeichnis und NAS-Hosts*, *Ingest-Endpunkt und Token* und *Daten und Logs* nennen die Ursachen.
- Der Companion zeigt `Server: Token abgelehnt`, nachdem Sie den Container neu erstellt haben: Der Container lief ohne `-v` oder das Volume wurde gelöscht, sodass der Server ein neues Token erzeugt hat. Es lesen (`docker exec censio cat /config/ingest-token`) und im Einstellungsfenster eintragen.

## Probleme melden

Ein GitHub-Issue mit der Vorlage [Bug report](../.github/ISSUE_TEMPLATE/bug_report.md) auf `https://github.com/LarsLaskowski/Censio/issues/new/choose` öffnen. Angeben:

- die Version: die Startseite (`Version <version>`) oder das Tray-Menü des Companions;
- wie Sie ihn betreiben: Ihren `docker run`-Befehl (ohne Geheimnisse und private Pfade) oder wie Sie den Companion gestartet haben, und Ihr Host-Betriebssystem;
- das Log: einen Auszug aus `docker logs censio` (Token und Geheimnisse schwärzen); beim Companion die Logdatei des Tages (`Protokollordner öffnen`). **Das Log vor dem Weitergeben auf Ihren Windows-Benutzernamen prüfen.**

Nie eine rohe Aufzeichnung, den Katalog-Cache oder die Einstellungsdatei an ein Issue anhängen: Sie enthalten private Namen, Spieldaten oder das Token. Stattdessen das Problem und den Tooltip beschreiben und die Datei behalten, bis ein Maintainer fragt, wie man sie übergibt. Ein Screenshot des Diagnosefensters zeigt Ihre Inselnamen: sie vorher verbergen.

Eine Sicherheitslücke privat melden, wie [SECURITY.md](../SECURITY.md) es beschreibt, nie in einem öffentlichen Issue.
