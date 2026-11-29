<div align="center">

# 🏝️ OpenIsland

**Нативный Dynamic Island для Windows 10/11 + пульт управления ИИ-агентом OpenCode**

[![Release](https://img.shields.io/github/v/release/mmmatveyz/OpenIsland?style=flat-square&color=7D7AFF&label=Версия)](https://github.com/mmmatveyz/OpenIsland/releases/latest)
[![Platform](https://img.shields.io/badge/Windows-10%20%2F%2011-0078D4?style=flat-square)](https://github.com/mmmatveyz/OpenIsland/releases/latest)
[![Stack](https://img.shields.io/badge/.NET%2010-WPF-512BD4?style=flat-square)](#%EF%B8%8F-стек-сборка-и-аргументы-запуска)
[![License](https://img.shields.io/badge/License-MIT-30D158?style=flat-square)](./LICENSE)

**[⬇️ Скачать последний релиз](https://github.com/mmmatveyz/OpenIsland/releases/latest)** · **[🗺️ Roadmap](./docs/ROADMAP.md)** · **[🏗️ Архитектура](./docs/ARCHITECTURE.md)**

<br/>

![OpenIsland Preview](./docs/media/openisland-preview.gif)

<sub>🎬 <a href="./docs/media/openisland-promo.mp4">Смотреть промо-ролик в 60 fps (MP4)</a></sub>

</div>

---

## ✨ Возможности

- **🌊 Liquid Glass и пружинная физика** — преломление краёв (`GlassEffect`), сезонные сцены (Весна, Лето, Осень, Зима), желейные слайдеры (`JellySlider`), резиновый индикатор вкладок (`RubberStack`), живые персонажи и более 30 виджетов рабочего стола.
- **🤖 OpenCode AI Hub (`Ctrl+Alt+O`)** — локальный ИИ-агент прямо в островке: список сессий, выбор модели, живой стриминг ответа, просмотр диффов, подтверждение разрешений в один клик, тост и звук завершения задачи (`staplebops-01.mp3`).
- **🎵 Музыка, караоке и эквалайзер** — обложка-винил, синхронизированные слова песен, WASAPI-волна на системный звук, встроенный веб-плеер/радио и настройка эквалайзера (через Equalizer APO).
- **🧰 Инструменты на каждый день** — быстрые действия (скриншоты, OCR текста с экрана, QR-код, пипетка, запись экрана, кнопка «Команда»), строка команд (`Alt+Space`), таймер/помодоро/секундомер, погода, календарь, заметки, буфер обмена, полка файлов, мониторинг ПК и **Процессы и порты**.
- **🎨 Гибкое оформление** — встроенные темы («Жидкое стекло», «Полупрозрачная», «Матовая», сезонные, цветные), онлайн-галерея и конструктор тем (`openisland-theme:…`), собственное фото на фон островка.
- **⚡ Нативный и лёгкий** — C# WPF (`.NET 10`), минимум нагрузки в фоне, автоскрытие в полноэкранных приложениях/играх (или компактный счётчик FPS), пер-юзер установщик и автообновление с проверкой `sha256`.

---

## 🚀 Быстрый старт

1. Скачайте [**OpenIslandSetup-2.0.0.exe**](https://github.com/mmmatveyz/OpenIsland/releases/latest) (установка без прав администратора) или portable-версию `OpenIsland.exe`.
2. Запустите — островок появится по центру верхней кромки экрана и предложит выбрать тему оформления.
3. Для работы **OpenCode AI Hub** достаточно запущенного OpenCode Desktop или демона `opencode` (авторизация через DPAPI выполняется автоматически). Остальные функции работают автономно.

---

## 📖 Подробности (нажмите, чтобы раскрыть)

<details>
<summary><b>🎮 Управление, жесты и горячие клавиши</b></summary>

| Действие | Результат |
| :--- | :--- |
| **Наведение / клик по островку** | Раскрыть текущую вкладку (Главная, Музыка, OpenCode, Погода, Система и др.) |
| **Смахнуть вверх** | Спрятать островок (вернуть: `Ctrl+Alt+I` или полоска у верхнего края) |
| **Правый клик** | Контекстное меню (выбор вкладок, настройки, выравнивание, выход) |
| **Колесо мыши над свёрнутым** | Переключение активной Live-активности (таймер, музыка, звонок) |
| **Перетащить файл на остров** | Полка файлов, отправка, сжатие фото или упаковка в ZIP |
| **`Ctrl + Alt + O`** | Открыть или свернуть вкладку OpenCode AI Hub |
| **`Ctrl + Alt + I`** | Показать / спрятать островок |
| **`Alt + Space`** (или **`Ctrl + Alt + Space`**) | Строка команд (программы, калькулятор, таймер, напоминания, `> cmd`) |
| **`Ctrl + Alt + S` / `Ctrl + Alt + R`** | Скриншот области / запись экрана |

</details>

<details>
<summary><b>🧩 Подробно о виджетах и интеграциях</b></summary>

- **Музыка и караоке:** обложка в стиле винила с кольцом прогресса, управление воспроизведением, поиск текстов (LRCLIB), любимые треки и встроенные источники (YouTube Music, YouTube, Spotify, SoundCloud, радио и локальные папки).
- **OpenCode AI Hub:** управление сессиями и моделями, отправка промптов, живой стриминг, просмотр диффов, апрув разрешений, звук завершения (`staplebops-01`) и тихий тост при длительных задачах.
- **Процессы и порты (вкладка «Система»):** список активных dev-процессов и слушающих локальных портов (IP Helper API), опрашивается только при открытой странице системы.
- **Погода и календарь:** прогноз MET Norway (`complete`, с автоматическим резервом Open-Meteo: температура, ощущается, ветер, УФ-индекс, вероятность осадков, 7-дневный и почасовой прогноз), напоминания и локальные заметки.
- **Строка команд и «Команда» на главной:** быстрый калькулятор, «таймер 10», «напомни…», поиск приложений, выполнение `> команда` в cmd и переходы по вкладкам.

</details>

<details>
<summary><b>🛠️ Стек, сборка из исходников и аргументы запуска</b></summary>

### Стек технологий
- **Платформа:** C# WPF, .NET 10 (`net10.0-windows10.0.19041.0`, x64), Windows 10 (2004+) / Windows 11.
- **Рендеринг:** Liquid Glass HLSL-шейдер (`GlassEffect`), `RubberStack`, `JellySlider`, `MenuMorph`, `SeasonView`, `CharacterView`.
- **Безопасность:** токен OpenCode шифруется через Windows DPAPI (`%LOCALAPPDATA%\OpenIsland\opencode-token.bin`). Настройки в `%APPDATA%\OpenIsland\settings.json`. Логи в `%LOCALAPPDATA%\OpenIsland\logs\app.log`.

### Команды сборки
Если .NET 10 SDK не установлен, скрипт автоматически скачает его в локальную папку `.dotnet/`.

```powershell
# Сборка Release в bin\OpenIsland
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\build.ps1

# Сборка и запуск
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\build.ps1 -Run

# Прогон всех юнит-тестов (xUnit)
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\build.ps1 -Test

# Диагностика OpenCode (--selftest)
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\build.ps1 -SelfTest

# Сборка установщика (требуется Inno Setup 6)
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\build.ps1 -Installer
```

### Аргументы запуска
| Аргумент | Назначение |
| :--- | :--- |
| `--selftest` | Headless-проверка интеграции с OpenCode |
| `--safe` | Безопасный запуск без экспериментальных эффектов |
| `--restart` | Внутренний флаг перезапуска после смены языка или обновления |

</details>

<details>
<summary><b>📂 Структура репозитория, ресурсы и благодарности</b></summary>

```text
OpenIsland/
├── desktop/OpenIsland/         # Основное приложение (C# WPF)
├── tests/OpenIsland.Tests/     # Юнит-тесты (xUnit)
├── installer/OpenIsland.iss    # Скрипт установщика Inno Setup
├── scripts/build.ps1           # Сборка, тесты и упаковка
├── docs/                       # Архитектура, Product Map, Roadmap, медиа
└── Запуск_OpenIsland.bat       # Запуск в один клик
```

- **Основа UI и Liquid Glass (v2.0):** [Fuwni/dynamic-island-windows (Atoll)](https://github.com/Fuwni/dynamic-island-windows) (лицензия MIT) — резиновая и желейная физика, шейдер стекла и макеты карточек.
- **Звук завершения:** `staplebops-01.mp3` из [sst/opencode](https://github.com/sst/opencode) (MIT).
- **Ранний апстрим ядра:** `mihailkotovski/DynamicIsland`.
- **Безопасность:** об уязвимостях сообщайте согласно [SECURITY.md](./SECURITY.md).

</details>

---

<div align="center">
<sub>MIT License · Copyright © 2026 OpenIsland · <a href="./docs/PRODUCT.md">Product Map</a> · <a href="./docs/ROADMAP.md">Roadmap</a></sub>
</div>
