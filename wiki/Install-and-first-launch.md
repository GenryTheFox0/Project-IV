# Install and first launch

The preview was tested on Windows 11 x64 with an NVIDIA RTX GPU. The launcher uses Microsoft Edge WebView2, and the first game launch needs NVIDIA's Streamline libraries. [WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/)

1. Download the Setup EXE or portable ZIP. Choose a new installation directory or extract the ZIP into its own folder. [Releases](https://github.com/GenryTheFox0/Project-IV/releases)
2. Start `Project IV.exe`. On **Build**, select your own Xbox Series 1.0.2.1 folder with `game_scarlett_master.exe` and `appdata0.rpf`. The runtime executable is installed as `Runtime\victory.exe`.
3. Press **Install DLSS** when shown. The launcher downloads NVIDIA's files from the vendor's repository. [NVIDIA Streamline](https://github.com/NVIDIA-RTX/Streamline)
4. Go to **Settings** to choose game language and controls, then press **Play**. The first run may stutter while shaders and pipelines are prepared.

The `State` folder holds your local saves, cache, settings and logs. Move it to the new Project IV folder if you want to carry them over when upgrading.
