# SPEC — StreamDeck SS-552 (Redragon Ragnaros SS-552 + narzędzie C#)

> Źródło decyzji: `C:\Claude\02_Projekty\StreamDeck-SS552\UKLAD.md` (zmiany tylko po „да” Wlada).
> Zwiad: `C:\Claude\02_Projekty\StreamDeck-SS552\2026-12-02_zwiad.md` + uzupełnienie w §7.
> Tryb: schemat dużych projektów (CLAUDE.md §11): SPEC → testy przed kodem → kod → odbiór → „ok” → scalenie do `main`.
> Status: części 1–2 w `main` (2026-12-02). **Część 3 w `main` (2026-12-04):** K3.1–K3.10 zielone (302/302), plugin wdrożony, R3.1–R3.5 ✅. **Część 4 w `main` (2026-12-05):** K4.1–K4.10 zielone (367/367), profil SS-552 wdrożony `deploy.ps1`, R4.1–R4.6 ✅. **Część 5 w `main` (2026-12-05):** decyzja Wlada (a) — UKLAD zmieniony; K5.1–K5.10 zielone (500/500), pasek wdrożony `deploy.ps1`, R5.1–R5.5 ✅. **Część 6 (`feature/gesty`):** zwiad E6.0 ✅, UKLAD Główna 5–7 zmieniony, **SPEC części 6 przyjęty** (2026-12-05, „Ok, пиши тесты”); E6.1–E6.3 ✅ (580/580, testy bez zmian), E6.4 ✅ (`deploy.ps1` przy Wladzie, kopie `StreamDock_2026-12-05_091845`, `…_094025`), E6.5 ✅ (flag nie przyjęto). **K6.1–K6.10 zielone (581/581); R6.1–R6.3, R6.5–R6.8 ✅, R6.4 (sen / restart) — Wlad sprawdzi później.** **W `main` (2026-12-05, fast-forward po „Ок, сливай”).** **Część 7 (`feature/cooler`):** zwiad E7.0 ✅, SPEC przyjęty, E7.1 (pierwszy zapis EC) ✅ (2026-12-06); E7.2–E7.5 ✅, **K7.1–K7.10 zielone (693/693), R7.1–R7.6 ✅. W `main` (2026-12-06, fast-forward po „Ок, сливай”).**

## 0. Cel
Jedno narzędzie C# (`ss552.exe`) na wszystkie „mądre” akcje stream decka (dźwięk, okna, projekty, system, Cooler Boost, bateria słuchawek, demonstracja ekranu w Discordzie) + plugin Stream Station (ten sam exe) dla ikon ze stanem, pokręteł z % i paska dotykowego + skonfigurowany profil SS-552 zgodny z `UKLAD.md`.

## 1. Granice
**Wchodzi:** wszystko z `UKLAD.md` ze statusem „решено”; jeden plik konfiguracji; plugin `.sdPlugin` w C# (decyzja 3A z 2026-12-02); profil Stream Station; README z miejscem konfigu.
**Nie wchodzi:** pozycje „отложено” (Nauka 5–8 — puste); przycisk „zmień projekt” (projekt zmieniany ręcznie w konfigu); zrzut ekranu (jest na klawiszu End); FACEIT (usunięty z decka); Node.js; publikacja kodu (kod tylko lokalnie).

## 2. Architektura i decyzje (D)
- **D1** .NET 10 (SDK 10.0.403 jak ChestTally), C#, `Nullable` włączone; testy xUnit (`dotnet test`), wersje pakietów jak w ChestTally.
- **D2** Rozwiązanie `Ss552.slnx`:
  - `src/Ss552.Core` (`net10.0`) — logika bez Windows: konfiguracja, komendy, decyzje, formatowanie; świat zewnętrzny tylko przez interfejsy.
  - `src/Ss552` (`net10.0-windows`, **WinExe**) — punkt wejścia + implementacje Windows (P/Invoke, COM, Core Audio, UIA, WMI). Tryb CLI (`ss552.exe <komenda>`) albo tryb pluginu (gdy Stream Station poda `-port … -pluginUUID …`).
  - `tests/Ss552.Tests` — testy Core na fałszywych implementacjach + testy artefaktu (exe).
  - Część 7: osobny mały `src/Ss552.Cooler` (pomocnik z uprawnieniami admina).
- **D3** Interfejsy (świat zewnętrzny): `IPlatform` (procesy i drzewo procesów, okna, ShellExecute, pulpit, blokada, uśpienie, ekrany, skróty `.lnk`, czekanie), `IAudio` (część 2), później `IUiTree` (9), `ICooler` (7), `IHeadset` (8). W testach — fałszywe, zapisujące wywołania. System plików — prawdziwy (testy na katalogach tymczasowych). *(Zmiana 2026-12-02 przy E1.1: jeden `IPlatform` zamiast siedmiu małych interfejsów — prostsze fałszywki, ta sama testowalność.)*
- **D4** Konfiguracja: `%APPDATA%\StreamDeckSS552\config.json` (poza folderem programu i pluginu — reinstalacja go nie nadpisze). JSON z komentarzami `//`, klucze po angielsku, komentarze po polsku. Brak pliku → tworzony z szablonu (ścieżki ustalone w zwiadzie); szablon jest jedynym źródłem wartości domyślnych (brakujące klucze w pliku użytkownika = wartości z szablonu). Ścieżka opisana w README projektu.
- **D5** Log: `%APPDATA%\StreamDeckSS552\log.txt` (powyżej 1 MB → `log.old.txt`). Błąd komendy = wpis w logu + kod wyjścia ≠ 0; żadnych okien z komunikatami (kradłyby fokus w grze). W pluginie błąd → `showAlert` na przycisku.
- **D6** „Otwórz lub pokaż”: jest widoczne okno procesu → przywróć i daj na wierzch; nie ma (zasobnik / nie działa) → uruchom cel z konfigu. Programy jednoinstancyjne (Telegram, Discord, Steam, Claude, Menedżer zadań) same pokazują okno przy ponownym uruchomieniu — to pewniejsze niż szukanie ukrytego okna.
- **D7** Wbudowane akcje Stream Station tam, gdzie wystarczą: Hotkey (Discord Ctrl+Alt+Shift+F8, NVIDIA Alt+F10 i Alt+R), Multimedia (Spotify), Folder / Wstecz (strony). Reszta — komendy `ss552.exe`.
- **D8** Do czasu pluginu (część 3) komendy podpina się do wbudowanej akcji „Open” przez skróty `.lnk` generowane przez `ss552.exe shortcuts` (akcja „Open” ma tylko ścieżkę, bez argumentów). Skróty zostają też jako zapas.
- **D9** Wdrożenie: `deploy.ps1` publikuje do `%LOCALAPPDATA%\StreamDeckSS552\app\` (część 1); od części 3 także do folderu pluginu `%APPDATA%\HotSpot\StreamDock\plugins\local.ss552.sdPlugin\`.
- **D10** Bez dodatkowych zależności, gdy wystarcza .NET (JSON, WebSocket, COM). Wyjątki: `System.Management` (WMI, tylko pomocnik Cooler Boost), ewentualnie UIA z Windows Desktop (część 9).
- **D11** Bez konsoli: exe jest WinExe; procesy w tle (git, shutdown, headsetcontrol) z `CreateNoWindow`. Okna terminala tylko tam, gdzie mają być widoczne (git, build/test, Claude Code).

## 3. Plan części

| Nr | Część | Gałąź | Urządzenie potrzebne? | Zależy od |
|---|---|---|---|---|
| 1 | **Rdzeń**: konfiguracja, CLI, okna, projekty, system, skróty `.lnk`, wdrożenie | `feature/rdzen` | nie | — |
| 2 | **Audio**: mute Fifine, przełączanie wyjścia, głośność/mute: całość, Spotify, Discord, program z przodu | `feature/audio` | nie | 1 |
| 3 | **Plugin + sonda**: tryb pluginu, akcje dla wszystkich komend, log wszystkich zdarzeń SS-552 | `feature/plugin` | **tak** | 1–2 |
| 4 | **Profil Stream Station**: wszystkie strony z UKLAD, przypisania, ikony | `feature/profil` | **tak** | 3 |
| 5 | **Pokrętła i pasek**: obrót/naciśnięcie, tryb A (%), tryb B (info), tapy | `feature/pasek` | **tak** | 3 (wynik sondy) |
| 6 | **Stany i gesty**: ikony stanu (mikrofon, wyjście), sen ×2 / restart przytrzymanie, git pull przytrzymanie | `feature/gesty` | **tak** | 3 |
| 7 | **Cooler Boost** (WMI, pomocnik + zadanie Harmonogramu) | `feature/cooler` | nie (ikona — tak) | 3 |
| 8 | **Bateria Arctis + Razer** (HeadsetControl 4.3.0, HID Razer) **i zwijanie aplikacji** (`app-*`, `vs`) | `feature/bateria` | nie (ikona — tak) | 3 |
| 9 | **Discord: stan deafen (RPC) i demonstracja ekranu** (UI Automation) | `feature/discord-ekran` | nie (ikona — tak) | 3 |

Każda część: szczegółowy SPEC (części 1–4 poniżej; 5–9 — zarys, szczegóły i numery `K` przy starcie części, po wyniku sondy), testy przed kodem, odbiór, raport ✅/❌ po każdym `K`, „ok” Wlada → scalenie do `main`, `PROMPT_KONTYNUACJA.md`. Części 7, 8, 9 są od siebie niezależne (osobne pliki) — można je robić równolegle; domyślnie po kolei (§11.4: mniej konfliktów i limitu).

## 4. Pokrycie UKLAD.md

| Strona / element | Realizacja | Część |
|---|---|---|
| Główna 1 — mute Fifine | `mic`; ikona czerwona/zielona | 2; 6 |
| Główna 2 — Discord deafen | wbudowany Hotkey **Ctrl+Alt+Shift+F8** (Wlad ustawia w Discordzie); od części 9 — stan na ikonie i przełączanie przez Discord RPC | 4; 9 |
| Główna 3 — Arctis ↔ GS3 | `output`; ikona urządzenia / „brak Arctis” | 2; 6 |
| Główna 4, 5 — Claude, Telegram | `app claude`, `app telegram` (Telegram na 5 od 2026-12-05) | 1; 6 |
| Główna 6, 7 — Spotify play/next | wbudowane Multimedia (na 6, 7 od 2026-12-05) | 4; 6 |
| Główna 8–10 — strony | wbudowany Folder | 4 |
| Pokrętła 1–4 | `volume <cel> ±n`, `mute <cel>`; w pluginie obrót/naciśnięcie | 2; 5 |
| Pasek (stale informacje + % po obrocie / naciśnięciu; tapy i swipe usunięte z UKLAD 2026-12-05) | plugin | 5 |
| Gry 1–3 — Steam, Epic, Discord | `app steam|epic|discord` | 1 |
| Gry 4 — Cooler Boost | pomocnik WMI + zadanie | 7 |
| Gry 5 — demonstracja ekranu Discord | UI Automation; zapas: tylko okno wyboru | 9 |
| Gry 6, 7 — CS2, Fortnite | `open cs2`, `open fortnite` (URI z konfigu) | 1 |
| Gry 8, 9 — NVIDIA klip / nakładka | wbudowany Hotkey **Alt+F10** / **Alt+R** (sprawdzone w rejestrze) | 4 |
| System 1 — blokada | `lock` (LockWorkStation, bez emulacji Win+L) | 1 |
| System 2 — Menedżer zadań | `app taskmgr` | 1 |
| System 3 — pulpit | `desktop` (ToggleDesktop) | 1 |
| System 4 — hibernacja ×2 (`sleep` → S4, §6.0) / restart przytrzymanie | `sleep`, `restart`; akcja `local.ss552.power` z gestami (D43) | 1; 6 |
| System 5 — sen (wyłączenie ekranów = Modern Standby, §6.0) | `screens-off` | 1 |
| System 6, 7, 9 — Pobrane, mikser, Ustawienia | `open pobrane|mikser|ustawienia` | 1 |
| System 8 — bateria: Arctis ↔ Razer Viper V4 Pro (klik = następne urządzenie) | plugin + HeadsetControl + HID Razer | 8 |
| Nauka 1–4 — semestr, poczta, USOS, Gmail | `open semestr|poczta|usos|gmail` | 1 |
| Nauka 5–8 | puste („отложено”) | — |
| Nauka 9 — strona Kod | wbudowany Folder | 4 |
| Kod 1 — VS 2026 | `vs` | 1 |
| Kod 2 — git | `git-status`; przytrzymanie → `git-pull` | 1; 6 |
| Kod 3 — GitHub | `github` | 1 |
| Kod 4 — Claude Code | `claude-code` | 1 |
| Kod 5 — SSMS 22 | `app ssms` | 1 |
| Kod 6 — `C:\Projects` | `open projekty` | 1 |
| Kod 7, 8, 9 — VS Code, terminal, build+test | `vscode`, `terminal`, `build-test` | 1 |
| Przycisk 10 na stronach | wbudowane Wstecz | 4 |

## 5. Czego nie wolno zmieniać (cały projekt)
1. Decyzji z `UKLAD.md` — tylko po „да” Wlada. Pozycji „отложено” nie realizować.
2. Urządzenia **komunikacji** (rola Communications) i urządzenia wyjścia Discorda — nigdy. Przełączane jest tylko domyślne wyjście (role Console i Multimedia).
3. Klawisza **End** — w żadnej kombinacji.
4. `git pull` — tylko `--ff-only`. Narzędzie nie robi commit / push / merge / reset w repozytoriach projektów.
5. Sen — tylko `SetSuspendState(hibernate=false)`, nie `rundll32 powrprof.dll,SetSuspendState`.
6. Zakazane: YAMDCC, WinRing0 i inne sterowniki jądra; moduły PowerShell typu AudioDeviceCmdlets.
7. Bez praw administratora w normalnej pracy. Jedyne wyjątki: jednorazowa rejestracja zadania Cooler Boost (część 7, UAC klika Wlad) i instalacja HeadsetControl (Wlad).
8. Pliki Stream Station (`%APPDATA%\HotSpot\StreamDock`, profile, cudze pluginy, folder programu) — nie zmieniać bez kopii zapasowej i „ok”; cudzych pluginów nie ruszać.
9. Zapis do EC laptopa (`Set_*` w `MSI_ACPI`) — tylko bit 7 bajtu 0x98, tylko po potwierdzeniu zwiadem i pierwszy raz przy Wladzie.
10. Format konfiguracji po przyjęciu części 1 — tylko zmiany zgodne wstecz (nowe klucze z wartościami domyślnymi).
11. W `main` nie pisać bezpośrednio; testów nie dopasowywać do kodu.

## 6. Ryzyka (cały projekt)
- **Modern Standby (S0), brak S3** — „sen” może okazać się hibernacją albo nic nie zrobić; `SC_MONITORPOWER` może uśpić PC. → ręczne kontrole R1.5, R1.6; przy problemie — wrócić do Wlada z wariantami. *(Potwierdzone 2026-12-05, §6.0: `sleep` = hibernacja, `screens-off` = sen; decyzja Wlada — bez zmian kodu, zmieniony UKLAD.)*
- **Wyciąganie okna na wierzch** z procesu w tle (Windows blokuje `SetForegroundWindow`) → standardowe obejścia (przywrócenie + `AttachThreadInput` / sztuczny Alt), R1.4.
- **Przełączanie domyślnego urządzenia** wymaga nieudokumentowanego `IPolicyConfig` (publicznego API brak; tak robią wszystkie narzędzia). Może się zmienić w przyszłym Windows.
- **Protokół Stream Station** bez czytelnej dokumentacji (wiki Mirabox renderuje się JS) → część 3 zaczyna się od sondy. *(Zrobione 2026-12-03 — wynik w §3.0.)*
- **MSI_ACPI**: metody ACPI nie są bezpieczne wątkowo, MSI Center pyta równolegle; zadanie „z najwyższymi uprawnieniami” to furtka obejścia UAC → pomocnik tylko w `C:\Program Files\…` (zapis tylko dla admina), wąskie komendy.
- **Discord UIA** kruche (aktualizacje, język) i drzewo „rozgrzewa się” kilka sekund → nazwy elementów w konfigu, zapas (b).
- **Kolejność ekranów**: Windows wymienia najpierw ekran laptopa (`DISPLAY1`), XV272U jest główny (`DISPLAY5`) → „Экран 1” w Discordzie może być laptopem; kalibracja w części 9.
- **Temperatura CPU** bez admina i bez WinRing0 zwykle niedostępna → decyzja (część 5, Wlad 2026-12-05): na pasku obciążenie CPU, GPU % i temperatura z NVML; temperatura CPU — część 7 (EC przez pomocnika), jeśli EC ją podaje.
- **Klawisze multimedialne** trafiają do ostatniego aktywnego odtwarzacza (UKLAD, Główna 6; do 2026-12-05 — Główna 5).
- **Start .NET** ~0,1–0,2 s na komendę CLI (do czasu pluginu).

## 7. Zwiad — uzupełnienie 2026-12-02 (po decyzjach 1A–5A)
- **Discord UIA:** okno `Chrome_WidgetWin_1`; drzewo UIA puste (12 węzłów), dopóki klient UIA o nie nie zapyta; po zapytaniu MSAA (`AccessibleObjectFromWindow`) i kilku sekundach — ~1500 węzłów, 117 przycisków z rosyjskimi nazwami („Заглушить”, „Откл. звук”, „Настройки пользователя”…). Przycisk demonstracji pojawia się tylko w kanale głosowym — start/stop do sprawdzenia z Wladem w kanale (część 9).
- **Monitory:** `\\.\DISPLAY5` = XV272U V3, **główny**, 2048×1152 (skalowanie); `\\.\DISPLAY1` = ekran laptopa, 1536×864, wymieniany pierwszy.
- **MSI Center:** `Base Module\API_NB_Base Module.dll` (.NET) zawiera `WMI_CoolerBoost`, `CMD_FanCoolerBoostON/OFF` i komunikat „Failed to write data {0} into EC address 0x98” → Cooler Boost = bajt EC **0x98** (zgodnie z msi-ec: bit 7). Opakowanie WMI: `MSIWMIACPI2.dll` (`Get_Data/Set_Data`, `Get_Byte/Set_Byte`).
- **MSI_ACPI:** wszystkie metody biorą/zwracają `Package_32` (32 B: wejście — bajt 0 = podfunkcja; wyjście — bajt 0 = powodzenie, `0x00` = błąd). `Get_EC`, `Get_WMI`, `Get_EC2` — tylko wyjście. Bez admina — „Отказано в доступе”.
- **UAC:** `ConsentPromptBehaviorAdmin=5`, bezpieczny pulpit → każde podniesienie uprawnień wymaga kliknięcia Wlada.
- Skrypt zwiadu (tylko odczyt): `tools/zwiad/Zmierz-CoolerBoost.ps1`.

---

# Część 1 — Rdzeń: konfiguracja, CLI, okna, projekty, system

## 1.1 Cel
Działający `ss552.exe` (bez konsoli, bez admina) z konfiguracją i wszystkimi komendami, które nie wymagają audio, MSI, słuchawek, Discord UIA ani pluginu; skróty `.lnk` do podpięcia pod wbudowaną akcję „Open”.

## 1.2 Granice
**Wchodzi:** komendy z §1.3, konfiguracja, log, `deploy.ps1`, `shortcuts`, `diag`, README projektu.
**Nie wchodzi:** audio (część 2), plugin (3), gesty (6), profil Stream Station (4).

## 1.3 Komendy

| Komenda | Działanie |
|---|---|
| `app <nazwa>` | Otwórz lub pokaż (D6). Nazwy z sekcji `apps` konfigu: `claude` (`shell:AppsFolder\Claude_pzs8sxrjxfjjc!Claude`), `telegram`, `steam`, `epic`, `discord` (`Update.exe --processStart Discord.exe`), `ssms`, `taskmgr` |
| `open <klucz>` | Folder / URL / URI z sekcji `links`: `semestr` (`C:\Studia\Semestr 5`), `projekty` (`C:\Projects`), `pobrane` (`shell:Downloads`), `mikser` (`ms-settings:apps-volume`), `ustawienia` (`ms-settings:`), `poczta`, `usos`, `gmail`, `cs2` (`steam://rungameid/730`), `fortnite` (URI z §4 zwiadu) |
| `vs` | VS 2026 z rozwiązaniem bieżącego projektu (`.slnx` przed `.sln`); okno z tym rozwiązaniem już jest → na wierzch |
| `vscode` | `Code.exe <projekt>` (VS Code sam używa istniejącego okna; nie `code.cmd` — mignęłaby konsola) |
| `terminal` | `wt.exe -d <projekt>` |
| `claude-code` | `wt.exe -d <projekt> <claudeCode>` (ścieżka z konfigu, domyślnie `%USERPROFILE%\.local\bin\claude.exe` — nie ma jej w PATH) |
| `git-status` | `wt.exe -d <projekt> cmd /k "git fetch && git status"` |
| `git-pull` | `wt.exe -d <projekt> cmd /k "git pull --ff-only"` |
| `github` | `git remote get-url origin` (w tle) → adres https → przeglądarka; brak → `https://github.com` |
| `build-test` | `wt.exe -d <projekt> cmd /k "dotnet build && dotnet test"` |
| `lock` | `LockWorkStation()` |
| `desktop` | `Shell.Application.ToggleDesktop()` |
| `screens-off` | po ~1 s `SC_MONITORPOWER = 2` do wszystkich okien (bez blokowania na zawieszonych oknach) |
| `sleep` | `SetSuspendState(false, false, false)` |
| `restart` | `shutdown /r /t 0` (w tle) |
| `shortcuts` | skróty `.lnk` dla wszystkich komend z §4 do `%APPDATA%\StreamDeckSS552\skroty\` |
| `diag` | raport tekstowy: konfiguracja, istnienie ścieżek, znalezione procesy/okna → `%APPDATA%\StreamDeckSS552\diag.txt` + otwarcie w Notatniku |

Konfiguracja (szkic; dokładne klucze w E1.1):
```jsonc
{
  // Bieżący projekt — zmieniasz ręcznie
  "project": "C:\\Projects\\Fortnite-ChestCounter",
  "claudeCode": "%USERPROFILE%\\.local\\bin\\claude.exe",
  "apps": { "telegram": { "path": "%APPDATA%\\Telegram Desktop\\Telegram.exe", "process": "Telegram" } /* … */ },
  "links": { "semestr": "C:\\Studia\\Semestr 5", "poczta": "https://poczta.s.tu.koszalin.pl/?_task=mail&_mbox=INBOX" /* … */ }
}
```

## 1.4 Zadania i kolejność
- **E1.1** Szkielet: `Ss552.slnx`, projekty z D2, interfejsy D3, zaślepki (`NotImplementedException`), testy K1.1–K1.12 → czerwone (strażnicy zieloni), stare — brak.
- **E1.2** Kod Core, aż wszystkie testy zielone (testów nie zmieniać; błąd w teście — zgłosić).
- **E1.3** Implementacje Windows + `deploy.ps1` + README projektu; ręczne kontrole R1.x przy Wladzie.
- **E1.4** Raport ✅/❌ po K1.x i R1.x, `PROMPT_KONTYNUACJA.md`, „ok” → scalenie do `main`.

## 1.5 Kryteria gotowości
- **K1.1** Konfiguracja: brak pliku → utworzony z wartościami domyślnymi i komentarzami; poprawny plik → wartości wczytane; komentarze `//` i przecinki końcowe dozwolone; zmienne środowiskowe (`%APPDATA%`…) rozwinięte.
- **K1.2** Konfiguracja: błędny JSON → błąd z numerem linii w logu, kod ≠ 0, plik użytkownika nietknięty (bajt w bajt); brak klucza → wartość domyślna; zły typ → błąd z nazwą klucza.
- **K1.3** CLI: rozpoznaje każdą komendę z §1.3 (wielkość liter bez znaczenia); nieznana komenda / brak argumentu / nieznana nazwa w `app` lub `open` → kod ≠ 0 + wpis w logu, wyjątek nie wychodzi na zewnątrz.
- **K1.4** `app`: widoczne okno procesu → aktywacja, bez uruchamiania; brak widocznego okna → uruchomienie celu z konfigu z argumentami; błąd uruchomienia → log + kod ≠ 0.
- **K1.5** `vs`: `.slnx` przed `.sln`; kilka plików → pierwszy alfabetycznie + ostrzeżenie; brak → `devenv` z folderem; okno `devenv` z nazwą rozwiązania w tytule → aktywacja zamiast nowej instancji.
- **K1.6** Terminal: dokładne linie poleceń — `git fetch && git status`, `git pull --ff-only` (nigdy bez `--ff-only`), `dotnet build && dotnet test`, Claude Code ze ścieżki z konfigu; katalog = projekt; ścieżki ze spacjami (`C:\Studia\Semestr 5`) poprawnie w cudzysłowach.
- **K1.7** `github`: normalizacja `git@github.com:u/r.git`, `ssh://git@github.com/u/r.git`, `https://github.com/u/r.git`, `https://user@github.com/u/r/`, inne hosty → poprawny adres https; brak `origin` / błąd git → `https://github.com`; git w tle (bez okna).
- **K1.8** `open`: folder z `links` musi istnieć (brak → błąd, nic się nie otwiera); URL / URI / `shell:` / `ms-settings:` → ShellExecute; nieznany klucz → błąd.
- **K1.9** System: `lock` → LockWorkStation; `desktop` → ToggleDesktop; `screens-off` → odczekanie ≥ 1 s, potem wyłączenie ekranów; `sleep` → SetSuspendState z `hibernate=false`; `restart` → `shutdown /r /t 0` w tle; żadna komenda nie używa `rundll32`.
- **K1.10** Artefakt: zbudowany `ss552.exe` ma podsystem PE = GUI (bez konsoli) i manifest `asInvoker` (bez admina).
- **K1.11** `shortcuts`: jeden skrót na każdą komendę z §4 (lista stała), nazwy łacińskie bez spacji, cel = wdrożony exe, poprawne argumenty; ponowne uruchomienie nadpisuje tylko własne skróty.
- **K1.12** Log: błędy i ostrzeżenia z czasem w `log.txt`; powyżej 1 MB → `log.old.txt`.

## 1.6 Ręczne kontrole (Wlad + Claude)
- **R1.1** Każda komenda z §1.3 działa na tym PC (lista do odhaczenia).
- **R1.2** Żadna komenda nie miga konsolą.
- **R1.3** Telegram / Discord / Steam z zasobnika → okno na wierzchu.
- **R1.4** Okno wychodzi na wierzch także wtedy, gdy aktywna jest inna aplikacja.
- **R1.5** `sleep`: to sen (Modern Standby), nie hibernacja; wybudzenie działa. **❌ → przyjęte inaczej (2026-12-05, §6.0):** to hibernacja (S4); Wlad: tak zostaje (System 4 ×2 = hibernacja).
- **R1.6** `screens-off`: ekrany gasną, PC nie śpi, muzyka gra; mysz Razer nie budzi ekranów sama. **Wynik 2026-12-05 (§6.0):** ekrany gasną i wracają po ruchu myszy ✅, ale PC od razu śpi (Modern Standby) — Wlad: System 5 = sen. Muzyka i Razer — nie sprawdzane.
- **R1.7** `vs`: ChestTally się otwiera; drugie naciśnięcie → to samo okno.

## 1.7 Ryzyka części 1
- Ograniczenia `SetForegroundWindow` (R1.4).
- Modern Standby (R1.5, R1.6).
- Proces `claude` to i Claude desktop, i Claude Code CLI — CLI nie ma własnego okna, więc szukanie „widocznego okna procesu” go pomija.

---

# Część 2 — Audio

## 2.1 Cel
Komendy dźwięku przez Core Audio (COM, bez modułów PowerShell), gotowe do użycia z CLI i później z pluginu.

## 2.2 Komendy
| Komenda | Działanie |
|---|---|
| `mic` | przełącz mute urządzenia nagrywania o nazwie z konfigu (Fifine) — niezależnie od tego, co jest domyślne |
| `output` | przełącz domyślne wyjście słuchawki (Arctis) ↔ głośniki (GS3) — tylko role Console i Multimedia |
| `volume <cel> <±n>` | cel: `master`, `spotify`, `discord`, `foreground`; n kroków × krok z konfigu (2 %) |
| `mute <cel>` | przełącz wyciszenie celu |
| `diag` (rozszerzenie) | urządzenia, role domyślne, sesje audio z procesami |

## 2.3 Zadania i kolejność
- **E2.1** Interfejs `IAudio` + fałszywa implementacja, testy K2.1–K2.7 (czerwone).
- **E2.2** Logika Core → zielone.
- **E2.3** Implementacja Core Audio (`IMMDeviceEnumerator`, `IAudioEndpointVolume`, `IAudioSessionManager2`, `ISimpleAudioVolume`, `IPolicyConfig`) + ręczne R2.x.
- **E2.4** Raport, PROMPT, „ok” → `main`.

## 2.4 Kryteria gotowości
- **K2.1** `mic`: urządzenie nagrywania dobrane po nazwie z konfigu, nie domyślne; brak urządzenia → błąd, nic nie wyciszone; przełącznik odwraca stan.
- **K2.2** `output`: domyślne = słuchawki → głośniki; inne → słuchawki, jeśli aktywne; słuchawki nieaktywne (wyłączone) → głośniki + komunikat „Arctis niedostępne”; ustawiane wyłącznie role Console i Multimedia.
- **K2.3** `volume`: zmiana o n × krok, obcięcie do 0–100; dotyczy wszystkich sesji procesu na **wszystkich** aktywnych wyjściach (Discord gra na Arctis, gdy domyślne jest GS3).
- **K2.4** `foreground`: proces aktywnego okna → jego sesje; brak → potomkowie (przeglądarki grają z procesu potomnego), potem przodkowie (bez `explorer` i dalej w górę), potem procesy o tej samej nazwie exe; brak → komunikat „brak dźwięku”, nic się nie zmienia. *(Zmiana 2026-12-02 przy E2.1: potomkowie przed przodkami — Opera GX / Chrome.)*
- **K2.5** `mute`: przełącza wyciszenie celu; `master` = domyślne urządzenie wyjścia.
- **K2.6** Nienaruszalność: żadna komenda nie ustawia roli Communications ani urządzenia aplikacji (fałszywy `IAudio` zapisuje każde wywołanie).
- **K2.7** Nazwy urządzeń: dopasowanie fragmentu bez wielkości liter („Sound Blaster GS3” pasuje do „Speakers (Sound Blaster GS3)”); dwa pasujące → błąd niejednoznaczności.
- *(Doprecyzowanie 2026-12-02 przy E2.1: urządzenia szukane tylko w swoim kierunku — „fifine Microphone” wśród nagrywania, bo „Speakers (fifine Microphone)” to wyjście; brak sesji celu → kod 1 + „brak dzwieku” w logu; K2.1/K2.2 obejmują też skróty `mic`, `output`; raport `diag` z urządzeniami i sesjami — test w K2.7.)*

## 2.5 Ręczne kontrole
- **R2.1** `output` naprawdę przełącza dźwięk; Discord dalej gra na Arctis; urządzenie komunikacji bez zmian (Panel dźwięku).
- **R2.2** `mic`: Fifine wyciszony w Windows; czy dioda AM8 reaguje (UKLAD: raczej nie).
- **R2.3** Głośności widoczne w mikserze Windows; `foreground` na Fortnite, GTA V, Spider-Man 2, Subnautica.
- **R2.4** Arctis wyłączone → `output` zostaje na GS3 i loguje komunikat.

## 2.6 Ryzyka części 2
- **Wyłączone Arctis nie znikają z Windows**: odbiornik USB zostaje podłączony, więc urządzenie „Headphones (Arctis Nova 7 Gen 2)” jest dalej aktywne, gdy słuchawki są wyłączone. Część 2 wykrywa tylko wyjęty odbiornik; wyłączone słuchawki rozpozna część 8 (HeadsetControl: `BATTERY_UNAVAILABLE`) i wtedy `output` nie przełączy na Arctis.
- `IPolicyConfig` nieudokumentowany (§6).

---

# Część 3 — Plugin Stream Station (`feature/plugin`)

## 3.0 Wynik sondy E3.0 (2026-12-03; SS-552 + Stream Station 3.10)
Sonda: `tools/sonda` (jednorazowy plugin C#, log `%APPDATA%\StreamDeckSS552\sonda.log`, 403 zdarzenia), instalacja `tools/sonda/Instaluj-Sonde.ps1` (kopia `StreamDock` w `%APPDATA%\StreamDeckSS552\kopie\StreamDock_2026-12-03_233716`). Akcje sondy stoją w profilu „Пользовательские сайты” (górny lewy przycisk zamiast google.com, pokrętło 1 zamiast Alt+←/→ / F5).
- **Start:** natywny exe jako plugin (`CodePathWin`) działa. Argumenty: `-port <n> -pluginUUID <token> -registerEvent registerPlugin -info <json>`; `-pluginUUID` to jednorazowy token rejestracji (nie nazwa pluginu); rejestracja `{"event":"registerPlugin","uuid":<token>}`. UUID pluginu = nazwa folderu bez `.sdPlugin`.
- **`-info`:** `application.language = "ru"`, `application.version = "2.9"` (mimo programu 3.10), `devices[0] = { name: "N4V25", size: 5×3, type: 0 }` — dla hosta SS-552 to Mirabox **N4** (firmware `V3.SS_552.02.014`). `deviceDidConnect.deviceInfo.size` = 1×1 (nieużyteczne).
- **Kontrolery:** na liście akcji tylko `Keypad` (zakładka „Клавиша”) i `Knob` („Ручка”); akcje `Information` i `SecondaryScreen` się nie pojawiają.
- **Współrzędne:** przyciski `row 2` = górny rząd, `row 1` = dolny, `column 0–4` (górny lewy = `0,2`); pokrętła `row 0`, `column 0–3`.
- **Przycisk:** `keyDown` / `keyUp` z rzeczywistymi czasami (`payload`: `coordinates`, `state`, `userDesiredState`). Przytrzymanie 3 s = `keyDown`, po 3 s `keyUp` — bez osobnego zdarzenia; dwukrotne = dwie pary (odstęp ~90 ms). Host sam nie przełącza `state`.
- **Pokrętło:** `dialRotate` zawsze `ticks: ±1` — jedno zdarzenie na ząbek, do ~30/s, bez sklejania; `pressed` zawsze `false`. `dialDown` → `dialUp` zawsze 55–110 ms (naciśnięcie raportowane prawdopodobnie przy puszczeniu — przytrzymanie pokrętła niepotwierdzone).
- **Pasek dotykowy:** tapy i długi dotyk — **żadnego `touchTap`**; swipe przełącza strony profilu wewnątrz programu (`willDisappear` → `willAppear` po ~2 s). Obraz akcji `Knob` (`setImage`) wyświetla się na pasku nad pokrętłem; natywny rozmiar segmentu według wtyczki Mirabox Discord — **176×112** (`viewBox 0 0 176 112`; przyciski — 128×128).
- **Wyświetlanie (przycisk):** `setTitle` z cyrylicą ✅; `setImage` PNG ✅ i SVG (`data:image/svg+xml;base64`) ✅; inne proporcje — wpisane z zachowaniem proporcji; `showOk` ✅, `showAlert` ✅; `setFeedback` — brak efektu; `setState` zmienia stan, ale nie obraz ustawiony przez `setImage`. Nowy obraz pojawia się z widocznym opóźnieniem (host → USB).
- **Czasy:** odpowiedź pluginu ≤ 1 ms od zdarzenia; od startu procesu do rejestracji ~1,4 s.

## 3.1 Cel
`ss552.exe` w trybie pluginu: każda komenda części 1–2 jako akcja przycisku, pokrętła 1–4 jako akcje `Knob` (obrót = głośność, naciśnięcie = mute); komendy wykonywane w procesie pluginu — bez skrótów `.lnk` i bez nowego procesu na każde naciśnięcie.

## 3.2 Granice
**Wchodzi:** tryb pluginu (argumenty, WebSocket, rejestracja, pętla zdarzeń, kolejka), akcje przycisków dla każdego wpisu `ShortcutCatalog`, 4 akcje pokręteł, `showAlert` przy błędzie, komenda `plugin-manifest`, wdrożenie przez `deploy.ps1` do folderu pluginu, zwalnianie obiektów COM w `WindowsAudio`, przeniesienie sondy do kopii.
**Nie wchodzi:** profil i rozmieszczenie akcji, ikony docelowe (część 4); % i informacje na pasku, tryby A/B (5); ikony stanu, gesty podwójne/długie (6); Property Inspector; własne ponowne łączenie (D12).

## 3.3 Decyzje części 3
- **D12** Zamknięcie WebSocketu → proces kończy się (kod 0), tak jak pluginy Mirabox (`process.exit` przy `close`); host uruchamia plugin ponownie. Bez własnego ponownego łączenia (zmiana względem zarysu; sprawdzenie R3.5).
- **D13** Akcje przycisków = `ShortcutCatalog.Entries` (jedno źródło, jak D8): UUID `local.ss552.<Name>` (np. `local.ss552.app-claude`), wykonanie = `Arguments`, nazwa na liście = `SS-552: <Arguments>`, kategoria „SS-552”, jedna wspólna ikona (ikony docelowe — część 4). Manifest generuje `ss552.exe plugin-manifest <folder>` — bez ręcznie utrzymywanej listy.
- **D14** Pokrętła: akcje `Knob` `local.ss552.knob-<cel>`, `<cel>` = `master|spotify|discord|foreground`. `dialRotate` → `volume <cel> <ticks>` (krok `stepPercent` z konfigu), `dialDown` → `mute <cel>`, `dialUp` — nic. Obroty tej samej akcji czekające w kolejce łączone w jedno wywołanie (suma `ticks`; suma 0 → brak wywołania).
- **D15** Wykonanie: to samo `App.Run(args)` co w CLI (konfig czytany przy każdym zdarzeniu — zmiany w `config.json` działają bez restartu); jeden wątek STA z kolejką (COM: Shell, Core Audio) — zdarzenia po kolei, odbiór z WebSocketu nie czeka na komendę. Kod ≠ 0 / wyjątek → `showAlert` na tej akcji; sukces → nic (bez `showOk`).
- **D16** Folder pluginu `%APPDATA%\HotSpot\StreamDock\plugins\local.ss552.sdPlugin\` (D9). Exe pluginu jest zajęty, dopóki działa Stream Station → `deploy.ps1` jak instalator sondy: testy → publish → czeka na zamknięcie Stream Station z zasobnika (klika Wlad) → kopia `StreamDock` (bez cache) → kopiowanie + `plugin-manifest` → start Stream Station. Kopia w `%LOCALAPPDATA%\StreamDeckSS552\app` (skróty CLI) zostaje.
- **D17** Log pluginu do `log.txt`: start, rejestracja, błędy, zamknięcie; pojedyncze zdarzenia nie (obrót do 30/s zapchałby log).
- **D18** Sonda po wdrożeniu pluginu: folder `local.ss552.sonda.sdPlugin` przeniesiony do `%APPDATA%\StreamDeckSS552\kopie\` (nie usuwany); kod `tools/sonda` zostaje w repo.

## 3.4 Zadania i kolejność
- **E3.1** Szkielet w Core: `PluginArgs`, `PluginHost`, `PluginManifest` (zaślepki), próbki zdarzeń z `sonda.log`, testy K3.1–K3.10 (czerwone; serwer testowy WebSocket na 127.0.0.1 przez `HttpListener`, fałszywe `IPlatform` / `IAudio`); dawne 187 zielone.
- **E3.2** Kod Core → zielone (testów nie zmieniać).
- **E3.3** Windows: wybór trybu w `Program`, wątek STA, zwalnianie COM w `WindowsAudio`, `deploy.ps1` (D16), przeniesienie sondy (D18); wdrożenie przy Wladzie, akcje na deku (Claude przez computer use), R3.x.
- **E3.4** Raport ✅/❌, `PROMPT_KONTYNUACJA.md`, LOG, „ok” → scalenie do `main`.

## 3.5 Kryteria gotowości
- **K3.1** Argumenty: `-port <1–65535> -pluginUUID <s> -registerEvent <s> [-info <json>]` w dowolnej kolejności → tryb pluginu; brak któregoś z trzech, zły port → błąd użycia (kod 2 + log), bez połączenia; zwykłe komendy CLI (`app claude`, `diag`…) działają jak dotąd.
- **K3.2** Rejestracja: pierwszy komunikat po połączeniu to dokładnie `{"event":<registerEvent>,"uuid":<pluginUUID>}`; nic nie jest wysyłane przed nim.
- **K3.3** Zdarzenia: prawdziwe komunikaty z sondy (`keyDown`, `keyUp`, `dialRotate` ±1, `dialDown`, `dialUp`, `willAppear`, `willDisappear`, `titleParametersDidChange`, `deviceDidConnect`) odczytane poprawnie (zdarzenie, akcja, `context`, `ticks`); nieznane zdarzenie / pole, zepsuty JSON → pominięte + log, pętla działa dalej.
- **K3.4** Przyciski: `keyDown` akcji `local.ss552.<Name>` → `App.Run` z `Arguments` tego wpisu dokładnie raz, dla każdego wpisu `ShortcutCatalog`; `keyUp`, `willAppear` itp. → nic; nieznany UUID → nic + log.
- **K3.5** Pokrętła: `dialRotate` n → `volume <cel> n`; `dialDown` → `mute <cel>`; `dialUp` → nic; obroty czekające w kolejce → jedno wywołanie z sumą `ticks` (suma 0 → żadnego); obroty różnych pokręteł nie są łączone.
- **K3.6** Błędy: komenda z kodem ≠ 0 lub wyjątkiem → `{"event":"showAlert","context":<context tej akcji>}`; sukces → nic nie jest wysyłane; po błędzie kolejne zdarzenia obsługiwane.
- **K3.7** Kolejka: komendy wykonywane po kolei na jednym wątku STA; komenda blokująca 1 s nie opóźnia odbioru kolejnych komunikatów.
- **K3.8** Zamknięcie: serwer zamyka WebSocket → `Run` kończy się kodem 0 w ≤ 2 s; brak serwera / zerwane połączenie → kod ≠ 0 + log, bez okien.
- **K3.9** Manifest: `plugin-manifest <folder>` zapisuje `manifest.json` (poprawny JSON) z `CodePathWin = ss552.exe`, `SDKVersion = 1`, każdym wpisem `ShortcutCatalog` jako akcją `Keypad`, 4 akcjami `Knob`; UUID unikalne, pliki ikon istnieją; poza folderem docelowym nic się nie zmienia.
- **K3.10** Artefakt: opublikowany `ss552.exe` uruchomiony z argumentami pluginu łączy się z testowym serwerem, rejestruje się, kończy po zamknięciu połączenia z kodem 0, bez okna konsoli.

## 3.6 Ręczne kontrole
- **R3.1** Kategoria „SS-552” w Stream Station: akcje przycisków w „Клавиша”, pokrętła w „Ручка”.
- **R3.2** Przyciski `app-claude`, `open-pobrane`, `desktop` działają od razu; w Menedżerze zadań jeden proces `ss552` (bez nowego procesu na naciśnięcie).
- **R3.3** Pokrętło master: ±2 %/ząbek, szybki obrót bez narastającego opóźnienia; naciśnięcie = mute (Discord zostaje na Arctis).
- **R3.4** Błędna konfiguracja (np. nieistniejący folder projektu + `vs`) → `showAlert` na przycisku.
- **R3.5** Restart Stream Station → plugin startuje (jeden proces); zabity proces `ss552` → host uruchamia go ponownie (D12) — jeśli nie, wracam z wariantami.

**Wynik (2026-12-04, z Wladem):** R3.1 ✅ (kategoria w obu zakładkach); R3.2 ✅ (jeden proces przez wszystkie naciśnięcia); R3.3 ✅; R3.4 ✅ (`vs` przy nieistniejącym folderze → ⚠; config przywrócony z kopii); R3.5 ✅ (zabity proces → nowy po ~1 s; restart Stream Station → jeden proces). Obserwacja: przy wyjściu Stream Station kończy proces pluginu bez zamykania WebSocketu — wpisu „koniec” w logu nie ma (D17 bez skutków praktycznych).

## 3.7 Ryzyka części 3
- Host nie uruchomi ponownie zabitego / zakończonego pluginu → R3.5; wtedy ponowne łączenie na tym samym porcie.
- Opóźnienie zmiany obrazu (USB) — dotyczy części 5–6: `setImage` tylko przy zmianie i nie częściej niż co ~100 ms (wysyłać ostatni stan).
- `application.version` w `-info` = 2.9 — na numer wersji SDK się nie powoływać.
- `deploy.ps1` wymaga zamknięcia Stream Station (exe pluginu zajęty) — jedno kliknięcie Wlada w zasobniku przy każdym wdrożeniu.

---

# Część 4 — Profil Stream Station i ikony (`feature/profil`)

> Odpowiedzi Wlada (2026-12-04): profil budowany **generatorem w kodzie** (najpierw mini-zwiad E4.0); **nadpisać** obecny profil „Пользовательские сайты”; ikony — **tylko glif, bez podpisu**, ładne, statyczne, wszystkie w jednym stylu; swipe po pasku — **odłożony do części 5**.

## 4.0 Zwiad E4.0 — stan wyjściowy i wynik
Już wiadomo z plików (2026-12-04, tylko odczyt):
- Aktywny profil SS-552: `config\StreamDockConfig.ini` → sekcja `[N4V25<serial>DeviceConfig]`, klucz `sdProfilePath` = `profiles\U4DQQ02X-….sdProfile` („Пользовательские сайты”, `DeviceUUID` `N4V25`, `DeviceModel` `20GBA9901`, `DeviceSerialNumber` `4250D2783A4B`).
- `manifest.json` profilu: `Actions` pod kluczami `"kolumna,wiersz"` — `x,2` górny rząd, `x,1` dolny, `x,0` pokrętła. Akcja = `ActionID` (format `xxxxxxxx-xxxx-xxxx-xxxx-xxxxxxxxxxxx`, małe litery i cyfry), `Controller`, `Name`, `Settings`, `State`, `States[].Image`, `UUID`. `Pages.Pages` = lista stron (podprofile `profiles\<ID>.sdProfile` wewnątrz profilu); dziś 2 strony (druga — domyślne akcje Discord Mirabox).
- Obraz akcji pluginu: `"Image": "icon.png"` (względem folderu pluginu). Własne obrazy wbudowanych akcji: `Images\<ID>.mbg` — nagłówek `mbg89a`, to nie zwykły PNG.
- Hotkey: `Settings.Hotkeys[]` z `VKeyCode` (kod VK Windows), `KeyCtrl`, `KeyShift`, `KeyOption` (prawdopodobnie Alt), `KeyCmd` (prawdopodobnie Win), `KeyModifiers` (65536 — znaczenie nieznane); na pokrętle 3 wpisy (lewo, prawo, naciśnięcie).
- Stream Station trzyma własne kopie `manifest.json.A.bak` / `.B.bak` w każdym profilu.
- **Żaden profil nie zawiera folderu** (`profile.openchild`) ani „Wstecz” (`profile.backtoparent`) — format nieznany; w exe hosta jest ustawienie `ProfileUUID`.

**Wynik E4.0 (2026-12-04, z Wladem; Claude przez computer use).** Kopia przed zwiadem: `%APPDATA%\StreamDeckSS552\kopie\StreamDock_E40_2026-12-04_234818`. W edytorze Stream Station środek okna jest teraz widoczny na zrzutach.
- **Z1 Folder ✅** Akcja `com.hotspot.streamdock.profile.openchild`, `Settings.ProfileUUID = "<ID>.sdProfile"`, obraz domyślny `Images/btn_custom_folder`. Zawartość = podprofil `profiles\<ID>.sdProfile\manifest.json` w folderze profilu głównego (`Actions`, `DeviceModel`, `DeviceUUID`, `Name: ""`, `Version: "1.0"`); strony profilu to też podprofile (lista `Pages.Pages`). Wstecz = `com.hotspot.streamdock.profile.backtoparent`, `Settings.ProfileUUID = ""`, obraz `Images/btn_back`; program stawia go sam na `0,2` i w edytorze nie da się go przesunąć, ale wpisany do pliku na `4,1` działa (Z5). **Folder ma własne sloty pokręteł** `x,0`: pusty slot w folderze = pokrętło nic nie robi. Kliknięcie pozycji na liście akcji wstawia ją w pierwsze wolne miejsce (pełna strona → nowa strona); przeciąganie bierze ostatnio zaznaczoną pozycję listy. Stara strona 2 (`K4432639`) zniknęła z dysku razem z wpisem w `Pages` — program sam usuwa podprofil usuniętej strony.
- **Z2 Hotkey ✅** `com.hotspot.streamdock.system.hotkey`, `Settings = { Coalesce: true, Hotkeys: [h0, h1, h2], hotkeyRadioButtonIndex: -1 }`; przycisk używa tylko `h0`, `h1`/`h2` puste (`VKeyCode: -1`). Pola: `KeyCtrl`, `KeyShift`, `KeyOption` (= **Alt**, potwierdzone Alt+Q → `VKeyCode 81`), `KeyCmd` (Win), `RKey*` = klawisze prawe, `VKeyCode` = kod VK Windows, `KeyModifiers` zawsze `65536`, `NativeCode`/`QTKeyCode` = `-1`. Ctrl+Alt+Shift+F7 wpisany do pliku → program pokazuje „L-Ctrl+L-Alt+L-Shift+F7”. Obraz domyślny `Images/btn_custom_trigger_hotkey`. (Ctrl+Alt+Shift i Alt+F-klawisze nie dają się nagrać z computer use — Alt+Shift przełącza układ klawiatury, Alt+F11 to skrót systemowy; nieważne, bo generator pisze plik.)
- **Z3 Multimedia ✅** `com.hotspot.streamdock.system.multimedia`, `Settings.actionIdx`: `0` poprzedni, `1` play/pause, `2` następny (dalej: stop, cisza, głośniej, ciszej); `"Image": ""` = obraz domyślny operacji.
- **Z4 Obrazy ✅** Własny obraz wbudowanej akcji = zwykły PNG w `Images\` profilu (program przeskalował wybrany plik do 126×126 RGB), w `States[0].Image` sama nazwa pliku, bez `Images/`. Akcja pluginu: ścieżka względem folderu pluginu (`icon.png`, też podfolder `ikony/x.png`) **albo** nazwa pliku z `Images\` profilu. Podprofil (strona, folder) bierze obrazy z **własnego** `Images\`.
- **Z5 Edycja z zewnątrz ✅** `manifest.json` zmieniony przy zamkniętym programie (nazwa „SS-552”, hotkey, 3 obrazy o dowolnych nazwach — `Z5BUILTIN.png`, `Z5PLUGINIMG.png`, `ikony/z5-plugin.png` — Wstecz przeniesiony na `4,1`, nowy folder z naszymi ID `z5test01-0000-…` i `Z5CHILD0-0000-…`) → po starcie wszystko widać w programie i **na deku** (Wlad: obrazy widoczne, oba foldery i Wstecz działają, pokrętła w folderze działają wg slotów folderu, pusty slot milczy). Program **nie** przywraca `.A.bak` / `.B.bak`; sam zmienia tylko `Pages.Current` (strona otwarta w edytorze) i formatowanie (`{` `}` w osobnych liniach).
- Po zwiadzie w profilu zostały ślady testów (znikną przy E4.4): strona 2 z dwoma folderami, obrazy Z5, hotkey Ctrl+Alt+Shift+F7 zamiast mtv, Multimedia zamiast starbucks; w folderze pluginu `ikony/z5-plugin.png`.

## 4.1 Cel
Aktywny profil SS-552 zgodny z `UKLAD.md`: strona główna, foldery Gry / System / Nauka / Nauka → Kod, Wstecz, pokrętła, wbudowane akcje (D7) i akcje pluginu, własny zestaw ikon w jednym stylu — generowany komendą `ss552 profile` z jednej mapy w kodzie, odtwarzalny przy każdym wdrożeniu.

## 4.2 Granice
**Wchodzi:** zwiad E4.0; mapa UKLAD → przyciski (§4.4) jako jedno źródło w Core; komenda `profile`; wywołanie z `deploy.ps1`; zestaw ikon (glify) + narzędzie do ich rysowania; ikony w `Images\` stron profilu; statyczne obrazy pokręteł na pasku (176×112).
**Nie wchodzi:** swipe, tryby paska, % na pasku (część 5); ikony stanu i gesty (6) — `mic` i `output` dostają ikonę statyczną; Cooler Boost (7), bateria (8), demonstracja ekranu (9) — ich miejsca puste; Nauka 5–8 (отложено); profile innych urządzeń; zmiany w `StreamDockConfig.ini` (tylko odczyt), w tym `SlideSwitchMode`.

## 4.3 Decyzje części 4
- **D19** Nadpisanie aktywnego profilu N4V25 (dziś „Пользовательские сайты”, folder `U4DQQ02X-…`); ścieżka czytana z `StreamDockConfig.ini`, bez ID wpisanego na sztywno. `Name` → „SS-552”. `Actions` i `Pages` zapisywane w całości: wszystko spoza UKLAD (rezka, strony WWW, hotkeye Ctrl±, Scene Shift, strona 2 z akcjami Discord Mirabox) znika z profilu i zostaje tylko w kopii `kopie\StreamDock_<data>` z `deploy.ps1`. Stare podprofile i obrazy `.mbg` zostają na dysku nieużywane (§8 — nic nie usuwamy). `DeviceUUID`, `DeviceModel`, `DeviceSerialNumber` i nazwa folderu — bez zmian.
- **D20** Jedno źródło: `ProfileLayout` w Core (tabela §4.4) — strona → przycisk → akcja + ikona. Akcje pluginu biorą UUID z `ShortcutCatalog` / `PluginActions` (bez drugiej listy). ID akcji i podprofili deterministyczne (z nazwy strony i klucza przycisku) → ponowne wdrożenie daje te same pliki.
- **D21** Formaty folderu, Wstecz, Hotkey, Multimedia i obrazów — z wyniku E4.0 (§4.0). Wszystkie ikony (wbudowanych akcji i pluginu) jako PNG w `Images\` strony, na której są użyte (główna → `Images\` profilu, folder → `Images\` podprofilu); w `States[0].Image` nazwa pliku. *(Po E4.0: Z4 ✅, warianty zapasowe (a)/(b) niepotrzebne.)*
- **D22** Ikony — jeden styl: kwadrat 126×126, ciemne tło, jeden glif pośrodku, bez napisów, statyczne PNG. Źródła glifów: **Fluent UI System Icons** (Microsoft, MIT, wariant Filled) — akcje ogólne; **Simple Icons** (CC0) — marki (Steam, Discord, Telegram, Spotify, Epic, Claude, GitHub, Gmail, Counter-Strike…) jako jednokolorowe sylwetki; marki, których tam nie ma (VS, VS Code, SSMS), zastępuje glif ogólny. Paczki pobierane jednorazowo (jsDelivr / npm) **po „да” Wlada**; do repo trafiają tylko użyte ścieżki SVG + pliki licencji. Rysowanie: `tools/ikony/Rysuj-Ikony.ps1` + `tools/ikony/ikony.csv` (nazwa, akcent strony, glif, format, dodatki) — HTML z wbudowanym SVG renderuje **Edge headless** (zrzut 1:1), kafle wycina System.Drawing → `assets/ikony/*.png` w repo; Core osadza je jako zasoby (jak `plugin-icon.png`). Bez NuGet (D10). Zmiana względem szkicu: WPF odpadł, bo jego parser ścieżek nie czyta zwartych flag łuków z Simple Icons. **Pobrane 2026-12-05:** `@fluentui/svg-icons` 1.1.347 (MIT), `simple-icons` 16.39.0 (CC0) — `tools/ikony/glify/` (`ZRODLA.md`, licencje). Akcenty stron: Główna #8B5CF6, Gry #22C55E, System #3B82F6, Nauka #F59E0B, Kod #06B6D4; ikona folderu w akcencie strony docelowej; Wstecz w akcencie swojej strony; marki — sylwetka w kolorze strony, nie w barwach marki. **Wybrany wariant A (Wlad, 2026-12-05):** grafitowe tło (gradient radialny z lekkim odcieniem akcentu) + glif w akcencie strony z poświatą; zestaw 50 PNG (`Rysuj-Ikony.ps1 -Wariant A`, 46 × 126×126 + 4 × 176×112).
- **D23** Akcje pluginu biorą ikonę tak samo jak wbudowane — z `Images\` strony (D21); manifest pluginu bez zmian (wspólna `icon.png`, K3.9 bez zmian). *(Zmiana po E4.0: jeden sposób dla wszystkich ikon zamiast osobnych ikon w manifeście pluginu; lista akcji w Stream Station dalej pokazuje wspólną ikonę.)*
- **D24** Pokrętła 1–4 = `knob-master`, `knob-spotify`, `knob-discord`, `knob-foreground` na **każdej** stronie — główna i 4 foldery (Z1: folder ma własne sloty pokręteł, pusty slot nic nie robi). Obraz pokrętła na pasku — statyczny glif 176×112 w tym samym stylu (część 5 zastąpi go dynamicznym).
- **D25** Miejsca części 6–9 (System 4, Gry 4, Gry 5, System 8) — puste do swojej części (System 4 zajęte w części 6, D45); ich ikony rysowane już teraz (cały zestaw w jednym stylu). Kod 2 = `git-status` (przytrzymanie → pull w części 6). `sleep`, `restart`, `git-pull` nie trafiają na pojedyncze naciśnięcie.
- **D26** `ss552 profile` odmawia (kod ≠ 0, nic nie zapisane), gdy działa Stream Station (zapisuje profil na bieżąco i nadpisałby pliki) albo profil docelowy nie należy do urządzenia N4V25. `deploy.ps1`: po instalacji pluginu (Stream Station już zamknięty, kopia zrobiona) → `ss552 profile` → start Stream Station. Kopii `.A.bak` / `.B.bak` generator nie rusza (Z5: program ich nie przywraca). Format zapisu: zwykły JSON UTF-8 z wcięciem 4 spacji (program czyta go bez problemu, sam formatuje po swojemu).
- Swipe: strona 2 znika razem z resztą spoza UKLAD (D19), więc każdy poziom ma jedną stronę; zachowanie swipe (`SlideSwitchMode`) — decyzja w części 5.

## 4.4 Mapa przycisków
Klucze: przycisk 1–5 → `0,2`…`4,2`; 6–10 → `0,1`…`4,1`; pokrętło 1–4 → `0,0`…`3,0`. Kolumna „Ikona” — opis słowny; ostateczne glify i nazwy plików — `tools/ikony/ikony.csv` (plik = `assets/ikony/<nazwa>.png`, nazwa = akcja / cel folderu / `wstecz-<strona>`).

**Główna** (pokrętła — D24) — *Główna 5–7 i System 4 zmienione w części 6 (D45, 2026-12-05).*
| # | Akcja | Ikona |
|---|---|---|
| 1 | `mic` | mikrofon |
| 2 | Hotkey Ctrl+Alt+Shift+F8 (Discord deafen) | słuchawki przekreślone |
| 3 | `output` | głośnik / słuchawki |
| 4 | `app claude` | Claude |
| 5 | `app telegram` | Telegram |
| 6 | Multimedia play/pause | play/pause |
| 7 | Multimedia następny utwór | następny |
| 8 | Folder → Gry | pad |
| 9 | Folder → System | komputer / koło zębate |
| 10 | Folder → Nauka | czapka absolwenta |
| P1–P4 | `knob-master`, `knob-spotify`, `knob-discord`, `knob-foreground` | głośnik, Spotify, Discord, okno |

**Gry**
| # | Akcja | Ikona |
|---|---|---|
| 1 | `app steam` | Steam |
| 2 | `app epic` | Epic |
| 3 | `app discord` | Discord |
| 4 | puste (część 7) | wentylator |
| 5 | puste (część 9) | monitor ze strzałką |
| 6 | `open cs2` | Counter-Strike |
| 7 | `open fortnite` | Fortnite / glif |
| 8 | Hotkey Alt+F10 (klip NVIDIA) | klaps / klip |
| 9 | Hotkey Alt+R (nakładka NVIDIA) | wykres FPS |
| 10 | Wstecz | strzałka wstecz |

**System**
| # | Akcja | Ikona |
|---|---|---|
| 1 | `lock` | kłódka |
| 2 | `app taskmgr` | wykres aktywności |
| 3 | `desktop` | pulpit |
| 4 | `local.ss552.power` (×2 sen, 2 s restart — część 6) | zasilanie |
| 5 | `screens-off` | monitor wyłączony |
| 6 | `open pobrane` | pobieranie |
| 7 | `open mikser` | suwaki |
| 8 | puste (część 8) | bateria |
| 9 | `open ustawienia` | koło zębate |
| 10 | Wstecz | strzałka wstecz |

**Nauka**
| # | Akcja | Ikona |
|---|---|---|
| 1 | `open semestr` | folder |
| 2 | `open poczta` | koperta |
| 3 | `open usos` | dokument / czapka |
| 4 | `open gmail` | Gmail |
| 5–8 | puste (отложено) | — |
| 9 | Folder → Kod | nawiasy `</>` |
| 10 | Wstecz | strzałka wstecz |

**Nauka → Kod**
| # | Akcja | Ikona |
|---|---|---|
| 1 | `vs` | glif „VS” |
| 2 | `git-status` | gałąź git |
| 3 | `github` | GitHub |
| 4 | `claude-code` | Claude w terminalu |
| 5 | `app ssms` | baza danych |
| 6 | `open projekty` | folder z kodem |
| 7 | `vscode` | glif edytora |
| 8 | `terminal` | terminal |
| 9 | `build-test` | młotek / ptaszek |
| 10 | Wstecz (do Nauki) | strzałka wstecz |

## 4.5 Zadania i kolejność
- **E4.0** Zwiad przy Wladzie: kopia `StreamDock`; w programie (Claude przez computer use albo Wlad wg listy) — folder na Główna 10 z „Wstecz”, akcją pluginu i pokrętłem w środku, Hotkey Ctrl+Alt+Shift+F8, Multimedia play/pause, własny obraz na jednej wbudowanej akcji; potem Stream Station zamknięty → odczyt plików (Z1–Z4); próba zmiany pliku z zewnątrz (Z5). Wynik → §4.0, doprecyzowanie D21/D24 i K4.x (zmiany K — pokazać Wladowi). **✅ 2026-12-04** — zmienione: D21, D23 (ikony tylko w `Images\` stron), D24, D26, K4.1, K4.3–K4.7.
- **E4.1** Styl ikon: pobranie glifów (po „да”), `tools/ikony`, podgląd ~6 ikon w 2 wariantach (np. A — grafitowe tło + biały glif; B — grafitowe tło + glif w kolorze strony) → Wlad wybiera.
  - *Stan 2026-12-05:* glify pobrane, `Rysuj-Ikony.ps1 -Podglad` → `tools/ikony/podglad.png` (9 ikon): **A** — grafitowe tło + glif w akcencie strony z poświatą; **B** — kafel w gradiencie akcentu + biały glif z cieniem. **✅ Wlad wybrał A**; pełny zestaw w `assets/ikony/` (50 PNG).
- **E4.2** Szkielet: `ProfileLayout`, `ProfileWriter` (zaślepki), komenda `profile`, testy K4.1–K4.10 (czerwone); stare 302 zielone.
  - *✅ 2026-12-05 (`b2f2e55`):* 65 nowych testów (`K4_00_Profil.cs` — fałszywy `StreamDock` jak u Wlada po E4.0), 64 czerwone, 1 zielony na zaślepce (`profile` bez folderu → Usage); stare 302 zielone.
- **E4.3** Kod → zielone (testów nie zmieniać); pełny zestaw ikon w wybranym stylu.
  - *✅ 2026-12-05:* `Profile.cs` — `ProfileLayout` (§4.4) + `ProfileWriter`; ikony osadzone w Core (`Ss552.Core.ikony.*`); `deploy.ps1` woła `ss552 profile "<StreamDock>"` po manifeście pluginu. **367/367** zielone, testów nie zmieniano. Próba na kopii prawdziwego profilu (scratch, prawdziwy ini z podmienioną ścieżką): kod 0, układ i obrazy jak w §4.4.
- **E4.4** `deploy.ps1` z `profile`; wdrożenie przy Wladzie; R4.x.
  - *✅ 2026-12-05:* wdrożenie przy Wladzie (kopia `kopie\StreamDock_2026-12-05_020414`), kod 0; R4.1–R4.5 ✅ na deku z Wladem (obraz pokrętła z `Images\` profilu widoczny na pasku — ryzyko §4.8 zamknięte); R4.6 ✅ — restart Stream Station + ponowny `deploy.ps1` (kopia `StreamDock_2026-12-05_022157`): 87 plików profilu bajt w bajt, różni się tylko `manifest.json.A.bak` (rotuje go sama Stream Station). Stare puste podprofile i obrazy z poprzedniego profilu zostają w folderze (nieużywane; nic nie usuwamy).
- **E4.5** Raport ✅/❌, `PROMPT_KONTYNUACJA.md`, LOG, „ok” → scalenie do `main`.
  - *✅ 2026-12-05:* K4.1–K4.10 ✅, R4.1–R4.6 ✅; „ok” Wlada → fast-forward `feature/profil` do `main`.

## 4.6 Kryteria gotowości
- **K4.1** Mapa: każda pozycja §4.4 ma dokładnie tę akcję na tym przycisku tej strony; Nauka 5–8 i miejsca części 6–9 puste; przycisk 10 (`4,1`) na Gry / System / Nauka / Kod = `profile.backtoparent` z `ProfileUUID: ""`; Główna 8 / 9 / 10 i Nauka 9 = `profile.openchild`, którego `ProfileUUID` wskazuje istniejący podprofil Gry / System / Nauka / Kod; podprofile mają `DeviceModel` / `DeviceUUID` profilu głównego.
- **K4.2** Akcje pluginu: każdy UUID `local.ss552.*` w profilu istnieje w manifeście pluginu (`ShortcutCatalog` + pokrętła); `sleep`, `restart`, `git-pull` nie występują w profilu.
- **K4.3** Hotkeye (`system.hotkey`, `Coalesce: true`, `hotkeyRadioButtonIndex: -1`): `Hotkeys[0]` = Ctrl+Alt+Shift+F8 (`KeyCtrl`, `KeyOption`, `KeyShift`, `VKeyCode 119`), Alt+F10 (`KeyOption`, `121`), Alt+R (`KeyOption`, `82`); `KeyModifiers 65536`; `Hotkeys[1]`, `[2]` puste (`VKeyCode -1`); w całym profilu nie ma `VKeyCode 35` (End) ani innych hotkeyów.
- **K4.4** Multimedia (`system.multimedia`): Główna 5 `actionIdx 1` (play/pause), Główna 6 `actionIdx 2` (następny). *(Od części 6: Główna 6 i 7 — §6.8, D45.)*
- **K4.5** Pokrętła: `knob-master`, `knob-spotify`, `knob-discord`, `knob-foreground` w slotach `0,0`…`3,0` **każdej** strony (główna + 4 foldery).
- **K4.6** Ikony: każdy niepusty przycisk i pokrętło ma `States[0].Image` = nazwa pliku PNG, który leży w `Images\` tej samej strony; PNG 126×126 (pokrętła 176×112); nazwy łacińskie bez spacji; manifest pluginu bez zmian (K3.9 dalej zielone).
- **K4.7** Zapis: profil docelowy z `StreamDockConfig.ini` (urządzenie N4V25); `DeviceUUID` / `DeviceModel` / `DeviceSerialNumber` i nazwa folderu bez zmian; `Name` = „SS-552”; `Pages.Pages` = tylko strona główna, `Pages.Current` = strona główna; poprawny JSON w UTF-8 (cyrylica); zmieniane tylko pliki w folderze profilu docelowego — inne profile, `config`, pluginy bajt w bajt; `.A.bak` / `.B.bak` nietknięte.
- **K4.8** Determinizm: dwa uruchomienia → identyczne pliki; ID akcji i podprofili unikalne, w formacie Stream Station.
- **K4.9** Odmowa: działa Stream Station / brak `StreamDockConfig.ini` / brak wpisu N4V25 / profil innego urządzenia / zepsuty `manifest.json` → kod ≠ 0 + log, nic nie zapisane.
- **K4.10** CLI: `profile <folder StreamDock>` rozpoznana (wielkość liter bez znaczenia), brak folderu → Usage; pozostałe komendy bez zmian (stare testy zielone). *(E4.2: folder podawany jawnie — `deploy.ps1` przekazuje `%APPDATA%\HotSpot\StreamDock`, test nigdy nie trafi w prawdziwy profil; K4.9 dodatkowo: profil spoza `<StreamDock>\profiles` → odmowa.)*

## 4.7 Ręczne kontrole
- **R4.1** Po `deploy.ps1` deck = tabela §4.4 (każdy przycisk każdej strony).
- **R4.2** Foldery: wejście i wyjście; Wstecz z Kod → Nauka, z Gry / System / Nauka → główna.
- **R4.3** Pokrętła 1–4 działają na każdej stronie.
- **R4.4** Discord deafen (Ctrl+Alt+Shift+F8), klip NVIDIA (Alt+F10), nakładka (Alt+R), Spotify play/pause i następny.
- **R4.5** Ikony czytelne na LCD, jeden styl (ocena Wlada).
- **R4.6** Restart Stream Station i ponowny `deploy.ps1` → układ bez zmian.

## 4.8 Ryzyka części 4
- Stream Station zapisuje profil na bieżąco (każda zmiana w edytorze, nawet zmiana oglądanej strony → `Pages.Current`) → generator tylko przy zamkniętym programie (D26). `.bak` nie są przywracane (Z5).
- Wstecz na `4,1` działa tylko z pliku — w edytorze program go tam nie przeniesie; ręczna edycja folderu w programie może dodać drugi Wstecz na `0,2` (wtedy ponowny `deploy.ps1` przywraca układ).
- Cienkie glify mogą być nieczytelne na LCD 126×126 → wariant Filled, sprawdzenie na deku w R4.5.
- Simple Icons nie ma części marek → glif ogólny.
- Obraz pokrętła pluginu z `Images\` profilu (176×112) nie był sprawdzony w E4.0 (Z4 — tylko przycisk); jeśli pasek go nie pokaże → R4.3/R4.5, zapas: ścieżka względem folderu pluginu (Z4 ✅ dla `ikony/x.png`).
- Nadpisanie usuwa z decku rezka i strony WWW (decyzja Wlada) — zostają tylko w kopii.

## 4.9 Czego nie zmieniać w części 4 (oprócz §5)
Protokołu i logiki pluginu z części 3 (poza ikonami w manifeście); `StreamDockConfig.ini`; profili innych urządzeń; cudzych pluginów; `UKLAD.md`; formatu `config.json`.

---

# Część 5 — Pokrętła i pasek (`feature/pasek`)

> Decyzje Wlada (2026-12-05, wszystkie wg rekomendacji; `UKLAD.md` zmieniony za jego „да”): **(a)** pasek stale pokazuje informacje, obrót / naciśnięcie pokrętła pokazuje na ~3 s głośność tego pokrętła; tapy i „swipe → główna” **usunięte z UKLAD** (nie docierają do pluginu, §3.0; `SlideSwitchMode` bez zmian); segmenty: **zegar | pogoda | CPU | GPU**, temperatura CPU — w części 7; pogoda — **ikona + temperatura**, „да” na pobranie glifów pogody (Fluent UI 1.1.347, jsDelivr).

## 5.0 Stan wyjściowy
- Sonda (§3.0): tapów i swipe brak; `setImage` akcji `Knob` = obraz segmentu paska nad pokrętłem, 176×112; SVG (`data:image/svg+xml;base64`) działa na przycisku; nowy obraz z widocznym opóźnieniem (USB).
- Plugin Discord od Mirabox (`com.hotspot.streamdock.discord`, tylko odczyt) rysuje głośność na pasku właśnie tak: SVG 176×112 z `<text>` (Arial, pogrubiony), glifem i paskiem z `<rect>` → tekst w SVG na pasku działa. Host renderuje przez **Qt5Svg** (`Qt5Svg.dll` w folderze programu) = SVG Tiny 1.2: gradienty tak, **filtry (rozmycie, poświata) nie**.
- Część 4: w profilu pokrętła mają statyczne obrazy 176×112 (`knob-*.png`, akcent strony głównej #8B5CF6) — zostają jako obraz, zanim plugin się zarejestruje (~1,4 s).
- Sprzęt: Intel UHD + RTX 4050 Laptop (Optimus), `C:\Windows\System32\nvml.dll` jest; monitor XV272U podłączony do karty NVIDIA.

## 5.1 Cel
Pasek nad pokrętłami żyje: stale 4 segmenty informacji (zegar, pogoda w Koszalinie, CPU, GPU), a po obrocie / naciśnięciu pokrętła jego segment na ~3 s pokazuje głośność tego celu („Общая 45%”, „Spotify 30%”, „Discord 80%”, nazwa programu z przodu), potem wraca do informacji.

## 5.2 Granice
**Wchodzi:** rysowanie segmentów (SVG w Core), stan paska w pluginie (widoczne konteksty pokręteł, OSD 3 s, odświeżanie, ograniczenie częstotliwości), odczyt poziomu głośności celu, źródła danych (zegar, CPU, GPU przez NVML, pogoda Open-Meteo), nowe klucze `weather` w konfigu, glify pogody i wyciszenia, podgląd wyglądu → wybór Wlada.
**Nie wchodzi:** tapy, swipe (niewykonalne, UKLAD zmieniony); temperatura CPU (część 7); ikony stanu przycisków i gesty (6); zmiany profilu i manifestu pluginu (statyczne obrazy pokręteł z części 4 zostają); pokazywanie zmian głośności zrobionych poza deckiem (mikser Windows) — % tylko po zdarzeniu pokrętła; Property Inspector; `SlideSwitchMode`.

## 5.3 Decyzje części 5
- **D27** Segment = SVG 176×112 (`viewBox 0 0 176 112`) generowany w Core, wysyłany `setImage` jako `data:image/svg+xml;base64` (jak Mirabox). Tylko elementy SVG Tiny (bez `<filter>`), tekst `font-family="Arial"`, styl A z części 4: grafitowe tło, akcent #8B5CF6, „poświata” = gradient radialny (nie rozmycie). Glify (`d` ścieżek Fluent / Simple Icons) osadzone w Core jako zasoby — te same co w ikonach części 4 + pogoda + głośnik wyciszony. Wygląd (E5.1, Wlad wybrał **wariant 2**): liczby w akcencie #8B5CF6, podpisy białe; układ jak `tools/pasek/podglad.png` (dolny wariant).
- **D28** Segment w trybie informacji zależy od pokrętła (= kolumny, D24): `knob-master` → zegar (`21:47` + `пт 05.12`), `knob-spotify` → pogoda (ikona + `3°` + krótki opis po rosyjsku), `knob-discord` → `CPU` + `%` + pasek, `knob-foreground` → `GPU` + `%` + temperatura `°`. Brak danych → `—`.
- **D29** OSD po zdarzeniu pokrętła: po wykonaniu komendy (`volume` / `mute`, K3.5 bez zmian) plugin czyta poziom celu i segment tego pokrętła pokazuje: podpis (`Общая`, `Spotify`, `Discord`, nazwa programu z przodu), glif, `45%` i pasek; wyciszony → glif wyciszenia + `выкл`; brak sesji → `нет звука`. OSD trwa **3 s od ostatniego** zdarzenia tego pokrętła (stała w kodzie), potem informacja. Inne pokrętła bez zmian. Błąd komendy pokrętła → **bez `showAlert`** (na pasku trójkąt zasłania cały segment — uwaga Wlada z R5.2, 2026-12-05), zamiast niego OSD z tym, co da się odczytać (`нет звука`); wpis w logu zostaje. Przyciski — `showAlert` bez zmian (K3.6).
- **D30** Odczyt poziomu (tylko odczyt, bez `Set*`): `master` = głośność / wyciszenie domyślnego wyjścia; `spotify`, `discord`, `foreground` = sesje celu wybrane jak w `volume` (K2.3, K2.4): % = najgłośniejsza sesja (tak jak liczy `volume`), wyciszony = wszystkie sesje wyciszone. Nazwa dla `foreground` = nazwa procesu z dużej litery, > 12 znaków → 11 + `…`; brak procesu → `Игра`.
- **D31** Konteksty: plugin zapamiętuje widoczne akcje pokręteł (`willAppear` → dodaj + od razu obraz, `willDisappear` → usuń). Obrazy tylko dla widocznych kontekstów `knob-*`, nigdy dla przycisków. Na każdej stronie (główna + foldery, D24) działa tak samo.
- **D32** Ograniczenie (§3.7): dla każdego kontekstu obraz wysyłany tylko, gdy się zmienił, i nie częściej niż co 100 ms; po serii wysyłany ostatni stan (wartość końcowa nigdy nie ginie).
- **D33** Odświeżanie: zegar — przy zmianie minuty; CPU i GPU — co 2 s; pogoda — przy pierwszym widocznym segmencie i co 15 min (bez widocznych segmentów — żadnych zapytań). Odczyt CPU / GPU tylko, gdy widoczny jest jakiś segment. Pogoda: błąd → zostaje ostatnia wartość + `[WARN]` w logu; wartość starsza niż 1 h albo brak → `—`. Zapytanie HTTP (limit 10 s) poza wątkiem STA — powolna sieć nie opóźnia pokręteł.
- **D34** Jeden nadawca: wszystkie wiadomości (obrazy, `showAlert`) wysyła wątek STA — czeka na kolejkę z limitem czasu do najbliższego terminu (koniec OSD, odświeżenie, 100 ms). Do kolejki trafiają też `willAppear` / `willDisappear`. Blokada przy `SendAsync` niepotrzebna (zamyka `shortcut:` z części 3).
- **D35** Źródła danych — interfejs `ISensors` (Core; Windows w `Ss552`): CPU % z `GetSystemTimes` (różnica między odczytami), GPU % i temperatura z NVML (`nvml.dll`, P/Invoke; brak biblioteki / błąd → brak danych, bez wyjątku), HTTP GET (pogoda). Bez admina, bez nowych pakietów (D10). Parsowanie odpowiedzi Open-Meteo i mapowanie kodu WMO → glif + opis — w Core.
- **D36** Pogoda: `https://api.open-meteo.com/v1/forecast?latitude=<lat>&longitude=<lon>&current=temperature_2m,weather_code,is_day` — na zewnątrz idą tylko współrzędne. Konfig (zgodnie wstecz, §5.10): nowa sekcja `"weather": { "latitude": 54.19, "longitude": 16.17 }` (Koszalin; przy przeprowadzce — zmiana w konfigu). Kody WMO: 0 ясно (słońce / księżyc wg `is_day`), 1–2 прояснения (słońce / księżyc z chmurą), 3 пасмурно, 45/48 туман, 51–57 морось, 61–67 i 80–82 дождь, 71–77 i 85–86 снег, 95–99 гроза, inne → chmura + `—`; brak danych → chmura, `—`, `нет данных`.

## 5.4 Zadania i kolejność
- **E5.0** Stan wyjściowy (§5.0) ✅ 2026-12-05.
- **E5.1** ✅ 2026-12-05 (glify w repo, podgląd `tools/pasek/podglad.png`, Wlad wybrał wariant 2). Glify pogody i wyciszenia (pobranie — „да” jest) do `tools/ikony/glify/fluent/` (+ `ZRODLA.md`); podgląd: makiety SVG wszystkich rodzajów segmentu (zegar, pogoda dzień / noc, CPU, GPU, OSD: zwykły, wyciszony, brak sesji, długa nazwa) tylko z elementami SVG Tiny → PNG (Edge headless) → Wlad wybiera / poprawia wygląd.
- **E5.2** Szkielet (zaślepki): `ISensors`, rysowanie segmentów, stan paska, pogoda, odczyt poziomu; testy K5.1–K5.10 (czerwone); stare 367 zielone.
  - *✅ 2026-12-05:* `src/Ss552.Core/Strip.cs` (zaślepki: `ISensors`, `Weather`, `StripSvg`, `Strip`), `App.Level`, `WeatherConfig`, `PluginHost(…, strip, level)`, glify osadzone w Core (`Ss552.Core.glify.*`); 122 testy `K5_01…K5_10` + obsługa `K5_00_Pasek.cs` (`FakeTime`, `FakeSensors`, prawdziwa próbka Open-Meteo, `PasekRun`): 120 czerwonych, 2 zielone na zaślepce (strażnicy: przycisk bez `setImage`, zły typ w konfigu); stare 367 zielone.
- **E5.3** Kod Core → zielone (testów nie zmieniać).
  - *✅ 2026-12-05:* `Strip.cs` (`Weather`, `StripSvg` — SVG Tiny, glify jako `<g transform>`, poświata = gradient; `Strip` — widoczne konteksty, OSD 3 s, 100 ms, odświeżanie, pogoda w tle), `AudioCommands.Level`, `App.Level` + pasek w trybie pluginu (gdy są czujniki), `PluginHost`: `willAppear`/`willDisappear` w kolejce, oczekiwanie do terminu paska, jedyny nadawca — wątek STA (D34, `shortcut:` z części 3 zamknięty); szablon konfigu z `weather`. **499/499** (367 + 132; teorie z `MemberData` na zaślepce liczyły się jako 1 test), 8/8 stabilnych przebiegów, testów nie zmieniano.
- **E5.4** Windows: `ISensors` (`GetSystemTimes`, NVML, HTTP), przekazanie do pluginu; `deploy.ps1` przy Wladzie; R5.x.
  - *2026-12-05:* `src/Ss552/WindowsSensors.cs` (`GetSystemTimes`, NVML `nvml.dll` z System32 — init ~66 ms raz, potem ~0 ms; `HttpClient` z limitem 10 s, tworzony leniwie), `Program` przekazuje czujniki. Próba na tym PC (skrypt w scratchpad): CPU 22 %, GPU 14 % / 53°, pogoda 3,6° kod 51; SVG z kodu wygląda jak wariant 2. Wdrożenie przy Wladzie: `deploy.ps1` (kopia `kopie\StreamDock_2026-12-05_025149`), po uwadze z R5.2 (trójkąt `showAlert` na pasku) — D29 / K5.9 zmienione, test przepisany, 500/500, drugi `deploy.ps1` (kopia `StreamDock_2026-12-05_025840`).
- **E5.5** Raport ✅/❌, `PROMPT_KONTYNUACJA.md`, LOG, TODO, README; „ok” → fast-forward do `main`.
  - *✅ 2026-12-05:* K5.1–K5.10 ✅, R5.1–R5.5 ✅, R5.6 (opcjonalna) — nie robiona; „ok” Wlada → fast-forward `feature/pasek` do `main`.

## 5.5 Kryteria gotowości
- **K5.1** Segment informacji: zegar dla zadanego czasu → `21:47` i `пт 05.12` (dni tygodnia po rosyjsku: пн…вс); pogoda → temperatura zaokrąglona z `°` (też ujemna), opis i glif wg kodu WMO i `is_day` (D36); CPU → `12%` + pasek proporcjonalny; GPU → `30%` i `54°`; brak danych → `—`.
- **K5.2** Segment OSD: podpis wg celu (D29, D30), `45%` + pasek proporcjonalny (0 % → pusty, 100 % → pełny), wyciszony → `выкл` + glif wyciszenia, brak sesji → `нет звука`; długa nazwa programu skrócona do 12 znaków z `…`.
- **K5.3** SVG: poprawny XML, `width 176`, `height 112`, `viewBox 0 0 176 112`, bez `<filter>`; znaki `& < > "` w tekstach (nazwa programu) zakodowane; `data:image/svg+xml;base64,` dekoduje się z powrotem do tego samego SVG (UTF-8, cyrylica).
- **K5.4** Odczyt poziomu: `master` = głośność i wyciszenie domyślnego wyjścia; `spotify` / `discord` / `foreground` = sesje celu jak w K2.3 / K2.4 (najgłośniejsza; wyciszony tylko, gdy wszystkie); brak sesji → brak % (bez wyjątku); fałszywy `IAudio` nie notuje żadnego `Set*`.
- **K5.5** Stan paska (fałszywy zegar): `willAppear` pokrętła → od razu obraz informacji dla tego kontekstu; `willDisappear` → koniec obrazów dla niego; zdarzenie pokrętła → OSD na jego widocznych kontekstach; po 3 s od **ostatniego** zdarzenia → informacja; kolejne zdarzenie przedłuża; inne pokrętła bez zmian; akcje przycisków nigdy nie dostają obrazu.
- **K5.6** Ograniczenie: ten sam obraz nie jest wysyłany ponownie; ≤ 1 obraz na kontekst na 100 ms; po serii obrotów ostatnio wysłany obraz = stan końcowy.
- **K5.7** Odświeżanie (fałszywy zegar i `ISensors`): zegar zmienia obraz przy zmianie minuty, nie częściej; CPU / GPU czytane co 2 s i tylko przy widocznym segmencie; pogoda przy pierwszym widocznym segmencie i co 15 min (bez widocznych — zero zapytań); błąd pogody → ostatnia wartość + log; starsza niż 1 h → `—`; zawieszone zapytanie pogody nie opóźnia obsługi pokręteł.
- **K5.8** Pogoda: prawdziwa próbka odpowiedzi Open-Meteo → temperatura, kod, `is_day`; zepsuty JSON / brak pól → brak danych bez wyjątku; adres zawiera współrzędne z konfigu w formacie z kropką (`54.19`, nie `54,19`) i tylko pola `current` z D36.
- **K5.9** Plugin (fałszywa Stream Station): `willAppear` `knob-*` → `{"event":"setImage","context":…,"payload":{"image":"data:image/svg+xml;base64,…","target":0}}`; `dialRotate` → komenda `volume` jak w K3.5, potem `setImage` z OSD; `keyDown` przycisków → bez `setImage`; błąd komendy pokrętła → OSD bez `showAlert`, błąd przycisku → `showAlert` (zmiana 2026-12-05 po R5.2); wszystkie wiadomości z jednego wątku; testy K3.1–K3.10 zielone bez zmian.
- **K5.10** Konfig: `weather.latitude` / `weather.longitude` z domyślnymi wartościami Koszalina w szablonie; stary `config.json` bez sekcji `weather` → wartości domyślne; zły typ → błąd z nazwą klucza (K1.2).

## 5.6 Ręczne kontrole
- **R5.1** Po `deploy.ps1` pasek: zegar zgodny z zegarem Windows, pogoda zgodna z rzeczywistością, CPU ~ Menedżer zadań, GPU % i temperatura ~ Menedżer zadań; czytelne na deku (ocena Wlada).
- **R5.2** Każde pokrętło: obrót → % na swoim segmencie, powrót po ~3 s; szybki obrót płynny, bez narastającego opóźnienia, wartość końcowa = mikser Windows; naciśnięcie → `выкл` / powrót.
- **R5.3** W folderach (Gry, System, Nauka, Kod) to samo; po wejściu / wyjściu z folderu pasek od razu aktualny.
- **R5.4** `foreground` w programie / grze: nazwa programu na segmencie.
- **R5.5** Proces `ss552` w spoczynku: CPU ~0 % w Menedżerze zadań; restart Stream Station → pasek wraca.
- **R5.6** (opcjonalnie, na baterii bez monitora) dyskretna karta usypia mimo odczytu NVML — jeśli nie, wracam z wariantami.

**Wynik (2026-12-05, z Wladem):** R5.1 ✅ (zegar, pogoda ~4° морось, CPU, GPU czytelne); R5.2 ✅ — po pierwszym wdrożeniu uwaga: przy wyłączonym Discordzie obrót / naciśnięcie dawało trójkąt `showAlert` na cały segment → D29 zmienione (pokrętła bez `showAlert`, tylko OSD `нет звука`), po drugim wdrożeniu Wlad potwierdził `нет звука`; R5.3 ✅; R5.4 ✅; R5.5 ✅ (plugin w spoczynku ~0 % CPU przez 20 s, pamięć ~97 MB — do obejrzenia w części 6); R5.6 — nie robiona (opcjonalna). Pytanie Wlada przy R5: ikony przycisków nie pokazują stanu (np. mikrofon) — to część 6 (ikony stanu `mic`, `output`).

## 5.7 Ryzyka części 5
- Qt5Svg nie zna filtrów i części CSS → podgląd E5.1 tylko z elementami SVG Tiny; coś nie wyświetli się na deku → uproszczenie SVG.
- NVML na laptopie z Optimus może nie dawać karcie zasnąć (bateria, bez monitora) → R5.6; zapas: odczyt GPU tylko na zasilaczu albo bez GPU.
- `showAlert` na pokrętle + `setImage` — kolejność na pasku nieznana → R5.2.
- Opóźnienie USB przy szybkim obrocie → D32 (100 ms, ostatni stan), R5.2.
- Open-Meteo niedostępne / brak sieci → `—`, plugin działa dalej.

## 5.8 Czego nie zmieniać w części 5 (oprócz §5)
Zachowania komend i kolejki z części 3 (K3.1–K3.10, sklejanie obrotów, `showAlert`); manifestu pluginu (K3.9); profilu i ikon z części 4 (K4.x); `StreamDockConfig.ini`; cudzych pluginów; `UKLAD.md` poza zmianą z 2026-12-05; istniejących kluczy `config.json`.

---

# Część 6 — Stany i gesty (`feature/gesty`)

> Decyzje Wlada (2026-12-05, wszystkie wg rekomendacji): zwiad E6.0 przed SPEC; przycisk mute na AM8 niewidoczny dla Windows → ograniczenie przyjęte (2a); „brak Arctis” tylko bez urządzenia, stan słuchawek — część 8 (3a); zestaw stanów ikon + podgląd (4); gesty: przytrzymanie 2 s od razu, podwójne 400 ms, restart bez opóźnienia (5a); `local.ss552.power` + zmiana starych K (6); pamięć — pomiar + flagi bez zmian kodu (7a); powtórzenia w logu sklejane (8). **Zmiana UKLAD (prośba Wlada, „да”):** Główna 5 = Telegram, 6 = play/pause, 7 = następny utwór.

## 6.0 Zwiad E6.0 (2026-12-05, przy Wladzie)
Sonda `tools/zwiad/Sonda-Audio.cs` (`dotnet run`, tylko odczyt): `IMMNotificationClient` + `IAudioEndpointVolumeCallback` na aktywnych mikrofonach, kontrolnie odczyt stanu co 500 ms (POLL); log `%APPDATA%\StreamDeckSS552\sonda-audio_E60.log`.
- **Z1** Przycisk mute na samym AM8 (2× z przerwą 5 s): **brak zdarzenia i brak zmiany w POLL** — Windows nie widzi wyciszenia sprzętowego (mute AM8 i mute Windows są niezależne).
- **Z2** Przycisk 1 decku (`mic`) 2×: `OnNotify` Fifine `mute=True` / `mute=False` od razu (kontekst `GUID_NULL`), POLL potwierdza ~0,3 s później. Wywołania na wątkach MTA (3, 6), nie na wątku STA sondy.
- **Z3** Diod AM8 przy `mic` (stara R2.2): **nie zmienia się** (Wlad).
- **Z4** Arctis wyłączone i włączone: urządzenie dalej `ACTIVE` (dongiel), **żadnego zdarzenia** — wyłączenie słuchawek nie jest widoczne w Core Audio.
- **Z5** Szum zdarzeń: przez ~1,5 min jedno `OnPropertyValueChanged` (GS3) — zdarzeń mało.
- Pamięć pluginu (2026-12-05, proces z 02:59): zestaw roboczy 93 MB = **42 MB prywatne** + ~51 MB współdzielonych obrazów DLL (`nvml.dll` 23,5 MB, `System.Private.CoreLib` 15 MB, `shell32`, …); bajty prywatne 46,6 MB.
- **Wynik R6.4 / R1.5 / R1.6 (2026-12-05, przy Wladzie, dziennik System Windows):** laptop ma tylko „S0 low power idle” (Modern Standby) i hibernację, S1–S3 brak (`powercfg /a`). (1) System 4 pojedyncze → brak wywołania ✅. (2) System 4 ×2 → Kernel-Power 187 (wywołujący `…\local.ss552.sdPlugin\ss552.exe`, `SystemAction=2`, `LightestSystemState=2`), potem 42 z `TargetState=5` (**S4 — hibernacja**), przy wybudzeniu Kernel-Boot 27 `boot type 0x2` + metryki firmware, zegar przesunięty o 65 s. Windows bez S1–S3 zamienia `SetSuspendState(false)` na hibernację; oficjalnego API „wejdź w Modern Standby” brak. (3) System 5 (`screens-off`, `SC_MONITORPOWER = 2`) → 566 `MonitorReason=3` (ScMonitorpower), 506 „entering Modern Standby”, po 0,5 s `SleepEntered=true`; wyjście 507 `Reason=32` (mysz), ekran po 0,4 s. Na zasilaczu, z monitorem zewnętrznym — i tak sen. **Decyzja Wlada:** System 5 = sen, System 4 ×2 = hibernacja; kod bez zmian (`sleep` dalej `SetSuspendState(false)`, §5.5), zmieniony UKLAD i opisy w §4 / R1.5 / R1.6 / R6.4. Nazwa akcji w manifeście („×2 sen”) zostaje — tylko etykieta na liście akcji Stream Station.
- **Uwaga środowiska (2026-12-06, przy R6.4):** aplikacja Claude Desktop jest pakietem MSIX (`Claude_pzs8sxrjxfjjc`) — procesy uruchomione z konsoli Claude (CLI, `deploy.ps1`, Stream Station uruchomiona przez `deploy.ps1`) widzą **zwirtualizowany** `%APPDATA%` / `%LOCALAPPDATA%`: nowe foldery najwyższego poziomu (`StreamDeckSS552` w Roaming i Local) trafiły do `%LOCALAPPDATA%\Packages\Claude_pzs8sxrjxfjjc\LocalCache\…`, a zapisy do istniejących folderów (`HotSpot\StreamDock`) — do prawdziwych (wniosek z obserwacji). Skutki: kopie `kopie\*` (862 MB), `skroty\`, `app\ss552.exe`, `diag.txt` i stary `config.json` (2026-12-02) są tylko w folderze pakietu Claude; prawdziwy `config.json` (2026-12-05 07:16, z `weather`) i prawdziwy `log.txt` czyta plugin. Kod narzędzia bez winy (poza Claude działa poprawnie). **Naprawione 2026-12-06 (Wlad w Eksploratorze):** `kopie`, `skroty`, pliki zwiadu skopiowane do prawdziwego `%APPDATA%\StreamDeckSS552`, `app` — do prawdziwego `%LOCALAPPDATA%\StreamDeckSS552`; foldery w pakiecie przemianowane na `StreamDeckSS552_stare` (nie usunięte). Sprawdzone: zapis do logu z konsoli Claude trafia do prawdziwego `log.txt`, nowy folder w pakiecie nie powstaje. Zasada na przyszłość: nowe foldery najwyższego poziomu w `AppData` tworzy Wlad (albo program poza Claude), nie konsola Claude.
- **Wynik E6.5 / R6.7 (2026-12-05, D46):** ten sam scenariusz 10 min (pasek 4 pokręteł + `mic` + `output` + obrót co 1,5 s, ~250 obrazów), 7 wariantów równolegle na kopiach (`SS552_DATA` osobno). Prywatny zestaw roboczy (średnia od 2. min): bez flag **42,5 MB**; `gcConcurrent=0` 42,7; `GCConserveMemory=7` 42,3; `InvariantGlobalization` 42,1; trzy flagi 42,0; ReadyToRun 42,7; ReadyToRun + trzy flagi **41,7 MB (−2 %)**. Start CLI (mediana z 15): 74 ms → 60–74 ms. Pamięć stała przez 10 min (bez wycieku). **Decyzja: flag nie przyjmujemy** (próg −20 % daleko); ~42 MB to podstawa środowiska .NET + COM; realnie mniej dałby dopiero NativeAOT (COM przez `ComImport` do przepisania na `ComWrappers`) — poza zakresem.

## 6.1 Cel
Przyciski pokazują stan: mikrofon (włączony / wyciszony / brak), wyjście (słuchawki / głośniki / głośniki bez Arctis / inne) — od razu po zmianie, także zrobionej poza deckiem (Ustawienia, mikser). System 4: ×2 = sen, przytrzymanie 2 s = restart. Kod 2: krótko = status, przytrzymanie 2 s = pull. Przy okazji: nowa kolejność Główna 5–7, mniej pamięci (jeśli tanio), log bez powtórzeń.

## 6.2 Granice
**Wchodzi:** ikony stanu `mic` i `output` (`setImage` PNG), zdarzenia Core Audio (`IAudio.Watch`), gesty `power` i `git-status` w pluginie, akcja `local.ss552.power` w manifeście, profil (Główna 5–7, System 4), 7 ikon stanu w stylu A (podgląd → wybór Wlada), pomiar pamięci i flagi środowiska .NET, sklejanie powtórzeń w logu.
**Nie wchodzi:** mute sprzętowy AM8 na ikonie (Z1 — niewykonalne bez odpytywania / HID); stan „słuchawki wyłączone” (Z4 — część 8, HeadsetControl); potwierdzenie na przycisku przy geście (`showOk`); opóźniony / odwoływalny restart; strona „Питание” (zapas niepotrzebny — gesty działają); stany innych przycisków; zmiany głośności poza deckiem na pasku (dalej jak §5.2); zmiany kodu dla pamięci.

## 6.3 Decyzje części 6
- **D37** Ikona mikrofonu pokazuje **tylko wyciszenie Windows** urządzenia `audio.microphone` (Z1). Wyciszenie przyciskiem na AM8 jest niezależne — ikona może być zielona przy wyciszonym AM8 (ograniczenie przyjęte, decyzja 2a).
- **D38** „Bez Arctis” = brak **aktywnego** urządzenia `audio.headphones` (dongiel wyjęty / urządzenie wyłączone w Windows). Słuchawki wyłączone przy podłączonym donglu = Arctis obecne (Z4); prawdziwy stan słuchawek — część 8.
- **D39** Stany (nazwa = plik ikony `assets/ikony/<nazwa>.png`, 126×126, styl A, rysuje `Rysuj-Ikony.ps1`):
  - `mic`: `mic-on` (Fifine aktywny, mute = nie; zielony #22C55E), `mic-off` (mute = tak; czerwony #EF4444), `mic-brak` (Fifine nieaktywny; szary).
  - `output` (domyślne wyjście roli Console): `output-sluchawki` (= Arctis), `output-glosniki` (= GS3, Arctis aktywne), `output-bez-arctis` (= GS3, Arctis brak; głośnik + mały znak „brak słuchawek”), `output-inne` (inne urządzenie albo brak domyślnego; szary głośnik). Akcent `output-*` — #8B5CF6 (Główna).
  - Ostateczny wygląd — podgląd E6.1, wybiera Wlad. Obraz wysyłany `setImage` jako `data:image/png;base64,…` (§3.0: PNG na przycisku ✅). Statyczne `mic.png` / `output.png` w profilu zostają (widoczne do rejestracji pluginu).
- **D40** Stan czytany tylko odczytem (bez `Set*`), nazwy urządzeń z konfigu jak w K2.1 / K2.2 (fragment nazwy, tylko aktywne urządzenia), konfig czytany przy każdym odczycie (D15).
- **D41** Zdarzenia zamiast odpytywania: `IAudio.Watch(Action changed)` → `IDisposable`. Windows: `IMMNotificationClient` (domyślne urządzenie, dodanie / usunięcie / zmiana stanu) + `IAudioEndpointVolumeCallback` na każdym aktywnym urządzeniu nagrywania; po zmianie listy urządzeń rejestracja odnawiana poza callbackiem (dokumentacja zabrania rejestracji w `IMMNotificationClient`), osobnym enumeratorem. `changed` przychodzi z wątków MTA (Z2) → plugin tylko wkłada do kolejki jedno zdarzenie „audio” (kolejne sklejane, dopóki czeka); stan czyta i obrazy wysyła wątek STA (D34). Po komendzie `mic` / `output` stan czytany od razu (nie czekamy na zdarzenie). `Watch` tylko w trybie pluginu.
- **D42** Konteksty stanu: plugin zapamiętuje widoczne konteksty akcji `local.ss552.mic` / `local.ss552.output` (`willAppear` → dodaj + od razu obraz, `willDisappear` → usuń; po powrocie z folderu host pokazuje obraz z profilu → wysłać ponownie). Obraz tylko gdy stan kontekstu się zmienił. Inne przyciski — nigdy `setImage`.
- **D43** Gesty (stałe w kodzie): przytrzymanie **2 s**, okno podwójnego **400 ms** (od `keyUp` pierwszego do `keyDown` drugiego; sonda: ~90 ms). Czas zdarzenia = chwila odbioru z WebSocketu (komenda w kolejce nie przesuwa czasów). Przytrzymanie wykonuje komendę **w chwili 2 s**, bez czekania na puszczenie; późniejsze `keyUp` — nic. `willDisappear` kontekstu w trakcie gestu → gest anulowany (zgubione `keyUp` nie może zrestartować PC).
  - `local.ss552.power` (System 4): drugie krótkie naciśnięcie w oknie → `sleep` (na `keyDown` drugiego); przytrzymanie 2 s → `restart` (od razu `shutdown /r /t 0`, decyzja 5a — ryzyko: niezapisana praca); pojedyncze → nic; trzecie szybkie naciśnięcie po `sleep` = nowe pierwsze.
  - `local.ss552.git-status` (Kod 2): `keyUp` przed 2 s → `git-status`; 2 s → `git-pull` (`--ff-only`, §5).
  - Komendy gestów idą tą samą drogą co inne (`App.Run`, kolejka, `showAlert` przy błędzie — K3.6).
- **D44** `local.ss552.power` — nowa akcja `Keypad` w manifeście (nazwa „SS-552: power (×2 sen, 2 s restart)”, ikona jak inne); **nie** wpis `ShortcutCatalog` (to nie komenda CLI, `.lnk` nie powstaje). Kod 2 zostaje `local.ss552.git-status` (UUID bez zmian; zmienia się tylko obsługa w pluginie; `PluginActions.Command` i CLI `git-status` bez zmian).
- **D45** Profil (§4.4 zmieniona): Główna 5 = `app telegram`, 6 = Multimedia play/pause (`actionIdx 1`), 7 = Multimedia następny (`actionIdx 2`); System 4 = `local.ss552.power`, ikona `power.png`.
- **D46** Pamięć (decyzja 7a): z 93 MB zestawu roboczego tylko ~42 MB to pamięć prywatna (§6.0) — reszta to współdzielone DLL. Eksperyment bez zmian kodu, flagi w `Ss552.csproj` po kolei: `ConcurrentGarbageCollection=false`, `System.GC.ConserveMemory`, `InvariantGlobalization` (bez ICU; kod używa `InvariantCulture` / `Ordinal`), ewentualnie ReadyToRun. Przyjęte tylko, gdy prywatny zestaw roboczy pluginu spada ≥ 20 % (ten sam scenariusz: 10 min z paskiem + obroty), wszystkie testy zielone, start CLI nie wolniejszy; inaczej — tylko wpis wyniku w §6.0.
- **D47** Log: kolejne identyczne wpisy (poziom + treść) jednej instancji `FileLog` nie są zapisywane; przed następnym innym wpisem — linia `[INF] poprzedni wpis powtorzony N razy`. Usuwa zalew `[ERR] … brak dzwieku` przy obrocie pokrętła bez Discorda / Spotify. Licznik w pamięci procesu (CLI bez zmian w praktyce: jeden wpis na proces); dostęp z kilku wątków pod blokadą. Uzupełnienie po R6.8 (2026-12-05): wpis błędu `volume <cel> <n>` bez kroku (`volume discord: …`) — szybkie obroty dają różne kroki i bez tego wpisy się nie sklejały; test w K6.9.

## 6.4 Zadania i kolejność
- **E6.0** Zwiad (§6.0) ✅ 2026-12-05; UKLAD Główna 5–7 zmieniony ✅.
- **E6.1** ✅ Ikony stanu: 7 wierszy w `tools/ikony/ikony.csv` (+ kolory stanów w `Rysuj-Ikony.ps1`), podgląd → wybór Wlada → 7 PNG w `assets/ikony/` (osadzane w Core jak reszta).
- **E6.2** ✅ (81 nowych testów, 69 czerwonych + 5 zmienionych starych) Szkielet (zaślepki): `IAudio.Watch`, odczyt stanu, gesty, ikony stanu w `PluginHost`, akcja `power`; testy K6.1–K6.10 (czerwone); zmiany starych testów wg §6.8 (K3.9, K4.1, K4.4 + `ProfileLayoutExpect`) — czerwone do E6.3; reszta starych zielona.
- **E6.3** ✅ Kod Core → zielone (testów nie zmieniać) — 580/580, 5 przebiegów, `3d3d9cf`.
- **E6.4** Windows: `WindowsAudio.Watch` (callbacki COM, odnawianie rejestracji) ✅ `1618f86` — na PC: 2× `mic` → 2 zdarzenia z wątków MTA, po `Dispose` 0; `deploy.ps1` przy Wladzie (kopia `StreamDock`, nowy profil); R6.1–R6.6, R6.8. ✅ wdrożone 2026-12-05 09:18, poprawka logu (R6.8) 09:40; R6.4 odłożone przez Wlada.
- **E6.5** ✅ Pamięć (D46): pomiar przed / po flagach (na kopiach opublikowanego exe z fałszywą Stream Station — bez restartów decka); R6.7 — wynik w §6.0, flag nie przyjęto.
- **E6.6** Raport ✅/❌, `PROMPT_KONTYNUACJA.md`, LOG, TODO, README; „ok” → fast-forward do `main`.

## 6.5 Kryteria gotowości
- **K6.1** Kod 2 (fałszywy zegar): `keyDown` + `keyUp` po < 2 s → `git-status` dokładnie raz, w chwili `keyUp`; trzymanie 2 s → `git-pull` dokładnie raz w chwili 2 s (bez `keyUp`), późniejsze `keyUp` → nic; nigdy obie komendy z jednego naciśnięcia; sam `keyDown` przed 2 s → nic.
- **K6.2** System 4: dwa krótkie naciśnięcia, drugie `keyDown` ≤ 400 ms po pierwszym `keyUp` → `sleep` raz, w chwili drugiego `keyDown`; pojedyncze → nic (także po upływie okna); drugie po > 400 ms → nic (nowe pierwsze); trzymanie 2 s → `restart` raz, w chwili 2 s; trzecie szybkie naciśnięcie po `sleep` → nic; drugie naciśnięcie trzymane 2 s po `sleep` → bez `restart`.
- **K6.3** Czasy i anulowanie: czas zdarzenia = odbiór (komenda blokująca 1 s w kolejce nie zamienia krótkiego naciśnięcia w przytrzymanie, ani dwóch szybkich w dwa pojedyncze); `willDisappear` kontekstu w trakcie trzymania → brak `restart` / `git-pull`; `keyUp` bez `keyDown` → nic; gesty różnych kontekstów niezależne.
- **K6.4** Inne przyciski bez zmian: `keyDown` każdej innej akcji `ShortcutCatalog` → komenda od razu (K3.4); `PluginActions.Command` bez zmian; błąd komendy gestu → `showAlert` na kontekście (K3.6); pokrętła i pasek bez zmian (K5.x).
- **K6.5** Stan audio (fałszywy `IAudio`): `mic-on` / `mic-off` / `mic-brak` i `output-sluchawki` / `output-glosniki` / `output-bez-arctis` / `output-inne` wg D39 (nazwy z konfigu, tylko aktywne urządzenia, rola Console); żadnego `Set*`; niejednoznaczna nazwa → stan `*-brak` / `output-inne` bez wyjątku.
- **K6.6** Ikony stanu w pluginie (fałszywa Stream Station): `willAppear` `mic` / `output` → od razu `{"event":"setImage","context":…,"payload":{"image":"data:image/png;base64,…","target":0}}`, obraz = bajty `<stan>.png` z zasobów; zmiana stanu + powiadomienie → nowy obraz tylko dla widocznych kontekstów tej akcji; ten sam stan → nic; `willDisappear` → koniec obrazów; ponowny `willAppear` → obraz ponownie; po komendzie `mic` / `output` → obraz nowego stanu bez powiadomienia; inne przyciski i pokrętła nie dostają ikon stanu.
- **K6.7** Wątki: `changed` wywołane z obcego wątku → odczyt stanu i `setImage` tylko na wątku `ss552-plugin`; 100 powiadomień naraz → najwyżej kilka odczytów i jeden obraz na zmianę; `Watch` wywołane raz po starcie pluginu, zwolnione (`Dispose`) przy końcu; w CLI — nigdy; wyjątek z `Watch` → `[ERR]` w logu, plugin działa dalej bez zdarzeń.
- **K6.8** Manifest i profil: manifest = wpisy `ShortcutCatalog` + 4 pokrętła + `local.ss552.power` (`Keypad`) — `ShortcutCatalog.Entries.Count + 5` akcji, UUID unikalne; profil: Główna 5 = `local.ss552.app-telegram`, 6 = Multimedia `actionIdx 1`, 7 = Multimedia `actionIdx 2`; System 4 = `local.ss552.power` z `power.png` w `Images\` strony; `sleep`, `restart`, `git-pull` dalej nie w profilu (K4.2).
- **K6.9** Log: 10 identycznych wpisów → 1 linia, a przed następnym innym wpisem `poprzedni wpis powtorzony 9 razy`; różna treść albo poziom → osobne linie; pisanie z 2 wątków naraz bez wyjątku i bez zgubionych innych wpisów; rotacja 1 MB bez zmian (K1.12).
- **K6.10** Zasoby: 7 PNG stanu (D39) w `assets/ikony/`, 126×126, osadzone w Core; ikony profilu i manifestu bez zmian (K3.9 / K4.6 poza §6.8).

## 6.6 Ręczne kontrole
- **R6.1** `mic`: przycisk → ikona zielona / czerwona w ≤ ~1 s; wyciszenie w Ustawieniach Windows → ikona też się zmienia; przycisk na AM8 → ikona bez zmian (D37).
- **R6.2** `output`: przycisk → słuchawki / głośniki; zmiana domyślnego wyjścia w Windows → ikona; Discord dalej na Arctis.
- **R6.3** (opcjonalnie) wyjęty dongiel Arctis → `output-bez-arctis`; po włożeniu → wraca.
- **R6.4** System 4: pojedyncze → nic ✅; ×2 → sen (S0, nie hibernacja; R1.5) — **gest ✅, skutek = hibernacja (§6.0), przyjęte przez Wlada**; przytrzymanie 2 s → **✅ 2026-12-05 09:59:21** (System 1074 od `shutdown.exe`, restart), po starcie Windows Stream Station i plugin wracają same ✅ (prawdziwy `log.txt`: `plugin: start` / `zarejestrowany` 12-05 21:48, 12-06 13:57, 14:23); przytrzymanie 2 s → restart (**przed testem Wlad zapisuje pracę**; po restarcie Stream Station i plugin wracają).
- **R6.5** Kod 2: krótko → terminal z `git fetch` + `git status`; przytrzymanie 2 s → terminal z `git pull --ff-only`.
- **R6.6** Główna 5–7 = Telegram, play/pause, następny; folder → powrót → ikony stanu od razu aktualne.
- **R6.7** Pamięć: prywatny zestaw roboczy przed / po flagach (D46) w tym samym scenariuszu; decyzja zapisana w §6.0.
- **R6.8** Obroty pokrętła Discord przy wyłączonym Discordzie → w `log.txt` jedna linia + licznik powtórzeń.

## 6.7 Ryzyka części 6
- Callbacki COM z wątków MTA + wątek STA pluginu → tylko kolejka (D41); obiekty `IAudioEndpointVolume` z rejestracją muszą żyć do `Unregister` (inaczej brak zdarzeń albo awaria przy zamknięciu).
- Restart przy przytrzymaniu bez opóźnienia — przypadkowe 2 s = utrata niezapisanej pracy (decyzja 5a); zgubione `keyUp` zabezpieczone przez D43 (`willDisappear`).
- `sleep` blokuje wątek STA do wybudzenia — zdarzenia z tego czasu czekają w kolejce (powtórzenia sklejane); po wybudzeniu stan ikon czytany ponownie przy pierwszym zdarzeniu.
- Flagi pamięci zmieniają zachowanie środowiska (np. `InvariantGlobalization` — kultura) → tylko przy zielonych wszystkich testach i R6.7.
- Mute AM8 niezależny od Windows (D37) — możliwe „zielona ikona, a nikt nie słyszy”.

## 6.8 Czego nie zmieniać w części 6 (oprócz §5) i zmiany starych kryteriów
Nie zmieniać: protokołu i kolejki z części 3 poza gestami (K3.1–K3.8, K3.10), paska i OSD (K5.x), formatu `config.json` (bez nowych kluczy), `StreamDockConfig.ini`, cudzych pluginów, roli Communications.
Zmiany starych kryteriów (wymaganie się zmienia — testy poprawiane w E6.2, zgłoszone Wladowi):
- **K3.9** manifest: `Entries.Count + 4` → `+ 5` (akcja `power`).
- **K4.1** mapa: System 4 nie jest już puste (`local.ss552.power`); Główna 5–7 wg D45.
- **K4.4** Multimedia: play/pause na Główna **6**, następny na Główna **7** (było 5, 6).
- `ProfileLayoutExpect` (oczekiwany układ w testach) — wg D45.

---

# Część 7 — Cooler Boost (`feature/cooler`)

> Status (2026-12-06): zwiad E7.0 ✅ (przy Wladzie) — bit 7 bajtu EC 0x98 potwierdzony, format zapisu z kodu MSI Center; decyzje Wlada — wszystko wg rekomendacji; **SPEC części 7 (§7.1–7.8, D48–D57, K7.1–K7.10, R7.1–R7.6) przyjęty** (2026-12-06, „Ok, делай E7.1”); E7.1 ✅ (Z6); E7.2–E7.4 ✅; E7.5 ✅ (instalator przy Wladzie, `deploy.ps1` 2026-12-06 20:35, kopia `StreamDock_2026-12-06_203508`). **K7.1–K7.10 zielone (693/693: 112 nowych + 581 starych); R7.1–R7.6 ✅** — **W `main` (2026-12-06, fast-forward po „Ок, сливай”).**

## 7.0 Zwiad E7.0 (2026-12-06, przy Wladzie)
Skrypt `tools/zwiad/Zmierz-CoolerBoost.ps1` (tylko `Get_*`), uruchomiony przez Wlada w terminalu administratora (poza Claude), 180 s, odczyt co 2 s, co 10 s `Get_Fan(0)` i `Get_Temperature(0)`; Cooler Boost w MSI Center 2× wł./wył. Log `tools/zwiad/cooler-boost-odczyt.log` (poza git, `*.log`).
- **Z1** `Get_WMI` = `01 02 08 00` → WMI **2.8**; `Get_EC` → firmware EC `15K1IMS1.111` (`02012024 9:56:22`).
- **Z2** `Get_Data` z `[0] = 0x98` → `[0] = 01` (powodzenie), `[1]` = **`0x06` wył. / `0x86` wł.**, reszta 30 B = 0. Cztery zmiany dokładnie przy przełączeniach (19:39:10 wł., 19:39:40 wył., 19:40:05 wł., 19:40:49 wył.), pozostałe bity (`0x06`) bez zmian → **Cooler Boost = bit 7 bajtu EC 0x98 — potwierdzone.**
- **Z3** `Get_Fan(0)`: `[1..2]` (big-endian) 173–205 bez CB, **76 przy CB** — odwrotność obrotów (mniej = szybciej); potwierdza, że wentylatory naprawdę przyspieszają. Wzór na RPM niepotwierdzony.
- **Z4** `Get_Temperature(0)`: `[1]` 86 → 50–58 (skok przy starcie skryptu), `[2]` 51 → 44 (spada przy CB). Prawdopodobnie `[1]` = CPU, `[2]` = GPU (°C) — **niepotwierdzone** (porównanie z NVML możliwe dopiero z uprawnieniami admina). EC podaje temperaturę CPU, ale tylko przez `MSI_ACPI` (admin).
- **Z5** Kod MSI Center (zrzut IL, tylko odczyt plików: `Base Module\API_NB_Base Module.dll` z 2026-11-11, `MSIWMIACPI2.dll`): `UserScenario.set_IsCoolerBoost` dla WMI ≥ 2 — odczyt `Get_Thermal` (enum 12) z indeksem 3 → bajt `Data[0]`, `SetBit(7, wł./wył.)`, zapis **`Set_Data` (enum 25), pakiet 32 B: `[0] = 0x98`, `[1] = nowy bajt`** (`Header_Length_For_Set_Method = 1`), reszta 0; błąd → „Failed to write data {0} into EC address 0x98”. `WMI_CoolerBoost` czyta bit i synchronizuje rejestr MSI Center (`Component\Base Module\1_Scenario\Fan` = 2 / 0) — MSI Center przewiduje zmianę bitu z zewnątrz (jak klawisz Cooler Boost).
- **Z6 (E7.1, 2026-12-06 19:58, przy Wladzie, MSI Center w trybie MSI AI Engine)** `tools/zwiad/Przelacz-CoolerBoost.ps1`: `Set_Data([0x98, 0x86])` → `01` (powodzenie), odczyt `0x86`; `Get_Fan` = 76 już po 2 s i przez całe 32 s; **nikt nie cofnął bitu** (AI Engine też nie); `Set_Data([0x98, 0x06])` → `01`, końcowy bajt = wyjściowy `0x06`. Przełącznika w MSI Center nie oglądano: w trybie AI MSI Center nie czyta bitu (Z5: `WMI_CoolerBoost` kończy się dla `Intelligent` = 1 / 2), a pokazuje go tylko w scenariuszu „Ekstremalna wydajność”. Log `tools/zwiad/cooler-boost-zapis.log`.
- **Wniosek:** zapis = `Set_Data([0x98, bajt z odczytu z ustawionym / wyczyszczonym bitem 7])` — tak samo jak MSI Center, w granicach §5.9. Kontrolowany pierwszy zapis — ✅ Z6.

## 7.1 Cel
Przycisk Gry 4 włącza / wyłącza Cooler Boost bez UAC i bez MSI Center (1. naciśnięcie — wł., 2. — wył., UKLAD), a ikona pokazuje stan. Zmiana EC — tylko bit 7 bajtu 0x98 (§5.9), przez mały pomocnik z prawami administratora uruchamiany zadaniem Harmonogramu.

## 7.2 Granice
**Wchodzi:** kontrolowany pierwszy zapis przy Wladzie (E7.1); pomocnik `ss552-cooler.exe` (`toggle` / `stan`); dwa zadania Harmonogramu; instalator z `-Usun`; komenda `cooler` (CLI + akcja pluginu + `.lnk`); ikona stanu Gry 4 (3 stany, podgląd → wybór Wlada); profil Gry 4.
**Nie wchodzi:** temperatura CPU na pasku (decyzja 2a — wymaga stale działającego procesu admina; dane z Z4 zostają w §7.0); stale działający pomocnik i odpytywanie EC (decyzja 1a); otwieranie MSI Center jako zapas (decyzja 7a); inne bajty / bity EC, prędkość wentylatorów, tryby MSI Center; aktualizacja pomocnika przez `deploy.ps1`.

## 7.3 Decyzje części 7
Wlad (2026-12-06): wszystko wg rekomendacji — 1a, 2a, 3a, 4a, 5a, 6a, 7a.
- **D48** EC (z §7.0): odczyt `Get_Data`, pakiet 32 B `[0] = 0x98` → wynik `[0]` = powodzenie (`0x00` = błąd), `[1]` = bajt; zapis `Set_Data`, pakiet 32 B `[0] = 0x98`, `[1]` = nowy bajt, reszta 0 (jak MSI Center, Z5). Nowy bajt = odczytany XOR `0x80` — inne bity nie mogą się zmienić z konstrukcji. Po zapisie zawsze ponowny odczyt i porównanie.
- **D49** Pomocnik `src/Ss552.Cooler` (`net10.0-windows`, **WinExe**, `System.Management` — D10). Logika w Core (`CoolerHelper`, świat zewnętrzny przez `ICoolerEc` — fałszywka w testach); `Program` pomocnika podaje tylko stałą ścieżkę pliku stanu i prawdziwe `ICoolerEc` (WMI `root\WMI`, `MSI_ACPI`, pierwsza instancja). Jedyne wejście = argument: dokładnie `toggle` albo `stan`; cokolwiek innego → kod 2, zero wywołań EC, plik stanu nietknięty. Nie czyta `config.json`, zmiennych środowiska ani plików użytkownika; nie pisze logu (błąd → pole `blad` w pliku stanu).
- **D50** Zadania Harmonogramu w folderze `\StreamDeckSS552\`: `Cooler toggle` i `Cooler stan`; akcja = pełna ścieżka `C:\Program Files\StreamDeckSS552\ss552-cooler.exe` + stały argument; konto Wlada, tylko gdy zalogowany (interaktywnie), **najwyższe uprawnienia**; bez wyzwalaczy (tylko na żądanie); `MultipleInstances = IgnoreNew`; limit czasu 1 min; start także na baterii (`AllowStartIfOnBatteries`, `DontStopIfGoingOnBatteries` — domyślnie zadanie nie rusza bez zasilacza).
- **D51** Plik stanu `%ProgramData%\StreamDeckSS552\cooler.json`, UTF-8 bez BOM: `{"stan": "on" | "off" | "blad", "bajt": "0x86", "czas": "<UTC ISO-8601>", "blad": "<komunikat>"}` (`bajt` — gdy odczytany, `blad` — tylko przy błędzie). Zapis atomowy: plik tymczasowy w tym samym folderze → zamiana. Folder tworzy instalator z ACL: SYSTEM i Administratorzy — pełna kontrola, Użytkownicy — tylko odczyt, bez dziedziczenia (domyślny ACL `ProgramData` pozwala użytkownikom tworzyć pliki → ryzyko podstawienia dowiązania pod zapis z prawami admina). Pomocnik folderu nie tworzy (brak folderu → kod 1, bez pliku). Odczyt pliku przez ss552 z `FileShare.Delete` — nie blokuje zamiany pliku przez pomocnika.
- **D52** Komenda `cooler` (wpis w `ShortcutCatalog` → akcja `local.ss552.cooler` i `.lnk`): `schtasks.exe /run /tn "\StreamDeckSS552\Cooler toggle"` w tle (`RunHidden`, limit 5 s), potem czekanie na plik stanu z `czas` ≥ chwila startu komendy (co 100 ms, ≤ 5 s); `on` / `off` → kod 0, `blad` → błąd z komunikatem pomocnika. Ścieżka pliku stanu — `AppPaths.CoolerStateFile` (domyślnie `%ProgramData%\…`, w testach — katalog tymczasowy).
- **D53** Ikona stanu (rozszerzenie `StateIcons`, zasady D42 bez zmian): akcja `local.ss552.cooler`, stany `cooler-on` / `cooler-off` / `cooler-brak`. Odczyt: plik stanu z `czas` ≤ 5 s temu → stan z pliku bez zadania; starszy / brak → `schtasks /run … Cooler stan` raz i czekanie jak w D52; `blad`, brak zadania, brak / uszkodzony plik, przekroczony czas → `cooler-brak`. Po komendzie `cooler` → `Changed()` (plik świeży → bez drugiego uruchomienia pomocnika). `willAppear` → odczyt (D42: świeży stan po otwarciu strony Gry). Flagi odczytu osobno dla każdej akcji: powiadomienie audio (D41) odczytuje tylko mic / output, nigdy cooler (inaczej każdy obrót pokrętła przy otwartej stronie Gry mógłby uruchamiać pomocnika).
- **D54** Brak pomocnika (decyzja 7a): `schtasks` ≠ 0 → `[ERR] cooler: brak pomocnika (zadanie \StreamDeckSS552\Cooler toggle)`, kod ≠ 0 → `showAlert` (K3.6), ikona `cooler-brak`. MSI Center nie jest otwierany.
- **D55** Instalator `tools/cooler/Instaluj-Cooler.ps1` (uruchamia Wlad w terminalu administratora, poza Claude): sprawdza prawa admina; `dotnet publish src/Ss552.Cooler -c Release` do folderu tymczasowego; kopiuje do `C:\Program Files\StreamDeckSS552\`; tworzy `%ProgramData%\StreamDeckSS552\` z ACL D51; rejestruje zadania D50 (`-Force` = podmiana); uruchamia `Cooler stan` i wypisuje plik stanu. `-Usun`: wyrejestrowuje zadania, usuwa oba foldery. `deploy.ps1` pomocnika nie dotyka (nowa wersja pomocnika = ponowny instalator).
- **D56** Ikony: 3 PNG 126×126 w stylu A, akcent Gier #22C55E (`tools/ikony/ikony.csv` + `Rysuj-Ikony.ps1`), podgląd → wybór Wlada (E7.2); statyczne `cooler.png` w profilu zostaje (widoczne do rejestracji pluginu).
- **D57** Pierwszy zapis EC (E7.1, decyzja 5a) przed testami i kodem: jednorazowy `tools/zwiad/Przelacz-CoolerBoost.ps1` (Wlad, admin, poza Claude): odczyt → zapis wg D48 (wł.) → odczyt → 30 s obserwacji (`Get_Fan`, MSI Center pokazuje wł.? nie cofa?) → zapis bajtu wyjściowego → odczyt = bajt wyjściowy; przywrócenie także przy błędzie (`finally`); log jak w E7.0. Gdy MSI Center cofa bit albo zapis się nie udaje — stop, wrócić do Wlada z wariantami.

## 7.4 Zadania i kolejność
- **E7.0** ✅ Zwiad (§7.0).
- **E7.1** ✅ Kontrolowany zapis przy Wladzie (D57) → wynik w §7.0 (Z6).
- **E7.2** ✅ Ikony stanu: 3 wiersze w `ikony.csv`, podgląd → wybór Wlada → 3 PNG w `assets/ikony/`.
- **E7.3** ✅ Szkielet (zaślepki): `CoolerHelper`, `ICoolerEc`, stan z pliku, komenda `cooler`, `StateIcons` z `cooler`, projekt `src/Ss552.Cooler` w `Ss552.slnx`; testy K7.1–K7.10 (czerwone) + zmiany starych testów wg §7.8.
- **E7.4** ✅ Kod Core + pomocnik → wszystkie zielone (testów nie zmieniać) — 693/693 (2026-12-06).
- **E7.5** ✅ Instalator (D55) → Wlad instaluje (UAC) → R7.2–R7.3; `deploy.ps1` przy Wladzie (nowy plugin + profil, kopia `StreamDock`) → R7.4–R7.6.
- **E7.6** Raport ✅/❌, `PROMPT_KONTYNUACJA.md`, LOG, TODO, README; „ok” → fast-forward do `main`.

## 7.5 Kryteria gotowości
- **K7.1** Argumenty pomocnika: `CoolerHelper.Run` przyjmuje tylko `["toggle"]` i `["stan"]`; brak, inne słowo, inna wielkość liter, więcej argumentów → kod 2, **zero** wywołań `ICoolerEc`, plik stanu nie powstaje / nie zmienia się.
- **K7.2** `stan`: jeden odczyt `Get_Data` z `[0] = 0x98`; bit 7 = 1 → `on`, 0 → `off`, `bajt` = odczytany bajt; **zero** zapisów; nieudany odczyt (wyjątek, `[0] = 0`, wynik krótszy niż 2 B) → `stan: blad` z komunikatem, kod ≠ 0.
- **K7.3** `toggle` (wszystkie 256 wartości bajtu): odczyt → dokładnie jeden `Set_Data` z pakietem 32 B `[0x98, b XOR 0x80, 0 × 30]` → ponowny odczyt → plik ze stanem z ponownego odczytu, kod 0; zapisany bajt różni się od odczytanego **tylko bitem 7**. Nieudany pierwszy odczyt → **zero** zapisów, `blad`; nieudany zapis (wyjątek / `[0] = 0`) → `blad`, bez ponowienia; ponowny odczyt ≠ oczekiwany → `blad` z odczytanym bajtem, kod ≠ 0.
- **K7.4** Plik stanu: format D51 (UTF-8 bez BOM, `czas` w UTC), zapis przez plik tymczasowy w tym samym folderze (po zapisie brak plików tymczasowych); `CoolerState.Read`: brak pliku, pusty, uszkodzony JSON, nieznany `stan` → stan `brak` bez wyjątku; brak folderu → kod ≠ 0, folder nie powstaje.
- **K7.5** Komenda `cooler` (fałszywa platforma, katalog tymczasowy): `RunHidden("schtasks.exe", "/run /tn \"\StreamDeckSS552\Cooler toggle\"", …)` dokładnie raz; świeży plik `on` / `off` → kod 0; `blad` → kod ≠ 0 i `[ERR] cooler: <komunikat pomocnika>`; `schtasks` ≠ 0 → kod ≠ 0 i `[ERR] cooler: brak pomocnika …`, bez czekania 5 s; brak świeżego pliku w 5 s (stary `czas`) → kod ≠ 0 po ≤ 5 s (fałszywe `Wait`).
- **K7.6** Ikona Gry 4 (fałszywa Stream Station): `willAppear` `local.ss552.cooler` + świeży plik → obraz stanu bez `schtasks`; stary / brak pliku → `Cooler stan` raz, potem obraz `cooler-on` / `cooler-off`; `blad` / brak zadania → `cooler-brak`; `keyDown` → komenda `cooler` → nowy obraz bez drugiego uruchomienia `Cooler stan`; ten sam stan → bez obrazu (K6.6); błąd komendy → `showAlert` (K3.6); powiadomienie audio → bez `Cooler stan`; inne przyciski i pokrętła bez obrazów cooler.
- **K7.7** Manifest i profil: `cooler` w `ShortcutCatalog` (akcja `local.ss552.cooler`, skrót `.lnk`); manifest = `ShortcutCatalog.Entries.Count + 5` (wzór bez zmian); profil: Gry 4 (`3,2`) = `local.ss552.cooler` z `cooler.png` w `Images\` strony; reszta profilu jak w §4.4 / D45.
- **K7.8** Zasoby: `cooler-on.png`, `cooler-off.png`, `cooler-brak.png` w `assets/ikony/`, 126×126, osadzone w Core; `StateIcons.States` = 7 stanów z części 6 + 3 cooler.
- **K7.9** Artefakt pomocnika: `ss552-cooler.exe` powstaje z `src/Ss552.Cooler`, jest WinExe (bez konsoli); uruchomiony bez admina z argumentami innymi niż `toggle` / `stan` (brak, `TOGGLE`, `toggle x`, `set`) → kod 2 w < 5 s, bez okna.
- **K7.10** Niezmienność reszty: wszystkie stare testy zielone (poza zmianami §7.8); CLI bez admina — żadna komenda `ss552` nie wywołuje `MSI_ACPI` ani nie podnosi uprawnień (jedyna droga do EC = `schtasks /run` zadań D50).

## 7.6 Ręczne kontrole
- **R7.1** (E7.1) Kontrolowany zapis (D57): bit 7 wł. → `Get_Fan` ~76, MSI Center pokazuje wł. i nie cofa przez 30 s; wył. → bajt = wyjściowy. **✅ 2026-12-06 (Z6)** — w trybie AI Engine; „MSI Center pokazuje wł.” nie do sprawdzenia w tym trybie (Z5).
- **R7.2** Instalator: pliki w `C:\Program Files\StreamDeckSS552\`; `schtasks /query /tn "\StreamDeckSS552\Cooler toggle" /xml` — argument `toggle`, `HighestAvailable`, `IgnoreNew`, bez wyzwalaczy (to samo dla `stan`); `icacls %ProgramData%\StreamDeckSS552` — Użytkownicy tylko odczyt; plik stanu po `Cooler stan`. **✅ 2026-12-06 20:31** (Wlad, terminal administratora): oba zadania — `HighestAvailable`, `InteractiveToken`, konto Wlada, `IgnoreNew`, `PT1M`, start na baterii, bez wyzwalaczy; ACL folderu: SYSTEM i Administratorzy (F), Użytkownicy (RX), bez dziedziczenia, plik dziedziczy; `Cooler stan` → wynik 0, `{"stan":"off","bajt":"0x06"}` — odczyt EC z C# (WMI) działa.
- **R7.3** Bez UAC: `ss552 cooler` z konta Wlada (bez admina) przełącza Cooler Boost w ≤ ~1 s, bez okna; drugi raz — wyłącza; MSI Center pokazuje to samo. **✅ 2026-12-06 20:37** (Wlad, zwykły terminal, `IsInRole(Administrator)` = False): `ss552 cooler` → kod 0, `on` / `0x86`, potem kod 0, `off` / `0x06`, bez okna i bez UAC. „MSI Center pokazuje to samo” — nie do sprawdzenia w trybie AI Engine (Z5). Uwaga: pierwszy przebieg (20:35) poszedł z terminala administratora razem z `deploy.ps1` → Stream Station i plugin działały jako admin; po restarcie Stream Station z menu Start — bez admina.
- **R7.4** Deck: Gry 4 → wł. / wył., ikona w ≤ ~1 s; zmiana w MSI Center przy zamkniętej stronie → po otwarciu Gier ikona aktualna. **✅ 2026-12-06 20:41** (Wlad, Stream Station i plugin bez admina): otwarcie Gier → `Cooler stan` (20:41:38, plik starszy niż 5 s), Gry 4 ×2 → wł. / wył., ostatni `Cooler toggle` 20:41:56 wynik 0, plik `off` / `0x06`, log bez błędów. Zmiany z MSI Center nie sprawdzano (tryb AI Engine, Z5) — mechanizm odczytu po otwarciu strony potwierdzony.
- **R7.5** `Instaluj-Cooler.ps1 -Usun` → zadania i foldery usunięte; Gry 4 → ⚠ i `cooler-brak`; ponowna instalacja → działa. **✅ 2026-12-06 20:45–20:46** (Wlad): `-Usun` → oba zadania, folder zadań, `Program Files\StreamDeckSS552` i `ProgramData\StreamDeckSS552` usunięte; Gry 4 → ⚠ i `cooler-brak`, w logu `[ERR] cooler: brak pomocnika (zadanie \StreamDeckSS552\Cooler toggle)`; ponowna instalacja → `Cooler stan` `off` / `0x06`, ACL jak w R7.2, otwarcie Gier → `Cooler stan` (20:46:19). Pierwszy `Cooler toggle` po ponownej instalacji — w R7.6.
- **R7.6** Po restarcie i po hibernacji (System 4 ×2): zadania działają; ikona = stan EC (Cooler Boost po restarcie zwykle wył.). **Hibernacja ✅ 2026-12-06** (Wlad): CB wł. → System 4 ×2 (uśpienie 20:48:51, wybudzenie 20:50:00, Kernel-Boot 27) → po wybudzeniu wentylatory normalne, ikona od razu `cooler-off` bez naciskania: **hibernacja zeruje bit 7**, a Stream Station po wybudzeniu sama wysyła `willAppear` → `Cooler stan` (20:51:18) → `off`; Gry 4 → `Cooler toggle` (20:51:19) wynik 0, `on` / `0x86`. **Restart ✅ 2026-12-06** (Wlad): CB wł. → System 4 przytrzymanie 2 s → start systemu 20:54:50, Stream Station i plugin same, bez admina (20:56:27 / 20:56:35) → otwarcie Gier → `Cooler stan` (20:56:45) wynik 0, `off` / `0x06` (restart też zeruje bit 7), ikona `cooler-off`. Gry 4 po restarcie nie naciskano — `Cooler toggle` po restarcie niesprawdzony osobno (to samo zadanie co po hibernacji, `Cooler stan` po restarcie działa).

## 7.7 Ryzyka części 7
- MSI Center może cofać bit (scenariusze, timer `CoolerBoost_Timer`) → R7.1 przed kodem; przy problemie — wrócić do Wlada.
- Metody ACPI nie są bezpieczne wątkowo, MSI Center pyta równolegle → pomocnik robi 3 wywołania na naciśnięcie, bez odpytywania.
- Zadanie „z najwyższymi uprawnieniami” uruchomi każdy proces Wlada → furtka ograniczona do przełączenia bitu 7 (stałe argumenty, pomocnik w `Program Files`, ACL D51). Ale zadanie na koncie Wlada dziedziczy jego środowisko (np. `CORECLR_PROFILER*`, `DOTNET_STARTUP_HOOKS`, `DOTNET_ROOT`) → proces Wlada mógłby przez nie wykonać kod jako admin. Na koncie administratora z UAC to nie nowa furtka (UAC nie jest granicą bezpieczeństwa); przy przejściu na konto standardowe — zadania na `SYSTEM` z prawem uruchamiania dla Wlada.
- Wątek STA pluginu czeka na pomocnika do 5 s (toggle, odczyt po otwarciu strony) — inne zdarzenia w tym czasie czekają w kolejce.
- Aktualizacja BIOS / EC / MSI Center może zmienić adres lub znaczenie bitu → ponowny odczyt po zapisie (D48) wykryje rozjazd; po aktualizacjach — powtórzyć R7.1.
- Instalacja i R7.x tylko z terminala Wlada (poza Claude): konsola Claude jest w pakiecie MSIX (§6.0), a podnoszenie uprawnień z niej blokuje system uprawnień Claude.

## 7.8 Czego nie zmieniać w części 7 (oprócz §5) i zmiany starych kryteriów
Nie zmieniać: protokołu, kolejki i gestów (K3.x, K6.1–K6.4), paska i OSD (K5.x), ikon stanu mic / output (K6.5–K6.7), formatu `config.json` (bez nowych kluczy), `StreamDockConfig.ini`, cudzych pluginów, innych bajtów EC.
Zmiany starych kryteriów (wymaganie się zmienia — testy poprawiane w E7.3, zgłoszone Wladowi):
- **K4.1** / `ProfileLayoutExpect`: Gry 4 (`3,2`) nie jest już puste — `local.ss552.cooler` (D25: „puste do swojej części”); w `K4_01_Mapa.MiejscaPozniejszychCzesci_Puste` usunięty przypadek `gry 3,2`.
- **K6.10**: lista stanów — 7 z części 6 + 3 cooler (K7.8); 7 PNG z części 6 bez zmian.
- Liczby wpisów `ShortcutCatalog` / akcji manifestu / skrótów `.lnk` rosną o 1 (testy liczą ze wzoru — bez zmian kodu testów).

---

# Część 8 — Bateria (Arctis, Razer) i zwijanie aplikacji (`feature/bateria`)

## 8.0 Zwiad E8.0 (2026-12-06 i 2026-12-18, przy Wladzie, tylko odczyt)
Sondy `tools/zwiad/Sonda-Razer.cs` (jednorazowo; `petla <min>` — mysz i Arctis co 2 s, w logu tylko zmiany) i `tools/zwiad/Sonda-Okna.cs`, bez admina. Logi `tools/zwiad/*.log` (poza git).
- **Z1 Razer — protokół.** OpenRazer (`master`, 12.2026) zna Viper V4 Pro: `0x00E6` = odbiornik, `0x00E5` = przewód; `transaction_id 0x1F`, **interfejs 3** (`index = 0x03`, nie 0 jak starsze myszy), czekanie 59,9 ms; odczyt poziomu `07/80` (`arg[1]` 0–255), ładowania `07/84` (`arg[1]` 0/1). Raport 90 B: status, tid, 2 B pakietów, protokół, rozmiar, klasa, id, 80 B argumentów, CRC = XOR bajtów 2–87, 0.
- **Z2 Razer — Windows.** Jedyna kolekcja z raportem feature 91 B (ID 0 + 90 B): `HID\VID_1532&PID_00E6&MI_03` (usage page `0x000C`, usage `0x0001`). `CreateFile` z dostępem 0 (bez admina) → `HidD_SetFeature` → 60 ms → `HidD_GetFeature`: status `0x02`, CRC zgodne, **99 %** (06.12), **64 %** (18.12); ładowanie 0. Synapse niepotrzebny.
- **Z3 Mysz wyłączona.** Od razu `status 0x04` (brak odpowiedzi myszy) na oba polecenia, przez cały czas wyłączenia (18.12 21:34:01–21:35:07 przy 60 s Wlada). **Po włączeniu pierwsza odpowiedź przez 1–3 s = `255` (fałszywe 100 %)**, potem prawdziwa (63 %). Raz (krótkie wył./wł.) odbiornik przeenumerował się w Windows (`LastArrivalDate` 21:32:38) i interfejs MI_03 zniknął na ~6 s → ścieżkę urządzenia szukać przy każdym odczycie, uchwytu nie trzymać.
- **Z4 Ładowanie myszy — niesprawdzone** (Wlad nie ma kabla). Urządzenie `00E5` nigdy nie pojawiło się w Windows.
- **Z5 Uśpienie myszy:** mysz leżała bez ruchu od 21:35:10 do końca obserwacji (21:46) — **przez ponad 10 min odbiornik odpowiadał poprawnie (63 %), uśpienia nie było**. Spadek 06.12 22:24:05–22:24:34 to najpewniej wyłączenie przez Wlada.
- **Z6 HeadsetControl 4.3.0.** Oficjalny instalator `headsetcontrol-windows-x86_64-setup.exe` (2 036 769 B, podpis GPG Denisa Arnsta / Sapd ✅, bez Authenticode) → `C:\Program Files\headsetcontrol 4.3.0\bin\headsetcontrol.exe`, **bez PATH**, folder z numerem wersji. Arctis `1038:227E` = „Arctis Nova 7 Gen 2” (README HeadsetControl). `-b -o json` ~65 ms.
- **Z7 Arctis — stany** (`devices[0]`): włączone → `"status":"success"`, `battery {"status":"BATTERY_AVAILABLE","level":61}`; ładowanie → `BATTERY_CHARGING` z poziomem; **wyłączone → `"status":"partial"`, `{"status":"BATTERY_UNAVAILABLE","level":-1}`, kod wyjścia 0** (tekstowo: „Device is offline or not responding”); po włączeniu poziom wraca po kilku sekundach. Poziom drga o ±1 (30/29). Na 06.12 wyłączenia nie złapano — słuchawki nie były wyłączone.
- **Z8 Okna.** Plugin (poziom Medium) widzi okno pierwszego planu i jego proces także dla okna podwyższonego. Menedżer zadań działa **podwyższony** (TokenElevation 1; UAC `EnableLUA` 1, `ConsentPromptBehaviorAdmin` 5): `ShowWindow(SW_MINIMIZE / SW_RESTORE)` nie działa (UIPI), **`PostMessage(WM_SYSCOMMAND, SC_MINIMIZE / SC_RESTORE)` działa w obie strony**. Notatnik: działają oba; sam `WM_SYSCOMMAND` też. Po zwinięciu fokus przechodzi do następnego okna (jak „_”). **Istniejący błąd:** `app-taskmgr` przy zwiniętym Menedżerze — okno dostaje fokus, ale zostaje zwinięte (`Activate` używa `ShowWindow(SW_RESTORE)`).
- **Z9 Procesy.** `claude` — 12 procesów, okno ma jeden; Steam i Epic w zasobniku bez okna (zostaje „uruchom” — druga instancja pokazuje okno, jak dziś).

> Decyzje Wlada (2026-12-18, wszystkie wg rekomendacji): niedostępne urządzenie — „—” i zostaje w cyklu (1a); naprawa `app-taskmgr` przy zwiniętym Menedżerze w tej części (2a); znaki urządzeń w stylu A, podgląd przed kodem (3a); ścieżka HeadsetControl w `config.json` (4a); błyskawica myszy wg OpenRazer, sprawdzenie, gdy będzie kabel (5a). `output` bez wiedzy „słuchawki wyłączone” (§2.6) — nie w tej części. **SPEC części 8 przyjęty 2026-12-18** („Ок, делай превью”).

## 8.1 Cel
System 8 pokazuje baterię słuchawek Arctis Nova 7 Gen 2 i myszy Razer Viper V4 Pro (klik = następne urządzenie), a przyciski aplikacji (`app-*`, `vs`) zwijają okno, które już jest na pierwszym planie.

## 8.2 Granice
**Wchodzi:** akcja `local.ss552.bateria` (manifest, profil System 8, ikona generowana), odczyt Arctis przez HeadsetControl i Razer przez raport HID (tylko odczyt), komenda CLI `bateria` (do logu), zwijanie dla `app-*` i `vs`, naprawa przywracania zwiniętego okna podwyższonego (Menedżer zadań).
**Nie wchodzi:** klawiatura Aula F75; mysz Bluetooth „X11mouse1”; zapis czegokolwiek do urządzeń (ustawienia, oświetlenie, DPI); inne funkcje HeadsetControl (sidetone, EQ, chatmix); `output` z wiedzą „słuchawki wyłączone” (§2.6 — osobna decyzja, nie teraz); zapamiętywanie wybranego urządzenia po restarcie pluginu; powiadomienia o niskim poziomie; zwijanie dla Terminala, Claude Code, build/test, VS Code (bez zmian).

## 8.3 Decyzje części 8
- **D58 Akcja `local.ss552.bateria`** — tylko pluginowa (jak `power`, D44): manifest (Keypad), profil System 8 (`2,1`) z ikoną `bateria.png` (styl A, glif `battery_7_24_filled`, akcent System #3B82F6) widoczną do pierwszego `setImage`. Bez wpisu w `ShortcutCatalog` i bez `.lnk`. Osobno komenda CLI **`ss552 bateria`** (poza katalogiem, jak `diag`): jednorazowy odczyt obu urządzeń do `log.txt` (`[INF] bateria: arctis 61 % | razer —`), kod 0 także przy niedostępnych — do kontroli R i diagnozy.
- **D59 Cykl:** Arctis → Razer → Arctis. `keyDown` = następne urządzenie i od razu jego odczyt; `keyUp` nic. Wybór w pamięci pluginu (po restarcie pluginu / Stream Station — Arctis). Naciśnięcie nie wywołuje `App.Run` (to nie komenda CLI).
- **D60 Kiedy czytać:** tylko wybrane urządzenie i tylko gdy przycisk widoczny — przy `willAppear`, po naciśnięciu, potem **co 5 min od ostatniego odczytu**. Niewidoczny → żadnego procesu HeadsetControl ani zapytania HID. Obraz wysyłany tylko, gdy różni się od wysłanego temu kontekstowi (jak D42).
- **D61 Arctis:** istniejące `IPlatform.RunHidden(<headsetControl>, "-b -o json", katalog null, limit 2 s)` (bez okna). Wynik z `devices[0].battery`: `BATTERY_AVAILABLE` + `level` 0–100 → poziom; `BATTERY_CHARGING` + `level` 0–100 → poziom + błyskawica; wszystko inne (`BATTERY_UNAVAILABLE`, inne statusy, `level` poza 0–100, `device_count` 0, brak pól, zły JSON, wyjątek, limit czasu) → „—”. Kod wyjścia nie decyduje (Z7: wyłączone też 0). **Plik exe nie istnieje → stan „нет HC”** (bez uruchamiania).
- **D62 Ścieżka HeadsetControl:** nowy klucz `headsetControl` w szablonie `config.json` = `C:\Program Files\headsetcontrol 4.3.0\bin\headsetcontrol.exe`; zmienne środowiskowe rozwijane jak w innych ścieżkach; czytana przy każdym odczycie (zmiana bez restartu, jak D15). Po aktualizacji HeadsetControl → „нет HC” → poprawić ten klucz.
- **D63 Razer — transport:** nowa metoda **`IPlatform.HidFeature(string match, byte[] request, TimeSpan wait)`** → odpowiedź (ta sama długość) albo `null`, gdy nie ma obecnego interfejsu HID, którego ścieżka zawiera `match` (bez wielkości liter) i którego raport feature ma długość `request`. Windows: wyszukiwanie SetupDi **przy każdym wywołaniu** (Z3), `CreateFile` z dostępem 0, `HidD_SetFeature` → `wait` → `HidD_GetFeature`, uchwyt zamykany od razu; błąd Win32 → wyjątek.
- **D64 Razer — protokół (Core):** raport 91 B (ID 0 + 90 B Razer, Z1), `transaction_id 0x1F`, rozmiar 2, CRC; czekanie 60 ms; **tylko polecenia odczytu 07/80 i 07/84** (stała lista, nic innego nie jest wysyłane — §5). Interfejsy po kolei: `vid_1532&pid_00e6&mi_03` (odbiornik), potem `vid_1532&pid_00e5&mi_03` (przewód — wg OpenRazer, niesprawdzone, Z4); pierwszy z odpowiedzią poprawną wygrywa. Poprawna = status `0x02`, zgodne CRC, klasa i id jak w żądaniu → poziom = round(`arg[1]` × 100 / 255); 07/84 `arg[1]` = 1 → błyskawica (niesprawdzone, Z4). Brak interfejsu, status ≠ `0x02` (Z3: `0x04` = mysz wyłączona), zła CRC / klasa, wyjątek → „—”.
- **D65 Fałszywe 100 % (Z3):** `arg[1]` = 255 → obrazu nie zmieniać, powtórny odczyt po **3 s** (termin, nie sen w wątku STA); znowu 255 → 100 %; inna wartość → ona; „—” → „—”.
- **D66 Ikona** — SVG generowany (jak pasek, D27; tylko SVG Tiny), 126×126, styl A: tło grafitowe z poświatą (gradient), u góry znak urządzenia — Arctis: glif `headphones_24_filled`, mysz: własny prosty kształt SVG (w Fluent nie ma myszy, nic nie pobieramy); pod spodem procent w kolorze strony System **#3B82F6**; **≤ 20 % — czerwony #EF4444**; ładowanie — błyskawica (kształt SVG) obok procentu; niedostępne — szare „—”; brak programu — szary napis „нет HC”. **Wygląd — wariant 1** (wybór Wlada 2026-12-18, `tools/ikony/podglad-bateria.png`, generator `tools/ikony/Podglad-Bateria.ps1`): znak 52 px na (37, 12) z poświatą, tekst Arial bold 38 px na środku y = 106 („нет HC” — 20 px), błyskawica biała #E6E7EB w prawym górnym rogu (94, 8); tło = gradient radialny od 18 % akcentu z #2B2E35 do #15171B; akcent stanu = System #3B82F6 / ≤ 20 % #EF4444 / niedostępne #6B7280 (tekst #9AA0AA).
- **D67 Zwijanie:** `RunApp` i `Vs` szukają okna jak dziś; okno jest i `GetForegroundProcessId()` == jego `ProcessId` → **`IPlatform.Minimize(window)`**; okno jest, inny proces na pierwszym planie → `Activate` (jak dziś); okna nie ma → start (jak dziś). Porównanie po PID, nie po uchwycie: na pierwszym planie może być dialog tego samego procesu — wtedy też zwijamy.
- **D68 `Minimize` / przywracanie:** `Minimize` = `PostMessage(WM_SYSCOMMAND, SC_MINIMIZE)` (jak przycisk „_”, do paska zadań). W `Activate` zwinięte okno przywraca **`PostMessage(WM_SYSCOMMAND, SC_RESTORE)`** zamiast `ShowWindow(SW_RESTORE)` — działa dla okien podwyższonych (Z8, naprawia `app-taskmgr`) i nie czeka na zawieszone okno; reszta `Activate` bez zmian.
- **D69 Plugin:** klasa **`BatteryButton`** (Core, tylko wątek STA, jak `StateIcons`): `Appear` / `Disappear` / `Press` / `Tick` (obrazy do wysłania) / `Next` (najbliższy termin: 5 min albo 3 s). `PluginHost` czeka też do terminu baterii; błąd odczytu → „—” i wpis w logu (sklejany, D46), pętla działa dalej. Odczyt w `Tick` blokuje wątek STA najwyżej ~2,2 s (limit HeadsetControl), typowo 65 ms (Arctis) / 130 ms (Razer).

## 8.4 Zadania i kolejność
1. **E8.0** zwiad — ✅ (§8.0).
2. **E8.1** ikona profilu `bateria.png` (wiersz w `tools/ikony/ikony.csv`, `Rysuj-Ikony.ps1 -Wariant A`) + podgląd stanów ikony (D66: Arctis 61 %, 15 %, ładowanie, „—”, „нет HC”; mysz 64 %, „—”) → `tools/ikony/podglad-bateria.png` → **wybór Wlada** — ✅ wariant 1 (`4c8a89e`).
3. **E8.2** testy K8.1–K8.10 przed kodem (zaślepki, czerwone) + zmiany starych testów (§8.8) — ✅ `bf8b39d`: 109 czerwonych / 711 zielonych z 820 (zielone nowe = zachowanie, które już działało).
4. **E8.3** kod: `src/Ss552.Core/Battery.cs` (parser HC, protokół Razer, `BatterySvg`, `BatteryButton`), `App` (`bateria`, `RunApp` / `Vs`), `PluginHost`, `PluginManifest`, `ProfileLayout`, `Config`; `src/Ss552/WindowsPlatform.cs` (`HidFeature`, `Minimize`, `Activate`). Wszystkie testy zielone. — ✅ `d2bc7c4`: **820/820**; poprawione 2 błędy w moich testach (CRC żądań 0x85 / 0x81; tekst na ikonie „21%” bez spacji jak w podglądzie wariantu 1); `ss552 bateria` na żywym sprzęcie: `arctis 28 % | razer 63 %`, ~0,4 s.
5. **E8.4** deploy (`deploy.ps1` — Wlad, zwykły terminal) + R8.1–R8.7 przy Wladzie. — ✅ 2026-12-18 22:03 (kopia `kopie\StreamDock_2026-12-18_220321`), wyniki w §8.9.
6. **E8.5** raport ✅/❌ K i R → „ок” Wlada → fast-forward do `main` → PROMPT_KONTYNUACJA, LOG, TODO, README. — ✅ „Ок, сливай” 2026-12-18, `main` = `d2bc7c4`.

## 8.5 Kryteria gotowości
- **K8.1 Parser HeadsetControl:** prawdziwe odpowiedzi z Z7 (`AVAILABLE` 61, `CHARGING` 61, `UNAVAILABLE` −1 / `partial`) → 61 %, 61 % + ładowanie, „—”; `device_count` 0, zły JSON, pusty tekst, `level` 101 / −1, brak `battery` → „—”.
- **K8.2 Odczyt Arctis:** dokładnie `RunHidden("<headsetControl>", "-b -o json")` z limitem 2 s i ścieżką z konfigu (zmienne rozwinięte, zmiana konfigu działa bez restartu); brak pliku → „нет HC” bez `RunHidden`; wyjątek / limit czasu → „—”.
- **K8.3 Żądania Razer:** bajty żądań 07/80 i 07/84 (91 B, `[2]` = 0x1F, `[6]` = 2, klasa, id, CRC = XOR `[3..88]` w `[89]`, reszta 0); kolejność `00e6&mi_03`, potem `00e5&mi_03`; czekanie 60 ms; w żadnym scenariuszu testów nie pada inne polecenie niż 07/80 i 07/84.
- **K8.4 Odpowiedzi Razer:** prawdziwe odpowiedzi z Z2 / Z3 (`0xFD` → 99 %, `0xA4` → 64 %, `0xA0` → 63 %, status `0x04` → „—”); zła CRC, zła klasa / id, `null` z obu interfejsów, wyjątek → „—”; `00e6` „—” a `00e5` poprawny → poziom z `00e5`; 07/84 `arg[1]` = 1 → ładowanie.
- **K8.5 Fałszywe 100 %:** 255 → brak nowego obrazu i termin +3 s; potem 164 → 64 %; dwa razy 255 → 100 %; 255, potem 0x04 → „—”.
- **K8.6 Cykl i odświeżanie:** `willAppear` → odczyt Arctis i obraz; `keyDown` → Razer (odczyt + obraz), kolejny → Arctis; `keyUp` nic; odczyt co 5 min od ostatniego, nie częściej; niewidoczny przycisk → zero `RunHidden` / `HidFeature`; ten sam wynik → obraz nie wysyłany ponownie; `Next()` = najbliższy termin albo `null`; `willAppear` po `willDisappear` → obraz od nowa.
- **K8.7 SVG ikony:** 126×126, tylko elementy SVG Tiny (lista jak K5.3); 21 % → #3B82F6, 20 % → #EF4444; błyskawica tylko przy ładowaniu; „—” i „нет HC” szare bez procentu; Arctis — ścieżki glifu `headphones_24_filled`, mysz — inny znak; `data:image/svg+xml;base64,`.
- **K8.8 Plugin:** (fałszywa Stream Station) `willAppear` bateria → `setImage` na ten kontekst; `keyDown` bateria → nowy obraz, bez wywołania `run`; wyjątek odczytu nie zatrzymuje obsługi kolejnych przycisków; manifest zawiera `local.ss552.bateria` (Keypad); profil: System 8 (`2,1`) = bateria z `bateria.png` 126×126; brak `bateria.lnk` w katalogu skrótów.
- **K8.9 Zwijanie:** dla każdego `app-*` (7) i `vs`: okno procesu na pierwszym planie (`ForegroundPid` = PID okna) → `Minimize` tego okna, bez `Activate` i `Start`; inny PID na pierwszym planie → `Activate` (jak dziś); brak okna → `Start` (jak dziś); `vs`: inne okno `devenv` (inny PID) na pierwszym planie → `Activate` właściwego.
- **K8.10 CLI `bateria`:** jeden wpis `[INF]` w logu z obu urządzeń (`arctis 61 % | razer 64 %`, ładowanie, „—”, „нет HC”), kod 0 także gdy oba niedostępne; brak w `ShortcutCatalog`; nieznany argument → kod 2.

## 8.6 Ręczne kontrole (przy Wladzie, po deployu)
- **R8.1** System 8 po otwarciu strony pokazuje Arctis z % — **SVG na przycisku działa** (dotąd tylko na pasku).
- **R8.2** Klik → mysz z %, klik → Arctis; po 5 min bez dotykania obraz odświeżony (log / zmiana %).
- **R8.3** Arctis wyłączone → po kliknięciu „—”; włączone → %.
- **R8.4** Mysz wyłączona → „—”; włączona → prawdziwy % (bez fałszywego 100 %).
- **R8.5** Arctis na ładowaniu → błyskawica. (Błyskawica myszy — gdy Wlad będzie miał kabel.)
- **R8.6** `ss552 bateria` z mojego terminala → wpis w `log.txt` zgodny z dekiem.
- **R8.7** Każdy `app-*` i `vs`: nie działa → start; działa w tle → na wierzch; na pierwszym planie → zwija **do paska zadań** (nie do zasobnika); ponownie → na wierzch. Menedżer zadań zwinięty → `app-taskmgr` go rozwija.

## 8.7 Ryzyka części 8
- **SVG na przycisku Keypad niesprawdzone** (pasek to Knob). R8.1 ❌ → stop i pytanie do Wlada (zapas: gotowe PNG co 5 % z `Rysuj-Ikony.ps1` — zmiana SPEC).
- **Uśpienie myszy** (Z5): w 10 min nie zasnęła; gdyby zasypiała po dłuższym czasie — „—” do pierwszego ruchu, tak samo jak wyłączona.
- **Synapse:** jeśli kiedyś zostanie zainstalowany, jego zapytania mogą się mieszać z naszymi (ten sam interfejs) → czasem „—”; nie obsługujemy.
- **Aktualizacja HeadsetControl** zmienia folder → „нет HC” (D62). Inny format JSON w przyszłej wersji → „—” + log.
- **Programy z „minimalizuj do zasobnika”** (np. ustawienia Discorda / Telegrama) przechwytują `SC_MINIMIZE` → zwinięcie do zasobnika zamiast paska; R8.7 pokaże, wtedy ustawienie programu, nie kod.
- **Zawieszony HeadsetControl** blokuje przyciski do 2 s (D69).

## 8.8 Czego nie zmieniać w części 8 (oprócz §5) i zmiany starych kryteriów
- HID: tylko polecenia 07/80 i 07/84; HeadsetControl: tylko `-b -o json` — żadnych poleceń zmieniających ustawienia urządzeń.
- `StateIcons` i jego 10 stanów (K6.10, K7.8) bez zmian; Terminal, Claude Code, build/test, VS Code bez zmian; pozostałe miejsca profilu bez zmian.
- **Zmiany starych testów:** K3.9, K6.8, K7.7 — liczba akcji manifestu `Entries.Count + 5` → `+ 6` (bateria); `ProfileLayoutExpect` — System `2,1` = `bateria`; `K4_01_Mapa` — usunąć przypadek `("system", "2,1")` z `MiejscaPozniejszychCzesci_Puste`; `FakePlatform` (Support.cs) — nowe `HidFeature`, `Minimize` (interfejs `IPlatform`).

## 8.9 Wyniki kontroli ręcznych (2026-12-18, przy Wladzie)
- **R8.1 ✅** System 8 po otwarciu strony: Arctis z % — **SVG na przycisku działa** (ryzyko zamknięte, PNG niepotrzebne).
- **R8.2 ✅** klik → mysz, klik → Arctis; bez dotykania: `22:10:12 arctis 40 % ladowanie` → `22:15:12 arctis 44 % ladowanie` (dokładnie 5 min).
- **R8.3 ✅** Arctis wyłączone → „—” (HeadsetControl: `partial` / `BATTERY_UNAVAILABLE`); włączone → 29 %.
- **R8.4 ✅** mysz wyłączona → „—” (22:06:29); włączona → 63 % (22:06:37), bez fałszywego 100 %.
- **R8.5 ✅ Arctis** na ładowaniu → błyskawica. Błyskawica myszy i przewód (PID 00E5) — **nie sprawdzone** (Wlad nie ma kabla).
- **R8.6 ✅** `ss552 bateria` z terminala Wlada → `arctis 30 % ladowanie | razer 63 %`, zgodne z dekiem.
- **R8.7 ✅** `app-claude`, `-telegram`, `-steam`, `-discord`, `-ssms`, `-taskmgr`, `vs`: start → na wierzch → zwinięcie do paska zadań → na wierzch; zwinięty Menedżer zadań rozwija się. `app-epic` pominięty — Epic Games Launcher nie jest zainstalowany (stary błąd w logu: brak pliku).

# Części 8–9 — zarys (szczegóły i numery K przy starcie części)

## Część 8 — szczegóły wyżej (§8.0–8.9)

## Część 9 — Discord: stan deafen i demonstracja ekranu (`feature/discord-ekran`)
- **Główna 2 (deafen):** ikona stanu wł./wył. i przełączanie przez **Discord RPC** (lokalny IPC `discord-ipc-0`, własna aplikacja Wlada w Developer Portal — tworzy ją Wlad; jednorazowe „Autoryzuj” w Discordzie; `GET_VOICE_SETTINGS` + subskrypcja `VOICE_SETTINGS_UPDATE`, `SET_VOICE_SETTINGS`). Sekret klienta i token — tylko w `config.json` / pliku danych, nigdy w git. RPC jest w „zamkniętej becie” Discorda — jeśli rozpoznanie nie potwierdzi, stop i pytanie do Wlada (zapas: pamiętany stan przy skrócie). Odpowiedzi Wlada 2026-12-06: B, C = a.
- UI Automation: „rozgrzanie” drzewa; start: „Демонстрация экрана” → zakładka „Экраны” → kafelek XV272U (nazwa kafelka kalibrowana w konfigu, §6) → przycisk startu transmisji; stop: przycisk zatrzymania. Nie w kanale → nic, ikona „нет канала”. Zapas (b): tylko otwarcie okna wyboru.
- Nazwy elementów w konfigu (szybka poprawka po aktualizacji Discorda).
- Zarys K: maszyna stanów na fałszywym drzewie UI (brak przycisku → „poza kanałem”; brak zakładki/kafelka → zapas b; limity czasu).
- R: test w prawdziwym kanale głosowym z Wladem.
