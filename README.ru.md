<p align="center"><img src="assets/cover.png" alt="Project IV" width="960"></p>

# Project IV

[English](README.md) · [Wiki](https://github.com/GenryTheFox0/Project-IV/wiki)

[Telegram](https://t.me/neoteamgenrythefox) · [Discord команды GenryTheFox (сервер Project 2099)](https://discord.gg/2Yy45gJap3)

Project IV — открытая экспериментальная сборка слоя совместимости Windows x64 для своего Xbox Series-билда GTA VI версии 1.0.2.1. Выкладываю первую сборку в помощь тем, кто пытается запустить игру на обычном ПК. Если у тебя найдётся время проверить её на другом железе или посмотреть исходники, это поможет дожать **30 кадров в секунду с рендером самой игры**.

## Как запустить

1. Скачай `Project-IV-Setup`, выбери диск и папку для Project IV. Setup скачает и проверит ZIP этой версии. Для установки офлайн положи ZIP рядом, выбери его в карточке пакета или распакуй как portable. Там же можно указать Xbox-билд и создать ярлык. [Релизы Project IV](https://github.com/GenryTheFox0/Project-IV/releases)
2. Открой `Project IV.exe`. Если пропустил выбор игры, укажи её папку на вкладке **Сборка**. В ней должны быть `game_scarlett_master.exe` и `appdata0.rpf` из твоего Xbox Series-билда 1.0.2.1. Лаунчер запустит `Runtime\victory.exe` с этой папкой.
3. Нажми **Установить DLSS из NVIDIA SDK**, если кнопка видна. Лаунчер скачает библиотеки с GitHub NVIDIA в свою папку. Для интерфейса лаунчера нужен Microsoft Edge WebView2. [WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/)
4. В **Настройках** выбери язык игры, режим управления и множитель кадров. Список языков берётся из манифеста выбранного Xbox-билда. Переводы и озвучку предоставляет этот же билд. Настройки применяются при следующем запуске. При первом запуске подготовка шейдеров может занять время.

Первый профиль запуска рассчитан на Windows 11 и NVIDIA RTX. Он запускает Series X при 1920×1080 с DLAA. Генерация кадров выключена по умолчанию. На поддерживаемых видеокарте и драйвере в лаунчере можно запросить **2×–6×**. Счётчик `FPS` показывает частоту рендера, `FG` — частоту вывода с генерацией.

Сохранения, настройки и кэш лежат в `State` внутри папки установки. Setup переносит `State` и `Music`, если выбрана папка установленного Project IV. Кнопка **Журнал** открывает папку состояния для отчёта. Лаунчер использует исходную компоновку от 22 ноября. Фон берётся из официальных онлайн-роликов или из папки старого лаунчера с `media` и `cast`. Трек можно слушать через плеер Bandcamp или из своего аудиофайла.

## Как это работает на моём ПК

| Компонент | Тестовая машина |
| --- | --- |
| Процессор | Intel Core i5-11400F |
| Видеокарта | GeForce RTX 5060, 8 ГБ |
| Память | 32 ГБ ОЗУ |
| Накопители | ADATA SU630 и Samsung Portable SSD T7 |

На моей машине в открытом мире обычно было **10–15 FPS без генерации**, с заметными перепадами по сценам. В одном запуске с DLSS 2× счётчик показывал около **31 FPS на выходе** при **16 FPS рендера**. Эти цифры относятся к моему железу и конкретным прогонам. Цель проекта — рабочие 30 FPS рендера с нормальной картинкой и управлением.

Если тестируешь сборку, укажи процессор, видеокарту, объём ОЗУ, накопитель, сцену и включён ли FG. При проблеме приложи относящийся к ней журнал и, по возможности, шаги для повтора. [Задачи Project IV](https://github.com/GenryTheFox0/Project-IV/issues)

## На чьей работе основана сборка

- **VIctory** от Marvisak и участников проекта — загрузчик, реализация системных вызовов Xbox, графический слой и перевод шейдеров. [VIctory](https://github.com/Marvisak/VIctory)
- **foxhound** от readmet3xt-lab и **VIctory-NVIDIA** от trustno1-coder и участников — ветка NVIDIA с интеграцией DLSS и Streamline, на которой вырос SandBar. [foxhound](https://github.com/readmet3xt-lab/foxhound) · [VIctory-NVIDIA](https://github.com/trustno1-coder/VIctory-NVIDIA)
- **VIctory-SandBar** от SandBar-developer и участников — база этого релиза, включая работу с памятью и ReBAR. Его авторы также указали вклад Belobug и вдохновение от VIctory-xmem. [VIctory-SandBar](https://github.com/SandBar-developer/VIctory-SandBar)
- **Project IV** от GenryTheFox — правки E06 для Series X 1080p и правильного HUD, подготовка кадров, работа с текстурами и звуком, лаунчер и установщик. Компоновка лаунчера выросла из моего проекта Solaris. Darner и TUFF использовались для сравнения.

## Исходники

В `runtime/` лежит соответствующий релизу исходный код рантайма. Лаунчер и установщик находятся в `src/`. Исходные уведомления и лицензии сохранены. [Лицензия GPL-3.0](LICENSE) · [Сторонние компоненты](THIRD-PARTY.md)

Для сборки рантайма нужны Rust из `runtime/rust-toolchain.toml` и Visual Studio Build Tools с C++. Для лаунчера нужен .NET 9 SDK, для установщика используется компилятор .NET Framework на Windows.

```powershell
Push-Location runtime
cargo build --release --locked -p victory
Pop-Location
.\Build-Release.ps1 -RuntimeExe .\runtime\target\release\victory.exe
```
