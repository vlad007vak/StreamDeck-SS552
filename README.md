# StreamDeck SS-552 — `ss552.exe`

A C# tool and Stream Station plugin that turns a budget **Redragon SS-552** macro deck into a control panel for a Windows PC: audio devices and per-app volume, windows and projects, git and build commands, system actions, MSI Cooler Boost and headset/mouse battery — with live state icons and an info strip above the knobs (clock, weather, CPU/GPU load).

One executable, no console window, no administrator rights, never shows message boxes (it must not steal focus from a game). Errors go to a log file.

## Parts

Each part has its own section in `SPEC.md` with numbered acceptance criteria (`K…`), tests written before the code, its own git branch, and was merged into `main` only after all tests passed and a manual acceptance check on the real device.

| # | Part | Highlights |
|---|---|---|
| 1 | Core | JSON config with comments, CLI, "open or bring to front" for apps, project shortcuts (VS, VS Code, terminal, Claude Code, git, build/test), system actions, `.lnk` shortcuts, deploy script |
| 2 | Audio | Windows Core Audio via COM (including `IPolicyConfig`): mute a specific microphone, switch the default output, volume/mute for master, Spotify, Discord or the foreground app |
| 3 | Plugin + probe | Stream Station plugin over WebSocket in the same exe; a probe logged the device's undocumented events (403 recorded) |
| 4 | Profile | Generator of the whole Stream Station profile: 5 pages, 50 icons drawn by a script from one glyph set |
| 5 | Knobs and strip | Knob rotation/press; info strip with clock, weather (Open-Meteo), CPU and GPU (NVML) |
| 6 | States and gestures | Event-driven state icons (microphone, output device); double press / long press gestures |
| 7 | Cooler Boost | MSI laptop fan boost without a UAC prompt: bit in the EC written via WMI (`MSI_ACPI`) by a small helper started from a Task Scheduler task with highest privileges; the helper file is protected by an ACL |
| 8 | Battery and windows | Headset battery via HeadsetControl, Razer mouse battery via HID feature reports (OpenRazer protocol, checksum, read-only); minimizing elevated windows via `WM_SYSCOMMAND` (UIPI) |
| 9 | Discord *(in progress)* | Deafen state via Discord RPC and screen sharing via UI Automation |

## Architecture

```
src/Ss552.Core     net10.0, no Windows APIs: config, commands, decisions, formatting.
                   The outside world only through interfaces (IPlatform, IAudio, ISensors, …)
src/Ss552          net10.0-windows, WinExe: entry point + Windows implementations
                   (P/Invoke, COM / Core Audio, WMI, HID, WebSocket plugin host)
src/Ss552.Cooler   small elevated helper for Cooler Boost (part 7)
tests/Ss552.Tests  xUnit: Core tested on fakes + tests of the built exe (820 tests in main)
```

The same `ss552.exe` runs in two modes: **CLI** (`ss552.exe <command>`) or **plugin** (when Stream Station starts it with `-port … -pluginUUID …`). No extra dependencies beyond .NET, except `System.Management` for WMI in the Cooler helper.

Every test is tagged with the acceptance criterion it checks:

```powershell
dotnet test Ss552.slnx --filter "K=K8.3"
```

## Build and deploy

Requires the .NET 10 SDK (Windows).

```powershell
dotnet test Ss552.slnx
powershell -ExecutionPolicy Bypass -File deploy.ps1
```

`deploy.ps1`: tests → `dotnet publish` (Release) → copies the plugin to Stream Station's plugin folder.

| What | Where |
|---|---|
| Deployed program | `%LOCALAPPDATA%\StreamDeckSS552\app\ss552.exe` |
| Config | `%APPDATA%\StreamDeckSS552\config.json` (created on first run, with comments) |
| Error log | `%APPDATA%\StreamDeckSS552\log.txt` (over 1 MB → `log.old.txt`) |
| `diag` report | `%APPDATA%\StreamDeckSS552\diag.txt` |

`config.json` can be edited in Notepad: `//` comments and trailing commas are allowed, a missing key means the default value, `%APPDATA%`-style variables are expanded. An error in the file is logged with the line number and the file is never overwritten.

## Commands

| Command | What it does |
|---|---|
| `app <name>` | bring the app's window to the front or start it (`claude`, `telegram`, `steam`, `epic`, `discord`, `ssms`, `taskmgr`; list in `apps` in the config) |
| `open <key>` | folder / web page / URI from `links` in the config |
| `vs` / `vscode` / `terminal` / `claude-code` | open the current project in Visual Studio (`.slnx` before `.sln`), VS Code, Windows Terminal or Claude Code |
| `git-status` / `git-pull` / `github` / `build-test` | `git fetch && git status`, `git pull --ff-only`, the repository page, `dotnet build && dotnet test` |
| `lock` / `desktop` / `screens-off` / `sleep` / `restart` | lock, show desktop, turn screens off, sleep (not hibernate), restart |
| `mic` | mute / unmute the configured microphone (not the default one) |
| `output` | switch the default output between headphones and speakers (Console and Multimedia roles only — Discord's communication device stays) |
| `volume <target> <±n>` / `mute <target>` | volume step or mute for `master`, `spotify`, `discord` or `foreground` |
| `cooler` | toggle MSI Cooler Boost through the helper |
| `bateria` | battery level of the headset and mouse |
| `profile <folder>` / `plugin-manifest <folder>` | write the Stream Station profile / plugin manifest |
| `shortcuts` | create `.lnk` shortcuts for all commands |
| `diag` | report: config, whether paths exist, audio devices with roles, audio sessions, visible windows |

Exit codes: `0` OK, `1` runtime error, `2` wrong usage or invalid `config.json`.

## How it was built

Built by Vladyslav Vakula with an AI-assisted workflow (Claude Code): spec with numbered criteria → tests first → code → manual acceptance → merge. `SPEC.md` and `PROMPT_KONTYNUACJA.md` are the working documents (in Polish).
