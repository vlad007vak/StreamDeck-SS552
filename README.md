# StreamDeck SS-552 — `ss552.exe`

Narzędzie dla stream decka Redragon SS-552 (Stream Station): jedna aplikacja wiersza poleceń bez okna konsoli i bez praw administratora. Przyciski uruchamiają `ss552.exe <komenda>` — na razie przez skróty `.lnk` i wbudowaną akcję „Open”, od części 3 przez własny plugin.

Plan, kryteria i decyzje: [SPEC.md](SPEC.md). Kontynuacja pracy w nowym czacie: [PROMPT_KONTYNUACJA.md](PROMPT_KONTYNUACJA.md).

## Gdzie co leży

| Co | Gdzie |
|---|---|
| Kod | `C:\Projects\Stream-deck` |
| Wdrożony program | `%LOCALAPPDATA%\StreamDeckSS552\app\ss552.exe` |
| Konfiguracja | `%APPDATA%\StreamDeckSS552\config.json` (tworzona przy pierwszym uruchomieniu, z komentarzami) |
| Log błędów | `%APPDATA%\StreamDeckSS552\log.txt` (powyżej 1 MB → `log.old.txt`) |
| Skróty dla „Open” | `%APPDATA%\StreamDeckSS552\skroty\*.lnk` |
| Raport `diag` | `%APPDATA%\StreamDeckSS552\diag.txt` |

## Budowanie i wdrożenie

```powershell
dotnet test Ss552.slnx
powershell -ExecutionPolicy Bypass -File deploy.ps1
```

`deploy.ps1`: testy → `dotnet publish` (Release) do `%LOCALAPPDATA%\StreamDeckSS552\app` → `ss552.exe shortcuts`. Wymaga .NET 10.

## Komendy

| Komenda | Działanie |
|---|---|
| `app <nazwa>` | okno aplikacji na wierzch, a gdy go nie ma — uruchomienie (`claude`, `telegram`, `steam`, `epic`, `discord`, `ssms`, `taskmgr`; lista w `apps` konfigu) |
| `open <klucz>` | folder / strona / URI z `links` (`semestr`, `projekty`, `pobrane`, `mikser`, `ustawienia`, `poczta`, `usos`, `gmail`, `cs2`, `fortnite`) |
| `vs` | Visual Studio z rozwiązaniem bieżącego projektu (`.slnx` przed `.sln`); otwarte okno → na wierzch |
| `vscode` | VS Code w folderze projektu |
| `terminal` | Windows Terminal w folderze projektu |
| `claude-code` | Claude Code w terminalu, w folderze projektu |
| `git-status` | `git fetch && git status` w terminalu |
| `git-pull` | `git pull --ff-only` w terminalu |
| `github` | strona repozytorium (`origin`), a gdy go brak — github.com |
| `build-test` | `dotnet build && dotnet test` w terminalu |
| `lock` / `desktop` / `screens-off` / `sleep` / `restart` | blokada / pulpit / wygaszenie ekranów / uśpienie (nie hibernacja) / restart |
| `mic` | wycisza / włącza mikrofon Fifine (urządzenie z `audio.microphone`, nie domyślne) |
| `output` | domyślne wyjście: słuchawki Arctis ↔ głośniki GS3 (tylko role Console i Multimedia — urządzenie komunikacji Discorda zostaje) |
| `volume <cel> <±n>` | głośność o n × `audio.stepPercent` (2 %); cel: `master`, `spotify`, `discord`, `foreground` (aplikacja na wierzchu) |
| `mute <cel>` | wyciszenie celu (jak wyżej) |
| `shortcuts` | tworzy skróty `.lnk` dla wszystkich komend |
| `diag` | raport: konfiguracja, czy ścieżki istnieją, urządzenia audio z rolami, sesje audio, widoczne okna |

Kody wyjścia: `0` OK, `1` błąd wykonania, `2` złe użycie albo błędny `config.json`. Szczegóły zawsze w `log.txt` — program nigdy nie pokazuje okien z błędami (nie kradnie fokusu w grze).

## Podpięcie przycisku w Stream Station (do czasu pluginu)

Akcja **Open** → ścieżka do skrótu, np. `%APPDATA%\StreamDeckSS552\skroty\app-telegram.lnk`. Akcja „Open” nie przyjmuje argumentów, dlatego każdy przycisk ma własny skrót.

## Konfiguracja

Plik `config.json` można edytować w Notatniku: komentarze `//` i przecinki na końcu są dozwolone, brakujący klucz = wartość domyślna, `%APPDATA%` itp. są rozwijane. Bieżący projekt zmienia się kluczem `"project"`. Błąd w pliku → wpis w logu z numerem linii; plik nie jest nadpisywany.

## Testy

xUnit, każdy test oznaczony kryterium ze SPEC (`[Trait("K", "K1.x")]`):

```powershell
dotnet test Ss552.slnx --filter "K=K1.6"
```
