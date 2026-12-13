# Project IV V2 · 0.6.3.12

[Русское руководство](README.ru.md) · [Download V2](https://github.com/GenryTheFox0/Project-IV/releases/tag/v0.6.3.12) · [Release notes](RELEASE_NOTES.md) · [Report a run](https://github.com/GenryTheFox0/Project-IV/issues/new/choose)

![Prime launcher](assets/launcher-v2.png)

Project IV is an experimental Windows x64 compatibility project for a user-supplied, unpacked Xbox Series 1.0.2.1 copy of Grand Theft Auto VI. V2 brings the Prime 3.2 launcher, Project IV Runtime 0.6.3.12, Project IV Mods 1.2, IV Line 2.0 and Achievements 2.1 into one installation. Game binaries, RPF files, keys, saves and machine caches are excluded.

## First launch

1. Download **Project-IV-Setup-0.6.3.12.exe**. It finds the matching ZIP beside it or downloads the ZIP from GitHub and verifies its size and SHA-256. For a portable installation extract **Project-IV-0.6.3.12-win-x64.zip** to a writable folder.
2. Setup offers Russian, English, German, French, Spanish and Brazilian Portuguese. Prime and its companion apps use their original Russian UI. Game text has its own language option. The included Windows builds carry .NET. Use a DirectX 12 GPU, an x86-64-v3 capable CPU and Microsoft Edge WebView2 Runtime.
3. Open **Project IV.exe**. In **Файлы игры → Выбрать папку игры** (Game files → Choose game folder), select the folder with `game_scarlett_master.exe` and `appdata0.rpf` if you skipped this in Setup.
4. Open **Система → Компоненты → Установить обязательные** (System → Components → Install required). The default profile uses Direct3D 12 Agility SDK, SDL3, DLSS and Streamline. Wait for **4 из 4**. Each row also accepts a local folder through **Из папки**. Optional packages have their own section.
5. Press **Играть** to launch the story profile. Allow shader preparation to finish. You can also prepare shaders from **Система**. The first run may take substantially longer than a warm run.

## Prime and settings

V2 keeps Prime's original startup film, scene selector, eight character dossiers, five locations and video backgrounds. Open **Медиа** for music, replay and interface effects. The default soundtrack comes from the trailer mix. A local recording can be selected in the player or placed in the Music folder.

**Настройки** holds display, upscaling, camera, effects, CPU/GPU, language and controller options. The default targets 1920 × 1080 with DLAA at 1:1, hardware RT and frame generation off. Apply changes before starting the game. **Управление** includes device selection, key editing and conflict hints. Keyboard and mouse combine native handling and controller-compatible game actions.

| Default | Action |
|---|---|
| WASD | Movement |
| V | Switch camera |
| Ctrl | Crouch |
| Esc | Pause |
| M | Map |
| Enter | Confirm |
| N / U | IV Line menu / quick menu in a modded session |

## Mods and workshop

**Моды** opens the bundled Project IV Mods application. Select IV Line 2.0, enable mods and start from that window. **Project IV Line.exe** is a shortcut for the same trainer profile. The default gamepad menu shortcut is LB + D-pad right. A regular start from the main launcher leaves mods off. The mod manager creates a separate copy of the story data on first use. Later progress remains separate.

![Workshop](assets/workshop-v2.png)

The catalog has 72,734 reference rows including 60,778 dictionaries and 1,424 animation entries. Availability varies by build. The workshop supports a Luau project, syntax checks, SDK extraction, IV Line Classic source and ZIP export. The beta archive and local co-op options are experimental. Only enable native plug-ins you trust.

## Local achievements

![Gallery with a sample profile](assets/awards-v2.png)

**Достижения** opens 55 goals, 28 hidden entries and up to 1,000 local G. Save-title recognition covers 15 goals, including early milestones inferred from later chapters. A missing or unrecognized title can leave a goal locked. Bookmarks and notification previews are separate from confirmed progress. This tracker has no Xbox Network connection. The story launch starts a watcher for the duration of the game.

## Runtime and measured performance

The first preview used VIctory-SandBar. V2 is based on VODKA 0.6.3 with [selected changes from 0.7.0](benchmarks/BACKPORTS.md). The project includes D3D12 scheduling work, compact geometry pages, changes to command recording and resource tracking, and bounded reader buffers. See [runtime source](runtime), [the test route](benchmarks/TESTING.md) and [numeric results](benchmarks/RESULTS.md).

A development build on an i5-11400F, RTX 5060 8 GB and 32 GB RAM with IV Line active recorded **20.84 FPS** across 13,667 qualifying frames over 655.669 seconds. Windows at or above 7,000 draws averaged 19.58 FPS. Render and output were 1920 × 1080, DLAA and hardware RT on, frame generation off. These figures describe a development run. A sustained 30 FPS remains a goal.

**Known issue.** Enter may miss NPC greetings or farewells while the secondary mouse button is held. When reporting, mention which prompt was shown and which input devices were connected.

## Updates

Close all Project IV apps before updating. Setup preserves `State` and `Music` on recognized installations and keeps the previous program folder alongside. Use **Система → Перенести сейвы** for manual save imports. Keep a backup before moving progress. Story saves live in `State/PC/Play/data/7952987A/saves`, the cache in `State/PC/cache`, the primary log in `State/PC/Logs`, and mod profiles under `State/Mods/Play`. The gallery stores local progress in `State/PC/Achievements/profile-2.1.json`.

## Build from source

Use the Rust version in [rust-toolchain.toml](runtime/rust-toolchain.toml), MSVC x64 Build Tools with the Windows SDK, DXC on PATH or in the DXC environment variable, the .NET 9 SDK and PowerShell 7. Build outside a running installation. The tested developer build uses x86-64-v3. Match the CPU target to your hardware.

~~~powershell
$env:VODKA_BUILD_ID = 'dbaf59c4-IV06312'
$env:RUSTFLAGS = '-C target-cpu=x86-64-v3'
$env:CARGO_PROFILE_RELEASE_LTO = 'fat'
$env:CARGO_PROFILE_RELEASE_CODEGEN_UNITS = '1'
Push-Location runtime
cargo build --locked --release --target x86_64-pc-windows-msvc -p larp --bin vodka
Pop-Location
if ($LASTEXITCODE) { throw 'Runtime build failed' }
.\Build-Release.ps1 -RuntimeExe .\runtime\target\x86_64-pc-windows-msvc\release\vodka.exe
~~~

The build script verifies the runtime version, packages the DXC outputs and launcher, then embeds the payload filename, download URL, byte count and SHA-256 into Setup. The installer uses the .NET Framework compiler available on Windows. Do not commit generated files, caches, personally configured bindings or game data.

## Community

[NeoTeam Telegram](https://t.me/neoteamgenrythefox) · [Team Discord](https://discord.gg/2Yy45gJap3) · [First preview archive](https://github.com/GenryTheFox0/Project-IV/releases/tag/v0.1.0-preview.4)

This independent community project is unaffiliated with Rockstar Games, Take-Two or Microsoft. See [LICENSE](LICENSE).

