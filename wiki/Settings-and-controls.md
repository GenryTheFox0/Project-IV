# Settings and controls

## Launcher and game language

The **RU / EN** switch changes the launcher. **Settings → Game language** changes the language requested from the game on the next launch. The list comes from the manifest in the Xbox folder you selected. The test package declared 39 locale and region entries. French was verified on the title screen. Text and audio resources come from the supplied Xbox build.

## Input modes

| Mode | Behavior |
| --- | --- |
| Auto | Mixed input |
| Keyboard and mouse | Uses the PC keyboard and mouse bindings |
| Gamepad | Controller-only mode, with XInput and native Sony input when available |
| DualSense / Edge | Uses the runtime's native Sony HID path |

**Capture the mouse** applies to Auto and keyboard and mouse. **Edit key bindings** opens your editable `State\bindings.ini`. Defaults include WASD to move, M for map and Esc for the game menu. F1 opens runtime settings. [Runtime settings reference](https://github.com/GenryTheFox0/Project-IV/blob/main/runtime/docs/settings.md)

## Frame generation

The launcher offers Off and 2×–6×. The NVIDIA driver caps the available multiplier for your GPU. Use **FPS** for the game's rendered rate and **FG** for the displayed rate with generated frames. Record performance with FG off when comparing builds.

## Media

The launcher has the original Together, Lucia and Jason scene controls. It can show official online clips, a local photo or video, or the `media` and `cast` folders you choose with **Settings → Classic media folder**. The soundtrack panel opens the artist's Bandcamp player on demand and can also play an audio file you select from your PC. [Official Justice single](https://etjusticepourtous.bandcamp.com/album/flower-in-a-hurricane-feat-tame-impala-sza-king-gizzard-the-lizard-wizard-from-gtavi)
