## Project IV `0.1.0-preview.4`

### English

The installer now uses the Project 2099 Beta 5 layout adapted to Project IV. The small Setup downloads its version's ZIP from GitHub with progress and resume support. A Windows downloader fallback handles HTTPS connection errors with the system proxy. Setup also accepts the matching ZIP beside the EXE or through the package picker. It checks SHA-256 before extraction and carries over `State` and `Music` on update. The previous installation remains available beside the updated one.

Download Setup or the portable ZIP, open `Project IV.exe`, and point it to your own Xbox Series 1.0.2.1 folder. The original November 22 launcher layout now has one supported run profile, a language selector, keyboard and mouse, gamepad or native DualSense, and optional DLSS frame generation. The launcher navigation and controls switch between English and Russian. [Installation and controls](https://github.com/GenryTheFox0/Project-IV/wiki)

On my **Core i5-11400F, RTX 5060 8 GB and 32 GB of RAM**, open-world rendering varied around **10–15 FPS with FG off**. I tested on the **ADATA SU630 and Samsung T7**. In one DLSS 2× run I saw **about 31 displayed FPS at 16 rendered FPS**.

If you can test on another PC or contribute a fix, please send a report. The goal is to reach **30 rendered FPS** with correct textures, HUD and audio. [Project IV source](https://github.com/GenryTheFox0/Project-IV)

### Русский

Установщик переделан по интерфейсу Project 2099 Beta 5 с оформлением Project IV. Небольшой Setup скачивает ZIP этой версии с GitHub с прогрессом и докачкой. При ошибке HTTPS Setup пробует штатный загрузчик Windows с системным прокси. Для офлайна можно положить ZIP рядом с EXE или указать его вручную. Перед распаковкой проверяется SHA-256. При обновлении `State` и `Music` переходят в новую установку, предыдущую копию можно открыть из окна завершения.

**Установка.** Скачай Setup или ZIP, открой `Project IV.exe` и укажи свою папку Xbox Series 1.0.2.1. В лаунчере есть русский и английский интерфейс, язык игры, клавиатура и мышь, геймпад, DualSense и необязательная генерация кадров.

**Мой результат.** Intel Core i5-11400F, RTX 5060 8 ГБ и 32 ГБ ОЗУ. Сборку гонял на ADATA SU630 и Samsung T7. В мире было **10–15 FPS без генерации**, и частота кадров плавала. В проверочном запуске режим DLSS 2× показал около **31 FPS на выходе** при **16 FPS рендера**.

Буду рад замерам на другом железе и правкам к исходникам. Хочу вместе довести этот профиль до **30 FPS рендера** и сохранить нормальные текстуры, HUD и звук. [Исходники и инструкция](https://github.com/GenryTheFox0/Project-IV)

[Telegram](https://t.me/neoteamgenrythefox) · [Discord команды GenryTheFox (Project 2099)](https://discord.gg/2Yy45gJap3)
