# Credits and distribution

DualSense Enhanced 1.7.3 is an unofficial community modification. Changes dated 2026-12-23 include USB feedback, touch controls, audio routing, the controller illustration, packaging and tests. The modified Rust files are listed under src. This project is distributed under GNU GPL version 3. See LICENSE.

- [Vodka 0.9.1](https://git.gtahub.st/skuza/vodka/src/commit/b97d1a94dc5a3dd8f063efb51b03c734fbf9af59) by its contributors. GPL-3.0-or-later. See licenses/Vodka-LICENSE.txt.
- Adapted parts of [DualSense PS5 Parity](https://github.com/Chris346logo/dualsense-ps5-parity/tree/b6f261739eca16390b3cd9b363324d51f6c1f2c7) by Chris346logo and contributors. See licenses/Parity-LICENSE.txt.
- USB field reference [SpecialKO/XInput_HID](https://github.com/SpecialKO/XInput_HID/blob/master/dualsense.cpp).
- Texture format references [TTPF Studio](https://github.com/woreksami/ttpf-studio) and [DualSense Input Mod](https://github.com/mexht/dualsense-input-mod). The optional controller illustration was generated for this project. The installer reads the original UI container locally.
- Upstream dependencies retain their licenses. Include the complete matching source archive alongside every Windows build, including the installer sources, build scripts, Rust sources and upstream third-party notices.

The [GTA VI logo](https://www.rockstargames.com/VI) in art/gta.png belongs to Rockstar Games. The code license does not grant rights to that artwork.

Product names belong to their respective owners. This project is not endorsed by Sony, Rockstar Games or the Vodka developers.

## Авторство и происхождение кода

В основе проекта лежит Vodka 0.9.1. Из DualSense PS5 Parity адаптирована обработка звука динамика. Вклад этой версии включает настройку обратной связи для транспорта, интеграцию с Vodka, установщик, автопатч, восстановление и тесты. Авторы исходных проектов не отвечают за этот выпуск.

## Source map

| Contribution | Origin and scope |
| --- | --- |
| Runner and input modules | [skuza and Vodka contributors](https://git.gtahub.st/skuza/vodka/src/commit/b97d1a94dc5a3dd8f063efb51b03c734fbf9af59#license-and-credits), based on CNF LARP and [Marvisak/VIctory](https://github.com/Marvisak/VIctory). The Rust overlay retains upstream code and comments. |
| USB speaker | [Chris346logo and DualSense PS5 Parity contributors](https://github.com/Chris346logo/dualsense-ps5-parity/tree/b6f261739eca16390b3cd9b363324d51f6c1f2c7#credits-and-license), GPL-3.0-or-later. Adapted in gameinput/speaker.rs. |
| HID reports | Vodka credits marquezini and [FrancescoGelosoEterea/VIscosity](https://github.com/FrancescoGelosoEterea/VIscosity) at d8db7a0 in gameinput/playstation.rs. |
| USB haptics and hooks | gameinput/haptics.rs credits [lobomfz/VIctory-xmem #273](https://github.com/lobomfz/VIctory-xmem/pull/273). Loader comments credit larpcity/larp #1525, #1380 and #1672. |
| Map and menu input | Vodka credits TrustNo1 and Darner contributors for menu and map hooks. See gameinput/menumouse.rs. |
| Stick and menu behavior | Existing source comments credit [recompdev/tequila](https://github.com/recompdev/tequila) at 49973e7 and [readmet3xt-lab/Beer-by-Foxhound](https://github.com/readmet3xt-lab/Beer-by-Foxhound) at 58ac30e. |

The credits above identify upstream work. They do not imply endorsement or direct participation in this release. The distribution includes the license texts in [licenses](licenses). The Windows setup packages a source patch and builds the runner locally.
