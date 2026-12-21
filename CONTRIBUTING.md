# Build and contribute

## Contributors / Участники проекта

**Lvrmorgan** defined the requirements, tested the DualSense in game and guided feedback tuning. **[OpenAI Codex](https://openai.com/codex/)** assisted with the Vodka integration, installer implementation, tests and documentation.

**Lvrmorgan** определил требования, проверял поведение DualSense в игре и настраивал обратную связь по результатам заездов. **[OpenAI Codex](https://openai.com/codex/)** помог адаптировать код для Vodka, разработать установщик, подготовить тесты и документацию.

[Upstream authors, technical references and licenses](NOTICE.md)

## Build on Windows x64

Use a short local checkout path. Install Git, Visual Studio C++ build tools, Windows SDK with DXC, Windows PowerShell 5.1, .NET Framework 4.8 and rustup with the MSVC target. The Vodka toolchain file pins Rust 1.98.1. Use a clean environment without custom Cargo wrappers or private registry credentials.

Run in PowerShell from this checkout.

```powershell
.\Build.ps1
```

The script checks out the public Vodka tag, verifies commit `da4549a766325faecbd58d7c0b830b1614d2b44b`, exports a separate tree, copies the 13 files from `src` over their matching paths and builds with the upstream lockfile. It never patches a live installation. To use a local clone containing the tag and a populated dependency cache, run `.\Build.ps1 -LocalRepository <path> -Offline`.

The complete source bundle includes a clean base tree under `vodka`. From the extracted bundle root, run the following to build it directly. Make edits under `mod/src` first.

```powershell
.\mod\tools\diff.ps1 -Tree .\vodka
.\mod\tools\package.ps1 -Tree .\vodka -Out .\output
```

Run these commands in a dedicated PowerShell session. The optional compile.ps1 is for testing the Rust overlay locally on a disposable tree. The distributed installer builds on the destination machine using the offline Cargo cache. The installer and tests use the Windows .NET Framework C# compiler. The packaging script runs 14 simulated dependency checks plus synthetic installation and restore tests. It does not install system packages. With integration arguments Test.exe also probes the current Git and Cargo installations. For a local integration test, run `Test.exe` with an original platform.ttpf path and optionally a stock Vodka 0.8.1 executable path. Tests copy inputs into a disposable fixture. Never distribute these inputs or the test executable.

## Code map

| Area | Location |
| --- | --- |
| Pedal and impact logic | src/crates/larp-hle/src/modules/gameinput/drive141.rs |
| USB output and exit reset | src/crates/larp-hle/src/modules/gameinput/playstation.rs |
| Audio and haptics | speaker.rs and haptics.rs in that directory |
| Installer UI and file checks | installer/Setup.cs and installer/Component.cs |
| Optional artwork | art/controller.png and art/pack.cjs |

To change the menu illustration use Node 24, run `npm install` in `art`, then `node pack.cjs 7`. Review preview.png. The standard build uses the included compressed artwork and does not need Node.

Run `cargo test --locked -p larp-hle --lib gameinput::` from the overlaid Vodka tree. Include test results in a pull request. For new versions, port the changes to the new upstream files and update the version checks and tests together. Do not change the tag checks alone.

Keep contributions compatible with GPLv3. Submit small focused changes. Never attach game binaries, saves, personal logs, or account information.
