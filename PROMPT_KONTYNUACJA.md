# Промпт для продолжения — StreamDeck SS-552

> Вставить в новый чат Claude Code, открытый в `C:\Projects\Stream-deck`. Старый чат читать не нужно.

Привет. Это проект **StreamDeck SS-552**: настройка стримдека Redragon Ragnaros SS-552 и одна утилита на C# (`ss552.exe`) под него.

## Правила
- Мои правила — `C:\Claude\CLAUDE.md` (+ `C:\Claude\PROFIL.md`). Особенно: со мной по-русски; комментарии в коде короткие, по-польски; SPEC — по-польски; §7 (LOG/TODO); §8 (ничего не удалять); §11 (SPEC → тесты до кода с номерами K → код → мой «ок» → слияние в `main`; после каждой части — обновить этот файл).
- Решения по раскладке — `C:\Claude\02_Projekty\StreamDeck-SS552\UKLAD.md` (менять только с моего «да»). Разведка — `C:\Claude\02_Projekty\StreamDeck-SS552\2026-12-02_zwiad.md`.

## Где что
- Код и git: `C:\Projects\Stream-deck` (локальный git, ветки `main` и `feature/<część>`).
- План и спецификация: `SPEC.md` в корне (9 частей, критерии K1.x, K2.x; «Czego nie wolno zmieniać» — §5).
- Описание/статус: `C:\Claude\02_Projekty\StreamDeck-SS552\README.md`; журнал — `C:\Claude\99_Agent\LOG.md`.

## Мои ответы (2026-12-02, всё по рекомендациям)
1. Папка проекта — `C:\Projects\Stream-deck`.
2. `git init` — да.
3. Плагин — разморожен, по частям: сначала ядро + CLI (части 1–2), потом плагин на C# (тот же exe, без Node.js) с зондом событий SS-552.
4. Cooler Boost — сначала замер только на чтение от админа (`tools/zwiad/Zmierz-CoolerBoost.ps1`, UAC жму я, Cooler Boost вкл/выкл в MSI Center), потом запланированное задание Windows «с наивысшими правами» (регистрирую один раз), помощник — в `C:\Program Files\…`. Если не подтвердится — кнопка открывает MSI Center.
5. Discord deafen — Ctrl+Alt+Shift+F8 (ставлю сам в настройках Discord).
- По умолчанию: .NET 10, xUnit, конфиг `%APPDATA%\StreamDeckSS552\config.json`, окна из трея — повторным запуском программы.
- Админ-доступ на сессию 02.12 я дал, но UAC всё равно жму сам (безопасный рабочий стол).

## Состояние (после части 1)
- `main` = часть 1 (ядро + CLI), слито fast-forward с `feature/rdzen` после зелёных тестов — по моему «делай всё по своим рекомендациям» (02.12).
- Тесты: 138/138 зелёные (`dotnet test Ss552.slnx`; фильтр `--filter "K=K1.6"`).
- Развёрнуто: `%LOCALAPPDATA%\StreamDeckSS552pp\ss552.exe` (`deploy.ps1`), 30 ярлыков в `%APPDATA%\StreamDeckSS552\skroty\`, конфиг `%APPDATA%\StreamDeckSS552\config.json`.
- Хоткей Discord Ctrl+Alt+Shift+F8 выставлен. SPEC принят.
- Не проверено руками (R1.1–R1.7): каждая команда, отсутствие мигания консоли, окна из трея, вывод на передний план поверх другой программы, sleep (Modern Standby), screens-off, `vs` дважды. Опасные команды (lock/sleep/restart/screens-off/desktop) Claude сам не запускал.

## Следующий шаг
- Часть 2 (аудио) на ветке `feature/audio` от `main`: тесты K2.1–K2.7 красные → код → Core Audio COM + IPolicyConfig → обратимые проверки → слияние.
- Замер Cooler Boost (E7.0) — когда я у ПК (UAC жму я).
