# Project IV V2 · 0.6.3.12
**Windows x64 · Prime 3.2 · IV Line 2.0 · Achievements 2.1**

[Setup](https://github.com/GenryTheFox0/Project-IV/releases/download/v0.6.3.12/Project-IV-Setup-0.6.3.12.exe) · [Portable ZIP](https://github.com/GenryTheFox0/Project-IV/releases/download/v0.6.3.12/Project-IV-0.6.3.12-win-x64.zip) · [SHA-256](https://github.com/GenryTheFox0/Project-IV/releases/download/v0.6.3.12/SHA256SUMS.txt) · [Report an issue](https://github.com/GenryTheFox0/Project-IV/issues/new/choose)

## English

Project IV is an experimental Windows x64 compatibility project for a user-supplied, unpacked Xbox Series 1.0.2.1 copy of Grand Theft Auto VI. V2 brings the Prime 3.2 launcher, Project IV Runtime 0.6.3.12, Project IV Mods 1.2, IV Line 2.0 and Achievements 2.1 into one installation. Game binaries, RPF files, keys, saves and machine caches are excluded.

## First launch

1. Download **Project-IV-Setup-0.6.3.12.exe**. It finds the matching ZIP beside it or downloads the ZIP from GitHub and verifies its size and SHA-256. For a portable installation extract **Project-IV-0.6.3.12-win-x64.zip** to a writable folder.
2. Setup offers Russian, English, German, French, Spanish and Brazilian Portuguese. Prime and its companion apps use their original Russian UI. Game text has its own language option. The included Windows builds carry .NET. Use a DirectX 12 GPU, an x86-64-v3 capable CPU and Microsoft Edge WebView2 Runtime.
3. Open **Project IV.exe**. In **Файлы игры → Выбрать папку игры** (Game files → Choose game folder), select the folder with `game_scarlett_master.exe` and `appdata0.rpf` if you skipped this in Setup.
4. Open **Система → Компоненты → Установить обязательные** (System → Components → Install required). The default profile uses Direct3D 12 Agility SDK, SDL3, DLSS and Streamline. Wait for **4 из 4**. Each row also accepts a local folder through **Из папки**. Optional packages have their own section.
5. Press **Играть** to launch the story profile. Allow shader preparation to finish. You can also prepare shaders from **Система**. The first run may take substantially longer than a warm run.

## What changed since the first preview

The V2 launcher uses the full Prime 3.2 interface with its opening film, scene selection, music, graphics, key editor and diagnostic console. **Моды** opens Project IV Mods. Launch the enabled IV Line profile from there or open Project IV Line.exe and press **N** in the game. Standard story sessions have mods off. The local gallery tracks 15 of its 55 goals from saves. Workshop, beta archive and local co-op features are available for testing.

## Runtime and measured performance

The first preview used VIctory-SandBar. V2 is based on VODKA 0.6.3 with [selected changes from 0.7.0](https://github.com/GenryTheFox0/Project-IV/blob/v0.6.3.12/benchmarks/BACKPORTS.md). The project includes D3D12 scheduling work, compact geometry pages, changes to command recording and resource tracking, and bounded reader buffers. See [runtime source](https://github.com/GenryTheFox0/Project-IV/tree/v0.6.3.12/runtime), [the test route](https://github.com/GenryTheFox0/Project-IV/blob/v0.6.3.12/benchmarks/TESTING.md) and [numeric results](https://github.com/GenryTheFox0/Project-IV/blob/v0.6.3.12/benchmarks/RESULTS.md).

A development build on an i5-11400F, RTX 5060 8 GB and 32 GB RAM with IV Line active recorded **20.84 FPS** across 13,667 qualifying frames over 655.669 seconds. Windows at or above 7,000 draws averaged 19.58 FPS. Render and output were 1920 × 1080, DLAA and hardware RT on, frame generation off. These figures describe a development run. A sustained 30 FPS remains a goal.

**Known issue.** Enter may miss NPC greetings or farewells while the secondary mouse button is held. When reporting, mention which prompt was shown and which input devices were connected.

[Full English guide](https://github.com/GenryTheFox0/Project-IV/blob/v0.6.3.12/README.md) · [Credits and upstream projects](https://github.com/GenryTheFox0/Project-IV/blob/v0.6.3.12/THIRD-PARTY.md)

---

## Русский

![Главная Prime](https://raw.githubusercontent.com/GenryTheFox0/Project-IV/v0.6.3.12/assets/launcher-v2.png)

В V2 собраны лаунчер Prime 3.2, Project IV Runtime 0.6.3.12, Project IV Mods 1.2, IV Line 2.0 и достижения 2.1. Один профиль запуска, отдельные сохранения для модов и мастерская Luau. Экспериментальная сборка для Windows x64. Для игры нужна собственная распакованная версия Grand Theft Auto VI для Xbox Series 1.0.2.1. Исполняемый файл игры, архивы RPF, ключи, чужие сохранения и готовый кэш в комплект не входят.

## Первый запуск

1. Скачай **Project-IV-Setup-0.6.3.12.exe**. Он получает архив с GitHub и проверяет размер и SHA-256. Можно положить рядом одноимённый по версии ZIP или распаковать **Project-IV-0.6.3.12-win-x64.zip** в отдельную папку с правом записи.
2. Установщик поддерживает русский, английский, немецкий, французский, испанский и бразильский португальский. Основной интерфейс Prime, мастерской и галереи на русском. Язык игры задаётся отдельно.
3. Открой **Project IV.exe → Файлы игры → Выбрать папку игры**. Нужна папка с `game_scarlett_master.exe` и `appdata0.rpf`. Если уже выбрал её в Setup, проверь путь в лаунчере.
4. Перейди в **Система → Компоненты → Установить обязательные**. Для стартового профиля лаунчер загружает Direct3D 12 Agility SDK, SDL3, NVIDIA DLSS и Streamline. Дождись **4 из 4**. Вторая группа подключается по необходимости. При проблеме с сетью у каждого пакета есть «Из папки» для проверки локальных файлов.
5. Первый раз запускай с главной кнопкой **Играть**. Дождись подготовки конвейеров. Длительность зависит от драйвера, накопителя и кэша. В «Системе» есть отдельная подготовка шейдеров и проверка ПК.

Нужны совместимый с x86-64-v3 процессор, видеокарта с DirectX 12 и Microsoft Edge WebView2 Runtime. В комплекте приложений есть .NET. Для первого скачивания компонентов нужен интернет. Отдельно устанавливать VODKA и создавать её профиль не требуется.

## Что сохранилось из Prime

Вступительный ролик идёт 8,56 секунды. На главной доступны «Вместе», «Люсия» и «Джейсон». В «Героях» восемь досье. В «Медиа» можно сменить фон, включить или повторить заставку, поменять эффекты интерфейса и указать свою музыку. Для чистой установки используется микс из трейлера. Личная запись в папке `Music` остаётся локальной. Щёлкни по аватарке GenryTheFox для связи с командой и поддержки проекта.

**Настройки** сохраняют профиль графики. Остались «Как сейчас», «Чётче», «Плавнее», настройки экрана, камеры, эффектов, нагрузки, языка игры и геймпада. По умолчанию выбран вывод 1920 × 1080 с DLAA, без генерации кадров. При выборе другого способа масштабирования проверь соответствующий компонент. Часть экспериментальных параметров зависит от драйвера и самой игры.

**Управление** позволяет менять первую клавишу действия и предупреждает о пересечениях. Сохраняется запасное назначение. Клавиатурный ввод сочетает прямую обработку мыши и игровых действий с совместимыми сигналами контроллера. Для Xbox-совместимого геймпада доступны «Авто» и «Геймпад».

| Действие | Клавиша по умолчанию |
|---|---|
| Движение | WASD |
| Смена вида | V |
| Присесть | Ctrl |
| Карта | M |
| Пауза | Esc |
| Подтвердить | Enter |
| Открыть IV Line в подготовленной игре с модами | N |
| Быстрое меню IV Line | U |

## Сюжет, моды и мастерская

Обычная кнопка «Играть» запускает сюжет с отключёнными модами. Для экспериментов открой **Моды → IV Line**, выбери IV Line 2.0 и запусти игру из менеджера модов. Быстрый запуск доступен через **Project IV Line.exe**. Для меню по умолчанию используется N, на контроллере LB + вправо. В менеджере можно изменить клавиши. Список модов и их сочетания проверяются при подготовке.

![Мастерская](https://raw.githubusercontent.com/GenryTheFox0/Project-IV/v0.6.3.12/assets/workshop-v2.png)

В «Сюжете и хаосе» можно разделить прогресс и держать точки восстановления. При первом создании профиля модов менеджер копирует сюжетные сохранения. Более поздние изменения в копии живут отдельно. Перед ручным переносом сейвов оставь запасную копию.

В каталоге 72 734 строки, включая 60 778 записей словарей, 6 231 предмет гардероба, 2 535 записей персонажей, 1 424 записи анимаций, 1 414 мест и 352 записи транспорта. Это справочник. Доступность каждой позиции в мире зависит от версии игры. В мастерской доступны распаковка SDK, исходник IV Line Classic, свой проект Luau, проверка и упаковка ZIP. «Архив беты» и «Вдвоём» остаются экспериментальными. Перед запуском внешних модулей проверь их источник.

## Достижения

![Галерея на тестовом профиле](https://raw.githubusercontent.com/GenryTheFox0/Project-IV/v0.6.3.12/assets/awards-v2.png)

В галерее 55 целей, 28 скрытых и 1 000 локальных G. При обычном запуске игры наблюдатель читает сюжетные отметки из сохранений. Сейчас распознаются 15 целей, включая ранние этапы по более поздней главе. Если название задания отсутствует или не распознано, часть прогресса может остаться незачтённой. Закладки и предпросмотр уведомлений очков не дают. Локальный счёт не меняет профиль Xbox. Для проверки доступны обычный и расширенный звуки, а также предпросмотр награды.

## Замеры и известные проблемы

На i5-11400F, RTX 5060 8 ГБ и 32 ГБ ОЗУ тестовая сессия с IV Line дала **20,84 FPS** на 13 667 учтённых кадрах за 655,669 секунды. В тяжёлых интервалах с 7 000 вызовов отрисовки и выше получилось **19,58 FPS**. Вход и выход 1920 × 1080, DLAA, аппаратная трассировка, генерация выключена. Это замер разработческой сборки с той же базой рантайма. Стабильные 30 FPS остаются целью. [Методика](https://github.com/GenryTheFox0/Project-IV/blob/v0.6.3.12/benchmarks/TESTING.md) и [результаты](https://github.com/GenryTheFox0/Project-IV/blob/v0.6.3.12/benchmarks/RESULTS.md) открыты.

- В разговоре с NPC при удержании ПКМ клавиша Enter иногда пропускает приветствие или прощание. Эта проблема остаётся в 0.6.3.12.
- Эффекты, скрипты, моды и новая местность меняют время кадра. При сравнении используй одно сохранение, один маршрут и одинаковый набор модов.
- Первую загрузку и прогретый кэш полезно замерять отдельно. К отчёту приложи версию драйвера, разрешение рендера и вывода, режим генерации и краткое описание места.

## Обновление и файлы

Перед обновлением закрой игру, лаунчер, моды и галерею. Setup переносит `State` и `Music` из распознанной установки и оставляет предыдущую программу рядом. Для старых сохранений есть **Система → Перенести сейвы**. Кэш первой публичной версии не нужен для запуска V2.

| Что | Папка относительно Project IV.exe |
|---|---|
| Сюжет | `State/PC/Play/data/7952987A/saves` |
| Клавиши | `State/PC/Play/bindings.ini` |
| Кэш | `State/PC/cache` |
| Журналы основного запуска | `State/PC/Logs` |
| Профили модов | `State/Mods/Play` |
| Рабочий проект | `State/Mods/Workshop` |
| Достижения | `State/PC/Achievements/profile-2.1.json` |

[NeoTeam в Telegram](https://t.me/neoteamgenrythefox) · [Обратная связь](https://github.com/GenryTheFox0/Project-IV/issues/new/choose) · [Авторы и лицензии](https://github.com/GenryTheFox0/Project-IV/blob/v0.6.3.12/THIRD-PARTY.md)
