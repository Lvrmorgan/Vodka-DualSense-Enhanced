# DualSense Enhanced for Vodka

**v1.7.2-beta.4** · Windows x64 · USB · Vodka 0.8.1

**[Скачать установщик / Download installer](https://github.com/Lvrmorgan/Vodka-DualSense-Enhanced/releases/download/v1.7.2-beta.4/DualSense-Setup.exe)** · [Описание выпуска / Release notes](https://github.com/Lvrmorgan/Vodka-DualSense-Enhanced/releases/tag/v1.7.2-beta.4) · [SHA-256](https://github.com/Lvrmorgan/Vodka-DualSense-Enhanced/releases/download/v1.7.2-beta.4/SHA256SUMS.txt)

[Русский](#русский) · [English](#english) · [Contributing](CONTRIBUTING.md)

![DualSense menu illustration](art/preview.png)

## Русский

**Только для Vodka из Americas Launcher.** Для первой установки нужна собранная Vodka **0.8.1**, Windows x64 и DualSense по USB. Патч рассчитан на версию игры Series X 1.0.2.1. Это независимая разработка сообщества. DSX не требуется.

### Что меняется

| Компонент | Как работает |
| --- | --- |
| L2 и R2 | Сопротивление педалей, толчки при ударах и переключениях, реакции в лодках и самолётах |
| Вибрация и подсветка | Обратная связь и световая панель. При штатном выходе курки освобождаются, подсветка становится синей |
| Сенсорная панель | Перемещение указателя на карте |
| Динамик | Экспериментальный вывод звука. Часть звонков может оставаться на основном устройстве |
| Картинка в меню | Отдельная опция для оригинального файла интерфейса |

Удары и переключения оцениваются по сигналам вибрации. Возможны пропуски и ложные срабатывания. Полное совпадение с PS5 не гарантируется.

### Персональная установка

В комплекте есть изменения исходного кода, рисунок и помощник. Готового `vodka.exe` в нём нет. Для первой установки USB установщик экспортирует исходники из локального Git-репозитория игрока в отдельную папку, применяет патч и запускает `cargo build --offline --locked --release -p larp`. Нужны Git, Cargo, tar, зависимости и инструменты, которыми лаунчер уже собрал Vodka. Это занимает несколько минут. Доверяйте только проверенным исходникам и инструментам. Для замены одной картинки сборка не нужна.

При запуске язык определяется по интерфейсу Windows. Для русского выбран русский, для остальных языков — английский. Переключатель вверху меняет язык без сброса настроек. Программа ищет папки по полям `VodkaRoot` и `GameFolder` в локальном config.json Americas Launcher, а также проверяет стандартную папку Vodka. Можно выбрать пути вручную.

### Установка

1. Соберите чистую Vodka 0.8.1 через Americas Launcher. Закройте игру и дождитесь окончания сборки. На время первой проверки закройте DSX.
2. Скачайте [DualSense-Setup.exe](https://github.com/Lvrmorgan/Vodka-DualSense-Enhanced/releases/download/v1.7.2-beta.4/DualSense-Setup.exe) со [страницы выпуска](https://github.com/Lvrmorgan/Vodka-DualSense-Enhanced/releases/tag/v1.7.2-beta.4). Сравните SHA-256 с опубликованной суммой. Запустите с обычными правами. Сборка без цифровой подписи.
3. Выберите USB. Проверьте найденную папку Vodka. В ней должны быть `.launcher-source` и `target\release\vodka.exe`. Для картинки отметьте «Заменить изображение Xbox на DualSense» и укажите папку Game с оригинальным `data\ttdb\ui\platform.ttpf`.
4. При желании включите автопатч. Нажмите «Установить» и подтвердите пути. Подключите геймпад по USB и запускайте игру как обычно.

**Важно.** Установщик заменяет весь `vodka.exe`. Изменения других модов внутри этого файла перестанут действовать. Проверка версии не подтверждает подлинность сборки. Начните с чистого раннера. Используйте физические папки на локальном диске. Установщик обслуживает одну установку на пользователя Windows.

### Git и Cargo

Если не уверены, что инструменты доступны, отметьте **«Установить Git и Cargo, если их нет»** и подтвердите установку. Сначала проверяются существующие программы. При необходимости установщик использует WinGet для Git.Git и Rustlang.Rustup. Rustup устанавливает Rust 1.98.1 с Cargo для Windows x64 MSVC. Нужен интернет для скачивания. Windows может показать запрос разрешения. После установки проверка повторяется. При ошибке установка патча останавливается.

Опция выключена по умолчанию. Она не требуется для одной картинки. Если WinGet отсутствует и нужны новые пакеты, обновите «Установщик приложений» через Microsoft Store. Сборочные инструменты Visual Studio, Windows SDK и кеш зависимостей должны быть доступны после штатной сборки Vodka. Удаление патча оставляет общие инструменты на компьютере. Помощник в трее самостоятельно программы не устанавливает.

### Автопатч

**Новое в beta.4 для Americas Launcher 3.5.4.** При повторной установке официального Windows-релиза Vodka 0.8.1 лаунчер может снова выбрать стандартный EXE. Помощник сверяет SHA-256 релиза, проверяет патченную сборку и переключает запуск через `active=0` в `.al-release.txt`. Сам EXE релиза, сохранения, настройки и кэш остаются на месте. Для этого нужна собранная версия из исходников. Одного ZIP релиза недостаточно.

Если у вас beta.3, закройте игру, выйдите из помощника через трей, откройте новый установщик, отметьте автопатч и нажмите «Применить». После обновления дождитесь статуса «Патч активен». При несовпадении версий или сторонней привязке помощник не переключает запуск. Удаление возвращает прежний выбор, только если запись лаунчера с тех пор не менялась.

По умолчанию выключен. Если поставить галочку, в автозагрузку текущего пользователя добавится **Vodka DualSense Enhanced**. Помощник в трее следит за результатом сборки. Для повторной установки поверх идентичного оригинала берёт сохранённую копию. Для новой версии проверяет метку лаунчера, адрес репозитория, тег и коммит. Затем пробует применить изменения в отдельной копии и собрать её через Cargo с `--offline --locked`. Рабочие исходники лаунчера не редактирует.

Включайте только при доверии к исходникам Vodka. Сборочные скрипты выполняются от вашего имени. Нужны Git, Cargo, системный tar, инструменты сборки Vodka, локальные зависимости и свободное место для временной сборки. После обновления подождите уведомления перед запуском. При конфликте или ошибке сборки новая Vodka останется без патча. Откройте «Состояние» в трее, устраните причину и нажмите «Проверить снова». Совместимость с будущими версиями заранее неизвестна. Автопатч относится только к USB.

### Починка и удаление

Заново откройте тот же установщик. Если потеряли файл, скачайте тот же выпуск из **Releases**.

- **Починить** проверяет установленные компоненты и восстанавливает отсутствующий файл или повторно применяет патч поверх известного оригинала.
- **Применить** добавляет выбранные компоненты или меняет настройку автопатча. Чтобы отключить помощник, снимите галочку и нажмите «Применить».
- **Удалить всё** отключает помощник, возвращает проверенные оригиналы и удаляет файлы патча. Если помощник занят сборкой, дождитесь окончания.
- При неизвестных изменениях автоматическая перезапись блокируется. Не удаляйте резервные копии. Компоненты обрабатываются отдельно. При частичной ошибке проверьте состояние и повторите операцию.

Пути, резервные копии и состояние находятся только на этом ПК в `%LOCALAPPDATA%\VodkaDualSense172`. Папку не публикуйте. Пароли, токены и сохранения для установки не нужны.

### Для разработчиков

Скачайте **Source code (zip)** из GitHub или **DualSense-Source.zip** с исходной базой Vodka из Releases. Меняйте файлы в `src`. Команда `.\Build.ps1` в PowerShell собирает установщик на основе закреплённого коммита. Подробности в [CONTRIBUTING.md](CONTRIBUTING.md). Присылайте небольшие pull request с результатами тестов.

---

### Авторы и благодарности

**Lvrmorgan** определил требования, проверял поведение DualSense в игре и настраивал обратную связь по результатам заездов. **[OpenAI Codex](https://openai.com/codex/)** помог адаптировать код для Vodka, разработать установщик, подготовить тесты и документацию.

Патч основан на [Vodka](https://github.com/skuza-oss/vodka) от **skuza** и участников проекта. Оттуда взяты поддержка контроллеров и основа обработки ввода. Код динамика адаптирован из [DualSense PS5 Parity](https://github.com/Chris346logo/dualsense-ps5-parity) от **Chris346logo** и участников проекта.

Спасибо авторам VIctory, LARP, VIscosity, Darner и VIctory-xmem за работу над совместимостью, вводом и вибрацией. В [NOTICE.md](NOTICE.md) перечислены исходные версии, файлы, лицензии и технические материалы. За выпуск и поддержку этой адаптации отвечает команда DualSense Enhanced.

## English

**For the Vodka runner in Americas Launcher only.** First installation requires an existing Vodka **0.8.1** build, Windows x64 and a USB DualSense. Designed for game build Series X 1.0.2.1. Unofficial community project. DSX is optional.

### Features

| Component | Behavior |
| --- | --- |
| L2 and R2 | Pedal resistance, impact and shift feedback, boat and aircraft controls |
| Haptics and light bar | Vibration and lighting. Normal exit releases the triggers and returns the light bar to blue |
| Touchpad | Move the map pointer |
| Speaker | Experimental audio routing. Some calls may still use the main audio device |
| Menu illustration | Optional replacement for the original controls screen asset |

Shift and impact events are inferred from rumble. Missed events and false positives are possible. Exact PS5 parity is not guaranteed.

### Per-user setup

Setup includes source changes, artwork and the helper. No prebuilt `vodka.exe` is included. For USB it exports the user's local Vodka Git revision to a separate directory, applies the patch and runs `cargo build --offline --locked --release -p larp`. This takes several minutes. Use trusted sources and the same Git, Cargo, tar, toolchain and cached dependencies used for the launcher build. Artwork alone needs no compiler.

Setup follows the Windows display language, defaulting to English unless it is Russian. Switch languages at the top without losing your choices. It looks for `VodkaRoot` and `GameFolder` in the local Americas Launcher config.json and checks the standard Vodka directory. You can browse manually.

### Install

1. Build clean Vodka 0.8.1 through Americas Launcher. Close the game and wait for the build to finish. Close DSX for the first test.
2. Download [DualSense-Setup.exe](https://github.com/Lvrmorgan/Vodka-DualSense-Enhanced/releases/download/v1.7.2-beta.4/DualSense-Setup.exe) from the [release page](https://github.com/Lvrmorgan/Vodka-DualSense-Enhanced/releases/tag/v1.7.2-beta.4). Verify its SHA-256 against the published checksum. Run as a regular user. The build is unsigned.
3. Select USB support and verify the detected Vodka directory containing `.launcher-source` and `target\release\vodka.exe`. For the optional illustration check **Replace the Xbox image with DualSense** and select the Game folder containing the original `data\ttdb\ui\platform.ttpf`.
4. Optionally enable auto-patching. Click Install and confirm the paths. Connect the controller over USB and launch as usual.

**Important.** Setup replaces the entire `vodka.exe`. Other modifications inside that executable will be inactive. Version checks do not establish authenticity. Start from a clean runner and use physical directories on a local drive. One installation per Windows user is supported.

### Git and Cargo

Select **Install Git and Cargo if missing** to check tools and allow missing software to be installed. Setup uses WinGet packages Git.Git and Rustlang.Rustup when needed. Rustup provisions Rust 1.98.1 with Cargo for Windows x64 MSVC. Downloads require internet access. Windows may ask for permission. Setup checks the tools again and stops on errors.

This option is off by default and unavailable for artwork alone. If WinGet is missing and new packages are needed, update App Installer in Microsoft Store. Visual Studio build tools, Windows SDK and the dependency cache from the normal Vodka build are still required. Uninstalling the patch leaves shared tools in place. The tray helper does not install tools.

### Optional auto-patching

**New in beta.4 for Americas Launcher 3.5.4.** Reinstalling the official Vodka 0.8.1 Windows release can select the stock EXE again. The helper checks the release SHA-256 and patched build, then selects the source build via `active=0` in `.al-release.txt`. It leaves the release EXE, saves, settings and cache intact. A compiled source build is required alongside the release ZIP.

Upgrading from beta.3? Close the game, exit the tray helper, open the new installer, enable auto-patch and click **Apply**. Wait for **Patch active** after updates. A mismatched release or linked runner blocks automatic switching. Uninstall restores the previous selection only if the launcher record is unchanged.

Off by default. Enabling it registers **Vodka DualSense Enhanced** at sign-in for the current user. The tray app checks the build output. It reapplies the cached patch over an identical original. For a new version it checks launcher metadata, repository URL, tag and commit. It attempts to apply the changes in an isolated source copy and compile with Cargo using `--offline --locked`. The launcher's source files remain unchanged.

Enable this only if you trust Vodka source code. Build scripts run as your user. Git, Cargo, Windows tar, the Vodka toolchain, cached dependencies and temporary disk space are required. Wait for notification before starting the game. A patch conflict or failed build leaves the new stock runner in place. Check **Status** in the tray, address the issue and select **Check again**. Future releases may require a manual port. Auto-patching covers USB support only.

### Repair and remove

Open the same installer again. If lost, download the same release again.

- **Repair** checks installed components and restores missing targets or reapplies over known originals.
- **Apply** adds selected components or changes auto-patching. Uncheck auto-patching and apply to stop the helper.
- **Remove all** disables the helper, restores verified originals and removes patch files. Wait for any active build to finish first.
- Unknown changes block automatic replacement. Keep backups intact. Each component is processed separately. Check status after a partial failure and retry.

Local paths, state and backups stay in `%LOCALAPPDATA%\VodkaDualSense172`. Never upload that folder. Setup requires no passwords, tokens or saves.

### Contribute

Download GitHub **Source code (zip)** or the **DualSense-Source.zip** release asset with the base Vodka sources. Edit `src` and run `.\Build.ps1` in PowerShell to build from the pinned upstream revision. See [CONTRIBUTING.md](CONTRIBUTING.md). Focused pull requests with test results are welcome.

### Credits

**Lvrmorgan** defined the requirements, tested the DualSense in game and guided feedback tuning. **[OpenAI Codex](https://openai.com/codex/)** assisted with the Vodka integration, installer implementation, tests and documentation.

Built on [Vodka](https://github.com/skuza-oss/vodka) by **skuza** and contributors, including its controller input layer. The speaker implementation adapts [DualSense PS5 Parity](https://github.com/Chris346logo/dualsense-ps5-parity) by **Chris346logo** and contributors.

Thanks to the VIctory, LARP, VIscosity, Darner and VIctory-xmem teams for compatibility, input and haptics work. See [NOTICE.md](NOTICE.md) for revisions, file-level credits, licenses and technical references. DualSense Enhanced maintains this independent adaptation.

[Security](SECURITY.md) · [Credits](NOTICE.md) · [GPL v3](LICENSE)
