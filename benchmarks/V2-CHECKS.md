# Project IV V2 package verification

The public Windows build starts from the December 12 Prime 3.2.0 programs. The release tag includes a [manifest](../assets/prime-source.json) of 182 files checked by the packaging script, including the original intro, scene artwork, thumbnails, motion files, mod packs and achievement art.

| Source project | Reference files | Changes for distribution |
|---|---:|---|
| Prime 3.2.0 | 113 | One runtime, portable paths, setup integration, diagnostics, gallery entry and component checks |
| Project IV Mods 1.2 | 37 | One runtime, portable references and workshop checks |
| IV Line 2.0 launcher | 2 | Shared project reference and single profile |
| Achievements 2.1 | 81 | Original files unchanged |

## Checks on the Windows release candidate

- Setup rendered in Russian, English, German, French, Spanish and Brazilian Portuguese. Spanish extraction succeeded in a clean path containing both spaces and Cyrillic characters.
- WebView2 showed the 1920 × 1080 opening film for 8.5625 seconds. The trailer mix ran during the film. Captures covered home, Lucia, graphics, controls, characters, media, system, console and game paths. The view reported a single profile, three scenes, eight dossiers, 46 graphics selectors and 35 key rows.
- A clean component download verified all eleven files of the four default packages by SHA-256. A dry run resolved the runtime, game and local profile directories. The test switched to a second graphics profile in memory and checked its resolution, scale, frame generation setting, ray tracing selection, camera and game language.
- IV Line 2.0 and Classic prepared separate mod instances. The workshop opened all eight tabs, verified twelve package hashes, extracted its SDK and exported a sample ZIP.
- The gallery tested partial and duplicate saves, bookmark isolation, migration, persistence, sound loading and rendering. The watcher fixture recognized three goals for 35 G. Fixture data stays outside the release.
- The ZIP contains 177 shader files. No user State, Music folder, game executable, original game packages, save files, or device-specific caches were imported into the ZIP.

## Limits

The installed package was checked without entering the world. The [gameplay run](RESULTS.md) was recorded with the development executable. Co-op, individual third-party modules, every graphics setting on different hardware and NPC interaction need in-world testing. The in-game trainer activation key defaults to N. The executable launched for timed game sessions is vodka.exe.

