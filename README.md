# Censio

Censio reads the statistics of a running Anno 117 game on Windows and shows them live and over time in a web application: a Windows Companion extracts the data, a Blazor Server application stores and displays it.

![The page of the example good Example Planks: two charts of its production, consumption and delta, one for the island Example Island and one for all islands of its region, with the pickers for the period and the time axis, in the English light theme.](docs/images/web-good-charts.png)

*Example data, current development version.*

Deutsche Version: [Censio (Deutsch)](#censio-deutsch)

## Features

- **Live and history:** regions, islands and goods with production, consumption and delta, trade routes, filtered by folder, station and good (the island pages name the routes that deliver a good in deficit and those that take a good away; a deficit that the routes cover is marked, and so is one that the island's buildings would meet at full production), and trend charts over the last hour, day, week or the whole history ([web interface](docs/USER_GUIDE.md#web-interface)).
- **Region analysis:** goods balance, efficiency, economics and workforce of a region, the first three filtered by good and also by status (balance) or island, and a search for a good across all islands.
- **Names and icons** of regions and goods in English and German, read from your own game installation.
- **Two setups:** the Companion hosts the server itself (local mode, no Docker), or it sends to a Docker server elsewhere (forward mode).
- **Light and dark theme**, English and German, no login, no reload needed for new data.
- **Recording and replay** of what the game sends, for tests and bug reports ([recording and replay](docs/USER_GUIDE.md#recording-and-replay)).

## Getting Censio

- **Companion:** download `Censio-<version>-win-x64.zip` from the [releases page](https://github.com/LarsLaskowski/Censio/releases/latest), under *Assets*.
- **Server:** the Docker image `networlddev/censio:<version>` (or `latest`) on Docker Hub.
- **Verify a download:** the release text names the SHA-256 of the ZIP and the digest of the image. In Windows PowerShell the first command prints `True` when the ZIP matches; the second shows the image digest:

```text
(Get-FileHash .\Censio-<version>-win-x64.zip -Algorithm SHA256).Hash -eq '<SHA-256 from the release text>'
```

```text
docker image inspect --format '{{index .RepoDigests 0}}' networlddev/censio:<version>
```

- **From source:** `git clone https://github.com/LarsLaskowski/Censio.git`, then see *Build from source*.

Supported: Windows 10 22H2 or Windows 11 (x64) for the Companion (local mode: Windows 11 only), Docker 23 or later with linux/amd64 for the server.

The Companion is not signed, so Windows SmartScreen may show "Windows protected your PC" the first time: choose "More info", then "Run anyway". Alternatively open the properties of the ZIP or of `Censio.Companion.exe`, tick *Unblock* and apply.

## Choose a setup

| Setup | You need | Where the data lives |
| ----- | -------- | -------------------- |
| [Setup 1](#setup-1-windows-local-mode): the Companion hosts the server | Windows 11 x64 with the game; no Docker | `%LOCALAPPDATA%\Censio\Server` on that PC |
| [Setup 2](#setup-2-docker-server-and-companion-in-forward-mode): a Docker server, the Companion sends to it | Docker on a PC, NAS or home server, and the Companion on the PC with the game | the Docker volume `censio-config`, mounted as `/config` |

## Setup 1: Windows, local mode

The Companion hosts the server in its own process: no Docker, no installed .NET, no installer, no administrator rights, no firewall permission.

1. Download the ZIP and extract it to a folder in your own profile that stays where it is, for example `%LOCALAPPDATA%\Programs\Censio`. It holds one file, `Censio.Companion.exe`.
2. Start it. A tray icon appears (Windows may hide it behind the arrow `^` next to the clock); its tooltip reads `Censio Companion: Waiting for game`.
3. Right-click the icon, choose `Settings…`, `Local` under `Mode` and `Save`. The Companion restarts; the menu then shows `Server: running at http://localhost:5000/ (profile Live)`. `Game:` should read `Game: build <build> (Ubisoft Connect)`; for `Game: not found` see *Troubleshooting*.
4. Add `/pipe` to the launch arguments of the game (*Adding `/pipe`*).
5. Start the game and load a save. The tooltip changes to `Receiving`.
6. Choose `Open Censio`. The pages show `No data yet.` until the game sends, then the regions and goods.

**Accepted risk.** The server listens on `127.0.0.1` and `[::1]` only and answers only the host names `localhost`, `127.0.0.1` and `[::1]`, so no other device and no page of another site reaches it. But the pages need no login: every program and every other signed-in Windows user on the same PC can reach the port, read every profile and delete history. Use local mode only on a PC whose users and programs you trust. `Exit` stops the server; its data stays in `%LOCALAPPDATA%\Censio\Server`. Details: [local mode](docs/USER_GUIDE.md#local-mode).

## Setup 2: Docker server and Companion in forward mode

The server runs in Docker on a PC, a NAS or a home server, and the Companion on the PC with the game sends its live data to it. Run the commands one at a time.

1. Start the server with a volume for its data (Docker pulls the image itself):

```text
docker run -d --name censio -p 8080:8080 -v censio-config:/config networlddev/censio:latest
```

   The server speaks plain HTTP without a login, and `-p 8080:8080` publishes it on every interface of the host. If the Companion runs on the same PC, use `-p 127.0.0.1:8080:8080` instead. Without `-v` the data is lost with the container.
2. Check that it answers `Healthy`; `http://localhost:8080/` shows the start page:

```text
curl http://localhost:8080/health
```

3. Read the ingest token the server generated, and keep it private:

```text
docker exec censio cat /config/ingest-token
```

4. On the PC with the game do steps 1 and 2 of setup 1.
5. Choose `Settings…`, `Forward` under `Mode`, the server's address under `Server address` (`ws://<host>:8080/ingest`), the token under `Server token` and `Save`. The menu shows `Server: connecting`, then `Server: connected (profile Live)`.
6. Add `/pipe`, start the game and load a save: the tooltip reads `Receiving`.
7. Open `http://<host>:8080/` in a browser.

**Warnings.** Over `ws://` the token and the data cross the network unencrypted. Use `wss://` behind a reverse proxy with TLS, or a network you trust, when the PC leaves your home network. The server has no login: anyone who reaches the port reads every profile and deletes its history, so restrict who reaches it with the `-p` mapping or a reverse proxy. `settings.json` holds the token in plain text: do not share it. Details: [forward mode](docs/USER_GUIDE.md#forward-mode), [network and TLS](docs/USER_GUIDE.md#network-and-tls).

**Updating.** Pull the new tag, run `docker stop censio` and `docker rm censio`, then the same `docker run` command with the new tag on the same volume, and extract the new ZIP into the Companion's folder ([recreate and update](docs/USER_GUIDE.md#recreate-and-update)).

## Adding `/pipe`

The game creates its statistics pipe only with the launch argument `/pipe`, and the argument takes effect at the next game start: quit a running game first.

- *Ubisoft Connect (every copy, also one bought on Steam):* *Library*, the three dots on Anno 117, *Manage*, *Properties*, type `/pipe` into *Add launch arguments*, then *Close*.
- *Steam (alternative):* right-click Anno 117 in the *Library*, *Properties...*, *General*, type `/pipe` into *Launch Options*. If the tooltip stays at `Waiting for game`, add it in Ubisoft Connect.

## Troubleshooting

| Symptom | Cause | What to do |
| ------- | ----- | ---------- |
| The tooltip stays at `Waiting for game` | The game is not running, or it was started without `/pipe` | Add `/pipe` (*Adding `/pipe`*) and restart the game |
| `Game: not found` | The game is not where Ubisoft Connect records it, for example a Steam copy | Name the folder under `Game folder` in `Settings…` |
| `Server: port <port> in use` | Another program holds the port | Close it, or set another `Local port` in `Settings…` |
| `Server: failed` | The data folder or the database cannot be used | Choose `Open log folder` and read the log of the day |
| `Server: settings invalid` | A value of the settings is wrong | Correct it in `Settings…` |
| `Server: token refused` | The token differs from the server's | Enter the server's token in `Settings…` |
| `Server: does not support contract version 4, retrying` | Server and Companion are of different releases | Use the same release for both; after a server update the Companion connects by itself |
| `Server: unreachable, retrying` | Nothing answers at the address | Check the address and `curl http://<host>:8080/health`; the Companion keeps trying |
| The pages show `No data yet.` | No Companion has sent data yet | Check that the menu shows `Server: running …` or `connected` and the tooltip `Receiving` |
| `Region <number>` and `Good <number>` without icons | The server holds no catalog; it comes only from a live Companion with the game installed | Start the game with the Companion connected |
| Docker reports "port is already allocated" | Port 8080 is taken on the host | Map another port, for example `-p 9000:8080` |
| Docker reports that the container name is in use | An earlier run left the container | `docker rm -f censio`, then start again |
| `Delete history` is disabled | The page was not opened by IP address, as `localhost` or by a host name in `AllowedHosts` | Open the page by one of these |

More in the [user guide](docs/USER_GUIDE.md#troubleshooting).

## Configuration

Server settings (environment variables of the Docker image):

| Setting | Environment variable | Default | Meaning |
| ------- | -------------------- | ------- | ------- |
| `Censio:DataDirectory` | `CENSIO__DATADIRECTORY` | `/config` in the image | Absolute path of the data directory: data-protection keys, the ingest token file `ingest-token` (unless `Censio:Ingest:TokenFile` is set) and the database `censio.db`. |
| `Censio:Database:File` | `CENSIO__DATABASE__FILE` | `censio.db` in the data directory | Absolute path of the SQLite database file, on a local disk, not a network share. Without it and without a data directory the database is kept in memory and lost when the server stops. A path that is not absolute, a file that cannot be written or is not a Censio database, and a database written by a newer version stop the start. |
| `ASPNETCORE_HTTP_PORTS` | `ASPNETCORE_HTTP_PORTS` | `8080` in the image | Port the server listens on inside the image. |
| `AllowedHosts` | `ALLOWEDHOSTS` | `*` (host filtering off) | Host names the server answers, separated by `;` (`*.<domain>` for a domain). Any other host gets `400`, so list every name and address the server is reached by, `127.0.0.1` for the image's health check included. Also decides which pages may delete a profile's history: IP addresses and `localhost` always, a name only when listed. Behind a reverse proxy, pass the client's host (nginx: `proxy_set_header Host $host;`). |
| `Censio:Ingest:RequireToken` | `CENSIO__INGEST__REQUIRETOKEN` | `true` | `false` accepts any Companion; anyone who reaches the server can then send data, so use it only on a fully trusted network. Any other value stops the start. |
| `Censio:Ingest:TokenFile` | `CENSIO__INGEST__TOKENFILE` | unset | Absolute path of a file with the ingest token (32 to 1,024 visible ASCII characters), read at start instead of `ingest-token`. Cannot be combined with `RequireToken` `false`. |

The Companion's settings live in `%LOCALAPPDATA%\Censio\settings.json`. The settings window (`Settings…`) writes it; you can also edit it by hand with the Companion closed. It is read once at start.

| Setting | Meaning |
| ------- | ------- |
| `mode` | `"local"` (the Companion hosts the server), `"forward"` (it sends to `serverAddress`); without it both are off. |
| `localPort` | Port of the local server, 1 to 65535; default `5000`. |
| `serverAddress` | Forward mode: the ingest address, `ws://<host>:8080/ingest` or `wss://…`; required. |
| `serverToken` | Forward mode: the server's ingest token; leave out if the server has the token switched off. |
| `bufferHours`, `bufferMegabytes` | How long (1 to 168, default `24`) and how much (1 to 10240 MB, default `100`) unsent live messages are kept. |
| `gameFolder` | The folder of your Anno 117 installation, the one with `maindata\config.rda` and `bin\win64\anno117.exe`. Write a full path with doubled backslashes (`C:\\Games\\Anno 117`) or forward slashes. Without it the Companion looks in Ubisoft Connect's records and its default games folder. |
| `language` | `"en"` or `"de"` for the Companion's own texts; without it the Windows display language decides. |

A wrong value shows `Server: settings invalid` or a `Game: …` problem in the menu and is explained in the log. More: [settings window](docs/USER_GUIDE.md#settings-window), [game installation](docs/USER_GUIDE.md#game-installation).

**Buffer and retention.** While the server cannot be reached, the Companion keeps its live messages in `%LOCALAPPDATA%\Censio\Buffer` and sends them oldest first once it answers; beyond the limits the oldest are dropped and the pages show a gap. The server keeps every tick for 7 days, then folds it into hourly sums that are kept without limit.

## Build from source

Run the commands in the root folder of the checkout, one at a time.

**The server** needs Docker 23 or later with BuildKit. The build stamps the version `0.0.0`; pass another with `--build-arg VERSION=<MAJOR.MINOR.PATCH>`:

```text
docker build -f src/Censio.Server/Dockerfile -t censio .
```

```text
docker run -d --name censio --pull never -p 8080:8080 -v censio-config:/config censio
```

**The Companion** needs the .NET 11 SDK (11.0.100 or later) and writes `Censio.Companion.exe` to `publish`; it runs on Windows 10 22H2 or Windows 11, x64:

```text
dotnet publish src/Censio.Companion/Censio.Companion.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=embedded -p:PublishDocumentationFile=false -p:PublishReferencesDocumentationFiles=false -o publish
```

## User guide

The [user guide](docs/USER_GUIDE.md) covers installation, the Companion, both modes, the web interface, data and logs, troubleshooting and how to report a problem. Report a security vulnerability privately as [SECURITY.md](SECURITY.md) describes, never in a public issue.

## Licence

Censio is released under the MIT licence; see [LICENSE](LICENSE).

# Censio (Deutsch)

Censio liest die Statistik eines laufenden Anno-117-Spiels unter Windows und zeigt sie live und im Verlauf in einer Webanwendung: Ein Windows-Companion extrahiert die Daten, eine Blazor-Server-Anwendung speichert und zeigt sie an.

![Die Seite der Beispielware Example Planks: zwei Diagramme ihrer Produktion, ihres Verbrauchs und ihres Deltas, eines für die Insel Example Island und eines für alle Inseln ihrer Region, mit den Auswahlen für Zeitraum und Zeitachse, im hellen Design mit englischen Texten.](docs/images/web-good-charts.png)

*Beispieldaten, aktuelle Entwicklungsversion.*

English version: [Censio](#censio)

## Funktionen

- **Live und Verlauf:** Regionen, Inseln und Waren mit Produktion, Verbrauch und Delta, Handelsrouten, gefiltert nach Ordner, Station und Ware (die Inselseiten nennen die Routen, die eine Ware im Defizit liefern, und die, die eine Ware mitnehmen; ein durch die Routen gedecktes Defizit ist gekennzeichnet, ebenso eines, das die Gebäude der Insel bei voller Produktion decken würden) und Trenddiagramme über die letzte Stunde, den letzten Tag, die letzte Woche oder den ganzen Verlauf ([Weboberfläche](docs/USER_GUIDE.md#weboberfläche)).
- **Regionsanalyse:** Warenbilanz, Effizienz, Wirtschaft und Arbeitskräfte einer Region, die ersten drei nach Ware und zudem nach Status (Warenbilanz) oder Insel gefiltert, sowie eine Suche nach einer Ware über alle Inseln.
- **Namen und Symbole** von Regionen und Waren auf Englisch und Deutsch, gelesen aus Ihrer eigenen Spielinstallation.
- **Zwei Einrichtungen:** Der Companion betreibt den Server selbst (lokaler Modus, kein Docker) oder sendet an einen Docker-Server anderswo (Weiterleitungsmodus).
- **Helles und dunkles Design**, Englisch und Deutsch, keine Anmeldung, neue Daten ohne Neuladen.
- **Aufzeichnen und Abspielen** dessen, was das Spiel sendet, für Tests und Fehlerberichte ([Aufzeichnen und Abspielen](docs/USER_GUIDE.md#aufzeichnen-und-abspielen)).

## Censio beziehen

- **Companion:** `Censio-<version>-win-x64.zip` von der [Release-Seite](https://github.com/LarsLaskowski/Censio/releases/latest) laden, unter *Assets*.
- **Server:** das Docker-Image `networlddev/censio:<version>` (oder `latest`) auf Docker Hub.
- **Download prüfen:** Der Release-Text nennt die SHA-256 des ZIP und den Digest des Images. In Windows PowerShell gibt der erste Befehl `True` aus, wenn das ZIP passt; der zweite zeigt den Digest des Images:

```text
(Get-FileHash .\Censio-<version>-win-x64.zip -Algorithm SHA256).Hash -eq '<SHA-256 aus dem Release-Text>'
```

```text
docker image inspect --format '{{index .RepoDigests 0}}' networlddev/censio:<version>
```

- **Aus dem Quellcode:** `git clone https://github.com/LarsLaskowski/Censio.git`, dann *Aus dem Quellcode bauen*.

Unterstützt: Windows 10 22H2 oder Windows 11 (x64) für den Companion (lokaler Modus: nur Windows 11), Docker 23 oder neuer mit linux/amd64 für den Server.

Der Companion ist nicht signiert, deshalb zeigt Windows SmartScreen beim ersten Start unter Umständen „Der Computer wurde durch Windows geschützt“: „Weitere Informationen“, dann „Trotzdem ausführen“ wählen. Alternativ die Eigenschaften des ZIP oder der `Censio.Companion.exe` öffnen, *Zulassen* ankreuzen und übernehmen.

## Einrichtung wählen

| Einrichtung | Sie brauchen | Wo die Daten liegen |
| ----------- | ------------ | ------------------- |
| [Einrichtung 1](#einrichtung-1-windows-lokaler-modus): Der Companion betreibt den Server | Windows 11 x64 mit dem Spiel; kein Docker | `%LOCALAPPDATA%\Censio\Server` auf diesem PC |
| [Einrichtung 2](#einrichtung-2-docker-server-und-companion-im-weiterleitungsmodus): ein Docker-Server, an den der Companion sendet | Docker auf einem PC, NAS oder Heimserver und den Companion auf dem PC mit dem Spiel | das Docker-Volume `censio-config`, eingebunden als `/config` |

## Einrichtung 1: Windows, lokaler Modus

Der Companion betreibt den Server in seinem eigenen Prozess: kein Docker, kein installiertes .NET, kein Installer, keine Administratorrechte, keine Firewall-Freigabe.

1. Das ZIP laden und in einen Ordner im eigenen Profil entpacken, der an seinem Platz bleibt, zum Beispiel `%LOCALAPPDATA%\Programs\Censio`. Es enthält eine Datei, `Censio.Companion.exe`.
2. Sie starten. Ein Tray-Symbol erscheint (Windows versteckt es unter Umständen hinter dem Pfeil `^` neben der Uhr); sein Tooltip lautet `Censio Companion: Warte auf Spiel`.
3. Rechtsklick auf das Symbol, `Einstellungen…`, unter `Modus` `Lokal` wählen und `Speichern`. Der Companion startet neu; das Menü zeigt dann `Server: läuft unter http://localhost:5000/ (Profil Live)`. `Spiel:` sollte `Spiel: Build <Build> (Ubisoft Connect)` lauten; bei `Spiel: nicht gefunden` siehe *Fehlerbehebung*.
4. `/pipe` zu den Startargumenten des Spiels hinzufügen (*`/pipe` hinzufügen*).
5. Das Spiel starten und einen Spielstand laden. Der Tooltip wechselt zu `Empfange Daten`.
6. `Censio öffnen` wählen. Die Seiten zeigen `Noch keine Daten.`, bis das Spiel sendet, dann die Regionen und Waren.

**Akzeptiertes Risiko.** Der Server lauscht nur auf `127.0.0.1` und `[::1]` und beantwortet nur die Hostnamen `localhost`, `127.0.0.1` und `[::1]`, sodass ihn kein anderes Gerät und keine Seite einer anderen Website erreicht. Die Seiten brauchen aber keine Anmeldung: Jedes Programm und jeder andere angemeldete Windows-Benutzer auf demselben PC erreicht den Port, liest jedes Profil und löscht den Verlauf. Den lokalen Modus nur auf einem PC verwenden, dessen Benutzern und Programmen Sie vertrauen. `Beenden` stoppt den Server; seine Daten bleiben in `%LOCALAPPDATA%\Censio\Server`. Details: [Lokaler Modus](docs/USER_GUIDE.md#lokaler-modus).

## Einrichtung 2: Docker-Server und Companion im Weiterleitungsmodus

Der Server läuft in Docker auf einem PC, einem NAS oder einem Heimserver, und der Companion auf dem PC mit dem Spiel sendet seine Live-Daten an ihn. Die Befehle einzeln nacheinander ausführen.

1. Den Server mit einem Volume für seine Daten starten (Docker lädt das Image selbst):

```text
docker run -d --name censio -p 8080:8080 -v censio-config:/config networlddev/censio:latest
```

   Der Server spricht reines HTTP ohne Anmeldung, und `-p 8080:8080` veröffentlicht ihn auf jeder Schnittstelle des Hosts. Läuft der Companion auf demselben PC, stattdessen `-p 127.0.0.1:8080:8080` verwenden. Ohne `-v` gehen die Daten mit dem Container verloren.
2. Prüfen, dass er `Healthy` antwortet; `http://localhost:8080/` zeigt die Startseite:

```text
curl http://localhost:8080/health
```

3. Das vom Server erzeugte Ingest-Token lesen und privat halten:

```text
docker exec censio cat /config/ingest-token
```

4. Auf dem PC mit dem Spiel die Schritte 1 und 2 von Einrichtung 1 ausführen.
5. `Einstellungen…`, unter `Modus` `Weiterleiten`, unter `Serveradresse` die Adresse des Servers (`ws://<Host>:8080/ingest`), unter `Server-Token` das Token wählen und `Speichern`. Das Menü zeigt `Server: verbinde`, dann `Server: verbunden (Profil Live)`.
6. `/pipe` hinzufügen, das Spiel starten und einen Spielstand laden: Der Tooltip lautet `Empfange Daten`.
7. `http://<Host>:8080/` im Browser öffnen.

**Warnungen.** Über `ws://` laufen Token und Daten unverschlüsselt durch das Netz. `wss://` hinter einem Reverse-Proxy mit TLS oder ein vertrauenswürdiges Netz verwenden, wenn der PC Ihr Heimnetz verlässt. Der Server hat keine Anmeldung: Wer den Port erreicht, liest jedes Profil und löscht seinen Verlauf, also einschränken, wer ihn erreicht, mit der `-p`-Zuordnung oder einem Reverse-Proxy. `settings.json` enthält das Token im Klartext: nicht weitergeben. Details: [Weiterleitungsmodus](docs/USER_GUIDE.md#weiterleitungsmodus), [Netzwerk und TLS](docs/USER_GUIDE.md#netzwerk-und-tls).

**Aktualisieren.** Den neuen Tag laden, `docker stop censio` und `docker rm censio` ausführen, dann denselben `docker run`-Befehl mit dem neuen Tag auf demselben Volume, und das neue ZIP in den Ordner des Companions entpacken ([Neu erstellen und aktualisieren](docs/USER_GUIDE.md#neu-erstellen-und-aktualisieren)).

## `/pipe` hinzufügen

Das Spiel legt seine Statistik-Pipe nur mit dem Startargument `/pipe` an, und das Argument wirkt beim nächsten Spielstart: Ein laufendes Spiel zuerst beenden.

- *Ubisoft Connect (jede Kopie, auch eine bei Steam gekaufte):* *Bibliothek*, die drei Punkte bei Anno 117, *Verwalten*, *Eigenschaften*, `/pipe` in *Startargumente hinzufügen* eintragen, dann *Schließen*.
- *Steam (Alternative):* in der *Bibliothek* mit der rechten Maustaste auf Anno 117, *Eigenschaften*, *Allgemein*, `/pipe` in *Startoptionen* eintragen. Bleibt der Tooltip bei `Warte auf Spiel`, es in Ubisoft Connect eintragen.

## Fehlerbehebung

| Symptom | Ursache | Was tun |
| ------- | ------- | ------- |
| Der Tooltip bleibt bei `Warte auf Spiel` | Das Spiel läuft nicht oder wurde ohne `/pipe` gestartet | `/pipe` hinzufügen (*`/pipe` hinzufügen*) und das Spiel neu starten |
| `Spiel: nicht gefunden` | Das Spiel liegt nicht dort, wo Ubisoft Connect es verzeichnet, zum Beispiel eine Steam-Kopie | Den Ordner unter `Spielordner` in `Einstellungen…` angeben |
| `Server: Port <Port> belegt` | Ein anderes Programm hält den Port | Es schließen oder in `Einstellungen…` unter `Lokaler Port` einen anderen Port setzen |
| `Server: fehlgeschlagen` | Datenordner oder Datenbank sind nicht nutzbar | `Protokollordner öffnen` wählen und das Log des Tages lesen |
| `Server: Einstellungen ungültig` | Ein Wert der Einstellungen ist falsch | In `Einstellungen…` korrigieren |
| `Server: Token abgelehnt` | Das Token weicht von dem des Servers ab | Das Token des Servers in `Einstellungen…` eintragen |
| `Server: unterstützt Vertragsversion 4 nicht, neuer Versuch` | Server und Companion gehören zu verschiedenen Releases | Beide aus demselben Release verwenden; nach einem Update des Servers verbindet sich der Companion von selbst |
| `Server: nicht erreichbar, neuer Versuch` | An der Adresse antwortet nichts | Adresse und `curl http://<Host>:8080/health` prüfen; der Companion versucht es weiter |
| Die Seiten zeigen `Noch keine Daten.` | Noch kein Companion hat Daten gesendet | Prüfen, dass das Menü `Server: läuft …` oder `verbunden` und der Tooltip `Empfange Daten` zeigt |
| `Region <Nummer>` und `Ware <Nummer>` ohne Symbole | Der Server hat keinen Katalog; er kommt nur von einem Live-Companion mit installiertem Spiel | Das Spiel mit verbundenem Companion starten |
| Docker meldet „port is already allocated“ | Port 8080 ist auf dem Host belegt | Einen anderen Port zuordnen, zum Beispiel `-p 9000:8080` |
| Docker meldet, dass der Containername belegt ist | Ein früherer Lauf hat den Container hinterlassen | `docker rm -f censio`, dann neu starten |
| `Verlauf löschen` ist deaktiviert | Die Seite wurde nicht per IP-Adresse, als `localhost` oder mit einem Hostnamen aus `AllowedHosts` geöffnet | Die Seite auf eine dieser Arten öffnen |

Mehr im [Benutzerhandbuch](docs/USER_GUIDE.md#fehlerbehebung).

## Konfiguration

Einstellungen des Servers (Umgebungsvariablen des Docker-Images):

| Einstellung | Umgebungsvariable | Standard | Bedeutung |
| ----------- | ----------------- | -------- | --------- |
| `Censio:DataDirectory` | `CENSIO__DATADIRECTORY` | `/config` im Image | Absoluter Pfad des Datenverzeichnisses: Data-Protection-Schlüssel, die Token-Datei `ingest-token` (außer `Censio:Ingest:TokenFile` ist gesetzt) und die Datenbank `censio.db`. |
| `Censio:Database:File` | `CENSIO__DATABASE__FILE` | `censio.db` im Datenverzeichnis | Absoluter Pfad der SQLite-Datenbankdatei, auf einem lokalen Datenträger, nicht auf einer Netzwerkfreigabe. Ohne sie und ohne Datenverzeichnis liegt die Datenbank im Speicher und geht beim Stoppen des Servers verloren. Ein nicht absoluter Pfad, eine nicht beschreibbare oder keine Censio-Datenbank und eine Datenbank einer neueren Version verhindern den Start. |
| `ASPNETCORE_HTTP_PORTS` | `ASPNETCORE_HTTP_PORTS` | `8080` im Image | Port, auf dem der Server im Image lauscht. |
| `AllowedHosts` | `ALLOWEDHOSTS` | `*` (Host-Filterung aus) | Hostnamen, die der Server beantwortet, mit `;` getrennt (`*.<Domain>` für eine Domain). Jeder andere Host bekommt `400`, also jeden Namen und jede Adresse auflisten, unter der der Server erreicht wird, auch `127.0.0.1` für die Gesundheitsprüfung des Images. Bestimmt auch, welche Seiten den Verlauf eines Profils löschen dürfen: IP-Adressen und `localhost` immer, ein Name nur, wenn er aufgelistet ist. Hinter einem Reverse-Proxy den Host des Clients durchreichen (nginx: `proxy_set_header Host $host;`). |
| `Censio:Ingest:RequireToken` | `CENSIO__INGEST__REQUIRETOKEN` | `true` | `false` akzeptiert jeden Companion; jeder, der den Server erreicht, kann dann Daten senden, also nur in einem vollständig vertrauenswürdigen Netz verwenden. Jeder andere Wert verhindert den Start. |
| `Censio:Ingest:TokenFile` | `CENSIO__INGEST__TOKENFILE` | nicht gesetzt | Absoluter Pfad einer Datei mit dem Ingest-Token (32 bis 1.024 sichtbare ASCII-Zeichen), beim Start statt `ingest-token` gelesen. Nicht mit `RequireToken` `false` kombinierbar. |

Die Einstellungen des Companions stehen in `%LOCALAPPDATA%\Censio\settings.json`. Das Einstellungsfenster (`Einstellungen…`) schreibt sie; bei geschlossenem Companion lässt sich die Datei auch von Hand bearbeiten. Sie wird einmal beim Start gelesen.

| Einstellung | Bedeutung |
| ----------- | --------- |
| `mode` | `"local"` (der Companion betreibt den Server), `"forward"` (er sendet an `serverAddress`); ohne sie sind beide aus. |
| `localPort` | Port des lokalen Servers, 1 bis 65535; Standard `5000`. |
| `serverAddress` | Weiterleitungsmodus: die Ingest-Adresse, `ws://<Host>:8080/ingest` oder `wss://…`; erforderlich. |
| `serverToken` | Weiterleitungsmodus: das Ingest-Token des Servers; weglassen, wenn der Server das Token abgeschaltet hat. |
| `bufferHours`, `bufferMegabytes` | Wie lange (1 bis 168, Standard `24`) und wie viel (1 bis 10240 MB, Standard `100`) ungesendete Live-Nachrichten behalten werden. |
| `gameFolder` | Der Ordner Ihrer Anno-117-Installation, der mit `maindata\config.rda` und `bin\win64\anno117.exe`. Einen vollständigen Pfad mit verdoppelten Backslashes (`C:\\Games\\Anno 117`) oder Schrägstrichen schreiben. Ohne ihn sucht der Companion in den Einträgen von Ubisoft Connect und dessen Standard-Spieleordner. |
| `language` | `"en"` oder `"de"` für die eigenen Texte des Companions; ohne sie entscheidet die Anzeigesprache von Windows. |

Ein falscher Wert zeigt im Menü `Server: Einstellungen ungültig` oder ein `Spiel: …`-Problem und wird im Log erklärt. Mehr: [Einstellungsfenster](docs/USER_GUIDE.md#einstellungsfenster), [Spielinstallation](docs/USER_GUIDE.md#spielinstallation).

**Puffer und Aufbewahrung.** Solange der Server nicht erreichbar ist, behält der Companion seine Live-Nachrichten in `%LOCALAPPDATA%\Censio\Buffer` und sendet sie, sobald er antwortet, die ältesten zuerst; über die Grenzen hinaus werden die ältesten verworfen, und die Seiten zeigen eine Lücke. Der Server behält jeden Tick 7 Tage und fasst ihn dann zu Stundensummen zusammen, die ohne Begrenzung bleiben.

## Aus dem Quellcode bauen

Die Befehle im Wurzelordner des Checkouts ausführen, einzeln nacheinander.

**Der Server** braucht Docker 23 oder neuer mit BuildKit. Der Build stempelt die Version `0.0.0`; eine andere mit `--build-arg VERSION=<MAJOR.MINOR.PATCH>` übergeben:

```text
docker build -f src/Censio.Server/Dockerfile -t censio .
```

```text
docker run -d --name censio --pull never -p 8080:8080 -v censio-config:/config censio
```

**Der Companion** braucht das .NET-11-SDK (11.0.100 oder neuer) und schreibt `Censio.Companion.exe` nach `publish`; er läuft unter Windows 10 22H2 oder Windows 11, x64:

```text
dotnet publish src/Censio.Companion/Censio.Companion.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=embedded -p:PublishDocumentationFile=false -p:PublishReferencesDocumentationFiles=false -o publish
```

## Benutzerhandbuch

Das [Benutzerhandbuch](docs/USER_GUIDE.md#censio-benutzerhandbuch) behandelt Installation, den Companion, beide Modi, die Weboberfläche, Daten und Logs, die Fehlerbehebung und das Melden eines Problems. Eine Sicherheitslücke privat melden, wie [SECURITY.md](SECURITY.md) es beschreibt, nie in einem öffentlichen Issue.

## Lizenz

Censio steht unter der MIT-Lizenz; siehe [LICENSE](LICENSE).
