# Changelog

Notable changes to **OpenIsland**. Русская версия каждого пункта — ниже английской.

## 2.0.1 — 2026-11-29

- **Real WASAPI FFT equalizer.** Both compact pill `EqBars` and Music-tab `MusicBars` now react to the live system audio spectrum via WASAPI loopback FFT (`Spectrum.DownsampleBars`), resting flat on pause or silence with zero idle CPU.
- **Music seeking, timeline & repeat UX.** Normalized Windows SMTC timelines (guards against empty `1601-01-01` timestamps and non-zero `StartTime`), added optimistic seek updates with immediate lyrics clock sync, disabled the seek slider (`--:--`) with a clear tooltip when a player does not expose seeking, hid the Repeat button when `IsRepeatEnabled` is false, and clarified the OpenIsland local favorites (`★`) tooltip.
- **More accurate weather via MET Norway (`complete`).** Switched the primary weather provider to `api.met.no` (`locationforecast/2.0/complete`, high-res model with apparent temperature, UV index, and precipitation probability) with automatic Open-Meteo fallback, refined sleet and freezing drizzle labels (`Мокрый снег`, `Ледяная морось`), and added the provider name to the status line.

### По-русски
- **Живой эквалайзер по WASAPI FFT.** И значок `EqBars` в свёрнутом островке, и полоски `MusicBars` во вкладке «Музыка» теперь двигаются в такт реальному системному звуку через WASAPI loopback FFT (`Spectrum.DownsampleBars`), а на паузе или в тишине опускаются с нулевой нагрузкой.
- **Перемотка, таймлайн и повтор музыки.** Добавлена нормализация SMTC-таймлайна (защита от пустой метки `1601-01-01` и смещения `StartTime`), оптимистичное обновление ползунка при перемотке с синхронизацией караоке; для плееров без перемотки в Windows ползунок приглушается (`--:--` и подсказка), кнопка повтора скрывается при `IsRepeatEnabled = False`, а у сердечка уточнена подсказка об избранном OpenIsland (`★`).
- **Более точная погода через MET Norway (`complete`).** Основным источником погоды стал `api.met.no` (`locationforecast/2.0/complete` с ощущаемой температурой, УФ и вероятностью осадков) с автоматическим резервом Open-Meteo; уточнены подписи смешанных осадков (`Мокрый снег`, `Ледяная морось`) и добавлен источник в строку статуса.

## 2.0.0 — 2026-11-28

- **Liquid Glass UI base on Atoll (MIT) and .NET 10.** Rebuilt the island visual layer, spring physics (`Morph` transitions, rubber tab indicator, jelly sliders), Liquid Glass shader (`GlassEffect`), seasonal scenes, weather, music player with live lyrics, timer/pomodoro, clipboard & file shelf, notes, desktop widgets, and settings pages on `.NET 10`.
- **OpenCode AI Hub tab (`Ctrl+Alt+O`).** Manage local OpenCode sessions, switch models, send prompts with live streaming responses, inspect file diffs, approve or deny permission requests, receive completion toasts and chimes (`staplebops-01.mp3`), and store pairing tokens securely via Windows DPAPI.
- **Dev Processes & Ports in System tab.** Monitor active developer processes and listening TCP/UDP ports on demand inside the System tab, with one-click process termination.
- **Command Bar (`Alt+Space` or Home «Команда»).** Launch apps, calculate expressions, start quick timers, create reminders, execute shell commands (`> cmd`), or jump to OpenCode and island tabs.
- **OpenIsland GitHub updates.** Update checks, release downloads, changelog, and links point directly to `mmmatveyz/OpenIsland`.

### По-русски
- **Новая основа интерфейса Liquid Glass (Atoll, MIT) на .NET 10.** Полностью обновлены визуальный стиль, пружинная физика, шейдер жидкого стекла (`GlassEffect`), сезонные сцены, погода, музыкальный плеер с караоке, таймер/помодоро, буфер обмена и полка файлов, заметки, виджеты рабочего стола и настройки.
- **Пульт OpenCode AI Hub (`Ctrl+Alt+O`).** Отдельная вкладка с управлением сессиями OpenCode, выбором модели, отправкой задач, живым стримингом ответа, просмотром diff и подтверждением разрешений; токен хранится в зашифрованном виде через Windows DPAPI, а завершение задачи сопровождается тостом и звуковым сигналом.
- **Процессы и порты во вкладке «Система».** Просмотр активных dev-процессов и занятых портов по требованию с возможностью завершить процесс.
- **Строка команд (`Alt+Space` или кнопка «Команда» на главной).** Быстрый запуск программ, калькулятор, таймеры, напоминания, команды терминала (`> команда`) и переходы по вкладкам, включая OpenCode.
- **Обновления и ссылки OpenIsland.** Проверка обновлений, список версий и ссылки в приложении ведут в репозиторий `mmmatveyz/OpenIsland`.
