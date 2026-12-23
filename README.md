# DualSense Enhanced for Vodka 1.7.3

**Windows x64 · Vodka 0.9.1 · DualSense USB**

[Скачать установщик / Download setup](https://github.com/Lvrmorgan/Vodka-DualSense-Enhanced/releases/download/v1.7.3/DualSense-Setup.exe) · [SHA-256](https://github.com/Lvrmorgan/Vodka-DualSense-Enhanced/releases/download/v1.7.3/SHA256SUMS.txt) · [Все файлы / All assets](https://github.com/Lvrmorgan/Vodka-DualSense-Enhanced/releases/tag/v1.7.3)

[English](#english)

## Русский

Неофициальный патч для GTA VI через Vodka. Добавляет адаптивные курки с отдачей при столкновениях и переключении передач, вибрацию, управление картой через сенсорную панель, подсветку и поддержку динамика. Эффекты зависят от игровых данных и устройства вывода. Полное совпадение с PS5 не гарантируется.

### Установка

1. В Americas Launcher установите готовый релиз **Vodka 0.9.1**. Если установлен старый патч, сначала удалите его прежним установщиком. Закройте игру и лаунчер.
2. Скачайте `DualSense-Setup.exe`. Сравните результат `Get-FileHash .\DualSense-Setup.exe` с SHA-256 выше. Установщик без цифровой подписи.
3. Подключите DualSense по USB. Запустите установщик и проверьте путь к папке с оригинальным `vodka.exe` и `.al-release.txt`. По желанию включите замену изображения Xbox в меню игры.
4. Нужны интернет, Git, Rust с Cargo, средства сборки Visual Studio C++ и Windows SDK с DXC. Для Git и Rust есть отдельная галочка установки через WinGet и Rustup. Установщик сохранит оригинал, скачает исходники и соберёт раннер на вашем ПК. Дождитесь завершения сборки перед запуском игры.

### Что изменилось в 1.7.3

Патч поддерживает готовую сборку Vodka 0.9.1. У помощника появились окно состояния и новая иконка. Автопатч, запуск при входе в Windows и ярлык на рабочем столе настраиваются отдельно.

Помощник отслеживает обновления, пока работает в трее. Для ручного запуска откройте `%LOCALAPPDATA%\VodkaDualSense172\DualSense-Auto.exe`. При повторной установке знакомой версии он проверяет SHA-256 и применяет сохранённую сборку. Для новой версии запросит разрешение на сборку, если распознает её. Совместимость с будущими релизами не гарантируется.

Для восстановления или удаления откройте установщик повторно. При конфликте файлов сохраните резервную копию и проверьте версию раннера. Сторонние инструменты сборки остаются в системе.

[Авторы и лицензии](NOTICE.md) · [Сборка из исходников](CONTRIBUTING.md)

## English

Unofficial GTA VI patch for Vodka. Features include adaptive triggers with shift and collision feedback, vibration, touchpad map controls, lighting and controller speaker support. Effects depend on game signals and audio routing. This is a community implementation with partial PS5 parity.

### Installation

1. Install the official **Vodka 0.9.1** release through Americas Launcher. Remove older patches with their original setup first. Close the game and launcher.
2. Download the unsigned `DualSense-Setup.exe` and compare `Get-FileHash .\DualSense-Setup.exe` with the published SHA-256. Connect the controller over USB.
3. Confirm the folder containing the original `vodka.exe` and `.al-release.txt`. The in-game controller illustration is optional.
4. Setup backs up the executable and builds locally from downloaded sources. You need internet access, Git, Rust with Cargo, Visual Studio C++ Build Tools and the Windows SDK with DXC. Setup can install missing Git and Rust via WinGet and Rustup. Wait for completion before playing.

### New in 1.7.3

Support for the packaged Vodka 0.9.1 release, a redesigned tray dashboard and icon, separate options for automatic patching, Windows sign-in and the desktop shortcut.

Run `%LOCALAPPDATA%\VodkaDualSense172\DualSense-Auto.exe` manually if needed. While running, the helper checks hashes and reapplies a cached build after a matching reinstall. Recognized newer versions require confirmation before building. Future compatibility is not guaranteed. Run setup again to repair or remove the patch. Build tools remain installed.

**Downloads** · Windows-x64 includes setup and docs. GitHub contains the project alone. Source includes the project and upstream build sources.

### Credits

**Lvrmorgan** defined the requirements, tested the DualSense in game and guided feedback tuning. **[OpenAI Codex](https://openai.com/codex/)** assisted with the Vodka integration, installer implementation, tests and documentation.

Built on [Vodka](https://git.gtahub.st/skuza/vodka) by **skuza** and contributors, including its controller input layer. The speaker implementation adapts [DualSense PS5 Parity](https://github.com/Chris346logo/dualsense-ps5-parity) by **Chris346logo** and contributors.

Thanks to the VIctory, LARP, VIscosity, Darner and VIctory-xmem teams for compatibility, input and haptics work. See [NOTICE.md](NOTICE.md) for revisions, file-level credits, licenses and technical references. DualSense Enhanced maintains this independent adaptation.

[Security](SECURITY.md) · [Credits](NOTICE.md) · [GPL v3](LICENSE)
