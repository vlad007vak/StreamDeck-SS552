# Промпт для продолжения — StreamDeck SS-552

> Вставить в новый чат Claude Code, открытый в `C:\Projects\Stream-deck`. Старый чат читать не нужно.

Привет. Это проект **StreamDeck SS-552**: настройка стримдека Redragon Ragnaros SS-552 и одна утилита на C# (`ss552.exe`) под него.

## Правила
- Мои правила — `C:\Claude\CLAUDE.md` (+ `C:\Claude\PROFIL.md`). Особенно: со мной по-русски; комментарии в коде короткие, по-польски, без диакритики; SPEC — по-польски; §7 (LOG/TODO); §8 (ничего не удалять); §11 (SPEC → тесты до кода с номерами K → код → мой «ок» → слияние в `main`; после каждой части — обновить этот файл).
- Решения по раскладке — `C:\Claude\02_Projekty\StreamDeck-SS552\UKLAD.md` (менять только с моего «да»). Разведка — `C:\Claude\02_Projekty\StreamDeck-SS552\2026-12-02_zwiad.md`.
- Запреты (SPEC §5): клавиша End ни в каких комбинациях; роль Communications и вывод Discord не трогать; `git pull` только `--ff-only`; сон только SetSuspendState(false), не rundll32; без YAMDCC/WinRing0/AudioDeviceCmdlets; без админа в обычной работе; без мигания консоли; файлы Stream Station — только с бэкапом и моим «ок»; запись в EC — только бит 7 байта 0x98 и только при мне.

## Где что
- Код и git: `C:\Projects\Stream-deck` (локальный git, ветки `main` и `feature/<część>`).
- План и спецификация: `SPEC.md` в корне (9 частей, критерии K1.x, K2.x, K3.x; итоги зонда — §3.0; «Czego nie wolno zmieniać» — §5).
- Развёрнутый exe: `%LOCALAPPDATA%\StreamDeckSS552\app\ss552.exe` (ставится `deploy.ps1`: тесты → publish → ярлыки → плагин в `%APPDATA%\HotSpot\StreamDock\plugins\local.ss552.sdPlugin\`; для этого я закрываю Stream Station из трея, скрипт сам её запускает).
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

## Состояние (части 1–3 в `main`)
- `main` = части 1, 2 и 3 (слита fast-forward 2026-12-04 по моему «Да, сливай»). Тесты **302/302** зелёные (`dotnet test Ss552.slnx`; один критерий: `--filter "K=K2.4"`). Для части 4 — новая ветка `feature/<część>` от `main`.
- Часть 1 (ядро + CLI): `app`, `open`, `vs`, `vscode`, `terminal`, `claude-code`, `git-status`, `git-pull`, `github`, `build-test`, `lock`, `desktop`, `screens-off`, `sleep`, `restart`, `shortcuts`, `diag`.
- Часть 2 (аудио, Core Audio COM + IPolicyConfig): `mic`, `output`, `volume <master|spotify|discord|foreground> <±n>`, `mute <цель>`, `diag` с устройствами и сессиями.
- Проверено Claude на ПК (обратимо, туда-обратно, итог = исходное): `deploy`, `shortcuts`, `diag`, коды ошибок, `mic`, `output` (роль Communications не менялась), `mute discord`, `volume spotify/master`. Запуск ~110 мс.
- Реальные устройства: выход Console/Multimedia = «Speakers (Sound Blaster GS3)», Communications = «Headphones (Arctis Nova 7 Gen 2)», микрофон по умолчанию = Fifine.
- **Не проверено руками (жду меня):** R1.1–R1.7 (каждая команда; нет мигания консоли; окна из трея; вывод окна поверх другой программы; `sleep` = сон, не гибернация; `screens-off`; `vs` дважды), R2.1–R2.3 (звук реально переключается и Discord остаётся на Arctis; диод AM8 на `mic`; `foreground` в играх). Опасные команды (lock/sleep/restart/screens-off/desktop) Claude сам не запускал.
- **SS-552 подключён, Stream Station 3.10 запущена** (`C:\Program Files (x86)\Redragon Stream Station\Redragon Stream Station.exe`). Для хоста дека = Mirabox **N4** (`N4V25`), активный профиль — «Пользовательские сайты» (`profiles\U4DQQ02X-….sdProfile`, задаётся в `config\StreamDockConfig.ini`).
- Чужие плагины в `%APPDATA%\HotSpot\StreamDock\plugins\` (`com.hotspot.streamdock.discord`, `…memo`, `com.mirabox.streamdock.{calendar,switchAudio,time,weather}`) — **не трогать** (SPEC §5). Плагин Discord от Mirabox без авторизации не работает (`Not authenticated`) — deafen остаётся на горячей клавише.

## Часть 3 — что сделано (2026-12-03…04, слита в `main`)
- **E3.0 зонд готов и проведён.** Код `tools/sonda` (одноразовый плагин C#, вне `Ss552.slnx`), установщик `tools/sonda/Instaluj-Sonde.ps1` (ждёт, пока я закрою Stream Station из трея → копия `StreamDock` → новая папка плагина → запуск). Копия до установки: `%APPDATA%\StreamDeckSS552\kopie\StreamDock_2026-12-03_233716`. Лог: `%APPDATA%\StreamDeckSS552\sonda.log`.
- Зонд стоит в основном профиле (с моего разрешения «меняй основную раскладку»): верхняя левая кнопка (вместо google.com) и крутилка 1 (вместо Alt+←/→ / F5). Кнопку rezka не трогали.
- **Итоги — SPEC §3.0.** Коротко: exe-плагин работает; `keyDown/keyUp` с реальным временем (долгие/двойные нажатия распознаёт плагин сам); `dialRotate` всегда ±1 на щелчок до ~30/с; нажатие крутилки ~70 мс (видимо, при отпускании); **тапы по полоске до плагина не доходят**, свайп листает страницы профиля; картинка Knob видна на полоске, сегмент 176×112; `setFeedback` не работает, `setState` не меняет картинку от `setImage`; смена картинки с заметной задержкой.
- SPEC части 3 (§3.0–3.7, D12–D18, K3.1–K3.10, R3.1–R3.5) — **принят 2026-12-04** («Ок, пиши тесты»). Части 4–6 в зарысе обновлены по итогам зонда.
- **E3.1 готов:** заглушки в `src/Ss552.Core/Plugin.cs` — `PluginArgs` (`IsPluginMode`, `Parse`), `PluginEvent.Parse`, `PluginActions` (`Prefix = "local.ss552."`, `KnobTargets`, `Command`), `PluginHost(Func<string[],int> run, FileLog log).RunAsync`, `PluginManifest.Write` (`manifest.json` + `icon.png`). Тесты `tests/Ss552.Tests/K3_01…K3_10`, обвязка `K3_00_Wtyczka.cs` (реальные сообщения из `sonda.log`, `FakeStreamStation` = WebSocket на 127.0.0.1 через `HttpListener`, `PluginRun`). Итог: **302 теста — 189 зелёных (старые 187 + 2 сторожа), 113 красных** (все из-за заглушек / `App` ещё без режима плагина и `plugin-manifest`). Добавлено `SS552_DATA` в `AppPaths.Default` — только чтобы K3.10 (настоящий exe) не писал в мой лог.
- **E3.2 готов (2026-12-04, `0334c48`): 302/302 зелёных**, тесты не менялись (стабильно в 4 прогонах). `Plugin.cs`: `PluginHost` — подключение к `ws://127.0.0.1:<port>`, регистрация, приём (фреймы до EndOfMessage; Close → 0; обрыв/нет сервера → `[ERR]` и 1); `keyDown/dialRotate/dialDown` → очередь → поток STA `ss552-plugin` вызывает `App.Run(команда)` по одной; повороты того же context+action, ждущие в очереди, суммируются (0 → без вызова); код ≠ 0 или исключение → `showAlert` на этот context. `PluginManifest.Write` — `manifest.json` (32 Keypad + 4 Knob, `CodePathWin ss552.exe`) + `icon.png` из ресурса `Ss552.Core.icon.png` (`src/Ss552.Core/plugin-icon.png`, 126×126). `App.Run`: аргумент на «-» → режим плагина (до загрузки конфига); команда `plugin-manifest <folder>`.
- Заметка: `SendAsync` вызывает только поток STA (после регистрации) — в коде `shortcut:`; при новых отправителях (части 5–6) нужна блокировка.
- **E3.3 готов (2026-12-04, `27b408d`):** `WindowsAudio` отпускает каждый COM-объект сразу (старые сессии — перед новым `GetSessions`); `Program` не менялся (режим выбирает `App.Run`, STA-поток создаёт `PluginHost`). `deploy.ps1`: тесты → publish в `app` → ярлыки → ждёт, пока я закрою Stream Station из трея → копия `StreamDock` → зонд в `kopie` → `%APPDATA%\HotSpot\StreamDock\plugins\local.ss552.sdPlugin\` + `plugin-manifest` → запуск Stream Station (и после ошибки тоже).
- **Плагин установлен и работает.** Копия до установки: `kopie\StreamDock_2026-12-04_002114`; зонд: `kopie\local.ss552.sonda.sdPlugin_2026-12-04_002114`. В основном профиле (с моего «да»): верхний ряд слева — `app-claude`, `open-pobrane`, `desktop`, `vs` (вместо зонда, facebook, tiktok, twitter), справа ebay; крутилка 1 — `knob-master` (вместо зонда); rezka, нижний ряд и крутилки 2–4 не тронуты.
- **R3.1–R3.5 ✅ (со мной).** Убитый `ss552` Stream Station перезапускает за ~1 с (D12 подтверждён). При выходе Stream Station просто убивает плагин — строки `koniec` в логе нет. Для R3.4 config менялся временно, копия `kopie\config_R34_2026-12-04_002834.json`, возвращён байт в байт.
- Computer use: в развёрнутом окне сетка теперь другая — кнопки верхний ряд y≈172, колонки x≈605/657/709/761/813; крутилка 1 (вкладка «Ручка») ≈(620,300). Перетаскивать только из полного списка (не из поиска): клик по пункту → медленное перетаскивание; проверять по файлу профиля.
- Computer use: центральная область раскладки в Stream Station на скриншотах пустая (рисуется видеокартой) — действия ставятся вслепую (клик по месту → нижняя панель показывает, что там стоит); перетаскивание только медленное (mouse down → шаги → up).

## Следующий шаг
1. **Часть 4 (профиль и иконки), ветка `feature/profil`:** SPEC части 4 **принят** 2026-12-04 (SPEC §4.0–4.9, D19–D26, K4.1–K4.10, R4.1–R4.6). Мои ответы: генератор `ss552 profile` в коде; перезаписать «Пользовательские сайты» (rezka и сайты — только в копии); иконки — только значки, без подписи, красивые, статичные, в одном стиле; свайп — отложен до части 5. **E4.0 готов** (итоги — SPEC §4.0: формат папок, «Назад», Hotkey, Multimedia, PNG-картинок; правка файлов снаружи работает, `.bak` не откатываются; у папок свои слоты крутилок; всё проверено на деке). Копия до разведки: `kopie\StreamDock_E40_2026-12-04_234818`. В профиле пока следы разведки (стр. 2 с папками, картинки Z5) — уйдут при E4.4. **Следующий шаг — E4.1:** стиль иконок; скачивание Fluent UI System Icons (MIT) + Simple Icons (CC0) — только с моего «да»; превью ~6 иконок в 2 вариантах → я выбираю → тесты K4.x → код.
- Computer use в Stream Station: центр окна теперь виден на скриншотах. Клик по пункту списка действий = вставить в первое свободное место (полная страница → новая страница); перетаскивание берёт последний выделенный пункт — сначала клик, потом медленный drag. Хоткеи с Alt+Shift computer use не записывает (переключение раскладки) — не нужно, генератор пишет файл. Профиль Stream Station менять только с копией и моим «да».
2. Решение по полоске (меняет UKLAD, нужно моё «да») — при старте части 5, варианты в SPEC (часть 5): рекомендация (a) — режим B по умолчанию, вращение показывает % на ~3 с.
- Замер Cooler Boost (E7.0) — в любой момент, когда я у ПК (UAC жму я).
