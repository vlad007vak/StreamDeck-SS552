# Промпт для продолжения — StreamDeck SS-552

> Вставить в новый чат Claude Code, открытый в `C:\Projects\Stream-deck`. Старый чат читать не нужно.

Привет. Это проект **StreamDeck SS-552**: настройка стримдека Redragon Ragnaros SS-552 и одна утилита на C# (`ss552.exe`) под него.

## Правила
- Мои правила — `C:\Claude\CLAUDE.md` (+ `C:\Claude\PROFIL.md`). Особенно: со мной по-русски; комментарии в коде короткие, по-польски, без диакритики; SPEC — по-польски; §7 (LOG/TODO); §8 (ничего не удалять); §11 (SPEC → тесты до кода с номерами K → код → мой «ок» → слияние в `main`; после каждой части — обновить этот файл).
- Решения по раскладке — `C:\Claude\02_Projekty\StreamDeck-SS552\UKLAD.md` (менять только с моего «да»). Разведка — `C:\Claude\02_Projekty\StreamDeck-SS552\2026-12-02_zwiad.md`.
- Запреты (SPEC §5): клавиша End ни в каких комбинациях; роль Communications и вывод Discord не трогать; `git pull` только `--ff-only`; сон только SetSuspendState(false), не rundll32; без YAMDCC/WinRing0/AudioDeviceCmdlets; без админа в обычной работе; без мигания консоли; файлы Stream Station — только с бэкапом и моим «ок»; запись в EC — только бит 7 байта 0x98 и только при мне.

## Где что
- Код и git: `C:\Projects\Stream-deck` (локальный git, ветки `main` и `feature/<część>`).
- План и спецификация: `SPEC.md` в корне (9 частей, критерии K1.x, K2.x; «Czego nie wolno zmieniać» — §5).
- Развёрнутый exe: `%LOCALAPPDATA%\StreamDeckSS552\app\ss552.exe` (ставится `deploy.ps1`: тесты → publish → ярлыки).
- Конфиг: `%APPDATA%\StreamDeckSS552\config.json`; лог: `log.txt` там же; ярлыки `.lnk`: `skroty\` там же (32 шт.).
- Описание/статус: `C:\Claude\02_Projekty\StreamDeck-SS552\README.md`; журнал — `C:\Claude\99_Agent\LOG.md`.

## Мои ответы (2026-12-02, всё по рекомендациям)
1. Папка проекта — `C:\Projects\Stream-deck`.
2. `git init` — да.
3. Плагин — разморожен, по частям: сначала ядро + CLI (части 1–2), потом плагин на C# (тот же exe, без Node.js) с зондом событий SS-552.
4. Cooler Boost — сначала замер только на чтение от админа (`tools/zwiad/Zmierz-CoolerBoost.ps1`, UAC жму я, Cooler Boost вкл/выкл в MSI Center), потом запланированное задание Windows «с наивысшими правами» (регистрирую один раз), помощник — в `C:\Program Files\…`. Если не подтвердится — кнопка открывает MSI Center.
5. Discord deafen — Ctrl+Alt+Shift+F8 (**выставлен**).
- SPEC принят. «Сделай всё до 3 части, не спрашивай, делай по своим рекомендациям» (02.12) — поэтому части 1 и 2 слиты в `main` fast-forward после зелёных тестов, без отдельного «ок».
- По умолчанию: .NET 10, xUnit, окна из трея — повторным запуском программы.

## Состояние (после части 2)
- `main` = части 1 и 2. Тесты **187/187** зелёные (`dotnet test Ss552.slnx`; один критерий: `--filter "K=K2.4"`).
- Часть 1 (ядро + CLI): `app`, `open`, `vs`, `vscode`, `terminal`, `claude-code`, `git-status`, `git-pull`, `github`, `build-test`, `lock`, `desktop`, `screens-off`, `sleep`, `restart`, `shortcuts`, `diag`.
- Часть 2 (аудио, Core Audio COM + IPolicyConfig): `mic`, `output`, `volume <master|spotify|discord|foreground> <±n>`, `mute <цель>`, `diag` с устройствами и сессиями.
- Проверено Claude на ПК (обратимо, туда-обратно, итог = исходное): `deploy`, `shortcuts`, `diag`, коды ошибок, `mic`, `output` (роль Communications не менялась), `mute discord`, `volume spotify/master`. Запуск ~110 мс.
- Реальные устройства: выход Console/Multimedia = «Speakers (Sound Blaster GS3)», Communications = «Headphones (Arctis Nova 7 Gen 2)», микрофон по умолчанию = Fifine.
- **Не проверено руками (жду меня):** R1.1–R1.7 (каждая команда; нет мигания консоли; окна из трея; вывод окна поверх другой программы; `sleep` = сон, не гибернация; `screens-off`; `vs` дважды), R2.1–R2.3 (звук реально переключается и Discord остаётся на Arctis; диод AM8 на `mic`; `foreground` в играх). Опасные команды (lock/sleep/restart/screens-off/desktop) Claude сам не запускал.
- **SS-552 подключён (2026-12-03), Stream Station 3.10 запущена** (`C:\Program Files (x86)\Redragon Stream Station\Redragon Stream Station.exe`). В USB дека — скорее всего `VID_0200&PID_3001` (HID vendor-defined + клавиатура; подтвердить в зонде).
- Плагины Stream Station лежат в `%APPDATA%\HotSpot\StreamDock\plugins\`. Уже стоят чужие: `com.hotspot.streamdock.discord`, `com.hotspot.streamdock.memo`, `com.mirabox.streamdock.{calendar,switchAudio,time,weather}` — **не трогать** (SPEC §5); посмотреть только на чтение, особенно Discord (может покрывать часть кнопок Discord) и их `manifest.json` как образец.
- Ветка `feature/plugin` создана от `main` (в ней только этот файл).

## Следующий шаг — часть 3 (плагин Stream Station), ветка `feature/plugin`
1. **E3.0 зонд** (до тестов): минимальный плагин-зонд, который пишет в лог все события от SS-552 — keyDown/keyUp, dialRotate (ticks)/dialDown/dialUp, touchTap (есть ли `hold`), свайп, long press; плюс что реально отображается через setImage/setTitle/setFeedback. Установка в `%APPDATA%\HotSpot\StreamDock\plugins\` — новой папкой, перезапуск Stream Station — с моего «да». Я нажимаю кнопки, крутилки и полоску по списку.
2. По итогам зонда — уточнить SPEC части 3 (K3.x) → показать мне → тесты K3.x красные → код → мои ручные проверки → слияние.
3. Плагин = тот же `ss552.exe` в режиме плагина (WebSocket, `CodePathWin`), без Node.js; команды частей 1–2 вызываются внутри процесса (не через ярлыки).
- Для `WindowsAudio` в долгоживущем плагине — освобождать COM-объекты (сейчас помечено `shortcut:` в коде).
- Замер Cooler Boost (E7.0) — в любой момент, когда я у ПК (UAC жму я).
