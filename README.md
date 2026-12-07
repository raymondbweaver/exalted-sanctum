# Exalted Sanctum

The source of Exalted Sanctum, a private Realm of the Mad God server with its own client, built to play like RotMG Exalt. This
repository holds everything that builds and runs the server (`server\`, `platform\`) and the game client (`client\`, a Unity project).

It ships none of Exalt's own pictures, sounds or game data tables. One script, `get-exalt-assets.py`, takes them from your own
installed Exalt client and puts them where the client and the server read them (step 3), so the repository holds the code, the maps
and this project's own changes, and you bring the rest from the game you already have.

Three programs make a server:

| Program | What it does | Port |
|---|---|---|
| `wServer.exe` (the world server) | The game itself: the Nexus, the Realm, every dungeon, every enemy. .NET Framework 4.7.2. | TCP 2050 |
| `server.exe` (the account server) | Accounts, characters, guilds and the market over HTTP. .NET Framework 4.7.2. | HTTP 8080 |
| `platform\Platform.Api.dll` (the platform) | Sign-in, sessions, password reset mail, the launcher's news, the website. .NET 11. | HTTP 8090 |

All three read one MariaDB database, `rotmg`.

## 1. Install the tools

Windows 10 or 11, 64-bit. Install, in this order:

1. **Git**: <https://git-scm.com/download/win>.
2. **Visual Studio 2026** (Community is free, Build Tools is enough): <https://visualstudio.microsoft.com/downloads/>. In the installer
   pick the workload **.NET desktop development**, and under *Individual components* make sure **.NET Framework 4.7.2 targeting pack**
   and **.NET Framework 4.8 targeting pack** are ticked. The build script finds MSBuild through `vswhere`, so the edition does not matter.
3. **.NET SDK 11.0** (x64): <https://dotnet.microsoft.com/download/dotnet/11.0>. It brings the ASP.NET Core runtime the platform runs on.
   `dotnet --list-sdks` should print an 11.0 line afterwards. A PC that only runs a server built elsewhere needs the smaller
   **ASP.NET Core Runtime 11.0** (x64, same page) instead; `dotnet --list-runtimes` must show `Microsoft.AspNetCore.App 11.`
   or the platform does not start and nobody can sign in. The platform's own packages (MailKit 5, MySqlConnector 3) are
   restored by the build; nothing else to install.
4. **MariaDB 11.4 or newer** (13 is what the server runs on): <https://mariadb.org/download/>. Take the MSI. In the setup pick a root
   password and remember it, leave *Enable access from remote machines* unticked, keep the default port 3306, install as a service.
   The `Modify password for database user 'root'` page is the only one that matters; the defaults do for the rest.
5. **Unity 6000.6.12f1**, only to build the client: install [Unity Hub](https://unity.com/download), sign in (a free Personal licence
   is enough), then in Hub go to *Installs*, *Install Editor*, *Archive*, and pick exactly **6000.6.12f1** (the version in
   `client\ProjectSettings\ProjectVersion.txt`; another version re-imports the project and may not build). Tick the module
   **Windows Build Support (Mono)**. **Windows Build Support (IL2CPP)** is optional: it makes the players' build native code (step 8).
6. **Python 3.10 or newer**: <https://www.python.org/downloads/windows/> (tick *Add python.exe to PATH*), or in PowerShell
   `winget install Python.Python.3.12`. `python --version` should answer afterwards. Step 3's script installs the packages it
   needs into a private folder beside itself; nothing else of yours changes.
7. **FFmpeg**, for the music: `winget install Gyan.FFmpeg`, then open a new PowerShell so `ffmpeg -version` answers.
8. **Realm of the Mad God Exalt** itself, installed through its own launcher and started once, so the game's files are on your PC
   (the launcher puts them under `%LOCALAPPDATA%\RealmOfTheMadGod\Production`). Step 3 reads them and changes nothing there.

## 2. Download the source

Open PowerShell in the folder you want the server in:

```powershell
git clone https://github.com/raymondbweaver/exalted-sanctum.git
cd exalted-sanctum
```

## 3. Take Exalt's assets from your own client

In the `exalted-sanctum` folder:

```powershell
python get-exalt-assets.py
```

The first run makes a private Python environment (`.exalt-venv`, a minute or two), then reads your installed Exalt client and writes
the sprite sheets, UI pictures, Arcane Styles, 3D models and font into `client\Assets\StreamingAssets` and `client\Assets\Resources`,
decodes the sound effects and music into `client\Assets\StreamingAssets\Audio`, and rebuilds the server's `exalt_*.xml` game data
in `server\db\data` from the client's own data with this project's edits laid over it (the recipes are in `exalt-templates\`). It
ends by copying the data to the client's `StreamingAssets\Data`. Allow ten minutes or so; the music takes most of it. The script
only reads the Exalt install; `--exalt "<path>\RotMG Exalt_Data"` points it at another one, `--check` reports differences without
writing.

Everything it makes is listed in `.gitignore`, so a later `git status` stays clean and nothing of it can be committed by mistake.
Run it again after Exalt updates (the script tells you when your client is a newer build than the recipes were made from; a newer
build usually works, a sprite or a sound may differ) and after a `git pull` that changed `exalt-templates\`.

## 4. Create the database

The server's database user is `exaltedsanctum`; you choose its password. Pick one, and use the same one in steps 4 and 5.

1. Copy `server\setup\01-create-db-and-user.sql.example` to `server\setup\01-create-db-and-user.sql` (same folder, without `.example`)
   and replace `CHANGE_ME` in it with your password. That file is ignored by git, so your password stays on your PC.
2. Run it as root, then import the empty game database. The `mariadb.exe` client is in MariaDB's `bin` folder; adjust the version in
   the path if yours differs. Each command asks for the root password you chose at install:

```powershell
& "C:\Program Files\MariaDB 13.0\bin\mariadb.exe" -u root -p < server\setup\01-create-db-and-user.sql
```

```powershell
& "C:\Program Files\MariaDB 13.0\bin\mariadb.exe" -u root -p rotmg < server\db\rotmg.sql
```

3. Turn SQL strict mode off, permanently. The server inserts rows without every column, which strict mode refuses. Open
   `C:\Program Files\MariaDB 13.0\data\my.ini` as administrator, add this line under `[mysqld]`, save, then restart the MariaDB
   service (an elevated PowerShell: `Restart-Service MariaDB`):

```ini
sql_mode=
```

The world server adds the newer tables and columns itself the first time it starts, so an import of `rotmg.sql` is all the schema you
need. Keep MariaDB listening on `127.0.0.1` only (the install default); the servers connect locally.

## 5. Put your password in the two cfg files

`server\server\server.cfg` and `server\wServer\wServer.cfg` are plain localhost configurations with `CHANGE_ME` as the database
password. Replace `CHANGE_ME` in the `conn:` line of both with the password from step 4. Then tell git to leave your copies alone, so a
later `git pull` or commit never touches them:

```powershell
git update-index --skip-worktree server/server/server.cfg server/wServer/wServer.cfg
```

Every other setting has a default. The two `.example` files beside them list every key the servers read, with the defaults; copy a
line into your cfg when you want to change it.

## 6. Build

With the servers stopped (and step 3 done: the build refuses to run without the game data):

```powershell
.\scripts\build-server.ps1
```

This builds the solution with MSBuild, publishes the platform, copies the game data, the maps, the website and the run scripts, and
leaves everything the servers need in one folder, `server\bin\Release`. The first build takes a few minutes. A build prints a few
warnings from the old projects; an error stops it.

## 7. Start your server

```powershell
.\scripts\start-servers.ps1
```

The platform starts first (hidden, its log is `server\bin\Release\logs\platform.log`), then two console windows open, one per game
server. Each window restarts its server if it ever exits; closing a window stops that server. `-Hidden` keeps the windows hidden; their
output then goes to `server\bin\Release\logs\*.out`. The world server's own log is `server\bin\Release\wserver.log`, the account
server's `server.log`.

`http://127.0.0.1:8090/health/ready` answers `{"status":"ready"}` when the platform is up.

To stop everything:

```powershell
.\scripts\stop-servers.ps1
```

## 8. Build the client

With the Unity editor closed (the project is locked while it is open) and no game running:

```powershell
.\scripts\build-client.ps1
```

Unity runs headless and writes `client\BuildNew\ExaltedSanctum.exe`. The first build imports the project and takes ten minutes or more;
later ones are quicker. The very first build also bakes the game's font atlas from the font step 3 extracted, in a Unity run of its
own before the build. The build refuses to start while any of step 3's files is missing. Compile errors, if any, are printed at the end; the full log is `client\Logs\unity-build.log`. To work in the
editor instead, open the `client` folder from Unity Hub and press Play in the one scene: `Bootstrap.cs` builds the whole game at
startup, there is nothing in the scene itself.

```powershell
.\client\BuildNew\ExaltedSanctum.exe
```

The client connects to `127.0.0.1` by default. Register an account at its login screen, choose a name, and you are in the Nexus.

**The players' build.** `.\scripts\build-client.ps1 -Deploy` writes `client\BuildDeploy`: the game's files packed and scrambled, and the
code compiled to native code when Unity's IL2CPP module is installed (it stays Mono, and says so in the build log, when it is not).
That folder, zipped, is what you hand to players. Nothing in it is secret: the server is authoritative, so a player who edits the
client changes only what their own screen shows.

## 9. Point the client at your server

Players start the client with the address of your server:

```powershell
.\ExaltedSanctum.exe -host 192.168.1.20
```

A name works as well as an address (`-host play.example.com`). The login screen's *Remember* keeps the address after the first login.
To build a client that goes to your server without the argument, change the default in `client\Assets\Scripts\Game\GameClient.cs`,
where `host` is set to `"127.0.0.1"`, and build again. The website link on its menus is the `Website` constant in
`client\Assets\Scripts\Game\GameClient.Menus.cs`.

The client speaks plain HTTP and TCP to a private address (a LAN address, or localhost) and HTTPS and TLS to a public name, and it
refuses a certificate that does not match the name; the server side of that is in step 10. The game stream has no cipher of its
own: TLS is its only protection, so a server on the internet runs with `tls:true` (step 10). The client and the server must be
built from the same source: the server turns an older client away at login with an "update required" message.

To make yourself staff, set your account's `rank` in the database (7 is the highest; it unlocks the map editor and every command):

```powershell
& "C:\Program Files\MariaDB 13.0\bin\mariadb.exe" -u root -p rotmg -e "UPDATE accounts SET rank=7 WHERE name='YourName';"
```

## 10. Let others connect: setting your own IPs

Out of the box the servers listen on `127.0.0.1` and only the PC they run on can play.

### On your home network

Say the server PC is `192.168.1.20`. In `server\server\server.cfg`:

```
svr0Adr:192.168.1.20
bindHost:+
platformHost:192.168.1.20
```

`svr0Adr` is the address the client is told to connect to for the game, `bindHost:+` makes the account server listen on every address,
and `platformHost` makes the platform listen on the LAN too. `wServer.cfg` needs no change. Listening on every address needs a URL
reservation once, in an elevated PowerShell (your Windows user name in place of `YOURNAME`):

```powershell
netsh http add urlacl url=http://+:8080/ user=YOURNAME
```

Then open TCP 8080, 8090 and 2050 in Windows Firewall for your local subnet (elevated):

```powershell
New-NetFirewallRule -DisplayName "Exalted Sanctum" -Direction Inbound -Protocol TCP -LocalPort 2050,8080,8090 -RemoteAddress LocalSubnet -Action Allow
```

Restart the servers. Friends on the same network start the client with `-host 192.168.1.20`.

### Over the internet

The plain ports are for a home network; the servers refuse public callers on them. For the internet you need a DNS name pointing at
your public address, TCP 8443 and 2050 forwarded on the router to the server PC (never 8080 or 8090), and a certificate for the name,
for example from Let's Encrypt with [win-acme](https://www.win-acme.com/). Then in `server.cfg`:

```
publicHost:play.example.com
httpsPort:8443
certificate:cert\play.example.com-chain.pem
certificateKey:cert\play.example.com-key.pem
```

and in `wServer.cfg`:

```
tls:true
certificate:cert\play.example.com-chain.pem
certificateKey:cert\play.example.com-key.pem
```

`certificate` is the PEM chain (your certificate first, the issuer's after it, as Let's Encrypt's `fullchain.pem`) and
`certificateKey` an unencrypted PEM private key: PKCS#8 (`BEGIN PRIVATE KEY`) or PKCS#1 RSA (`BEGIN RSA PRIVATE KEY`), RSA or
ECDSA. win-acme's PEM files work as they are. An encrypted key, or a SEC1 EC key (`BEGIN EC PRIVATE KEY`), is refused with a
message that says how to convert it (`openssl pkcs8 -topk8 -nocrypt`). Windows itself loads the key; there is no crypto library
to install.

Players start the client with `-host play.example.com`; it speaks HTTPS and TLS to a public name. `requireHttps` and `requireTls`
stay `false` while anyone still plays plain from your home network; `true` refuses plain connections from everyone.

### Run it without being signed in

`server\bin\Release\install-service.ps1`, run once elevated in that folder, installs the three programs as the Windows service
`ExaltedSanctum`, started at boot. `-Uninstall` removes it again.

## 11. Keeping it safe

The server is written to be played over the internet, and these are the rules it is built around; keep them when you run one.

- **Only three ports face the world:** the game (2050, TLS) and HTTPS (8443). Never forward 8080 or 8090; they are the plain
  ports for your own network, and the servers refuse public callers on them anyway.
- **MariaDB listens on `127.0.0.1` only.** The servers connect locally; nothing outside needs the database. Keep its root
  password and the `exaltedsanctum` user's password out of git (steps 4 and 5 put them in ignored files).
- **The server decides everything.** The client only reports what the player did: the server rolls damage, checks reach and
  ownership on every inventory move, caps a chat line at 128 characters, disconnects a client whose packet it cannot read, and
  slows down a streak of wrong passwords on an account (five misses are free, then each try waits longer, up to five minutes).
  A modified client can change only what its own screen shows.
- **Rank is the permission.** A command only ever targets an account of a lower rank; rank 7 is yours alone. Give staff the
  lowest rank that does their job (`/help` in the game lists the commands the player's own rank allows).
- **Keep clients current.** A server update may change the game protocol; an old client is told to update at login, so give
  players the new build together with the new server (the `Updating` section).
- **Mail.** Password-reset mail is sent at most once per address every ten minutes, and only when a mail provider is set up:
  the `smtpHost`, `smtpPort`, `smtpUser`, `smtpPassword` and `mailFrom` keys of `server\server\server.cfg` (listed in its
  `.example`), which git already ignores. `platform\appsettings.json` is tracked, so no password goes there.

## Layout

| Folder | What it is |
|---|---|
| `server\ExaltedSanctum.sln` | The .NET Framework solution: `wServer\` (the game), `server\` (accounts over HTTP), `db\` (database and game data), `terrain\` (the Realm's terrain generation) and `Json2Wmap\` (map conversion). |
| `get-exalt-assets.py` | Step 3: fills the clone with Exalt's pictures, sounds and data from your installed Exalt client. |
| `exalt-templates\` | What that script works from: the recipes (`assets.json`) and the game data templates (`data\*.xml.tpl`: this project's edits, with a marker where an entry comes from the client as it is). |
| `server\db\data\` | The game data (`*.xml`): this project's own files, plus the `exalt_*.xml` that step 3 writes. `scripts\sync-data.ps1` copies it next to the built servers. |
| `server\db\rotmg.sql` | The empty database to import once. |
| `server\db\schema\` | Tables and columns the world server adds at start. |
| `server\maps\` | The Realm and the dungeon maps. |
| `server\packages\` | The NuGet packages of the .NET Framework projects (Newtonsoft.Json 13, log4net 3.6, MySql.Data, DotNetZip, zlib.net), checked in because the old projects cannot restore them. The platform restores its own. |
| `server\deploy\` | `start.ps1`, `stop.ps1`, `run-server.cmd` and `install-service.ps1`, copied beside the exes by the build. |
| `server\ServiceHost\` | The Windows service. |
| `platform\Platform.Api\` | The platform (.NET 11). |
| `shared\` | Code the platform and the servers both compile. |
| `site\` | The website the platform serves when `sitePort` is set. |
| `client\` | The Unity project. The code is in `Assets\Scripts` (`Game`: the client; `Protocol`: the rules and packet code the server compiles too; `UI`); `Assets\StreamingAssets` holds the data, sprite sheets, pictures and audio; `Assets\Editor\BuildScript.cs` is the headless build. |
| `scripts\` | Build the server and the client, start, stop, data sync. |

## Updating

```powershell
.\scripts\stop-servers.ps1
git pull
.\scripts\build-server.ps1
.\scripts\start-servers.ps1
```

Your cfg files are skipped by git (step 5), so a pull keeps your password and addresses. The world server adds any new tables and
columns at its next start. A pull that changed anything under `exalt-templates\` needs `python get-exalt-assets.py` again before the
build; one that changed anything under `client\` needs `.\scripts\build-client.ps1` again; after a change to the game data
(`server\db\data`) run `.\scripts\sync-data.ps1` before building the client, so its copy of the data matches the server's.
When a pull changes the game protocol (the version string in `server\wServer\networking\Client.cs` and
`client\Assets\Scripts\Protocol`), the old client is told to update at login: build the client again and hand players the new
build with the new server.

## Licence and credits

GNU Affero General Public License v3, see `LICENSE`. The licence came with Project B, the server this one grew from, and it stays
as it is: you may use, change and share this source, and if you run a changed version for other people you offer them its source on
the same terms.

**Project B.** This server began as Project B, itself based on the Seraphs Dominion source. Its authors asked that anyone who uses
their work credit them, and we do so with thanks: Bledixon, Kithio, Travoos, Lunarshade, Club559, Skilly, BLOODQWEEN, Miniguy,
Arcanuo, Jade, ossimc82, and everyone who helped make that project a reality.

**Exalted Sanctum.** Everything built on that base since November 2026 is Raymond's work (raymondbweaver on GitHub): the Exalt
rebuild of the game, the Unity client, the platform, the data tools and this guide. In the same spirit, and as an additional term
under section 7(b) of the licence, anyone who uses, forks or shares this source, in whole or in part, keeps this credit and names
Raymond alongside Project B's authors. Nothing else is asked.

**Realm of the Mad God** and Exalt belong to DECA Games. The game's own pictures, sounds and data are not part of this repository
and are not covered by its licence; step 3 takes them from your own installed client, for your own use.
