# Troubleshooting

| What you see | First check |
| --- | --- |
| Setup asks for a different install folder | Pick an empty folder or the actual installed Project IV folder. Use the Xbox folder field for the game data. |
| The download stopped | Run Setup again using the same installation folder. It resumes the `.part` file in the download cache on that drive. |
| Setup reports a ZIP checksum mismatch | Use the ZIP from the same release as your Setup, or select **Online** to download it again. |
| The Xbox folder is rejected | Point to the unpacked folder holding `game_scarlett_master.exe` and `appdata0.rpf`. The runtime performs the full build check when you start the game. |
| Play returns you to Build | Use **Install DLSS** in the launcher if the NVIDIA libraries have yet to be installed in this copy of Project IV. |
| The launcher window cannot open | Check that Microsoft Edge WebView2 Runtime is installed. For more detail, open `State/launch.log` in the installation folder. |
| Update asks you to close Project IV | Close the launcher and the game started from that installation and run Setup again. |
| FPS is low or uneven on the first run | Allow shaders to warm up, then compare the same in-world scene with frame generation off. |
| The current version exits during play | Open **Logs** in the launcher and look for `State/runtime-last.errors.log` and the matching file under `State/game-home/logs/`. |

For controls, languages and DLSS multipliers, see [Settings and controls](Settings-and-controls). For bug reports, include the preview version, the scene, the setting you changed, and the relevant log lines. [Issue templates](https://github.com/GenryTheFox0/Project-IV/issues/new/choose)

Установку и обновление можно пройти по [русской инструкции](Русская-инструкция).
