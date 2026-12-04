# Install and first launch

The preview was tested on Windows 11 x64 with an NVIDIA RTX GPU. The launcher uses Microsoft Edge WebView2, and the first game launch needs NVIDIA's Streamline libraries. [WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/)

## Windows Setup

<img src="https://raw.githubusercontent.com/GenryTheFox0/Project-IV/main/assets/installer-preview-3.png" alt="Project IV Setup with the game, destination, package and shortcut cards" width="880">

1. Download `Project-IV-Setup` from Releases. **RU / EN** at the top changes the installer language. [Releases](https://github.com/GenryTheFox0/Project-IV/releases)
2. Choose a drive and a folder for Project IV. The destination card shows space needed for extraction and any remaining download. A new folder or an empty folder is fine.
3. Optionally select your own unpacked Xbox Series 1.0.2.1 folder. Setup looks for `game_scarlett_master.exe` and `appdata0.rpf`. If you select a parent folder in **Browse** and it contains exactly one matching subfolder, Setup selects that subfolder for you.
4. Choose whether to create a desktop shortcut and open the launcher. Press **Install**. Setup downloads the versioned Project IV ZIP from GitHub, verifies its SHA-256, then unpacks it. Use the same install folder to resume an interrupted download.

## Offline setup

Place the matching Project IV ZIP next to Setup or use **Choose ZIP** in the package card. Setup applies the same SHA-256 check in both modes. The portable ZIP can also be extracted into its own folder without running Setup.

## First play

1. Start `Project IV.exe`. If you skipped the game path, select it under **Build**. The supplied Xbox folder can stay on another disk.
2. Use **Install DLSS** if that button appears. It gets NVIDIA's libraries using the runtime's existing download command. [NVIDIA Streamline](https://github.com/NVIDIA-RTX/Streamline)
3. Choose language and input under **Settings**. Press **Play**. The first run may stutter while shaders and pipelines are prepared. [Settings and controls](Settings-and-controls)

The portable ZIP contains the same launcher and runtime. Extract it to its own folder and start from **First play**.

## Updating

Close the running game and launcher, open the new Setup, and point it at the installed Project IV folder. The button changes to **Update**. The installer unpacks the verified package before it replaces the previous files. `State` and `Music` move to the updated folder. The **Previous installation** button opens the program backup kept beside it.

For a manual upgrade from the portable ZIP, extract into a new folder and copy `State` and `Music` from the old installation while the game is closed. `State` contains saves, launcher settings, bindings, logs and the shader cache.
