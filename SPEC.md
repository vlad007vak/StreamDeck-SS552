# SPEC — StreamDeck SS-552 (Redragon Ragnaros SS-552 + narzędzie C#)

> Źródło decyzji: `C:\Claude\02_Projekty\StreamDeck-SS552\UKLAD.md` (zmiany tylko po „да” Wlada).
> Zwiad: `C:\Claude\02_Projekty\StreamDeck-SS552\2026-12-02_zwiad.md` + uzupełnienie w §7.
> Tryb: schemat dużych projektów (CLAUDE.md §11): SPEC → testy przed kodem → kod → odbiór → „ok” → scalenie do `main`.
> Status: **SPEC 2026-12-02, czeka na „ok”** (gałąź `feature/rdzen`).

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
| 8 | **Bateria Arctis** (HeadsetControl 4.3.0) | `feature/bateria` | nie (ikona — tak) | 3 |
| 9 | **Discord: demonstracja ekranu** (UI Automation) | `feature/discord-ekran` | nie (ikona — tak) | 3 |

Każda część: szczegółowy SPEC (części 1–2 poniżej; 3–9 — zarys w §8, szczegóły i numery `K` przy starcie części, po wyniku sondy), testy przed kodem, odbiór, raport ✅/❌ po każdym `K`, „ok” Wlada → scalenie do `main`, `PROMPT_KONTYNUACJA.md`. Części 7, 8, 9 są od siebie niezależne (osobne pliki) — można je robić równolegle; domyślnie po kolei (§11.4: mniej konfliktów i limitu).

## 4. Pokrycie UKLAD.md

| Strona / element | Realizacja | Część |
|---|---|---|
| Główna 1 — mute Fifine | `mic`; ikona czerwona/zielona | 2; 6 |
| Główna 2 — Discord deafen | wbudowany Hotkey **Ctrl+Alt+Shift+F8** (Wlad ustawia w Discordzie) | 4 |
| Główna 3 — Arctis ↔ GS3 | `output`; ikona urządzenia / „brak Arctis” | 2; 6 |
| Główna 4, 7 — Claude, Telegram | `app claude`, `app telegram` | 1 |
| Główna 5, 6 — Spotify play/next | wbudowane Multimedia | 4 |
| Główna 8–10 — strony | wbudowany Folder | 4 |
| Pokrętła 1–4 | `volume <cel> ±n`, `mute <cel>`; w pluginie obrót/naciśnięcie | 2; 5 |
| Pasek (tryby A/B, tapy, swipe) | plugin | 5 |
| Gry 1–3 — Steam, Epic, Discord | `app steam|epic|discord` | 1 |
| Gry 4 — Cooler Boost | pomocnik WMI + zadanie | 7 |
| Gry 5 — demonstracja ekranu Discord | UI Automation; zapas: tylko okno wyboru | 9 |
| Gry 6, 7 — CS2, Fortnite | `open cs2`, `open fortnite` (URI z konfigu) | 1 |
| Gry 8, 9 — NVIDIA klip / nakładka | wbudowany Hotkey **Alt+F10** / **Alt+R** (sprawdzone w rejestrze) | 4 |
| System 1 — blokada | `lock` (LockWorkStation, bez emulacji Win+L) | 1 |
| System 2 — Menedżer zadań | `app taskmgr` | 1 |
| System 3 — pulpit | `desktop` (ToggleDesktop) | 1 |
| System 4 — sen ×2 / restart przytrzymanie | `sleep`, `restart`; gesty w pluginie; zapas: strona „Питание” | 1; 6 |
| System 5 — wyłącz ekrany | `screens-off` | 1 |
| System 6, 7, 9 — Pobrane, mikser, Ustawienia | `open pobrane|mikser|ustawienia` | 1 |
| System 8 — bateria Arctis | plugin + HeadsetControl | 8 |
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
- **Modern Standby (S0), brak S3** — „sen” może okazać się hibernacją albo nic nie zrobić; `SC_MONITORPOWER` może uśpić PC. → ręczne kontrole R1.5, R1.6; przy problemie — wrócić do Wlada z wariantami.
- **Wyciąganie okna na wierzch** z procesu w tle (Windows blokuje `SetForegroundWindow`) → standardowe obejścia (przywrócenie + `AttachThreadInput` / sztuczny Alt), R1.4.
- **Przełączanie domyślnego urządzenia** wymaga nieudokumentowanego `IPolicyConfig` (publicznego API brak; tak robią wszystkie narzędzia). Może się zmienić w przyszłym Windows.
- **Protokół Stream Station** bez czytelnej dokumentacji (wiki Mirabox renderuje się JS) → część 3 zaczyna się od sondy.
- **MSI_ACPI**: metody ACPI nie są bezpieczne wątkowo, MSI Center pyta równolegle; zadanie „z najwyższymi uprawnieniami” to furtka obejścia UAC → pomocnik tylko w `C:\Program Files\…` (zapis tylko dla admina), wąskie komendy.
- **Discord UIA** kruche (aktualizacje, język) i drzewo „rozgrzewa się” kilka sekund → nazwy elementów w konfigu, zapas (b).
- **Kolejność ekranów**: Windows wymienia najpierw ekran laptopa (`DISPLAY1`), XV272U jest główny (`DISPLAY5`) → „Экран 1” w Discordzie może być laptopem; kalibracja w części 9.
- **Temperatura CPU** bez admina i bez WinRing0 zwykle niedostępna → decyzja w części 5 (np. obciążenie CPU, temperatura GPU z NVML; temperatura CPU z EC przez pomocnika z części 7).
- **Klawisze multimedialne** trafiają do ostatniego aktywnego odtwarzacza (UKLAD, Główna 5).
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
- **R1.5** `sleep`: to sen (Modern Standby), nie hibernacja; wybudzenie działa.
- **R1.6** `screens-off`: ekrany gasną, PC nie śpi, muzyka gra; mysz Razer nie budzi ekranów sama.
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

# Części 3–9 — zarys (szczegóły i numery K przy starcie części)

## Część 3 — Plugin + sonda (`feature/plugin`, wymaga SS-552)
- Tryb pluginu w `ss552.exe`: argumenty `-port -pluginUUID -registerEvent -info` (do potwierdzenia sondą), `ClientWebSocket` + `System.Text.Json`, rejestracja, ponowne łączenie, log każdego zdarzenia.
- Folder `local.ss552.sdPlugin` (manifest, `CodePathWin = ss552.exe`, ikony); akcje = komendy z części 1–2 (jedna akcja na komendę, bez Property Inspectora).
- Sonda na urządzeniu: `keyDown/keyUp` (czasy), `dialRotate` (`ticks`), `dialDown/dialUp`, `touchTap` (pola), `setFeedback`/`setImage` na pasku (rozdzielczość), czy przychodzi swipe; wbudowane „LongPress”, „Slide to switch pages/scenes”, tryby paska. Wynik → aktualizacja SPEC części 4–6.
- Zarys K: parsowanie argumentów, JSON rejestracji, deserializacja przykładowych zdarzeń, mapowanie akcja → komenda, ponowne łączenie.

## Część 4 — Profil Stream Station (`feature/profil`)
- Strony: główna, Gry, System, Nauka, Nauka → Kod; foldery i Wstecz; wbudowane akcje (D7) i akcje pluginu; ikony 126×126.
- Sposób (decyzja po sondzie): wygenerowany plik profilu do importu (format `.streamDockProfile` = zip z manifestami) albo ustawienie w programie. Przed zmianami kopia `%APPDATA%\HotSpot\StreamDock\profiles`.
- Zarys K: każda pozycja „решено” z UKLAD ma przypisanie; Nauka 5–8 puste; przycisk 10 = Wstecz na każdej stronie; brak klawisza End w hotkeyach.

## Część 5 — Pokrętła i pasek (`feature/pasek`)
- Pokrętła 1–4: obrót ±2 %/klik, naciśnięcie = mute. Tryb A: podpisy i % („Общая 45%”, „Spotify 30%”, „Discord 80%”, „Игра 60%”/nazwa programu). Tryb B: zegar, pogoda Koszalin (Open-Meteo, bez klucza), obciążenie CPU/GPU, temperatura GPU (NVML), temperatura CPU — decyzja (ryzyko §6). Podwójny tap = zmiana trybu; pojedynczy tap = naciśnięcie pokrętła z opóźnieniem ~0,3 s; swipe → główna (jeśli sonda pokaże, że się da).
- Zarys K: detektor tapów na fałszywym zegarze; formatowanie tekstów (skracanie nazwy programu); kroki z `ticks`.

## Część 6 — Stany i gesty (`feature/gesty`)
- Ikony stanu: mikrofon (czerwona — wyłączony, zielona — włączony), wyjście (słuchawki / głośniki / „brak Arctis”) — odświeżanie zdarzeniami Core Audio, nie odpytywaniem.
- System 4: ×2 = sen, przytrzymanie ~2 s = restart, pojedyncze = nic. Kod 2: naciśnięcie = status, przytrzymanie = pull. Zapas: strona „Питание” (UKLAD).
- Zarys K: detektor naciśnięć (pojedyncze / podwójne / długie) na fałszywym zegarze; stan → obraz.

## Część 7 — Cooler Boost (`feature/cooler`)
- **E7.0 zwiad przy Wladzie:** `tools/zwiad/Zmierz-CoolerBoost.ps1` (tylko odczyt, UAC) — w trakcie Cooler Boost wł./wył. w MSI Center → potwierdzić bit 7 w `Get_Data(0x98)`; potem jeden kontrolowany zapis `Set_Data` przy Wladzie.
- Pomocnik `ss552-cooler.exe` (tylko: stan / wł. / wył.; odczyt → zmiana tylko bitu 7 → zapis → ponowny odczyt) w `C:\Program Files\StreamDeckSS552\`; zadanie Harmonogramu „z najwyższymi uprawnieniami” rejestrowane raz (UAC); plugin uruchamia zadanie bez UAC, stan czyta z `%ProgramData%\StreamDeckSS552\cooler.json`.
- Zapas (decyzja 4A/C): zwiad nie potwierdzi → przycisk otwiera MSI Center.
- Zarys K: tylko bit 7, reszta bajtu bez zmian; odczyt nieudany → brak zapisu; format pliku stanu; zadanie nie przyjmuje dowolnych argumentów.

## Część 8 — Bateria Arctis (`feature/bateria`)
- HeadsetControl **4.3.0** (instaluje Wlad, oficjalny instalator); `headsetcontrol -b -o json` w tle; odczyt co 5 min i po naciśnięciu.
- Zarys K: parser JSON (`BATTERY_AVAILABLE`, `BATTERY_CHARGING`, `BATTERY_UNAVAILABLE`, …, `level = -1`), limit czasu procesu, brak programu → stan „нет HeadsetControl”.

## Część 9 — Discord: demonstracja ekranu (`feature/discord-ekran`)
- UI Automation: „rozgrzanie” drzewa; start: „Демонстрация экрана” → zakładka „Экраны” → kafelek XV272U (nazwa kafelka kalibrowana w konfigu, §6) → przycisk startu transmisji; stop: przycisk zatrzymania. Nie w kanale → nic, ikona „нет канала”. Zapas (b): tylko otwarcie okna wyboru.
- Nazwy elementów w konfigu (szybka poprawka po aktualizacji Discorda).
- Zarys K: maszyna stanów na fałszywym drzewie UI (brak przycisku → „poza kanałem”; brak zakładki/kafelka → zapas b; limity czasu).
- R: test w prawdziwym kanale głosowym z Wladem.
