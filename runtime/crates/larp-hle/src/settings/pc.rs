//! Host options entered through the title's own pause-menu category.
//! A pending set is committed as a single settings file update.
use super::menu::{BACK, CONFIRM, DOWN, LEFT, NEXT_PAGE, PREV_PAGE, RIGHT, UP};
use super::{Opt, QUEUED, State, When, file, ours, save};
use crate::modules::gameinput::mnk;
use larp_gpu::overlay::{self, pc::Scene};
use std::collections::BTreeMap;
use std::sync::atomic::{AtomicU8, AtomicU32, Ordering::*};
use std::time::{Duration, Instant};
use windows_sys::Win32::UI::WindowsAndMessaging as wm;

static HEADER: std::sync::atomic::AtomicBool = std::sync::atomic::AtomicBool::new(false);
static HEADER_ENABLED: std::sync::atomic::AtomicBool = std::sync::atomic::AtomicBool::new(false);
static POINTER: AtomicU32 = AtomicU32::new(0);
static CLICK: AtomicU32 = AtomicU32::new(0);
static DEVICE: AtomicU8 = AtomicU8::new(0);
static CAPTURING: std::sync::atomic::AtomicBool = std::sync::atomic::AtomicBool::new(false);
pub(crate) fn pad_used(pad: bool, keys: bool) {
    static WAS_PAD: std::sync::atomic::AtomicBool = std::sync::atomic::AtomicBool::new(false);
    static WAS_KEY: std::sync::atomic::AtomicBool = std::sync::atomic::AtomicBool::new(false);
    let press = pad && !WAS_PAD.load(Relaxed);
    let typed = keys && !WAS_KEY.load(Relaxed);
    WAS_PAD.store(pad, Relaxed);
    WAS_KEY.store(keys, Relaxed);
    if typed {
        DEVICE.store(1, Relaxed)
    } else if press {
        DEVICE.store(2, Relaxed)
    }
}
pub(crate) fn pointer(hwnd: *mut std::ffi::c_void, msg: u32, wp: usize, lp: isize) -> bool {
    if !overlay::pc::active() {
        return false;
    }
    if !matches!(
        msg,
        wm::WM_MOUSEMOVE
            | wm::WM_LBUTTONDOWN
            | wm::WM_RBUTTONDOWN
            | wm::WM_MOUSEWHEEL
            | wm::WM_XBUTTONDOWN
            | wm::WM_MBUTTONDOWN
    ) {
        return false;
    }
    if msg == wm::WM_MOUSEMOVE && CAPTURING.load(Relaxed) {
        return true;
    }
    let mut rect = windows_sys::Win32::Foundation::RECT::default();
    // SAFETY: query this client area only, without drawing to the window.
    if unsafe { wm::GetClientRect(hwnd, &mut rect) } == 0 || rect.right <= 0 || rect.bottom <= 0 {
        return false;
    }
    let mut xy = POINTER.load(Relaxed);
    if msg != wm::WM_MOUSEWHEEL {
        let x = (lp as u16 as i16 as i32 * 1600 / rect.right).clamp(0, 1599);
        let y = ((lp >> 16) as i16 as i32 * 900 / rect.bottom).clamp(0, 899);
        xy = (x as u32) << 12 | y as u32;
        let above = y < 123 && HEADER_ENABLED.load(Acquire) && !CAPTURING.load(Acquire);
        HEADER.store(above, Release);
        if above {
            return false;
        }
        let old = POINTER.swap(xy, Relaxed);
        if msg == wm::WM_MOUSEMOVE && old == xy {
            return true;
        }
    }
    DEVICE.store(1, Relaxed);
    let code = match msg {
        wm::WM_LBUTTONDOWN => 1,
        wm::WM_RBUTTONDOWN => 2,
        wm::WM_MBUTTONDOWN => 4,
        wm::WM_XBUTTONDOWN => {
            if wp >> 16 == 1 {
                5
            } else {
                6
            }
        }
        wm::WM_MOUSEWHEEL => {
            if (wp >> 16) as i16 > 0 {
                14
            } else {
                15
            }
        }
        _ => 0,
    };
    if code != 0 {
        CLICK.store(code << 24 | xy, Release);
    }
    true
}

const KB: &[(&str, &str, &str)] = &[
    ("MoveUp", "Вперёд / газ", "Левый стик ↑"),
    ("MoveDown", "Назад / тормоз", "Левый стик ↓"),
    ("MoveLeft", "Влево", "Левый стик ←"),
    ("MoveRight", "Вправо", "Левый стик →"),
    ("Sprint", "Бег", "Нажатие LS"),
    ("Handbrake", "Прыжок / ручник", "X / RB"),
    ("B", "Присесть / назад", "B"),
    ("Y", "Сесть в транспорт / выйти", "Y"),
    ("A", "Выбрать / поздороваться", "A"),
    ("LT", "Взаимодействие", "LT"),
    ("RT", "Основное действие", "RT"),
    ("X", "Доп. действие", "X"),
    ("LB", "Колесо предметов", "LB"),
    ("RB", "Укрытие", "RB"),
    ("LS", "Сигнал", "Нажатие LS"),
    ("RS", "Посмотреть назад", "Нажатие RS"),
    ("Focus", "Особая способность", "LS + RS"),
    ("Menu", "Пауза", "Menu"),
    ("View", "Карта", "View"),
    ("DpadUp", "Телефон", "Крестовина ↑"),
    ("DpadDown", "Выбор персонажа", "Крестовина ↓"),
    ("DpadLeft", "Меню транспорта", "Крестовина ←"),
    ("DpadRight", "Контекстное действие", "Крестовина →"),
    ("AircraftYawLeft", "Самолёт влево", "LB"),
    ("AircraftYawRight", "Самолёт вправо", "RB"),
    ("Headlights", "Фары", ""),
    ("QuickThrow", "Быстрое действие", ""),
    ("SwitchShoulder", "Сменить плечо", ""),
    ("Dive", "Нырнуть", ""),
    ("VehicleAim", "Взаимодействие в машине", ""),
    ("RightStickMouse", "Мышь как правый стик", "RS"),
    ("LookUp", "Камера вверх", "Правый стик ↑"),
    ("LookDown", "Камера вниз", "Правый стик ↓"),
    ("LookLeft", "Камера влево", "Правый стик ←"),
    ("LookRight", "Камера вправо", "Правый стик →"),
    ("sens", "Чувствительность мыши", ""),
    ("invert", "Инверсия по вертикали", ""),
];
const QUALITY: [&str; 4] = ["low", "medium", "high", "ultra"];
const RANKS: [&str; 5] = ["Низкие", "Средние", "Высокие", "Ультра", "Свои"];
type Row = (&'static str, &'static str, &'static str);
const GRAPH: &[Row] = &[
    (
        "preset",
        "Общее качество",
        "Меняет уровни детализации и дальность. Разрешение, трассировка и генерация кадров сохраняются.",
    ),
    (
        "entry",
        "Подготовка при входе",
        "Повторно готовит нужную геометрию, если освободилась память. Первые кадры могут загружаться дольше.",
    ),
    (
        "quality30",
        "Нативное разрешение",
        "Игра рисует каждый кадр в разрешении экрана. Сглаживание DLAA, генерация кадров отключена. Дальность, текстуры и плотность города задаются отдельно.",
    ),
    (
        "texture_streaming_quality",
        "Текстуры",
        "Детализация загружаемых материалов. Высокое качество увеличивает расход видеопамяти.",
    ),
    (
        "directional_shadow_quality",
        "Тени от солнца",
        "Детализация теней от солнца и луны.",
    ),
    (
        "local_shadow_quality",
        "Локальные тени",
        "Тени от фонарей и других близких источников света.",
    ),
    (
        "reflection_quality",
        "Отражения",
        "Чёткость отражений на поверхностях.",
    ),
    ("mirror_quality", "Зеркала", "Детализация сцены в зеркалах."),
    ("water_quality", "Вода", "Детализация водной поверхности."),
    (
        "water_simulation_quality",
        "Физика воды",
        "Точность расчёта движения воды.",
    ),
    (
        "lighting_quality",
        "Освещение",
        "Детализация прямого и динамического освещения.",
    ),
    (
        "global_illumination_quality",
        "Глобальное освещение",
        "Качество непрямого освещения.",
    ),
    ("tree_quality", "Деревья", "Детализация листвы и ветвей."),
    (
        "grass_lod",
        "Растительность",
        "Дальность детального изображения травы.",
    ),
    (
        "draw_scale",
        "Дальность прорисовки",
        "Влияет на удалённые объекты. Ручной выбор отменяет адаптацию дальности.",
    ),
    (
        "volumetrics_quality",
        "Объёмные эффекты",
        "Качество облаков, тумана и атмосферы.",
    ),
    (
        "particle_quality",
        "Частицы",
        "Сложность эффектов в движении.",
    ),
    (
        "rt",
        "Трассировка лучей",
        "Включает аппаратную трассировку. При отключении отражения и освещение могут выглядеть иначе.",
    ),
    (
        "bvh_quality",
        "Геометрия для трассировки",
        "Детализация геометрии, используемой при трассировке лучей.",
    ),
    (
        "motion_blur",
        "Размытие в движении",
        "Размытие во время движения камеры.",
    ),
    (
        "texture_detail",
        "Подгрузка текстур",
        "Можно ограничить верхние уровни детализации при дефиците видеопамяти.",
    ),
    ("crowd_density", "Пешеходы", "Плотность прохожих в мире."),
    (
        "traffic_density",
        "Транспорт",
        "Плотность транспорта на улицах.",
    ),
];
const SCREEN: &[Row] = &[
    (
        "resolution",
        "Разрешение",
        "Размер изображения на выходе. При масштабировании игра рисует мир во внутреннем разрешении.",
    ),
    (
        "display_mode",
        "Режим экрана",
        "Полный экран без рамки или окно. Можно переключать сочетанием Alt + Enter.",
    ),
    (
        "frame_rate",
        "Лимит FPS",
        "Частота кадров игры до генерации.",
    ),
    (
        "upscaler",
        "Масштабирование",
        "Выбор технологии восстановления изображения. Доступность зависит от установленных библиотек.",
    ),
    (
        "upscaler_mode",
        "Качество масштабирования",
        "При режиме DLSS исходное разрешение включает DLAA. Качество при 1080p использует 1280 × 720.",
    ),
    (
        "upscaler_sharpening",
        "Резкость",
        "Усиление деталей после масштабирования.",
    ),
    (
        "frame_generator",
        "Метод генерации",
        "Выберите доступный на вашей видеокарте метод генерации кадров.",
    ),
    (
        "frame_generation",
        "Генерация кадров",
        "Добавляет промежуточные кадры. Скорость игровой логики при этом не увеличивается.",
    ),
    (
        "reflex",
        "NVIDIA Reflex",
        "Сокращает задержку управления при поддержке видеокартой.",
    ),
    (
        "ray_reconstruction",
        "Реконструкция лучей",
        "Обработка освещения средствами DLSS. Требуется поддержка NVIDIA.",
    ),
    (
        "hdr",
        "HDR",
        "Расширенный динамический диапазон на совместимых мониторах.",
    ),
    (
        "background",
        "FPS в фоне",
        "Ограничение нагрузки, когда активно другое окно.",
    ),
];
const BUTTONS: [&str; 4] = ["off", "15", "20", "30"];
const STEPS: [&str; 12] = [
    "0.0004", "0.0006", "0.0008", "0.0010", "0.0012", "0.0015", "0.0017", "0.0020", "0.0025",
    "0.0030", "0.0040", "0.0050",
];
fn rows(tab: usize) -> &'static [Row] {
    match tab {
        0 => KB,
        _ => {
            static ALL: std::sync::OnceLock<Vec<Row>> = std::sync::OnceLock::new();
            ALL.get_or_init(|| {
                GRAPH[..3]
                    .iter()
                    .chain(SCREEN.iter())
                    .chain(&GRAPH[3..])
                    .copied()
                    .collect()
            })
        }
    }
}
fn options(key: &str) -> Vec<&'static str> {
    match key {
        "preset" => QUALITY.to_vec(),
        "rt" | "invert" | "entry" | "quality30" => vec!["off", "on"],
        "background" => BUTTONS.to_vec(),
        "sens" => STEPS.to_vec(),
        _ => larp_game::settings::SETTINGS
            .iter()
            .find(|def| def.key == key)
            .map(|d| d.choices.iter().map(|c| c.text).collect())
            .unwrap_or_default(),
    }
}
fn nice(v: &str) -> String {
    match v {
        "native" => "Исходное",
        "quality" => "Качество",
        "balanced" => "Баланс",
        "performance" => "Скорость",
        "ultra performance" => "Макс. скорость",
        "ultra quality" => "Ультракачество",
        "dlss" => "DLSS",
        "xess" => "XeSS",
        "fsr" => "FSR",
        "off" => "Выкл.",
        "on" => "Вкл.",
        "boost" => "Усиление",
        "borderless" => "Без рамки",
        "windowed" => "Оконный",
        "full" => "Полная",
        "1 level down" => "На уровень ниже",
        "2 levels down" => "На два ниже",
        "default" => "Как в игре",
        "low" => "Низкие",
        "medium" => "Средние",
        "high" => "Высокие",
        "ultra" => "Ультра",
        "custom" => "Свои",
        _ => v,
    }
    .to_owned()
}
fn real(o: &Opt) -> String {
    if let Some((_, n)) = &o.env {
        return o.number(*n);
    }
    if let Some(i) = o.wanted {
        return o.def.choices[i].text.to_owned();
    }
    if let Some(v) = o.title {
        return o.number(v);
    }
    let s = o.def.target.layer_default().unwrap_or("default");
    if o.def.choices.iter().any(|c| c.text == s) {
        s.to_owned()
    } else {
        "default".to_owned()
    }
}
type Changes = BTreeMap<&'static str, String>;
fn group(rank: usize) -> Changes {
    let mut changes = Changes::new();
    for &(k, _, _) in GRAPH {
        if k != "preset" && options(k) == QUALITY {
            changes.insert(k, QUALITY[rank].to_owned());
        }
    }
    changes.insert("grass_lod", ["0.5", "0.75", "1", "1.5"][rank].to_owned());
    changes.insert(
        "texture_detail",
        ["2 levels down", "1 level down", "full", "full"][rank].to_owned(),
    );
    changes.insert(
        "tex_lod_scale_global",
        ["0.5", "0.75", "1", "1.5"][rank].to_owned(),
    );
    changes.insert(
        "draw_scale",
        ["70%", "90%", "100%", "125%"][rank].to_owned(),
    );
    changes
}
fn grade(c: &Changes) -> usize {
    (0..4)
        .find(|&r| group(r).iter().all(|(k, v)| c.get(k) == Some(v)))
        .unwrap_or(4)
}
fn boot_file(s: &State) -> std::path::PathBuf {
    s.path.with_file_name("project-iv-display.ini")
}
fn snapshot(s: &State) -> Changes {
    let mut values: Changes = s.opts.iter().map(|o| (o.def.key, real(o))).collect();
    values.insert(
        "entry",
        if std::env::var("PROJECT_IV_ENTRY").as_deref() == Ok("0") {
            "off"
        } else {
            "on"
        }
        .into(),
    );
    values.insert(
        "quality30",
        if std::env::var("PROJECT_IV_QUALITY30").as_deref() == Ok("1") {
            "on"
        } else {
            "off"
        }
        .into(),
    );
    values.insert(
        "rt",
        if std::env::var("LARP_RT").as_deref() == Ok("off") {
            "off"
        } else {
            "on"
        }
        .into(),
    );
    let fps = larp_gpu::frame::background_limit();
    values.insert(
        "background",
        if fps == 0 {
            "off".into()
        } else {
            fps.to_string()
        },
    );
    if let Ok(ini) = std::fs::read_to_string(boot_file(s)) {
        for line in ini.lines() {
            if let Some((key, value)) = line.split_once('=') {
                if let Some(k) = ["rt", "background", "resolution", "entry", "quality30"]
                    .into_iter()
                    .find(|k| *k == key && options(k).contains(&value))
                {
                    values.insert(k, value.into());
                }
            }
        }
    }
    values
}
fn restart(s: &State, key: &str) -> bool {
    matches!(key, "rt" | "resolution" | "entry" | "quality30")
        || s.opts
            .iter()
            .any(|o| o.def.key == key && matches!(o.when(s.live), When::Start(_)))
}
fn apply(s: &mut State, changes: &Changes) -> Result<bool, String> {
    let mut candidate = file::File::parse(&s.file.text());
    let mut boot = snapshot(s);
    let mut host = false;
    let mut pending = Vec::new();
    for (&key, v) in changes {
        if !options(key).contains(&v.as_str()) {
            return Err(format!("Недопустимое значение {key}"));
        }
        if matches!(
            key,
            "rt" | "background" | "resolution" | "entry" | "quality30"
        ) {
            boot.insert(key, v.clone());
            host = true;
            continue;
        }
        let i = s
            .opts
            .iter()
            .position(|o| o.def.key == key)
            .ok_or_else(|| key.to_owned())?;
        let o = &s.opts[i];
        if o.env.is_some() {
            return Err(format!("Параметр {key} закреплён в профиле запуска."));
        }
        let pick = super::parse(o.def, v).ok_or_else(|| key.to_owned())?;
        candidate.set(key, v, o.def.page);
        pending.push((i, pick));
    }
    let file = boot_file(s);
    let previous = std::fs::read_to_string(&file).ok();
    if host {
        let text = ["resolution", "rt", "background", "entry", "quality30"]
            .map(|k| format!("{k}={}\n", boot[k]))
            .concat();
        save(&file, &text).map_err(|e| format!("Ошибка сохранения экрана. {e}"))?;
    }
    if !pending.is_empty() {
        if let Err(e) = save(&s.path, &candidate.text()) {
            if host {
                if let Some(old) = previous {
                    let _ = save(&file, &old);
                } else {
                    let _ = std::fs::remove_file(file);
                }
            }
            return Err(format!("Ошибка сохранения параметров. {e}"));
        }
        s.file = candidate;
    }
    let later = changes.keys().any(|key| restart(s, key));
    for (i, pick) in pending {
        let o = &mut s.opts[i];
        o.wanted = pick;
        match o.when(s.live) {
            When::Start(_) => {}
            _ if o.def.target.in_block() => {
                o.queued = Some(pick);
                QUEUED.store(true, Release);
            }
            _ => {
                o.running = pick;
                ours(o.def.target, pick.map(|p| o.def.choices[p].value));
            }
        }
    }
    if let Some(v) = changes.get("background") {
        larp_gpu::frame::set_background_limit(v.parse().unwrap_or(0))
    }
    tracing::info!(?changes, later, "Project IV PC settings applied");
    Ok(later)
}
#[derive(Default)]
pub(super) struct Pc {
    opened: bool,
    tab: usize,
    index: usize,
    top: usize,
    held: u32,
    wait_release: bool,
    capturing: bool,
    pointer: u32,
    pad: bool,
    note: String,
    values: Changes,
    edited: Changes,
    keys: Changes,
    repeat: Option<(u32, Instant)>,
    refresh: Option<Instant>,
    dismiss: bool,
}
impl Pc {
    fn load(&mut self, s: &State, tab: usize) {
        *self = Self {
            opened: true,
            tab,
            wait_release: true,
            pointer: POINTER.load(Relaxed),
            values: snapshot(s),
            pad: false,
            ..Default::default()
        };
        if tab == 3 {
            self.note = last_save(&s.path);
        } else {
            self.read_keys();
        }
        CLICK.store(0, Release);
        tracing::info!(tab, "IV PC page entered from pause");
    }
    fn read_keys(&mut self) {
        for &(k, _, _) in KB {
            let v = match k {
                "sens" => format!("{:.4}", mnk::aim_sensitivity()),
                "invert" => if mnk::invert_y() { "on" } else { "off" }.to_owned(),
                _ => mnk::format_binding(k),
            };
            self.keys.insert(k, v);
        }
    }
    fn choose(&mut self, i: usize) {
        self.index = i.min(rows(self.tab).len() - 1);
        self.top = self.top.min(self.index).max(self.index.saturating_sub(10));
        self.note.clear();
        self.dismiss = false;
    }
    fn label(&self, k: &str) -> String {
        if options(k) == QUALITY {
            match self.values.get(k).map(String::as_str) {
                Some("4") => return "Свои".into(),
                Some("5") => return "Особые".into(),
                _ => {}
            }
        }
        match k {
            "preset" => RANKS[grade(&self.values)].to_owned(),
            "upscaler_mode"
                if self.values.get(k).is_some_and(|s| s == "native")
                    && self.values.get("upscaler").is_some_and(|s| s == "dlss") =>
            {
                "DLAA".into()
            }
            _ => nice(self.values.get(k).map_or("default", String::as_str)),
        }
    }
    fn scene(&self, s: &State) -> Scene {
        if self.tab == 3 {
            return Scene {
                tab: 3,
                index: self.index,
                note: self.note.clone(),
                ..Default::default()
            };
        }
        let r = rows(self.tab);
        let (key, title, _) = r[self.index];
        let value = |(k, _, button): Row| {
            if self.tab != 0 {
                self.label(k)
            } else if self.pad && !button.is_empty() {
                button.to_owned()
            } else {
                nice(self.keys.get(k).map_or("-", String::as_str))
            }
        };
        let list = r
            .iter()
            .copied()
            .skip(self.top)
            .take(11)
            .map(|row| {
                let suffix = if self.edited.contains_key(row.0) {
                    " *"
                } else {
                    ""
                };
                (format!("{}{}", row.1, suffix), value(row))
            })
            .collect();
        let mut tip = if self.tab != 0 {
            r[self.index].2.to_owned()
        } else if self.capturing {
            "Нажмите клавишу или кнопку мыши. Esc отменяет назначение.".into()
        } else if matches!(key, "sens" | "invert") {
            "Выберите значение стрелками влево и вправо.".into()
        } else if self.pad {
            "Назначения зависят от схемы геймпада в игре. Для изменения нажмите клавишу на клавиатуре.".into()
        } else {
            "Выберите действие и нажмите Enter или щёлкните по строке. Назначение сохраняется сразу.".into()
        };
        if self.tab != 0 && restart(s, key) {
            tip += "  После перезапуска игры."
        }
        let mut note = self.note.clone();
        if note.is_empty() && self.tab != 0 {
            note = if self.edited.keys().any(|k| restart(s, k)) {
                "Часть изменений вступит в силу после перезапуска.".into()
            } else {
                "Изменения вступят в силу после применения. При перестройке графики возможна пауза."
                    .into()
            }
        }
        Scene {
            tab: self.tab,
            index: self.index,
            count: r.len(),
            focus: self.index - self.top,
            list,
            title: title.to_owned(),
            tip,
            note,
            bind: value(r[self.index]),
            listening: self.capturing,
            dirty: !self.edited.is_empty(),
            memory: overlay::pc::memory(),
            pad: self.pad,
        }
    }
    fn cycle(&mut self, delta: isize) {
        let key = rows(self.tab)[self.index].0;
        if self.tab == 0 && !matches!(key, "sens" | "invert") {
            self.note =
                "Для смены клавиши нажмите Enter. Геймпад настраивается на своей вкладке.".into();
            return;
        }
        let choices = options(key);
        if choices.is_empty() {
            return;
        }
        let pos = if key == "preset" {
            grade(&self.values)
        } else {
            let v = if self.tab == 0 {
                self.keys.get(key)
            } else {
                self.values.get(key)
            };
            choices
                .iter()
                .position(|c| v.is_some_and(|val| val == c))
                .unwrap_or(choices.len())
        };
        let new = if pos >= choices.len() {
            if delta > 0 { 0 } else { choices.len() - 1 }
        } else {
            (pos as isize + delta).rem_euclid(choices.len() as isize) as usize
        };
        if key == "preset" {
            let c = group(new);
            self.edited.extend(c.clone());
            self.values.extend(c);
        } else if self.tab == 0 {
            let result = if key == "sens" {
                mnk::set_aim_sensitivity(choices[new].parse().unwrap())
            } else {
                mnk::set_invert_y(new == 1)
            };
            self.note = if result.is_ok() {
                "Сохранено".into()
            } else {
                "Не удалось сохранить назначение".into()
            };
            self.read_keys();
        } else {
            if key == "texture_streaming_quality" {
                for (k, v) in group(new) {
                    if matches!(k, "texture_detail" | "tex_lod_scale_global") {
                        self.values.insert(k, v.clone());
                        self.edited.insert(k, v);
                    }
                }
            }
            self.values.insert(key, choices[new].into());
            self.edited.insert(key, choices[new].into());
        }
    }
    fn finish_capture(&mut self, vk: u8) {
        self.capturing = false;
        CAPTURING.store(false, Release);
        self.wait_release = true;
        if vk == 0x1b {
            return;
        }
        let key = rows(0)[self.index].0;
        if matches!(vk, 0x76 | 0x78 | 0x79 | 0x5B | 0x5C | 0x73) {
            self.note = "Эта клавиша занята системой или игрой.".into();
            return;
        }
        let prev = mnk::format_binding(key);
        let result = mnk::set_binding(key, (vk != 0x2e).then_some(vk));
        self.note = match result {
            Ok(_) => format!("Назначение сохранено. Раньше использовалось  {prev}."),
            Err(e) => format!("Не удалось сохранить клавишу. {e}"),
        };
        self.read_keys();
    }
}

pub(super) fn poll(s: &mut State, held: u32, raw: &[u8]) -> bool {
    let request = super::native::take_request();
    if s.pc.opened && s.pc.tab != 3 && request == 6 {
        CAPTURING.store(false, Release);
        HEADER.store(false, Release);
        HEADER_ENABLED.store(false, Release);
        overlay::hide();
        s.pc = Pc::default();
        mnk::forget_buttons();
        return false;
    }
    if request == 3 || request == 4 {
        if let Some(i) = s
            .opts
            .iter()
            .position(|o| o.def.key == "first_person" && o.env.is_none())
        {
            super::menu::change(s, i, Some(usize::from(request == 3)));
        }
    }
    if !s.pc.opened && !matches!(request, 1 | 2 | 5) {
        return false;
    }
    let mut pc = std::mem::take(&mut s.pc);
    if matches!(request, 1 | 2 | 5)
        && (!pc.opened || (pc.tab != 3 && request as usize != pc.tab + 1))
    {
        if s.menu.open {
            super::menu::close(s)
        }
        HEADER.store(false, Release);
        CAPTURING.store(false, Release);
        pc.load(
            s,
            if request == 5 {
                3
            } else {
                (request - 1) as usize
            },
        );
        overlay::pc::present(pc.scene(s));
    }
    // Keys for navigating the actual title header have to go through the title.
    // While edits are pending we keep the page until Apply or Cancel.
    let native_navigation = pc.tab != 3
        && !pc.wait_release
        && !pc.capturing
        && pc.edited.is_empty()
        && (held & (PREV_PAGE | NEXT_PAGE | BACK) != 0
            || raw.contains(&b'Q')
            || raw.contains(&0x11)
            || raw.contains(&0xa2)
            || raw.contains(&0xa3));
    if native_navigation {
        pc.opened = false;
    } else {
        pc.update(s, held, raw);
    }
    HEADER_ENABLED.store(
        pc.opened && pc.tab != 3 && !pc.capturing && pc.edited.is_empty(),
        Release,
    );
    let hover =
        pc.opened && pc.tab != 3 && !pc.capturing && pc.edited.is_empty() && HEADER.load(Acquire);
    if !pc.opened {
        HEADER.store(false, Release);
        s.menu.swallow = !native_navigation;
        s.menu.held = held;
        overlay::hide();
        CAPTURING.store(false, Release);
        mnk::forget_buttons();
    }
    s.pc = pc;
    !native_navigation && !hover
}
impl Pc {
    fn update(&mut self, s: &mut State, held: u32, raw: &[u8]) {
        let mut act = held & !self.held;
        self.held = held;
        let ev = CLICK.swap(0, AcqRel);
        let click = (ev >> 24) as u8;
        if self.wait_release {
            if held == 0 && raw.is_empty() && click == 0 {
                self.wait_release = false;
            }
            return;
        }
        if self.tab == 3 {
            let point = if ev == 0 {
                POINTER.load(Relaxed)
            } else {
                ev & 0xffffff
            };
            let moved = point != self.pointer;
            self.pointer = point;
            let x = (point >> 12) & 0xfff;
            let y = point & 0xfff;
            let right = (502..733).contains(&x) && (602..674).contains(&y);
            let left = (88..483).contains(&x) && (602..674).contains(&y);
            let yes = click == 1 && right;
            let no = click == 1 && left;
            if moved && (right || left) && self.index != usize::from(right) && act == 0 {
                self.index = usize::from(right);
                overlay::pc::present(self.scene(s));
            }
            if act & BACK != 0 || click == 2 || no || (act & CONFIRM != 0 && self.index == 0) {
                self.opened = false;
            } else if yes || (act & CONFIRM != 0 && self.index == 1) {
                self.opened = false;
                crate::modules::lifecycle::end_title("Project IV pause menu", Box::new(|| {}));
            } else if act & (LEFT | RIGHT | PREV_PAGE | NEXT_PAGE) != 0 {
                self.index = 1 - self.index;
                overlay::pc::present(self.scene(s));
            }
            return;
        }
        if self.capturing {
            let code = if click != 0 {
                Some(click)
            } else {
                raw.iter().find(|k| **k != 0).copied()
            };
            if let Some(v) = code {
                self.finish_capture(v);
                overlay::pc::present(self.scene(s));
            }
            return;
        }
        let now = Instant::now();
        let pointer = if ev == 0 {
            POINTER.load(Relaxed)
        } else {
            ev & 0xffffff
        };
        let moved = self.pointer != pointer;
        self.pointer = pointer;
        let x = pointer >> 12;
        let y = pointer & 4095;
        let mut render = false;
        DEVICE.store(0, Relaxed);
        if act & (UP | DOWN) != 0 {
            self.repeat = Some((act & (UP | DOWN), now + Duration::from_millis(330)))
        } else if let Some((b, at)) = self.repeat {
            if held & b == 0 {
                self.repeat = None
            } else if now >= at {
                act |= b;
                self.repeat = Some((b, now + Duration::from_millis(94)))
            }
        }
        if self.tab != 0 && self.refresh.is_none_or(|t| t <= now) {
            self.refresh = Some(now + Duration::from_millis(2000));
            render = true;
        }
        let tab = self.tab;
        if act & (PREV_PAGE | NEXT_PAGE) != 0 && !self.edited.is_empty() {
            self.note = "Нажмите Enter для применения или Esc для отмены изменений.".into();
        }
        if (moved || click == 1) && (43..638).contains(&x) && (199..738).contains(&y) {
            let hit = self.top + ((y - 199) / 49) as usize;
            if hit < rows(tab).len() {
                if self.index != hit {
                    self.choose(hit);
                    render = true
                }
                if click == 1 {
                    act |= if tab == 0 {
                        CONFIRM
                    } else if x < 460 {
                        LEFT
                    } else {
                        RIGHT
                    }
                }
            }
        }
        if click == 1 && y >= 818 && y <= 872 {
            if x >= 1324 {
                act |= BACK
            } else if tab != 0 && x >= 957 {
                act |= CONFIRM
            }
        }
        if click == 2 {
            act |= BACK
        }
        if click == 14 {
            act |= UP
        }
        if click == 15 {
            act |= DOWN
        }
        let n = rows(tab).len();
        if act & BACK != 0 {
            if !self.edited.is_empty() && !self.dismiss {
                self.note = "Есть изменения. Enter сохранит их, повторный Esc отменит.".into();
                self.dismiss = true;
            } else {
                self.opened = false;
                return;
            }
        } else if act & UP != 0 {
            self.choose((self.index + n - 1) % n)
        } else if act & DOWN != 0 {
            self.choose((self.index + 1) % n)
        } else if act & (LEFT | RIGHT) != 0 {
            self.dismiss = false;
            self.note.clear();
            self.cycle(if act & LEFT != 0 { -1 } else { 1 });
        } else if act & CONFIRM != 0 {
            self.dismiss = false;
            if tab == 0 {
                if matches!(KB[self.index].0, "sens" | "invert") {
                    self.cycle(1)
                } else if self.pad {
                    self.note = "Схема геймпада меняется на вкладке «Геймпад».".into()
                } else {
                    self.capturing = true;
                    self.wait_release = true;
                    CAPTURING.store(true, Release);
                    self.note.clear();
                }
            } else if !self.edited.is_empty() {
                match apply(s, &self.edited) {
                    Err(e) => self.note = e,
                    Ok(later) => {
                        self.edited.clear();
                        self.note=if later{"Сохранено. Параметры с пометкой о перезапуске вступят в силу при следующем запуске."}
                        else{"Настройки сохранены. Изменения графики применятся при обновлении кадра."}.into();
                    }
                }
            }
        } else if raw.contains(&0x2e) && tab == 0 && !self.pad && self.index < KB.len() - 2 {
            self.finish_capture(0x2e);
            render = true;
        }
        if render || act != 0 {
            overlay::pc::present(self.scene(s));
        }
    }
}
#[cfg(test)]
mod tests {
    use super::*;
    #[test]
    fn iv30_preset_roundtrips_and_manual_is_custom() {
        for i in 0..4 {
            let mut items = group(i);
            assert!(items.len() >= 12);
            for (key, value) in &items {
                assert!(options(key).contains(&value.as_str()), "{key}={value}")
            }
            assert_eq!(grade(&items), i);
            items.insert("water_quality", QUALITY[(i + 1) % 4].into());
            assert_eq!(grade(&items), 4);
            assert!(!items.contains_key("rt") && !items.contains_key("resolution"));
        }
    }
    #[test]
    fn iv30_pages_use_real_inputs() {
        for meta in mnk::CONTROLS {
            assert!(KB.iter().any(|r| r.0 == meta.key), "{}", meta.key)
        }
        for row in GRAPH.iter().chain(SCREEN) {
            assert!(options(row.0).len() > 1, "{}", row.0);
        }
    }
    #[test]
    fn iv30_preview() {
        if std::env::var_os("IV30_PREVIEW").is_none() {
            return;
        }
        let mut pc = Pc::default();
        pc.read_keys();
        let dir = std::path::PathBuf::from(std::env::var_os("IV30_PREVIEW").unwrap());
        let index = 5;
        for pad in [false] {
            let value = |k: &'static str, button: &'static str| {
                if pad && !button.is_empty() {
                    button.to_owned()
                } else {
                    pc.keys[k].clone()
                }
            };
            let page=Scene{tab:0,index,count:KB.len(),focus:index,list:KB[..11].iter().map(|&(k,l,b)|(l.into(),value(k,b))).collect(), title:KB[index].1.into(),
                tip:if pad{"Назначения зависят от схемы геймпада в игре. Для изменения нажмите клавишу на клавиатуре."}else{"Выберите действие и нажмите Enter или щёлкните по строке. Назначение сохраняется сразу."}.into(),
                bind:value(KB[index].0,KB[index].2),pad,..Default::default()};
            let data = page.preview_rgb().unwrap();
            std::fs::write(
                dir.join(if pad { "pad.rgb" } else { "keys.rgb" }),
                data.as_flattened(),
            )
            .unwrap();
        }
    }
}

#[cfg(test)]
mod integration {
    use super::super::{menu, parse};
    use super::*;
    fn fixture() -> State {
        let path = std::env::temp_dir()
            .join(format!("ivpc-check-{}", std::process::id()))
            .join("settings.ini");
        std::fs::create_dir_all(path.parent().unwrap()).unwrap();
        let init = "[picture]\nupscaler = dlss\nupscaler_mode = native\nframe_generation = off\nframe_rate = 60\n";
        let opts = larp_game::settings::SETTINGS
            .iter()
            .map(|def| {
                let pick = match def.key {
                    "upscaler" => parse(def, "dlss").unwrap(),
                    "frame_rate" => parse(def, "60").unwrap(),
                    "frame_generation" => parse(def, "off").unwrap(),
                    "upscaler_mode" => parse(def, "native").unwrap(),
                    _ => None,
                };
                Opt {
                    def,
                    wanted: pick,
                    running: pick,
                    queued: None,
                    title: None,
                    env: None,
                }
            })
            .collect();
        State {
            path,
            pc: Pc::default(),
            file: file::File::parse(init),
            opts,
            menu: menu::Menu::default(),
            manager: None,
            live: true,
            applied: true,
        }
    }
    #[test]
    fn iv30_commit_and_reopen() {
        let mut s = fixture();
        let mut changes = group(2);
        changes.insert("resolution", "1920x1080".into());
        changes.insert("rt", "on".into());
        changes.insert("background", "15".into());
        changes.insert("entry", "on".into());
        changes.insert("quality30", "off".into());
        assert!(apply(&mut s, &changes).unwrap());
        let saved = std::fs::read_to_string(&s.path).unwrap();
        let ini = file::File::parse(&saved);
        for (k, v) in &changes {
            if matches!(
                *k,
                "resolution" | "rt" | "background" | "entry" | "quality30"
            ) {
                continue;
            }
            assert!(
                ini.entries().any(|e| e.key == *k && e.value == v.as_str()),
                "{k} missing in {saved}"
            );
        }
        let mut pc = Pc::default();
        pc.load(&s, 1);
        assert_eq!(grade(&pc.values), 2);
        assert_eq!(pc.values["resolution"], "1920x1080");
        assert_eq!(pc.values["rt"], "on");
        assert_eq!(pc.values["entry"], "on");
        assert_eq!(pc.values["quality30"], "off");
        if let Some(dir) = std::env::var_os("IV30_PREVIEW") {
            for tab in [1, 2] {
                pc.tab = tab;
                pc.choose(if tab == 1 { 0 } else { 7 });
                let scene = pc.scene(&s);
                let rgb = scene.preview_rgb().unwrap();
                std::fs::write(
                    std::path::PathBuf::from(&dir).join(if tab == 1 {
                        "graphics.rgb"
                    } else {
                        "screen.rgb"
                    }),
                    rgb.as_flattened(),
                )
                .unwrap();
            }
        }
        pc.tab = 1;
        pc.choose(
            rows(1)
                .iter()
                .position(|v| v.0 == "directional_shadow_quality")
                .unwrap(),
        );
        pc.cycle(1);
        assert_eq!(grade(&pc.values), 4);
        apply(&mut s, &pc.edited).unwrap();
        assert_eq!(
            real(
                s.opts
                    .iter()
                    .find(|o| o.def.key == "directional_shadow_quality")
                    .unwrap()
            ),
            "ultra"
        );
        let before = std::fs::read_to_string(&s.path).unwrap();
        assert!(apply(&mut s, &Changes::from([("water_quality", "bogus".into())])).is_err());
        assert_eq!(before, std::fs::read_to_string(&s.path).unwrap());
    }

    #[test]
    fn iv30_cancel_exit_is_the_default_and_esc_always_returns() {
        let mut s = fixture();
        for answer in [CONFIRM, BACK] {
            let mut pc = Pc::default();
            pc.load(&s, 3);
            pc.update(&mut s, CONFIRM, &[13]);
            assert!(pc.opened && pc.wait_release);
            pc.update(&mut s, 0, &[]);
            assert_eq!(pc.index, 0);
            pc.update(&mut s, answer, &[]);
            assert!(!pc.opened);
        }
    }
    #[test]
    fn iv30_original_quality_variants_belong_to_the_game() {
        let mut pc = Pc::default();
        for (raw, name) in [("4", "Свои"), ("5", "Особые"), ("high", "Высокие")] {
            pc.values.insert("water_quality", raw.into());
            assert_eq!(pc.label("water_quality"), name);
        }
        pc.values.insert("frame_rate", "40".into());
        assert_eq!(pc.label("frame_rate"), "40");
    }
    #[test]
    fn iv30_input_device_does_not_close_the_pc_tab() {
        let mut s = fixture();
        let mut pc = Pc::default();
        pc.load(&s, 0);
        pc.wait_release = false;
        pad_used(true, false);
        pc.update(&mut s, DOWN, &[]);
        assert!(pc.opened);
        pad_used(false, true);
        pc.load(&s, 0);
        assert!(pc.opened && !pc.pad);
        pc.wait_release = false;
        pc.update(&mut s, RIGHT, &[39]);
        assert!(pc.opened);
        overlay::hide();
    }
}

/// A dated observation, never a promise that a manual save happened.
/// Ignore player/options blobs and traverse only the local title save layout.
fn last_save(path: &std::path::Path) -> String {
    fn dirs(root: &std::path::Path) -> impl Iterator<Item = std::path::PathBuf> {
        std::fs::read_dir(root)
            .into_iter()
            .flatten()
            .flatten()
            .filter(|e| e.file_type().is_ok_and(|t| t.is_dir()))
            .map(|e| e.path())
    }
    let Some(parent) = path.parent() else {
        return String::new();
    };
    let mut newest = None;
    for user in dirs(&parent.join("saves")).take(8) {
        for title in dirs(&user).take(16) {
            for slot in dirs(&title)
                .filter(|p| {
                    p.file_name()
                        .is_some_and(|n| n.to_string_lossy().starts_with("SARC"))
                })
                .take(64)
            {
                for version in dirs(&slot).take(16) {
                    let Ok(blob) = version.join("0").metadata() else {
                        continue;
                    };
                    if !blob.is_file() || blob.len() == 0 || !version.join("manifest").is_file() {
                        continue;
                    }
                    newest = newest.max(blob.modified().ok());
                }
            }
        }
    }
    let Some(elapsed) = newest.and_then(|t| t.elapsed().ok()) else {
        return String::new();
    };
    let minutes = elapsed.as_secs() / 60;
    let age = match minutes {
        0 => "меньше минуты назад".into(),
        1..=59 => format!("{minutes} мин назад"),
        60..=1439 => format!("{} ч {} мин назад", minutes / 60, minutes % 60),
        _ => format!("{} дн. назад", minutes / 1440),
    };
    format!("Последнее сохранение   ·   {age}")
}
