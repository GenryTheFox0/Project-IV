<p align="center"><img src="assets/cover.png" alt="Project IV" width="960"></p>

# Project IV

[Русский](README.ru.md) · [Wiki](https://github.com/GenryTheFox0/Project-IV/wiki) · [Downloads](https://github.com/GenryTheFox0/Project-IV/releases)

[Telegram](https://t.me/neoteamgenrythefox) · [Team GenryTheFox Discord (Project 2099 server)](https://discord.gg/2Yy45gJap3)

Project IV is an experimental, open-source Windows x64 compatibility build for a user-supplied Xbox Series copy of GTA VI, version 1.0.2.1. I'm sharing the first community preview to help people trying to get it running on everyday hardware. Testing on other PCs and looking at the source will help us reach **30 rendered FPS** with a readable HUD, clean textures and stable audio.

## Play

1. Download Setup and choose where to install Project IV. Setup downloads and verifies the matching Project IV ZIP. For offline installation, put the ZIP for that release beside Setup or select it in the package card. You can also extract it to use the portable launcher. [Project IV releases](https://github.com/GenryTheFox0/Project-IV/releases)
2. Open `Project IV.exe`. If you skipped the game folder, choose it under **Build**. The folder should contain `game_scarlett_master.exe` and `appdata0.rpf`. The launcher runs `Runtime\victory.exe` against that folder.
3. Use **Install DLSS** on the Build tab to get the libraries from NVIDIA. The launcher UI uses Microsoft Edge WebView2. [WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/)
4. Open **Settings** to choose the game language, controls and frame generation. Press **Play** when ready. The first run may spend time building shaders.

The preview targets Windows 11 with NVIDIA RTX. The current profile runs Series X at 1920 × 1080 with DLAA. Frame generation is optional and starts off. The Project IV ZIP contains the launcher, runtime and Project IV artwork. The Media tab uses the artist's Bandcamp player or a local audio file you choose. The home screen restores the original November 22 launcher layout. It uses official online clips or the classic `media` and `cast` folders you provide under Settings.

Use the **RU / EN** switch to change the launcher interface. Game language choices come from your Xbox package manifest. The input menu offers Auto, keyboard and mouse, gamepad, and native DualSense / DualSense Edge. Setup can update an existing Project IV folder while carrying over `State` and `Music`. [Updates, settings and controls](https://github.com/GenryTheFox0/Project-IV/wiki)

## Our test PC

| Component | Test system |
| --- | --- |
| CPU | Intel Core i5-11400F |
| GPU | GeForce RTX 5060, 8 GB |
| RAM | 32 GB |
| Storage tested | ADATA SU630 and Samsung Portable SSD T7 |

Open-world rendering varied around **10–15 FPS without frame generation**. In one DLSS 2× run, the counter showed **about 31 displayed FPS from 16 rendered FPS**. These are observations from this test PC. If you have a different setup, send the scene, hardware and FPS with FG off. [Issue tracker](https://github.com/GenryTheFox0/Project-IV/issues)

## Credits

- **VIctory** by Marvisak and contributors provided the loader, Xbox runtime services, D3D12 backend and shader translation. [VIctory](https://github.com/Marvisak/VIctory)
- **foxhound** by readmet3xt-lab and **VIctory-NVIDIA** by trustno1-coder and contributors developed the NVIDIA line with DLSS and Streamline. [foxhound](https://github.com/readmet3xt-lab/foxhound) · [VIctory-NVIDIA](https://github.com/trustno1-coder/VIctory-NVIDIA)
- **VIctory-SandBar** by SandBar-developer and contributors is the runtime base for this release. Its memory work builds on earlier community contributions documented upstream, including Belobug's work and the approach explored in VIctory-xmem. [VIctory-SandBar](https://github.com/SandBar-developer/VIctory-SandBar)
- **Project IV** by GenryTheFox adds the E06 native 1080p and HUD changes, frame preparation, texture and audio work, and the launcher and installer. The launcher layout grew out of the author's Solaris project. Darner and TUFF were used for comparison during development.

## Build from source

The `runtime/` folder contains the source corresponding to the released runtime. Launcher and installer code is under `src/`. Use the Rust version in `runtime/rust-toolchain.toml`, Visual Studio Build Tools with C++, and the .NET 9 SDK. [License](LICENSE) · [Third-party notices](THIRD-PARTY.md)

```powershell
Push-Location runtime
cargo build --release --locked -p victory
Pop-Location
.\Build-Release.ps1 -RuntimeExe .\runtime\target\release\victory.exe
```
