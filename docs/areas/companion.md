# Companion

## Scope

The Companion process on Windows: its tray icon, tooltip and menu, how it exits, how many instances run, the
version it shows, its command line (recording the pipe, replaying a recording and sending it to a server), starting and stopping a recording
from the menu, the optional start with Windows, the menu entries for the settings window and the diagnostics window, the game installation line, the folders it opens, its settings file, the language of its texts, the entries of local mode, and the release ZIP it ships in. The settings window is in [`companion-settings.md`](companion-settings.md), the profiles in [`companion-profiles.md`](companion-profiles.md), every text in both languages in [`companion-texts.md`](companion-texts.md), the diagnostics window in [`companion-diagnostics.md`](companion-diagnostics.md) and the log file in [`companion-log.md`](companion-log.md). Local mode itself (the hosted server) is in [`local-mode.md`](local-mode.md). The user who starts the Companion relies on it.

## Behavior

### Tray icon and menu

- Started, the Companion shows one icon in the notification area. It opens no window until `Settings…` or `Open diagnostics` is chosen, and shows a taskbar button only while the diagnostics window or the settings window is open. A notification of the icon appears only for a profile hint ([`companion-profiles.md`](companion-profiles.md), *Notice*).
- The *status text* is the state of the pipe connection ([`pipe-connection.md`](pipe-connection.md), *States*): `Waiting for game`, `Connected`,
  `Receiving`, `Pipe busy`, `Protocol mismatch` or `Error`; before the first attempt it reads `Waiting for game`. In a
  replay it is the replay's text (*Replay*), with an invalid command line `Invalid command line`.
- The tooltip reads `Censio Companion: <status text>`. Once a tick has closed it has a second line,
  `Last tick: <time>, <n> islands` (`1 island` for one), where `<time>` is the receive time of the latest closed tick
  of this run, live or replayed: in local time as `HH:mm:ss` when its local date is today's, otherwise as
  `yyyy-MM-dd HH:mm:ss`; a time less than one day from the ends of the representable range (possible in a recording)
  is shown in UTC as `yyyy-MM-dd HH:mm:ssZ`. Before the first tick there is no second line. A tick closes by the rules
  of [`pipe.md`](pipe.md) (*Closing a tick*), so `Receiving` can show before the first last tick. The last tick stays when the connection ends, until a new tick arrives. The tooltip
  is cut to 127 characters, the limit of the tray icon; the longest English text the Companion builds is 109 and the longest German one 126 ([`companion-texts.md`](companion-texts.md), *Where the texts come from*).
- The tooltip follows the state, the recording and the last tick without any action by the player, and the date of
  the last tick is re-evaluated at the next local midnight. At most one tooltip update waits for the tray at a time
  and it shows the latest state. The tooltip shows no cause.
- The status text ends with ` (recording)` while the Companion records and with ` (recording failed)` after the
  recording failed (*Recording*); it shows neither while no recording runs.
- The icon follows the state with four looks that differ in colour and shape: a grey ring (*waiting*) for `Waiting
  for game`, `Connected` and `Pipe busy`; a green filled circle (*receiving*) for `Receiving`; a red filled triangle
  (*problem*) for `Protocol mismatch`, `Error` and an invalid command line; a blue square with a white `i` (*notice*) while a profile notice is pending, which wins over *waiting* and *receiving* but not over *problem* (`TraySnapshot.LookWith`), refreshed on `PendingNoticeChanged`. In a replay the icon follows the replayed
  state, shows *waiting* after `Replay finished` and *problem* after `Replay error`.
- The context menu holds, top to bottom: `Status: <status text>` (greyed out), `Last tick: <time>, <n> islands` or
  `Last tick: none` (greyed out), `Game: <state>` (greyed out), `Catalog: <state>` (greyed out), in local mode `Server: <state>` (greyed out, [`local-mode.md`](local-mode.md), *Menu*) and in forward mode `Server: <connection state>` (greyed out, [`live-sending.md`](live-sending.md), *Reconnect*), where live data is sent `Buffer: <n> waiting[, <d> dropped][, not saved to disk]` (greyed out, directly below the `Server:` line, [`live-buffer.md`](live-buffer.md), *Menu line and dropped messages*), a separator, in local mode `Open Censio`, then the pending notice about the profile (enabled, [`companion-profiles.md`](companion-profiles.md), *Notice*; a click opens the settings window), then `Settings…`, `Open diagnostics`, `Start recording` or `Stop recording`, `Open recordings folder`, `Open
  log folder`, a separator, `Version <version>` (greyed out, nothing happens on click), a separator and `Exit`. The
  values are current each time the menu opens. In a live run each `Server:` line ends with ` (profile <name>)`, the active profile's name in full ([`companion-texts.md`](companion-texts.md)); an `&` in a menu text is shown as typed. `Settings…` and `Open diagnostics` are enabled in every mode (live, `--record`, replay and an invalid command line); `Settings…` opens the settings window ([`companion-settings.md`](companion-settings.md)); `Start recording` is greyed out in a replay and with an invalid command
  line. The menu is light, also with Windows in dark mode.
- The `Game:` entry shows the state of the search for the game installation: `Game: searching`, `Game: build <build>
  (Ubisoft Connect)` or `(settings file)`, `Game: not found`, `Game: folder in settings not found`, `Game: folder in
  settings is not a full path`, `Game: folder in settings is not an Anno 117 installation` or `Game: settings file
  invalid`. The search, its order and the texts are in [`game-installation.md`](game-installation.md); it runs in the
  background in every mode and the menu never waits for it. The diagnostics window does not show the line.
- The `Catalog:` entry, directly below `Game:`, shows the state of the game catalog ([`game-catalog.md`](game-catalog.md)):
  `Catalog: reading` (also while the game search runs), `Catalog: checking`, `Catalog: extracting names`, `Catalog:
  extracting icons, <n> entries` (the names are shown), `Catalog: <n> entries` (`n` in decimal digits without grouping,
  also `1 entries`; also after a cache load), `Catalog: <n> entries, icons failed`, `Catalog: <n> entries, not cached`
  (names and icons are used, the cache could not be written), `Catalog: no game` (the search found no installation, or
  ended in a settings error) or `Catalog: failed`. The catalog is loaded from the cache or built in the background at
  every start in every mode, the invalid command line included, and again when a check at a new pipe connection finds the
  game changed; neither the menu, the connection, the diagnostics window nor `Exit` waits for it, and `Exit` during an
  extraction or a cache write ends the process within 2 seconds as always (5 in local mode).
- `<version>` is the informational version the Companion was built with: `0.0.0` without a version, otherwise
  the build property `Version` exactly as passed.
- `Exit` removes the icon at once and ends the process with exit code 0 within 2 seconds in every connection state, in local mode within 5 seconds so that the server can stop ([`local-mode.md`](local-mode.md), *Stop*);
  the tray never waits for a pending pipe call, the disk, the log, the server or the browser. The recording and the profiles writer share one second to finish.
- When Windows Explorer restarts, the icon appears again once the notification area is back. Sign-out and
  shutdown end the Companion without a dialog.

### Language

- Every text of the tray menu, the tooltip, the settings window and the notifications is English or German
  ([`companion-texts.md`](companion-texts.md)). The settings key `language` (`en` or `de`) chooses; without a valid one the Windows display
  language decides (German for a German one, otherwise English). It is read at start and changes at once when the settings window saves another
  language. The diagnostics window, the log and the web pages keep their own language, and so do `Status:` and
  `Version <version>`.
- The German form of each menu entry: `Einstellungen…` (`Settings…`), `Censio öffnen` (`Open Censio`), `Diagnose öffnen`
  (`Open diagnostics`), `Aufnahme starten` and `Aufnahme beenden` (`Start recording`, `Stop recording`),
  `Aufnahmeordner öffnen` (`Open recordings folder`), `Protokollordner öffnen` (`Open log folder`) and `Beenden` (`Exit`); the ending of a `Server:` line is ` (Profil <name>)`.
- The German form of each tooltip and status text: `Warte auf Spiel` (`Waiting for game`), `Verbunden` (`Connected`),
  `Empfange Daten` (`Receiving`), `Pipe belegt` (`Pipe busy`), `Protokollkonflikt` (`Protocol mismatch`), `Fehler`
  (`Error`), the suffixes ` (Aufnahme läuft)` (` (recording)`) and ` (Aufnahme fehlgeschlagen)` (` (recording failed)`),
  `Ungültige Befehlszeile` (`Invalid command line`), `Letzter Tick: <time>, <n> Inseln` (`Last tick: <time>, <n> islands`; `1 Insel`
  for one) and `Letzter Tick: keiner` (`Last tick: none`). The tooltip starts `Censio Companion: ` in both languages.
  The replay, server, buffer, catalog and game lines are in [`companion-texts.md`](companion-texts.md).

### Command line

The Companion knows five switches for a player; the case of a switch does not matter. A sixth, `--restarted`, is the
Companion's own (below). A start without a switch behaves as
described in the other sections.

| Switch | Meaning |
| ------ | ------- |
| `--record` | Start with the recording on: record every connection to the pipe to a file until it is stopped from the menu or `Exit` (*Recording*) |
| `--replay <file>` | Do not open the pipe; feed the recording `<file>` through the pipe's reader and tick assembler (*Replay*) |
| `--server <address>` | With `--replay` only: send the replay to the server at the `ws://` or `wss://` address ([`replay-sending.md`](replay-sending.md)) |
| `--token-file <file>` | With `--server` only: the file that holds the ingest token the replay presents ([`replay-sending.md`](replay-sending.md), *Token file*) |
| `--speed <value>` | With `--replay` only: `max` (no pauses) or a factor from `0.1` to `1000`, written with a decimal point (`.`) also on a German Windows; default `1` (real speed) |

- Any other command line is invalid: an unknown argument, a switch given twice, `--speed` without `--replay`, a speed
  that is not `max` or a factor in that range, `--replay` without a file or with an empty one or with a switch in
  the place of the file, `--record` together with `--replay`, `--server` without `--replay` or together with `--record`,
  `--token-file` without `--server`, `--server` or `--token-file` without a value, with an empty one or with a switch in
  its place, and an address that is not an absolute `ws://` or `wss://` address with a host, or that holds a user name,
  a password or a fragment ([`replay-sending.md`](replay-sending.md), *Switches*). The tooltip reads `Censio Companion: Invalid command
  line`, the Companion neither records, replays nor opens the pipe, the icon shows the *problem* look, and the menu shows
  `Last tick: none` with `Start recording` greyed out; the folder entries, the log and `Exit` work as usual.
- In forward mode and in local mode a start without a switch and `--record` send the pipe's data live; `--replay` and an invalid command line open no live connection ([`live-sending.md`](live-sending.md), *Switching on*).
- The menu has the entries of *Tray icon and menu* with every switch.
- A start with a switch obeys *Single instance*: if a Companion already runs in the user session, the new one ends
  at once, so close the running one first.
- `--restarted` (the case does not matter) is the one argument the settings window gives the Companion's own exe when a
  saved setting needs a restart ([`companion-settings.md`](companion-settings.md), *Restart*). It stands alone (with any other argument the
  command line is invalid), the Companion then runs as without a switch, and it waits up to 10 seconds for the single
  instance of the Companion that is ending (*Single instance*).

### Recording

- A recording starts and stops from the menu. A start without `--record` begins with it off, and `--record` starts with
  it on, so the entry reads `Stop recording` from the start. The entry works in every connection state of the live
  Companion: `Start recording` makes the status text end with ` (recording)` and the entry read `Stop recording`;
  `Stop recording` removes the suffix and makes the entry read `Start recording`. Each click toggles. In a replay and
  with an invalid command line nothing records.
- While recording, the Companion reads the pipe as usual (the states are unchanged) and writes the frames of each
  connection to its own file in `%LOCALAPPDATA%\Censio\Recordings`. The folder is fixed; no part of it comes from
  the pipe or the command line. What is recorded, when a file is created and named, the file format, the write queue
  and its failures, a start in the middle of a connection and the privacy of a recording are in
  [`pipe-recording.md`](pipe-recording.md).
- A start while no connection is open (every state but `Connected`, `Receiving` and `Protocol mismatch`) shows
  ` (recording)` at once; the file follows with the first frame of the next connection. No folder or file is created
  while no recording runs or while no frame arrives.
- `Stop recording` writes the frames still waiting in the background and closes the file; the tray never waits for the
  disk. A new start can run while the stopped recording still writes.
- `Exit` ends the Companion as without a recording, within 2 seconds (5 in local mode) with exit code 0; the frames still waiting get
  the time [`pipe-recording.md`](pipe-recording.md) (*Writing*) states.
- If the recording fails, the status text ends with ` (recording failed)` and the entry reads `Start recording`. The
  connection is not affected. A new `Start recording` tries again with a new file and shows ` (recording)`. A stopped
  recording that fails while it writes its remaining frames is only logged: it changes neither the status text nor
  the entry.
- Recordings are never deleted by the Companion; the user deletes them.

### Folders

- `Open recordings folder` opens `%LOCALAPPDATA%\Censio\Recordings` and `Open log folder` opens
  `%LOCALAPPDATA%\Censio\Logs` in Windows Explorer, creating a missing folder first. Both folders are fixed. Explorer
  is started directly, never through the shell, from the Windows folder by its full path
  (`<Windows folder>\explorer.exe`) with the folder as its one argument, and only for a fully qualified folder path.
- The menu does not wait for the disk or for Explorer. If a folder cannot be created or opened, or is not a full path
  (local app data unresolved), a warning is logged and nothing else changes.
- In local mode the hosted server's data folder is `%LOCALAPPDATA%\Censio\Server` ([`local-mode.md`](local-mode.md), *Hosted server and its data*): fixed, without a menu entry, created by the server at its first start, private like the recordings folder, and kept when the Companion is removed.
- The live buffer lies in `%LOCALAPPDATA%\Censio\Buffer` ([`live-buffer.md`](live-buffer.md)): fixed, without a menu entry, created when live sending starts, private like the recordings folder, and kept when the Companion is removed.
- The profiles and the links of figures to them lie in `%LOCALAPPDATA%\Censio\profiles.json`
  ([`companion-profiles.md`](companion-profiles.md)): fixed, without a menu entry, written in the background after a
  change, private like the recordings folder, and kept when the Companion is removed.
- The catalog cache lies in `%LOCALAPPDATA%\Censio\Cache` (file `catalog.bin`, [`game-catalog-cache.md`](game-catalog-cache.md)):
  fixed, without a menu entry, created at the first write, private like the recordings folder, and kept when the Companion is removed.

### Start with Windows

- Off by default: the Companion writes nothing about autostart until the settings window saves with the box `Start with Windows` changed (not at start, not when the window opens). The tray menu has no entry for it ([`decisions/0114-start-with-windows-switched-only-in-the-settings-window.md`](../decisions/0114-start-with-windows-switched-only-in-the-settings-window.md)); the box is the only switch. The entry is the string value `Censio Companion` under `HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run`, in the user's own hive; no other key or user is touched and no administrator rights are needed.
- The box `Start with Windows` of the settings window ([`companion-settings.md`](companion-settings.md)) is ticked when the value is exactly the command the Companion writes: the full path of the running `Censio.Companion.exe` in double quotes, without arguments, compared ignoring case and unexpanded. The state is read from the registry each time the window opens. Anything else counts as off: no value, another program's path, the same path unquoted, with arguments (for example `--record`), with spaces around it, or a value that is not a string. Ticking the box and saving then writes the Companion's own quoted command, replacing what was there.
- A save with the box ticked, while it was cleared at the opening, writes that command; a save with the box cleared, while it was ticked, deletes the value `Censio Companion`. The Companion starts with Windows the same way as when started by hand, without a command line argument, so it neither records nor replays.
- The path of the exe is used only when it is a full path of at most 200 characters without `"` or `%`. For any other path (a folder with `%` in its name, a very long one) the save changes nothing, the change warning is logged and the window shows `Start with Windows could not be changed.` ([`companion-settings.md`](companion-settings.md), *Limits and errors*).
- Moving the exe, or starting a new version from another folder, leaves the old command behind; the box then shows cleared. To remove it, start any copy of the exe, open the settings window, tick the box and save (it replaces the stale command with this exe's), then open the window again, clear the box and save (it deletes the value), or delete the value under the key above in the Registry Editor; switching it off in Windows' startup apps list does not delete it.
- Turning it on and off is logged ([`companion-log.md`](companion-log.md)). The Companion does not read or change the switch of Windows' startup apps list (`Settings > Apps > Startup`): a value switched off there is still ticked in the box, and the player switches it on again in that list.

### Settings file

- The Companion reads the optional file `%LOCALAPPDATA%\Censio\settings.json` once per start, for the game folder
  ([`game-installation.md`](game-installation.md)), for local mode (`mode` and `localPort`, below) and for forward mode (`mode`, `serverAddress` and `serverToken`), for the live buffer's limits (`bufferHours` and `bufferMegabytes`) and for the language of its texts (`language`, [`companion-texts.md`](companion-texts.md)). The path is fixed; a missing file, or a path that is not a full path, is no error. The file is written only by the settings window, which keeps unknown keys, drops comments
  and replaces the file as a whole ([`companion-settings.md`](companion-settings.md)); the Companion creates or repairs it in no other
  way, and a file edited by hand keeps working. A change made outside the window counts after a restart, and so does a change the window saves for the keys read at start (it restarts the Companion).
- The file is UTF-8 JSON whose root is an object. A leading byte order mark, `//` and `/* */` comments and trailing
  commas are accepted. The key `gameFolder` is matched ignoring case (`GameFolder`); so are `mode`, `localPort`, `serverAddress`, `serverToken`, `bufferHours`, `bufferMegabytes` and `language`: `mode` switches local mode or forward mode on ([`local-mode.md`](local-mode.md), *Switching on*: `"mode": "local"`, `localPort` from 1 to 65535,
  default 5000, read only with `mode` `local`; [`live-sending.md`](live-sending.md), *Switching on*: `"mode": "forward"`, `serverAddress` and the optional `serverToken`, read only with `mode` `forward`; `bufferHours` from 1 to 168, default 24, and `bufferMegabytes` from 1 to 10,240, default 100, read with `mode` `forward` and `local`, [`live-buffer.md`](live-buffer.md), *Limits*); `language` is `en` or `de` and a wrong or repeated one is read as not set (a warning is logged); every other key, and a
  `gameFolder` nested in another object, is ignored so that later settings can share the file. The value is used as
  written, without expanding variables; a blank text counts as no game folder.
- It is invalid, with the menu text `Game: settings file invalid`, when it is larger than 1 MiB (1,048,576 bytes,
  judged on the raw bytes, and only that many plus one are read), is not valid JSON or not an object, when
  `gameFolder` is not a text (a number, `null`, a boolean, an object, an array), when the key occurs more than once
  (also in different case), or when it cannot be read (locked, access denied, a folder of that name). A name that
  cannot be decoded (invalid UTF-8 or a lone surrogate) makes the whole file invalid, even under an unknown key;
  invalid bytes in a comment or in another key's value are accepted.
- The reason is logged as a warning ([`companion-log.md`](companion-log.md)); no automatic search follows an invalid file.
  A wrong value of `mode`, `localPort`, `serverAddress`, `serverToken`, `bufferHours` or `bufferMegabytes` does not make the file invalid for `gameFolder`; it shows `Server: settings invalid`
  ([`local-mode.md`](local-mode.md), [`live-sending.md`](live-sending.md)). The file may hold the ingest token (`serverToken`), so it is not shared. The window's own messages for an unreadable file or a wrong value are in [`companion-settings.md`](companion-settings.md) (*Errors from the file*).

### Replay

- With `--replay <file>` the Companion reads the file instead of the pipe, paced by `--speed`
  ([`pipe-recording.md`](pipe-recording.md), *Replay*).
- The status text reads `Replay: Connected` from the start until a replayed frame changes the state,
  then `Replay: Receiving` or `Replay: Protocol mismatch` by the same rules as the
  live connection ([`pipe-connection.md`](pipe-connection.md), *States*), and after the last frame `Replay finished`
  until `Exit`. A replay never shows `Error`. The tooltip is `Censio Companion: ` and the status text.
- A problem with the file ends the replay with the status text `Replay error: <reason>` after the frames before it
  were replayed, with a reason of [`pipe-recording.md`](pipe-recording.md) (*Limits and errors*).
- With `--server` the status text reads `Replay: Connecting to server` first (*waiting* look), and after the last frame
  `Replay finished: <n> ticks sent, <r> refused` (`1 tick sent` for one); a problem of sending ends it with `Replay
  error: <reason>` and the *problem* look, the reason one of [`replay-sending.md`](replay-sending.md) (*Limits and
  errors*), which wins over a problem of the file. Without `--server` a replay opens no network connection, except in local mode, where it sends to the hosted server on `127.0.0.1` and shows `Replay: Connecting to server` first ([`replay-sending.md`](replay-sending.md), *Local mode*).
- The tooltip, the last tick and the icon show the progress, and the diagnostics window shows the replayed ticks and follows the replay tick by tick; after `Replay finished` it keeps the last tick of the file. The last tick is the recorded receive time of the latest replayed tick.

### Single instance

- Only one Companion runs per Windows user session. A second start in the same session ends at once with exit
  code 0, without a message and without a second icon; the first keeps running.
- A start in another user session (another signed-in user) is not blocked and has its own icon.
- A start with `--restarted` waits up to 10 seconds for the first instance to end and then runs as the only one; if the
  time runs out it ends without an icon and logs `Restart failed: the previous Companion did not end`
  ([`companion-settings.md`](companion-settings.md), *Restart*). A start without it still ends at once.

### Platform

- The Companion runs on Windows x64. Every build writes `Censio.Companion.exe`, on Linux too; it runs only on
  Windows, and a local build needs the .NET 11 Desktop Runtime (the release ZIP below does not).
- Every release attaches the ZIP `Censio-<version>-win-x64.zip`. It holds exactly one file at its root, the
  self-contained single-file `Censio.Companion.exe` with the native libraries embedded, and needs no installed .NET,
  installer or administrator rights, on Windows 10 22H2 and Windows 11, x64; local mode is for Windows 11 x64 only ([`local-mode.md`](local-mode.md), *Target host*) and makes the exe larger, because it holds the server and its pages' assets (about 232 MB in a measured build). The exe is not signed, so SmartScreen
  asks once ("More info", "Run anyway"). Its tray menu shows `Version <version>`; the exe's file properties show no
  product version.
- From `v1.0.0` on, the text of every release names this ZIP's SHA-256, equal to the digest GitHub records for the asset: the release run
  checks the two against each other before it writes the text, and fails before the promotion when they differ
  ([`decisions/0120`](../decisions/0120-release-text-gets-checksum-digest-and-upgrading-from-a-secret-free-job.md)).

## Limits and errors

- The Companion shows no error message or dialog of its own outside the settings window (its messages are in
  [`companion-settings.md`](companion-settings.md)); a connection problem shows only as a status text, a recording
  problem as `(recording failed)`, a replay problem as `Replay error`, and details go to the log ([`companion-log.md`](companion-log.md)).
- A folder that cannot be opened, or a log that cannot be written, changes nothing else and shows no message (the writer rules are in [`companion-log.md`](companion-log.md)).
- A game folder that is missing or wrong, or a settings file that cannot be used, shows only as the `Game:` line of the menu, with the detail in the log; a local server that does not start shows only as the `Server:` line ([`local-mode.md`](local-mode.md), *Limits and errors*).
- A read failure (access denied, a policy, a value that is not a string): the box is shown cleared, and `Could not read the autostart setting` is logged once until a read succeeds again. If the value cannot be written or deleted, the save changes nothing for it, `Could not change the autostart setting` is logged and the window shows `Start with Windows could not be changed.` (the other values are saved); the next opening shows the state read then. A policy that stops Windows from starting the user's startup programs while the value can still be written is not visible: the box shows the state of the value only. A switch-off in Windows' startup apps list is not read: the box stays ticked while Windows does not start the Companion, and the player switches it on in that list; clearing the box and saving deletes the value, and ticking it and saving again writes it with Windows' switch-off still in place. An exe started from inside the ZIP runs from a temporary folder, so the box registers that path and nothing starts at sign-in once Windows cleans the folder.
- Manual runs on Windows confirmed the behavior above (issues #13, #14 and #15, and the Product Manager's run on
  Windows 11 26H2 with the real game). Not verified yet: that the menu stays light with Windows in dark mode, that the
  three icon looks show, that Explorer opens a folder whose path holds a comma (Explorer splits its command line at
  commas), whether SmartScreen asks at the first autostart, what name the startup apps list shows, and that a folder
  holding `%` stays unchecked.

## Related decisions

- [`decisions/0004-companion-shell-and-linux-build.md`](../decisions/0004-companion-shell-and-linux-build.md) — logic in a platform-neutral project, the Windows shell builds on Linux.
- [`decisions/0005-product-version-from-one-build-property.md`](../decisions/0005-product-version-from-one-build-property.md) — the version comes from the build property `Version`.
- [`decisions/0012-release-pre-release-first-and-secret-free-builds.md`](../decisions/0012-release-pre-release-first-and-secret-free-builds.md) — the release ZIP is built on Linux without secrets and checked before it is attached.
- [`decisions/0120-release-text-gets-checksum-digest-and-upgrading-from-a-secret-free-job.md`](../decisions/0120-release-text-gets-checksum-digest-and-upgrading-from-a-secret-free-job.md) — the release text names the ZIP's SHA-256, written by a job without secrets.
- [`decisions/0017-companion-tray-app-autostart-and-connect.md`](../decisions/0017-companion-tray-app-autostart-and-connect.md) — the autostart is a per-user Run value written on the player's click.
- [`decisions/0027-companion-zip-self-contained-single-file-unsigned.md`](../decisions/0027-companion-zip-self-contained-single-file-unsigned.md) — self-contained single-file exe in a ZIP, not signed.
- [`decisions/0036-pipe-recording-raw-frames-and-replay-on-a-recorded-clock.md`](../decisions/0036-pipe-recording-raw-frames-and-replay-on-a-recorded-clock.md) — recordings hold the raw frames, written off the read path; a replay feeds them back on a recorded clock.
- [`decisions/0048-catalog-names-shown-in-the-diagnostics-window-unresolved-guids-logged-once.md`](../decisions/0048-catalog-names-shown-in-the-diagnostics-window-unresolved-guids-logged-once.md) — names in the diagnostics window, unresolved GUIDs logged once.
- [`decisions/0044-game-installation-found-through-ubisoft-connect-or-the-settings-file.md`](../decisions/0044-game-installation-found-through-ubisoft-connect-or-the-settings-file.md) — the installation comes from Ubisoft Connect or the settings file.
- [`decisions/0045-companion-settings-in-a-json-file-under-local-app-data.md`](../decisions/0045-companion-settings-in-a-json-file-under-local-app-data.md) — the settings are a JSON file under the local app data folder (writing superseded by 0110).
- [`decisions/0110-settings-window-writes-the-settings-file-keeping-unknown-keys.md`](../decisions/0110-settings-window-writes-the-settings-file-keeping-unknown-keys.md) — the settings window writes the file, keeping unknown keys.
- [`decisions/0112-connection-settings-applied-by-a-restart-that-waits-for-the-old-companion.md`](../decisions/0112-connection-settings-applied-by-a-restart-that-waits-for-the-old-companion.md) — connection and game settings apply by a restart that waits for the old Companion.
- [`decisions/0114-start-with-windows-switched-only-in-the-settings-window.md`](../decisions/0114-start-with-windows-switched-only-in-the-settings-window.md) — `Start with Windows` is switched only in the settings window, not in the tray menu.
- [`decisions/0113-companion-texts-in-english-and-german-from-one-table.md`](../decisions/0113-companion-texts-in-english-and-german-from-one-table.md) — the Companion's texts come in English and German.
- [`decisions/0046-game-build-is-the-program-files-version.md`](../decisions/0046-game-build-is-the-program-files-version.md) — the build is the program file's version.
- [`decisions/0098-companion-hosts-the-server-from-a-reference-with-bundled-web-assets.md`](../decisions/0098-companion-hosts-the-server-from-a-reference-with-bundled-web-assets.md) — the Companion hosts the server and the ZIP bundles its web assets; `Exit` may take 5 seconds.
- [`decisions/0099-local-mode-switched-on-in-the-settings-file-off-by-default.md`](../decisions/0099-local-mode-switched-on-in-the-settings-file-off-by-default.md) — local mode is switched on by `mode` in the settings file.
- [`decisions/0103-forward-server-address-and-token-are-keys-of-the-settings-file.md`](../decisions/0103-forward-server-address-and-token-are-keys-of-the-settings-file.md) — forward mode's address and token are keys of the settings file.

## Not here

- Reading the statistics pipe and assembling ticks: [`pipe.md`](pipe.md).
- Opening the pipe, the connection states and the retry rules: [`pipe-connection.md`](pipe-connection.md).
- The recording file, its writing and failures, and the replay rules: [`pipe-recording.md`](pipe-recording.md).
- Finding the game installation: [`game-installation.md`](game-installation.md).
- The diagnostics window: [`companion-diagnostics.md`](companion-diagnostics.md).
- The log file, its lines and its writer: [`companion-log.md`](companion-log.md).
- Building the catalog: [`game-catalog.md`](game-catalog.md); the icons: [`game-catalog-icons.md`](game-catalog-icons.md); the cache: [`game-catalog-cache.md`](game-catalog-cache.md).
- The hosted server, its settings, menu line and failures: [`local-mode.md`](local-mode.md); live sending to a server, its settings and its menu line: [`live-sending.md`](live-sending.md).
- Reading the game files: [`game-files.md`](game-files.md); the connection to the server for a replay: [`replay-sending.md`](replay-sending.md) and in a live run: [`live-sending.md`](live-sending.md).
- The settings window, the restart and the file it writes: [`companion-settings.md`](companion-settings.md); profiles and their notice: [`companion-profiles.md`](companion-profiles.md); the language and every text: [`companion-texts.md`](companion-texts.md).
