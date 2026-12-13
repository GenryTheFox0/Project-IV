//! Project IV native settings. Adapted from ReTerryDavis/ReVIctory
//! crates/victory-loader/src/graphics_menu.rs, dd307da3d8d33d38b29e1eb2dabd3cb9c9ac0967.
//! GPL-3.0-or-later. Only settings, localized labels and the pause exit command.
//! The existing Project IV camera and input systems remain the sole owners.
use crate::modules::gameinput::mnk;
use std::ffi::c_char;
use std::sync::atomic::{AtomicU8, AtomicUsize, Ordering};
static OPEN: AtomicU8 = AtomicU8::new(0);
static SCHEME: std::sync::atomic::AtomicBool = std::sync::atomic::AtomicBool::new(false);
static SCHEME_VISITED: std::sync::atomic::AtomicBool = std::sync::atomic::AtomicBool::new(false);
pub fn displaying_native_pad() -> bool {
    SCHEME.load(Ordering::Relaxed) && !larp_gpu::overlay::pc::active()
}
pub(crate) fn leave_controls() {
    SCHEME.store(false, Ordering::Relaxed);
}
pub(super) fn take_request() -> u8 {
    OPEN.swap(0, Ordering::AcqRel)
}
static TEXT: AtomicUsize = AtomicUsize::new(0);
static VIS: AtomicUsize = AtomicUsize::new(0);
static TITLE_BASE: AtomicUsize = AtomicUsize::new(0);
/// Native category / section / layout hashes (`game_scarlett_master.exe` 1.0.2.1).
pub const CAT_GRAPHICS: u32 = 0x7a62_ca2d;
pub const NAME_GRAPHICS: u32 = 0xbc09_8ed9; // joaat_lo("graphics")
pub const TITLE_GRAPHICS: u32 = 0x9a46_cdb1; // "Graphics"
pub const CAT_DEV: u32 = 0xea7b_6536; // joaat_lit("Dev")
pub const NAME_DEV: u32 = 0xa159_0312; // joaat_lo("dev")
pub const LAYOUT_DEFAULT: u32 = 0xe4df_46d5; // DEFAULT list layout

/// `boolDefault` value-conversion hash used by native On/Off toggle widgets.
const VCR_BOOL_DEFAULT: u32 = 0x471b_54f1;
/// `joaat_lit("Toggle")` — UI control template hash for `settings_list_item_toggle`.
const TYPE_TOGGLE: u32 = 0x21fd_55a2;

/// Synthetic label hashes assigned to untitled Advanced Graphics BOOLs and the
/// custom Dev tab / Developer Tools toggles.
const SYNTH_TITLE_MOTION_BLUR: u32 = 0x7100_0001;
const SYNTH_DESC_MOTION_BLUR: u32 = 0x7100_0002;
const SYNTH_TITLE_SHARPEN_ENABLED: u32 = 0x7100_0003;
const SYNTH_DESC_SHARPEN_ENABLED: u32 = 0x7100_0004;
const SYNTH_TITLE_WATER_SSR: u32 = 0x7100_0005;
const SYNTH_DESC_WATER_SSR: u32 = 0x7100_0006;
const SYNTH_TITLE_VOL_UNCLAMPED: u32 = 0x7100_0007;
const SYNTH_DESC_VOL_UNCLAMPED: u32 = 0x7100_0008;

pub const SYNTH_TITLE_DEV: u32 = 0x7100_0010;
const SYNTH_SEC_DEV_TOOLS: u32 = 0x7100_0011;
static ADDR_COND_ATTR_ID: AtomicUsize = AtomicUsize::new(0);
static ADDR_COUNT_SECTIONS: AtomicUsize = AtomicUsize::new(0);
static ADDR_GET_SECTION: AtomicUsize = AtomicUsize::new(0);
static ADDR_GROW_VEC: AtomicUsize = AtomicUsize::new(0);
static ADDR_TOGGLE_BASE_CTOR: AtomicUsize = AtomicUsize::new(0);
static ADDR_TOGGLE_VT1: AtomicUsize = AtomicUsize::new(0);
static ADDR_TOGGLE_VT2: AtomicUsize = AtomicUsize::new(0);
/// Cloned vtables for our custom native On/Off toggle widgets (populated in
/// [`apply`] from `PTR_FUN_1461c5f50` (10 slots) and `PTR_FUN_1461c5fa0` (14 slots)).
const VT0_SLOTS: usize = 10;
const VT9_SLOTS: usize = 14;
static CUSTOM_VT0: [AtomicUsize; VT0_SLOTS] = [const { AtomicUsize::new(0) }; VT0_SLOTS];
static CUSTOM_VT9: [AtomicUsize; VT9_SLOTS] = [const { AtomicUsize::new(0) }; VT9_SLOTS];

/// Case-sensitive JOAAT (`parMemberData.m_hash`) values of internal/PC-only
/// fields that have no title or unbounded ranges and should be hidden in the
/// native Graphics tab.
const HIDDEN_MEMBER_HASHES: &[u32] = &[
    0x091f_9f90, // video.uiOverlay (no Title)
    0x7c9e_4cac, // video.adapterIndex (unbounded UINT 0..u32::MAX)
    0xe666_7002, // video.outputIndex (unbounded UINT 0..u32::MAX)
    0xf4e9_3d4c, // advancedGraphics.textureStreamingQuality (no Title, 0..0 enum)
    0x0af3_377d, // advancedGraphics.lensFlaresScreenResDivExponent (no Title, unbounded INT)
    0xa8d2_e681, // advancedGraphics.pedMaxTextureQuality (no Title, 0..0 enum)
    0xb449_51e0, // advancedGraphics.pedPropMaxTextureQuality (no Title, 0..0 enum)
    0x6cba_1e7f, // advancedGraphics.imposterQuality (no Title, 0..0 enum)
    0xe63a_6729, // advancedGraphics.waterReflectionResX (no Title, unbounded INT)
    0xe071_5b97, // advancedGraphics.waterReflectionResY (no Title, unbounded INT)
];

/// Case-sensitive JOAAT (`parMemberData.m_hash`) values of useful untitled
/// `BOOL` fields in `advancedGraphics` that receive synthetic titles.
const SYNTH_TITLED_MEMBERS: &[(u32, u32, u32)] = &[
    (0x7d93_2e4b, SYNTH_TITLE_MOTION_BLUR, SYNTH_DESC_MOTION_BLUR), // motionBlur
    (
        0x9f90_65ee,
        SYNTH_TITLE_SHARPEN_ENABLED,
        SYNTH_DESC_SHARPEN_ENABLED,
    ), // sharpenEnabled
    (0x3140_9a4f, SYNTH_TITLE_WATER_SSR, SYNTH_DESC_WATER_SSR),     // waterReflectionSSR
    (
        0x8ac8_9895,
        SYNTH_TITLE_VOL_UNCLAMPED,
        SYNTH_DESC_VOL_UNCLAMPED,
    ), // volumetricsRaymarchResolutionUnclamped
];

/// Minimal `CTextEntry` vtable matching all five virtual slots called by
/// `FUN_14375d280` (`CText::TryGet`), `FUN_140c3f3e0` (`fwui` localized text),
/// and `FUN_140c3f6b0` (grammatical variant lookup).
#[repr(C)]
struct FakeTextEntryVtable {
    dtor: extern "system" fn(*const FakeTextEntry),
    get_text: extern "system" fn(*const FakeTextEntry, u8, *mut u8) -> u8,
    get_flag_10: extern "system" fn(*const FakeTextEntry) -> u8,
    get_flag_18: extern "system" fn(*const FakeTextEntry) -> u8,
    get_flag_20: extern "system" fn(*const FakeTextEntry) -> u8,
    get_flag_28: extern "system" fn(*const FakeTextEntry) -> u8,
}

#[repr(C)]
struct FakeTextEntry {
    vtable: &'static FakeTextEntryVtable,
    text: *const c_char,
}

// SAFETY: `FakeTextEntry` is immutable after construction and only points to
// `'static` NUL-terminated UTF-8 string literals and a `'static` vtable.
unsafe impl Sync for FakeTextEntry {}

extern "system" fn fake_dtor(_this: *const FakeTextEntry) {}

extern "system" fn fake_get_text(this: *const FakeTextEntry, _variant: u8, out_buf: *mut u8) -> u8 {
    if this.is_null() || out_buf.is_null() {
        return 0;
    }
    // SAFETY: Both `FUN_14375d280` and `FUN_140c3f3e0` pass a 32-byte
    // zero-initialized result buffer whose `const char*` text slot is at +0x18.
    unsafe {
        out_buf
            .add(0x18)
            .cast::<*const c_char>()
            .write((*this).text);
    }
    1
}

extern "system" fn fake_flag_zero(_this: *const FakeTextEntry) -> u8 {
    0
}

static FAKE_VTABLE: FakeTextEntryVtable = FakeTextEntryVtable {
    dtor: fake_dtor,
    get_text: fake_get_text,
    get_flag_10: fake_flag_zero,
    get_flag_18: fake_flag_zero,
    get_flag_20: fake_flag_zero,
    get_flag_28: fake_flag_zero,
};

struct TextItem {
    hash: u32,
    entry: FakeTextEntry,
}

const fn item(hash: u32, text: &'static [u8]) -> TextItem {
    assert!(
        !text.is_empty() && text[text.len() - 1] == 0,
        "text must be NUL-terminated"
    );
    TextItem {
        hash,
        entry: FakeTextEntry {
            vtable: &FAKE_VTABLE,
            text: text.as_ptr().cast(),
        },
    }
}

static TEXT_TABLE: &[TextItem] = &[
    // 0x00..0x0f
    item(0x0026_e7f8, "Качество поверхности воды.\0".as_bytes()), // waterQuality desc
    item(
        0x01f0_6877,
        "Поле зрения в транспорте от первого лица\0".as_bytes(),
    ), // cond 29 FP vehicle FOV
    item(
        0x0406_ae28,
        "Детализация материалов при смешивании поверхностей.\0".as_bytes(),
    ), // deepsurfaceQuality desc
    item(0x053f_8e3b, "Контактные тени\0".as_bytes()), // directionalScreenSpaceShadowQuality
    item(
        0x0612_7053,
        "Качество объёмного света в тумане и облаках.\0".as_bytes(),
    ), // volumetricsLightingQuality desc
    item(
        0x0651_dd7e,
        "Детализация рассеянного света и непрямых теней.\0".as_bytes(),
    ), // ambientLightingQuality desc
    item(
        0x07ba_ef5d,
        "Баланс качества изображения и быстродействия.\0".as_bytes(),
    ), // graphicsQualityPreset desc
    item(0x0a00_2f12, "Тени рельефа\0".as_bytes()),    // terrainShadowQuality
    item(
        0x0a18_1927,
        "Скорость движения камеры по вертикали.\0".as_bytes(),
    ), // cond 5 mouse look V desc
    item(0x0b25_dfcf, "Качество FSR\0".as_bytes()),    // fsrQuality
    item(0x0bd3_a384, "Освещение воды\0".as_bytes()),  // waterLightingQuality
    item(0x0bf6_1c5c, "Масштаб рендеринга\0".as_bytes()), // scalingMode
    item(
        0x0e57_fd01,
        "Детализация волн на поверхности воды.\0".as_bytes(),
    ), // waterSurfaceWaveSimQuality desc
    item(0x0f98_6bb4, "Тесселяция\0".as_bytes()),      // tessellation
    // 0x10..0x1f
    item(
        0x104a_c344,
        "Разрешение и детализация отражений в зеркалах.\0".as_bytes(),
    ), // mirrorQuality desc
    item(
        0x133d_df31,
        "Параллельное выполнение части вычислений на видеокарте.\0".as_bytes(),
    ), // asyncComputeEnabled desc
    item(0x1501_c237, "Солнечные тени с трассировкой\0".as_bytes()), // rtDirectionalShadows
    item(
        0x1551_c556,
        "Движение камеры при перекате от первого лица.\0".as_bytes(),
    ), // cond 29 combat roll desc
    item(
        0x156c_b7a1,
        "Вертикальная чувствительность мыши при прицеливании.\0".as_bytes(),
    ), // cond 5 mouse aim V desc
    item(0x17ff_61df, "Точность освещения частиц.\0".as_bytes()),    // particleLightingQuality desc
    item(0x1861_e5a6, "Целевая частота кадров\0".as_bytes()),        // desiredFPS
    item(0x18ec_72d6, "Выбор экрана для игры.\0".as_bytes()),        // outputIndex desc
    item(0x1968_611c, "Управление от первого лица\0".as_bytes()),    // cond 29 FP control scheme
    item(0x19c1_ad65, "Анизотропная фильтрация\0".as_bytes()),       // anisotropicFiltering
    item(0x1a2c_3409, "Особые\0".as_bytes()),                        // QualityEnum[5]
    item(
        0x1c34_418e,
        "Качество глобального освещения в реальном времени.\0".as_bytes(),
    ), // globalIlluminationQuality desc
    item(0x1e97_cf85, "Резкость FSR\0".as_bytes()),                  // fsrSharpen
    // 0x20..0x2f
    item(0x207c_42a3, "Пропускание света\0".as_bytes()), // cond 29 auto-level desc
    item(0x21ea_1218, "Тени травы\0".as_bytes()),        // alphaTransmission
    item(
        0x2282_abf1,
        "Автоматическое выравнивание камеры при ходьбе.\0".as_bytes(),
    ), // shadowGrassShadows
    item(
        0x2468_2e0b,
        "Повышает детализацию геометрии деревьев.\0".as_bytes(),
    ), // treeTessellationEnabled desc
    item(0x24cb_1f6c, "Отражения на воде\0".as_bytes()), // waterReflectionQuality
    item(0x24e6_fd43, "Локальные тени с трассировкой\0".as_bytes()), // rtLocalShadows
    item(0x28a4_3c76, "Видео\0".as_bytes()),             // Section: Video
    item(
        0x29c3_9892,
        "Удлиняет тени на восходе и закате.\0".as_bytes(),
    ), // shadowLongShadows desc
    item(0x29cb_2e71, "Модели повреждений\0".as_bytes()), // damageModelsEnabled
    item(0x2aa5_adda, "Дальность травы\0".as_bytes()),   // grassLod
    item(
        0x2e08_b6ee,
        "Разрешение изображения в полноэкранном режиме.\0".as_bytes(),
    ), // resolutionFullscreen desc
    item(
        0x2fe9_195e,
        "Разрешение теней от местных источников света.\0".as_bytes(),
    ), // localShadowQuality desc
    // 0x30..0x3f
    item(0x328d_c9f4, "Качество BVH\0".as_bytes()), // bvhQuality
    item(0x32ac_bb73, "Материалы поверхностей\0".as_bytes()), // deepsurfaceQuality
    item(
        0x33b7_0478,
        "Покачивание камеры в ритме шагов.\0".as_bytes(),
    ), // cond 29 head bob desc
    item(
        0x3591_e44e,
        "Качество тумана, облаков и атмосферных эффектов.\0".as_bytes(),
    ), // volumetricsQuality desc
    item(
        0x3a79_f82a,
        "Дальность детального отображения объектов.\0".as_bytes(),
    ), // lodScale desc
    item(0x3df5_6743, "Преломление света в воде\0".as_bytes()), // waterRefractionQuality
    item(0x3e8c_994e, "Качество волос\0".as_bytes()), // hairQuality
    item(0x3f5a_ef60, "Покачивание камеры\0".as_bytes()), // cond 29 FP head bob
    item(0x3fd4_5547, "Качество освещения\0".as_bytes()), // lightingQuality
    // 0x40..0x4f
    item(
        0x4075_6049,
        "Скорость движения камеры по горизонтали.\0".as_bytes(),
    ), // cond 5 mouse look H desc
    item(0x41f7_2f8c, "Тени на частицах и от них.\0".as_bytes()), // shadowParticleShadows desc
    item(
        0x4228_4d54,
        "Сохраняет вид от первого лица при падениях.\0".as_bytes(),
    ), // cond 29 ragdoll desc
    item(0x4399_8925, "Тройная буферизация\0".as_bytes()),        // tripleBuffered
    item(0x479c_9364, "Детализация транспорта\0".as_bytes()),     // vehicleLodBias
    item(
        0x4823_f6ea,
        "Угол обзора при ходьбе от первого лица.\0".as_bytes(),
    ), // cond 29 FP on-foot FOV desc
    item(0x4b91_c0f1, "Моделирование волн\0".as_bytes()),         // waterSurfaceWaveSimQuality
    item(
        0x4c71_6b1d,
        "Качество прямого и динамического освещения.\0".as_bytes(),
    ), // lightingQuality desc
    item(
        0x4cad_0abe,
        "Точность физики отдельных прядей волос.\0".as_bytes(),
    ), // hairSimulationQuality desc
    item(
        0x4cc0_bc67,
        "Расстояние, на котором меняется детализация транспорта.\0".as_bytes(),
    ), // vehicleLodBias desc
    item(0x4d02_1b51, "Освещение частиц\0".as_bytes()),           // particleLightingQuality
    item(
        0x4d14_a412,
        "Качество отражений на поверхности воды.\0".as_bytes(),
    ), // waterReflectionQuality desc
    item(
        0x4e4c_6a04,
        "Рассеивание света в коже и полупрозрачных материалах.\0".as_bytes(),
    ), // subsurfaceScatterQuality desc
    // 0x50..0x5f
    item(0x50a5_e9c8, "Ультра\0".as_bytes()), // QualityEnum[3]
    item(0x51b0_58b3, "Монитор\0".as_bytes()), // outputIndex
    item(0x544b_440f, "Качество частиц\0".as_bytes()), // particleQuality
    item(0x56b9_4203, "Задержка центрирования камеры\0".as_bytes()), // cond 29 FP auto-center
    item(0x588b_587f, "Глобальное освещение\0".as_bytes()), // globalIlluminationQuality
    item(
        0x58c6_a7b7,
        "Детализация рельефа на плоских поверхностях.\0".as_bytes(),
    ), // POMQuality desc
    item(
        0x5c7b_b3e9,
        "Качество прорисовки волос персонажей.\0".as_bytes(),
    ), // hairQuality desc
    item(0x5c98_9df7, "Средние\0".as_bytes()), // QualityEnum[1]
    // 0x60..0x6f
    item(0x601b_87d8, "Рельефные текстуры\0".as_bytes()), // POMQuality
    item(
        0x64b6_7320,
        "Детализация теней в местах соприкосновения объектов.\0".as_bytes(),
    ), // directionalScreenSpaceShadowQuality desc
    item(0x6834_d987, "Тени частиц\0".as_bytes()),        // shadowParticleShadows
    item(0x6896_de76, "Рассеянный свет\0".as_bytes()),    // ambientLightingQuality
    item(
        0x690e_11f7,
        "Синхронизация кадров с частотой обновления монитора.\0".as_bytes(),
    ), // vSync desc
    item(
        0x6aba_c474,
        "Детализация геометрии и материалов ландшафта.\0".as_bytes(),
    ), // terrainQuality desc
    item(0x6bf1_43e4, "Частота обновления\0".as_bytes()), // refreshRate
    // 0x70..0x7f
    item(0x70a9_f115, "Рассеивание света в воде.\0".as_bytes()), // waterLightingQuality desc
    SYNTH_ITEM_71000001,
    SYNTH_ITEM_71000002,
    SYNTH_ITEM_71000003,
    SYNTH_ITEM_71000004,
    SYNTH_ITEM_71000005,
    SYNTH_ITEM_71000006,
    SYNTH_ITEM_71000007,
    SYNTH_ITEM_71000008,
    SYNTH_ITEM_71000010,
    SYNTH_ITEM_71000011,
    item(0x7100_0020, "Схема и назначение клавиш\0".as_bytes()),
    item(
        0x7100_0021,
        "Показать раскладку клавиатуры и мыши. Выберите действие и нажмите новую клавишу.\0"
            .as_bytes(),
    ),
    item(0x7100_0022, "Параметры графики ПК\0".as_bytes()),
    item(
        0x7100_0023,
        "Разрешение, режим экрана, пресеты, видеопамять, сглаживание и генерация кадров.\0"
            .as_bytes(),
    ),
    item(0x7100_0024, "Инверсия мыши по вертикали\0".as_bytes()),
    item(
        0x7100_0025,
        "Поменять направление вертикального движения мыши.\0".as_bytes(),
    ),
    item(
        0x7100_0026,
        "Управление транспортом с клавиатуры\0".as_bytes(),
    ),
    item(
        0x7100_0027,
        "Использовать клавиши движения для управления транспортом.\0".as_bytes(),
    ),
    item(0x7100_0028, "Снижать нагрузку в фоне\0".as_bytes()),
    item(
        0x7100_0029,
        "Ограничивать частоту до 15 кадров в секунду после переключения в другое окно.\0"
            .as_bytes(),
    ),
    item(0x7100_002a, "Сейчас от первого лица\0".as_bytes()),
    item(
        0x7100_002b,
        "Текущий вид камеры. Выкл. означает вид от третьего лица. Клавиша V доступна в обоих режимах.\0".as_bytes(),
    ),
    item(
        0x713d_c7eb,
        "Детализация теней от солнца и луны.\0".as_bytes(),
    ), // directionalShadowQuality desc
    item(0x727f_c65c, "Качество графики\0".as_bytes()), // graphicsQualityPreset
    item(0x73c2_58a0, "Мягкие тени\0".as_bytes()),      // shadowSoftShadows
    item(
        0x7444_526c,
        "Качество теней удалённого рельефа.\0".as_bytes(),
    ), // worldHeightShadowQuality desc
    item(0x75c7_0485, "Объёмное рассеивание\0".as_bytes()), // scatteringVolumeQuality
    item(
        0x75f8_0ed6,
        "Объём видеопамяти для прорисовки прядей волос.\0".as_bytes(),
    ), // hairGpuMemoryBudget desc
    item(0x78f7_6acc, "Качество текстур\0".as_bytes()), // textureQuality
    item(0x7913_3599, "Камера при падении\0".as_bytes()), // cond 29 FP ragdoll
    item(0x79fb_2767, "Качество меха\0".as_bytes()),    // furDisplayQuality
    item(
        0x7cc2_c84b,
        "Поведение камеры от первого лица под водой.\0".as_bytes(),
    ), // cond 29 underwater desc
    item(0x7eb7_28dd, "Трассировка дальних теней\0".as_bytes()), // rtLODLightShadows
    // 0x80..0x8f
    item(0x82cb_a269, "Локальные тени\0".as_bytes()), // localShadowQuality
    item(0x8916_3eb1, "Тени от солнца\0".as_bytes()), // directionalShadowQuality
    item(0x893e_9ed3, "Объёмные эффекты\0".as_bytes()), // volumetricsQuality
    item(
        0x8956_da84,
        "Детализация геометрии водной поверхности.\0".as_bytes(),
    ), // waterTessellationQuality desc
    item(0x8a44_6cc3, "Точность объёмных эффектов\0".as_bytes()), // volumetricsRaymarchQuality
    item(0x8d01_bf56, "Сглаживание контуров на карте.\0".as_bytes()), // mapMSAA desc
    item(0x8df8_8222, "Физика волос\0".as_bytes()),   // hairSimulationQuality
    item(0x8ef0_e277, "Динамические тени с трассировкой\0".as_bytes()), // rtDynamicShadows
    // 0x90..0x9f
    item(0x9016_bdb5, "Качество временного сглаживания.\0".as_bytes()), // taa desc
    item(0x949a_6d1e, "Сглаживание TAA\0".as_bytes()),                  // taa
    item(0x965f_44b5, "Плотность и детализация частиц.\0".as_bytes()),  // particleQuality desc
    item(
        0x975c_4ddd,
        "Выбор частоты обновления в полноэкранном режиме.\0".as_bytes(),
    ), // refreshRate desc
    item(0x9781_55a1, "Сглаживание карты MSAA\0".as_bytes()),           // mapMSAA
    item(0x9a2d_44bb, "Выравнивание камеры\0".as_bytes()),              // cond 29 FP auto-level
    item(0x9a46_cdb1, "Графика\0".as_bytes()),                          // Tab & Section: Graphics
    item(0x9c1c_c48d, "Высокие\0".as_bytes()),                          // QualityEnum[2]
    item(0x9c47_ea42, "Качество ландшафта\0".as_bytes()),               // terrainQuality
    item(
        0x9d5c_3548,
        "Цветные тени под полупрозрачными поверхностями.\0".as_bytes(),
    ), // shadowAlphaTintedShadows desc
    item(
        0x9e79_b35c,
        "Дополнительное разбиение геометрии поверхностей.\0".as_bytes(),
    ), // tessellation desc
    item(0x9fc8_6f40, "Интенсивность резкости\0".as_bytes()),           // sharpenIntensity
    // 0xa0..0xaf
    item(
        0xa0c6_63f9,
        "Кривая отклика при движении камеры.\0".as_bytes(),
    ), // cond 29 aim response curve desc
    item(
        0xa16c_8c72,
        "Детальная деформация и отображение повреждений.\0".as_bytes(),
    ), // damageModelsEnabled desc
    item(0xa178_3cb0, "Тесселяция деревьев\0".as_bytes()), // treeTessellationEnabled
    item(0xa7f0_9a54, "Сложность расчёта физики воды.\0".as_bytes()), // waterSimulationQuality desc
    item(
        0xaa79_3d00,
        "Тени от листвы и прозрачных участков текстур.\0".as_bytes(),
    ), // shadowAlphaShadowQuality desc
    item(0xaadb_87cf, "Объёмное освещение\0".as_bytes()),  // volumetricsLightingQuality
    item(0xac7d_ca88, "Тени дальнего рельефа\0".as_bytes()), // worldHeightShadowQuality
    item(
        0xaf06_fc15,
        "Детализация теней травы и низкой растительности.\0".as_bytes(),
    ), // shadowGrassShadows desc
    // 0xb0..0xbf
    item(0xb287_b54a, "Разрешение экрана\0".as_bytes()), // resolutionFullscreen
    item(
        0xb520_3db4,
        "Сглаживание границ теней и полутеней.\0".as_bytes(),
    ), // shadowSoftShadows desc
    item(0xb95f_c799, "Дальность прорисовки\0".as_bytes()), // lodScale
    item(0xb96b_da6d, "Качество зеркал\0".as_bytes()),   // mirrorQuality
    item(0xba2b_2657, "Детализация деревьев\0".as_bytes()), // treeQuality
    item(
        0xbc82_3ad0,
        "Чёткость текстур, расположенных под углом к камере.\0".as_bytes(),
    ), // anisotropicFiltering desc
    item(
        0xbed6_0833,
        "Детализация меха на животных и одежде.\0".as_bytes(),
    ), // furDisplayQuality desc
    // 0xc0..0xcf
    item(
        0xc01f_7b03,
        "Угол обзора в транспорте от первого лица.\0".as_bytes(),
    ), // cond 29 FP vehicle FOV desc
    item(0xc43d_3b9f, "Качество воды\0".as_bytes()), // waterQuality
    item(
        0xc463_1129,
        "Соотношение внутреннего и выходного разрешения.\0".as_bytes(),
    ), // scalingMode desc
    item(0xc527_c1e7, "Декали\0".as_bytes()),        // decalQuality
    item(0xc750_6fee, "Свои\0".as_bytes()),          // QualityEnum[4]
    item(0xc7a6_d2dd, "Перекаты от первого лица\0".as_bytes()), // cond 29 FP combat roll
    item(0xca83_aa05, "Тесселяция воды\0".as_bytes()), // waterTessellationQuality
    item(
        0xcb87_dff1,
        "Детализация структуры геометрии для трассировки лучей.\0".as_bytes(),
    ), // bvhQuality desc
    item(
        0xcd5e_3071,
        "Горизонтальная чувствительность мыши при прицеливании.\0".as_bytes(),
    ), // cond 5 mouse aim H desc
    item(0xcd67_6af6, "Качество отражений\0".as_bytes()), // reflectionQuality
    item(
        0xcf76_9761,
        "Точность преломления света под водой.\0".as_bytes(),
    ), // waterRefractionQuality desc
    // 0xd0..0xdf
    item(
        0xd06f_3e3c,
        "Использование трёх буферов кадров.\0".as_bytes(),
    ), // tripleBuffered desc
    item(
        0xd196_8c6c,
        "Разрешение объёмного рассеивания света.\0".as_bytes(),
    ), // scatteringVolumeQuality desc
    item(0xd1cc_b6de, "Асинхронные вычисления\0".as_bytes()), // asyncComputeEnabled
    item(0xd4f7_38df, "Низкие\0".as_bytes()),                 // QualityEnum[0]
    item(0xd562_56b3, "Выбор видеокарты для игры.\0".as_bytes()), // adapterIndex desc
    item(0xd5c4_a187, "Физика воды\0".as_bytes()),            // waterSimulationQuality
    item(
        0xd683_24f2,
        "Число шагов при прорисовке объёмных эффектов.\0".as_bytes(),
    ), // volumetricsRaymarchQuality desc
    item(
        0xd822_7d6b,
        "Интенсивность повышения резкости изображения.\0".as_bytes(),
    ), // sharpenIntensity desc
    item(
        0xd933_1a9f,
        "Целевая частота для динамического разрешения.\0".as_bytes(),
    ), // desiredFPS desc
    item(0xd95a_c7f9, "Поле зрения пешком\0".as_bytes()),     // cond 29 FP on-foot FOV
    item(0xda15_102a, "Режим масштабирования AMD FSR.\0".as_bytes()), // fsrQuality desc
    item(
        0xdb35_8169,
        "Детализация собственных теней ландшафта.\0".as_bytes(),
    ), // terrainShadowQuality desc
    item(
        0xdbb5_0da8,
        "Плотность декалей и расстояние их видимости.\0".as_bytes(),
    ), // decalQuality desc
    // 0xe0..0xef
    item(0xe017_741f, "Вид от третьего лица в укрытии.\0".as_bytes()), // cond 29 FP cover desc
    item(0xe0b5_f504, "Тени прозрачных текстур\0".as_bytes()),         // shadowAlphaShadowQuality
    item(0xe0fd_16f8, "Длинные тени\0".as_bytes()),                    // shadowLongShadows
    item(0xe195_934b, "Дополнительная графика\0".as_bytes()),          // Section: Advanced Graphics
    item(
        0xe2fa_d124,
        "Скорость возврата камеры к центру.\0".as_bytes(),
    ), // cond 29 auto-center desc
    item(0xe79c_3f8f, "Цветные тени\0".as_bytes()),                    // shadowAlphaTintedShadows
    item(
        0xe8f5_471e,
        "Качество отражений окружения и отражений с трассировкой.\0".as_bytes(),
    ), // reflectionQuality desc
    item(0xee79_4b6c, "Дальность и плотность травы.\0".as_bytes()),    // grassLod desc
    item(0xefd8_009a, "Вид в укрытии\0".as_bytes()), // cond 29 FP third-person cover
    // 0xf0..0xff
    item(
        0xf3ad_0f6f,
        "Разрешение и детализация подгружаемых текстур.\0".as_bytes(),
    ), // textureQuality desc
    item(
        0xf45e_fb84,
        "Интенсивность фильтра резкости AMD FSR.\0".as_bytes(),
    ), // fsrSharpen desc
    item(0xf77d_32f9, "Видеопамять для волос\0".as_bytes()), // hairGpuMemoryBudget
    item(0xfa0f_3db5, "Подповерхностное рассеивание\0".as_bytes()), // subsurfaceScatterQuality
    item(0xfb0e_70c2, "Вертикальная синхронизация\0".as_bytes()), // vSync
    item(0xff7f_05de, "Видеокарта\0".as_bytes()),            // adapterIndex
    item(
        0xffeb_863e,
        "Плотность листвы и детализация деревьев.\0".as_bytes(),
    ), // treeQuality desc
];

const SYNTH_ITEM_71000001: TextItem =
    item(SYNTH_TITLE_MOTION_BLUR, "Размытие в движении\0".as_bytes());
const SYNTH_ITEM_71000002: TextItem = item(
    SYNTH_DESC_MOTION_BLUR,
    "Размытие при движении камеры и объектов.\0".as_bytes(),
);
const SYNTH_ITEM_71000003: TextItem = item(
    SYNTH_TITLE_SHARPEN_ENABLED,
    "Повышение резкости\0".as_bytes(),
);
const SYNTH_ITEM_71000004: TextItem = item(
    SYNTH_DESC_SHARPEN_ENABLED,
    "Фильтр повышения резкости итогового изображения.\0".as_bytes(),
);
const SYNTH_ITEM_71000005: TextItem = item(
    SYNTH_TITLE_WATER_SSR,
    "Экранные отражения на воде\0".as_bytes(),
);
const SYNTH_ITEM_71000006: TextItem = item(
    SYNTH_DESC_WATER_SSR,
    "Отражения на воде по данным видимой части сцены.\0".as_bytes(),
);
const SYNTH_ITEM_71000007: TextItem = item(
    SYNTH_TITLE_VOL_UNCLAMPED,
    "Разрешение объёмных эффектов\0".as_bytes(),
);
const SYNTH_ITEM_71000008: TextItem = item(
    SYNTH_DESC_VOL_UNCLAMPED,
    "Снимает ограничение разрешения объёмных эффектов.\0".as_bytes(),
);
const SYNTH_ITEM_71000010: TextItem = item(SYNTH_TITLE_DEV, "Управление ПК\0".as_bytes());
const SYNTH_ITEM_71000011: TextItem = item(SYNTH_SEC_DEV_TOOLS, "Параметры ПК\0".as_bytes());
pub extern "system" fn text_entry_fallback(hash: u32) -> *const u8 {
    match TEXT_TABLE.binary_search_by_key(&hash, |it| it.hash) {
        Ok(idx) => std::ptr::from_ref(&TEXT_TABLE[idx].entry).cast(),
        Err(_) => std::ptr::null(),
    }
}

#[derive(Copy, Clone)]
#[repr(u8)]
enum ToggleKind {
    Invert = 3,
    Drive,
    Background,
    FirstPerson,
}
/// Heap-allocated native settings On/Off toggle widget matching the layout of
/// `FUN_14239f700` (bytes `0x00..0x55`) plus our [`ToggleKind`] tag at `+0x60`.
#[repr(C, align(16))]
struct CustomToggleWidget {
    raw: [u8; 0x60],
    kind: u8,
    _pad: [u8; 15],
}

extern "system" fn custom_toggle_dtor_vt0(this: *mut u8, delete_flag: i32) -> *mut u8 {
    if !this.is_null() && delete_flag != 0 {
        // SAFETY: `this` was allocated via `Box::into_raw(Box::new(CustomToggleWidget { .. }))`.
        unsafe {
            drop(Box::from_raw(this.cast::<CustomToggleWidget>()));
        }
    }
    this
}

extern "system" fn custom_toggle_dtor_vt9(this_plus_48: *mut u8, delete_flag: i32) -> *mut u8 {
    if this_plus_48.is_null() {
        return std::ptr::null_mut();
    }
    // SAFETY: `vt9` lives at offset `+0x48` inside `CustomToggleWidget`.
    let base = unsafe { this_plus_48.sub(0x48) };
    custom_toggle_dtor_vt0(base, delete_flag)
}

extern "system" fn custom_toggle_is_visible(this: *mut u8) -> u32 {
    if !this.is_null() {
        // SAFETY: `+0x38` is the widget visibility state byte (`0` = visible & enabled).
        unsafe {
            this.add(0x38).write(0);
        }
    }
    1
}

extern "system" fn custom_toggle_on_changed(
    this_plus_48: *mut u8,
    _a2: usize,
    _a3: usize,
    val_ptr: *const u8,
) {
    if this_plus_48.is_null() || val_ptr.is_null() {
        return;
    }
    // SAFETY: `vt9` lives at `+0x48`, `bool` value lives at `+0x54` (`this_plus_48 + 0x0c`),
    // and our `ToggleKind` tag lives at `+0x60` (`this_plus_48 + 0x18`).
    unsafe {
        if val_ptr != this_plus_48.add(0x0c) {
            return;
        }
        let enabled = *val_ptr != 0;
        let kind = *this_plus_48.add(0x18);

        match kind {
            3 => {
                if let Err(e) = mnk::set_invert_y(enabled) {
                    tracing::warn!(%e,"IV invert save")
                }
            }
            4 => {
                if let Err(e) = mnk::set_keyboard_driving(enabled) {
                    tracing::warn!(%e,"IV driving save")
                }
            }
            5 => larp_gpu::frame::set_background_limit(if enabled { 15 } else { 0 }),
            6 => {
                OPEN.store(if enabled { 3 } else { 4 }, Ordering::Release);
            }
            _ => return,
        }
        tracing::info!(kind, enabled, "Project IV native option");
    }
}
/// Allocates and initializes a native On/Off toggle widget (`TYPE_TOGGLE`)
/// backed by our cloned `CUSTOM_VT0` / `CUSTOM_VT9` vtables.
///
/// # Safety
/// `ADDR_TOGGLE_BASE_CTOR`, `ADDR_TOGGLE_VT1`, `ADDR_TOGGLE_VT2`, `CUSTOM_VT0`,
/// and `CUSTOM_VT9` must have been initialized by [`apply`].
unsafe fn make_custom_toggle(
    title_hash: u32,
    desc_hash: u32,
    initial: bool,
    kind: ToggleKind,
) -> *mut u8 {
    type BaseCtor =
        unsafe extern "system" fn(*mut u8, *const u32, u32, u32, u32, u8, u8, u8, u8, u32);
    let base_ctor_addr = ADDR_TOGGLE_BASE_CTOR.load(Ordering::Acquire);
    let vt1 = ADDR_TOGGLE_VT1.load(Ordering::Acquire);
    let vt2 = ADDR_TOGGLE_VT2.load(Ordering::Acquire);
    if base_ctor_addr == 0 {
        return std::ptr::null_mut();
    }

    let boxed = Box::new(CustomToggleWidget {
        raw: [0u8; 0x60],
        kind: kind as u8,
        _pad: [0u8; 15],
    });
    let ptr = Box::into_raw(boxed).cast::<u8>();

    // SAFETY: `ptr` points to a fresh zeroed `CustomToggleWidget` and
    // `base_ctor_addr` is `FUN_14239ef50`. Passing `TYPE_TOGGLE` (`0x21fd55a2`)
    // selects `settings_list_item_toggle` (clean On/Off switch).
    unsafe {
        let ctor: BaseCtor = std::mem::transmute(base_ctor_addr);
        let template_id = TYPE_TOGGLE;
        ctor(ptr, &template_id, title_hash, desc_hash, 0, 0, 0, 0, 0, 0);
        ptr.cast::<usize>().write(CUSTOM_VT0.as_ptr() as usize);
        ptr.add(0x08).cast::<usize>().write(vt1);
        ptr.add(0x10).cast::<usize>().write(vt2);
        ptr.add(0x48)
            .cast::<usize>()
            .write(CUSTOM_VT9.as_ptr() as usize);
        ptr.add(0x50).cast::<u32>().write(VCR_BOOL_DEFAULT);
        ptr.add(0x54).write(u8::from(initial));

        // Match `FUN_14239d470` Account widget initialization: call vt0[7] (+0x38) and vt0[8] (+0x40).
        let vt0_slot7 = CUSTOM_VT0[7].load(Ordering::Acquire);
        if vt0_slot7 != 0 {
            let fn7: unsafe extern "system" fn(*mut u8) = std::mem::transmute(vt0_slot7);
            fn7(ptr);
        }
        let vt0_slot8 = CUSTOM_VT0[8].load(Ordering::Acquire);
        if vt0_slot8 != 0 {
            let fn8: unsafe extern "system" fn(*mut u8) -> u32 = std::mem::transmute(vt0_slot8);
            fn8(ptr);
        }
    }
    ptr
}

/// Appends `widget` to a settings section's `atArray<Widget*>` (`[cap, len, ptr]`),
/// growing it via `FUN_1422be480` when full.
///
/// # Safety
/// `section` must be a valid settings section returned by `FUN_14239e120`.
unsafe fn push_section_widget(section: *mut u8, widget: *mut u8) {
    type GrowVec = unsafe extern "system" fn(*mut u8, u32);
    if section.is_null() || widget.is_null() {
        return;
    }
    // SAFETY: `section` starts with `{ cap: u32, len: u32, ptr: *mut *mut u8 }`
    // matching `FUN_14239d470`.
    unsafe {
        let cap = section.cast::<u32>().read();
        let mut len = section.add(4).cast::<u32>().read();
        if len == cap {
            let grow_addr = ADDR_GROW_VEC.load(Ordering::Acquire);
            if grow_addr == 0 {
                return;
            }
            let grow: GrowVec = std::mem::transmute(grow_addr);
            let add = if len > 1 { len >> 1 } else { 1 };
            grow(section, len.saturating_add(add));
            len = section.add(4).cast::<u32>().read();
        }

        let capacity = section.cast::<u32>().read();
        let data = section.add(8).cast::<*mut *mut u8>().read();
        if data.is_null() || len >= capacity {
            custom_toggle_dtor_vt0(widget, 1);
            return;
        }
        data.add(len as usize).write(widget);
        section.add(4).cast::<u32>().write(len + 1);
    }
}
/// Add the PC rows before the title sorts and counts the settings sections.
///
/// # Safety
/// `this` and `out_count` must be valid pointers passed by `FUN_14239d470`.
pub unsafe extern "system" fn dev_tab_populate_and_count(
    this: *mut u8,
    out_count: *mut i32,
) -> i32 {
    type CountSections = unsafe extern "system" fn(*mut u8, *mut i32) -> i32;
    type GetSection = unsafe extern "system" fn(*mut u8, *const [u32; 2]) -> *mut u8;

    let count_addr = ADDR_COUNT_SECTIONS.load(Ordering::Acquire);
    if count_addr == 0 {
        return 0;
    }
    // SAFETY: `this + 0x22c` holds the active settings category ID stored by `FUN_14239d470`.
    unsafe {
        let category = if this.is_null() {
            0
        } else {
            this.add(0x22c).cast::<u32>().read()
        };
        tracing::info!(
            category = format_args!("{category:08x}"),
            "Project IV native settings category"
        );
        // A tab may be populated twice. Changing the active input device
        // has no effect on navigation. On the controller scheme use the game's
        // own pad diagram and prompts; the host editor has its own category.
        SCHEME.store(category == 0x1b24_3adf, Ordering::Relaxed);
        static LAST_CATEGORY: std::sync::atomic::AtomicU32 = std::sync::atomic::AtomicU32::new(0);
        let fresh = LAST_CATEGORY.swap(category, Ordering::AcqRel) != category
            || !SCHEME_VISITED.load(Ordering::Acquire);
        SCHEME_VISITED.store(true, Ordering::Release);
        if fresh && std::env::var("PROJECT_IV_AUTO_KEYS").as_deref() != Ok("0") {
            match category {
                CAT_DEV => OPEN.store(1, Ordering::Release),
                CAT_GRAPHICS => OPEN.store(2, Ordering::Release),
                _ if larp_gpu::overlay::pc::active() => {
                    let _ = OPEN.compare_exchange(0, 6, Ordering::AcqRel, Ordering::Relaxed);
                }
                _ => {}
            }
        }
        if category == CAT_DEV {
            let get_sec_addr = ADDR_GET_SECTION.load(Ordering::Acquire);
            if get_sec_addr != 0 {
                let get_sec: GetSection = std::mem::transmute(get_sec_addr);
                let sec_info = [SYNTH_SEC_DEV_TOOLS, 0u32];
                let section = get_sec(this, &sec_info);
                if !section.is_null() {
                    for (n, (kind, on)) in [
                        (ToggleKind::Invert, mnk::invert_y()),
                        (ToggleKind::Drive, mnk::keyboard_driving_setting()),
                        (
                            ToggleKind::Background,
                            larp_gpu::frame::background_limit() != 0,
                        ),
                        (ToggleKind::FirstPerson, crate::firstperson::on()),
                    ]
                    .into_iter()
                    .enumerate()
                    {
                        let id = 0x7100_0024 + 2 * n as u32;
                        push_section_widget(section, make_custom_toggle(id, id + 1, on, kind));
                    }
                    tracing::info!("Project IV: populated native PC settings");
                }
            }
        }
        let count_fn: CountSections = std::mem::transmute(count_addr);
        count_fn(this, out_count)
    }
}
/// Returns:
/// - `0` to hide the widget immediately (`*(widget + 0x38) = 2`, fn returns `0`).
/// - `1` to continue to the title's normal visibility evaluator.
/// - `2` to force the widget visible & enabled (`*(widget + 0x38) = 0`, fn returns `1`).
///
/// # Safety
/// `widget` must be either null or a valid writable settings widget struct
/// matching the title's `FUN_1423a36d0` layout.
pub unsafe extern "system" fn widget_vis_filter(widget: *mut u8) -> u8 {
    if widget.is_null() {
        return 1;
    }
    // SAFETY: `widget` is the settings item passed to `FUN_1423a36d0`.
    // `+0x40` holds `parMember*` (or NULL); `*(parMember + 8)` holds
    // `parMemberData*`, whose case-sensitive JOAAT field hash is at `+0x18`
    // and whose `parAttributeList*` is at `+0x00`.
    unsafe {
        let par_member = widget.add(0x40).cast::<*const u8>().read();
        let attr_list: *const *const usize = if !par_member.is_null() {
            let member_data = par_member.add(8).cast::<*const u8>().read();
            if !member_data.is_null() {
                let m_hash = member_data.add(0x18).cast::<u32>().read();
                if HIDDEN_MEMBER_HASHES.contains(&m_hash) {
                    widget.add(0x38).write(2);
                    return 0;
                }
                let title_ptr = widget.add(0x1c).cast::<u32>();
                if title_ptr.read() == 0 {
                    for &(target_hash, synth_title, synth_desc) in SYNTH_TITLED_MEMBERS {
                        if m_hash == target_hash {
                            title_ptr.write(synth_title);
                            widget.add(0x20).cast::<u32>().write(synth_desc);
                            break;
                        }
                    }
                }
                member_data.cast::<*const *const usize>().read()
            } else {
                std::ptr::null()
            }
        } else {
            let alt = widget.add(0x48).cast::<*const u8>().read();
            if !alt.is_null() {
                alt.add(0x10).cast::<*const *const usize>().read()
            } else {
                std::ptr::null()
            }
        };

        // Check `DAT_1498cbba0` visibility condition `[en_cond, en_exp, vis_cond, vis_exp]`
        // to unlock console-hidden Mouse (cond 5, exp 1), First-Person (cond 29, exp 1),
        // and in-game HDR toggle (cond 19, exp 1) without hiding Controller items.
        let cond_id_ptr = ADDR_COND_ATTR_ID.load(Ordering::Acquire) as *const u32;
        if !attr_list.is_null() && !cond_id_ptr.is_null() {
            let vtable = *attr_list;
            if !vtable.is_null() {
                let get_attr_addr = *vtable.add(1);
                if get_attr_addr != 0 {
                    type GetAttr =
                        unsafe extern "system" fn(*const *const usize, u32) -> *const [u8; 4];
                    let get_attr: GetAttr = std::mem::transmute(get_attr_addr);
                    let cond_ptr = get_attr(attr_list, *cond_id_ptr);
                    if !cond_ptr.is_null() {
                        let [en_cond, _en_exp, vis_cond, vis_exp] = *cond_ptr;
                        if en_cond == 0 && vis_exp == 1 && matches!(vis_cond, 5 | 19) {
                            widget.add(0x38).write(0);
                            return 2;
                        }
                    }
                }
            }
        }
    }
    1
}

/// First 8 bytes of `FUN_1437580d0`: `push r15 ; push r14 ; push r13 ; push r12`.
pub const TEXT_PROLOGUE: [u8; 8] = [0x41, 0x57, 0x41, 0x56, 0x41, 0x55, 0x41, 0x54];

/// First 9 bytes of `FUN_1423a36d0`: `push r14 ; push rsi ; push rdi ; push rbx ; sub rsp, 28h`.
pub const VIS_PROLOGUE: [u8; 9] = [0x41, 0x56, 0x56, 0x57, 0x53, 0x48, 0x83, 0xec, 0x28];

/// Where all hook sites and runtime helper addresses live in the title image.
pub struct Layout {
    /// Start of the Display tab registration sequence inside `FUN_1423a5590`.
    pub display_setup_at: usize,
    pub display_setup_bytes: &'static [u8],
    /// Offset of the 5-byte `call FUN_1423a5790` inside `display_setup_bytes`.
    pub display_call_offset: usize,
    /// Target of that `call` (`FUN_1423a5790`, register category tab).
    pub register_tab_at: usize,

    /// Central text-entry lookup (`FUN_1437580d0`) and its leading bytes.
    pub text_lookup_at: usize,
    pub text_lookup_head: &'static [u8],

    /// Widget visibility evaluator (`FUN_1423a36d0`) and its leading bytes.
    pub vis_check_at: usize,
    pub vis_check_head: &'static [u8],
    /// Global `DAT_1498cbba0` (visibility condition attribute hash ID).
    pub cond_attr_id_at: usize,

    /// `call FUN_14239e0a0` inside `FUN_14239d470` (Dev tab custom toggles).
    pub dev_count_setup_at: usize,
    pub dev_count_setup_bytes: &'static [u8],
    pub dev_count_call_offset: usize,
    pub count_sections_at: usize,
    pub get_section_at: usize,
    pub grow_vec_at: usize,
    pub toggle_base_ctor_at: usize,
    pub toggle_vt0_at: usize,
    pub toggle_vt1_at: usize,
    pub toggle_vt2_at: usize,
    pub toggle_vt9_at: usize,

    /// Pause Menu `ExitGameVisible` call (`call FUN_1423ad380` inside `FUN_142356b70`).
    pub exit_game_setup_at: usize,
    pub exit_game_setup_bytes: &'static [u8],
    pub exit_game_call_offset: usize,
    pub set_exit_game_visible_at: usize,
}
/// `game_scarlett_master.exe` 1.0.2.1.
pub const TITLE: Layout = Layout {
    // 1423a5647: Display tab registration -> call +0x23a5790
    display_setup_at: 0x23a_5647,
    display_setup_bytes: &[
        0x48, 0x8d, 0x54, 0x24, 0x44, 0x48, 0x89, 0xf1, 0x41, 0xb8, 0x47, 0x2a, 0xd8, 0x17, 0x41,
        0xb9, 0x17, 0xa7, 0x99, 0xc3, 0x89, 0x7c, 0x24, 0x20, 0xc7, 0x02, 0xf1, 0x18, 0xb1, 0x8c,
        0xe8, 0x26, 0x01, 0x00, 0x00,
    ],
    display_call_offset: 30,
    register_tab_at: 0x23a_5790,

    // 1437580d0: TEXT_PROLOGUE ; push rsi/rdi/rbp/rbx ; sub rsp, 78h ; vmovdqa [rsp+60h], xmm6
    text_lookup_at: 0x375_80d0,
    text_lookup_head: &[
        0x41, 0x57, 0x41, 0x56, 0x41, 0x55, 0x41, 0x54, 0x56, 0x57, 0x55, 0x53, 0x48, 0x83, 0xec,
        0x78, 0xc5, 0xf9, 0x7f, 0x74, 0x24, 0x60,
    ],

    // 1423a36d0: VIS_PROLOGUE ; mov rax, [rcx+40h] ; mov rsi, rcx ; test rax, rax ; jz +9
    vis_check_at: 0x23a_36d0,
    vis_check_head: &[
        0x41, 0x56, 0x56, 0x57, 0x53, 0x48, 0x83, 0xec, 0x28, 0x48, 0x8b, 0x41, 0x40, 0x48, 0x89,
        0xce, 0x48, 0x85, 0xc0, 0x74, 0x09,
    ],
    cond_attr_id_at: 0x98c_bba0,

    // 14239d627: lea rdx, [rsp+34h] ; mov rcx, rsi ; mov [rdx], ebp ; call +0x239e0a0
    dev_count_setup_at: 0x239_d627,
    dev_count_setup_bytes: &[
        0x48, 0x8d, 0x54, 0x24, 0x34, 0x48, 0x89, 0xf1, 0x89, 0x2a, 0xe8, 0x6a, 0x0a, 0x00, 0x00,
    ],
    dev_count_call_offset: 10,
    count_sections_at: 0x239_e0a0,
    get_section_at: 0x239_e120,
    grow_vec_at: 0x22b_e480,
    toggle_base_ctor_at: 0x239_ef50,
    toggle_vt0_at: 0x61c_5f50,
    toggle_vt1_at: 0x61c_5df0,
    toggle_vt2_at: 0x61c_5e20,
    toggle_vt9_at: 0x61c_5fa0,

    // 142356cbf: mov rcx, rsi ; mov edx, r14d ; call +0x23ad380 (SetExitGameVisible) ; call +0x4ec8b40
    exit_game_setup_at: 0x235_6cbf,
    exit_game_setup_bytes: &[
        0x48, 0x89, 0xf1, 0x44, 0x89, 0xf2, 0xe8, 0xb6, 0x66, 0x05, 0x00, 0xe8, 0x71, 0x1e, 0xb7,
        0x02,
    ],
    exit_game_call_offset: 6,
    set_exit_game_visible_at: 0x23a_d380,
};
fn check_rel_call(setup_at: usize, setup_bytes: &[u8], call_off: usize, target_at: usize) -> bool {
    if call_off + 5 > setup_bytes.len() || setup_bytes[call_off] != 0xe8 {
        return false;
    }
    let disp = i32::from_le_bytes(
        setup_bytes[call_off + 1..call_off + 5]
            .try_into()
            .unwrap_or_default(),
    );
    (setup_at + call_off + 5) as i64 + i64::from(disp) == target_at as i64
}

unsafe extern "system" fn lookup(a: usize, hash: u32, c: usize, d: usize) -> *const u8 {
    // SAFETY: for this build the text lookup has the label as second argument.
    let original: unsafe extern "system" fn(usize, u32, usize, usize) -> *const u8 =
        unsafe { std::mem::transmute(TEXT.load(Ordering::Acquire)) };
    let value = unsafe { original(a, hash, c, d) };
    if value.is_null() {
        text_entry_fallback(hash)
    } else {
        value
    }
}
unsafe extern "system" fn visible(widget: *mut u8) -> u8 {
    // SAFETY: forward the same widget to the original evaluator unless the known
    // console filter explicitly marks it visible or hidden.
    unsafe {
        match widget_vis_filter(widget) {
            0 => 0,
            2 => 1,
            _ => {
                let orig: unsafe extern "system" fn(*mut u8) -> u8 =
                    std::mem::transmute(VIS.load(Ordering::Acquire));
                orig(widget)
            }
        }
    }
}
unsafe extern "system" fn after_display(
    owner: usize,
    cat: *const u32,
    name: u32,
    title: u32,
    layout: u32,
) -> usize {
    // SAFETY: all inputs and storage match the existing display registration.
    unsafe {
        let reg: unsafe extern "system" fn(usize, *const u32, u32, u32, u32) -> usize =
            std::mem::transmute(TITLE_BASE.load(Ordering::Acquire) + TITLE.register_tab_at);
        SCHEME_VISITED.store(false, Ordering::Relaxed);
        let result = reg(owner, cat, name, title, layout);
        reg(
            owner,
            &CAT_GRAPHICS,
            NAME_GRAPHICS,
            TITLE_GRAPHICS,
            LAYOUT_DEFAULT,
        );
        reg(owner, &CAT_DEV, NAME_DEV, SYNTH_TITLE_DEV, LAYOUT_DEFAULT);
        tracing::info!("Project IV: Graphics and PC controls tabs registered after Display");
        result
    }
}
unsafe extern "system" fn exit_visible(owner: usize, _show: u8) -> usize {
    leave_controls();
    // SAFETY: same arguments as the title call, only change visibility.
    let orig: unsafe extern "system" fn(usize, u8) -> usize = unsafe {
        std::mem::transmute(TITLE_BASE.load(Ordering::Acquire) + TITLE.set_exit_game_visible_at)
    };
    tracing::info!("Project IV: pause Exit Game visible");
    unsafe { orig(owner, 1) }
}

/// # Safety
/// Caller owns the mapped title image with this blake3 id before any title thread runs.
pub unsafe fn install(hash: &str, base: usize, size: usize) -> Result<(), String> {
    if hash != crate::mouselook::BUILD
        || std::env::var("PROJECT_IV_NATIVE_MENU").as_deref() == Ok("0")
    {
        return Ok(());
    }
    let layout = &TITLE;
    let sites = [
        (
            layout.exit_game_setup_at,
            layout.exit_game_setup_bytes,
            layout.exit_game_call_offset,
            layout.set_exit_game_visible_at,
            exit_visible as *const () as usize,
        ),
        (
            layout.dev_count_setup_at,
            layout.dev_count_setup_bytes,
            layout.dev_count_call_offset,
            layout.count_sections_at,
            dev_tab_populate_and_count as *const () as usize,
        ),
        (
            layout.display_setup_at,
            layout.display_setup_bytes,
            layout.display_call_offset,
            layout.register_tab_at,
            after_display as *const () as usize,
        ),
    ];
    let verify = |at: usize, bytes: &[u8]| -> Result<(), String> {
        if at.saturating_add(bytes.len()) > size
            || unsafe { std::slice::from_raw_parts((base + at) as *const u8, bytes.len()) } != bytes
        {
            return Err(format!("Project IV menu: different program at {at:#x}"));
        }
        Ok(())
    };
    for (at, bytes, off, target, _) in sites {
        verify(at, bytes)?;
        if !check_rel_call(at, bytes, off, target) || target >= size {
            return Err("Project IV menu: different call destination".into());
        }
    }
    verify(layout.text_lookup_at, layout.text_lookup_head)?;
    verify(layout.vis_check_at, layout.vis_check_head)?;
    if layout.toggle_vt0_at + VT0_SLOTS * 8 > size
        || layout.toggle_vt9_at + VT9_SLOTS * 8 > size
        || [
            layout.cond_attr_id_at,
            layout.get_section_at,
            layout.grow_vec_at,
            layout.toggle_base_ctor_at,
            layout.toggle_vt1_at,
            layout.toggle_vt2_at,
        ]
        .iter()
        .any(|a| *a + 8 > size)
    {
        return Err("Project IV menu: invalid layout".into());
    }
    TITLE_BASE.store(base, Ordering::Release);
    ADDR_COND_ATTR_ID.store(base + layout.cond_attr_id_at, Ordering::Release);
    ADDR_COUNT_SECTIONS.store(base + layout.count_sections_at, Ordering::Release);
    ADDR_GET_SECTION.store(base + layout.get_section_at, Ordering::Release);
    ADDR_GROW_VEC.store(base + layout.grow_vec_at, Ordering::Release);
    ADDR_TOGGLE_BASE_CTOR.store(base + layout.toggle_base_ctor_at, Ordering::Release);
    ADDR_TOGGLE_VT1.store(base + layout.toggle_vt1_at, Ordering::Release);
    ADDR_TOGGLE_VT2.store(base + layout.toggle_vt2_at, Ordering::Release);
    // SAFETY: bounds-checked above; image stays mapped for process lifetime.
    unsafe {
        let src_vt0 = (base + layout.toggle_vt0_at) as *const usize;
        for (i, slot) in CUSTOM_VT0.iter().enumerate() {
            slot.store(*src_vt0.add(i), Ordering::Release);
        }
        let dtor0: extern "system" fn(*mut u8, i32) -> *mut u8 = custom_toggle_dtor_vt0;
        let vis0: extern "system" fn(*mut u8) -> u32 = custom_toggle_is_visible;
        CUSTOM_VT0[0].store(dtor0 as usize, Ordering::Release);
        CUSTOM_VT0[8].store(vis0 as usize, Ordering::Release);

        let src_vt9 = (base + layout.toggle_vt9_at) as *const usize;
        for (i, slot) in CUSTOM_VT9.iter().enumerate() {
            slot.store(*src_vt9.add(i), Ordering::Release);
        }
        let dtor9: extern "system" fn(*mut u8, i32) -> *mut u8 = custom_toggle_dtor_vt9;
        let on_chg: extern "system" fn(*mut u8, usize, usize, *const u8) = custom_toggle_on_changed;
        CUSTOM_VT9[0].store(dtor9 as usize, Ordering::Release);
        CUSTOM_VT9[1].store(on_chg as usize, Ordering::Release);
    }
    // All sites verified. An error aborts launch before the game can observe a partial setup.
    unsafe {
        larp_loader::detour(
            base + layout.text_lookup_at,
            &TEXT_PROLOGUE,
            &[],
            lookup as *const () as usize,
            &TEXT,
        )
        .map_err(|e| e.to_string())?;
        larp_loader::detour(
            base + layout.vis_check_at,
            &VIS_PROLOGUE,
            &[],
            visible as *const () as usize,
            &VIS,
        )
        .map_err(|e| e.to_string())?;
        for (at, bytes, off, _, callback) in sites {
            larp_loader::call_site(
                base + at + off,
                bytes[off..off + 5].try_into().unwrap(),
                callback,
            )
            .map_err(|e| e.to_string())?;
        }
    }
    // Both entry signatures are complete register saves with no relative operands.
    // Install only on the already identified build. Fail closed on a differing layout.
    if std::env::var("PROJECT_IV_PAUSE_ROOT").as_deref() != Ok("0") {
        const RBF_HEAD: &[u8] = &[0x41, 0x56, 0x56, 0x57, 0x53];
        const EVENT_HEAD: &[u8] = &[0x41, 0x57, 0x41, 0x56, 0x41, 0x55, 0x41, 0x54];
        verify(0x9df920, RBF_HEAD)?;
        verify(0x1b96760, EVENT_HEAD)?;
        // SAFETY: checked at the mapped image's original digest, before launch.
        unsafe {
            larp_loader::detour(
                base + 0x1b96760,
                EVENT_HEAD,
                &[],
                event as *const () as usize,
                &EVENT,
            )
            .map_err(|e| e.to_string())?;
            larp_loader::detour(
                base + 0x9df920,
                RBF_HEAD,
                &[],
                document as *const () as usize,
                &DOCUMENT,
            )
            .map_err(|e| e.to_string())?;
        }
        tracing::info!("Project IV native pause root extension installed");
    }
    tracing::info!("Project IV native settings: five menu sites verified, exit enabled");
    Ok(())
}
#[cfg(test)]
mod tests {
    use super::*;
    #[test]
    fn native_names_and_order() {
        assert!(TEXT_TABLE.windows(2).all(|p| p[0].hash < p[1].hash));
        for h in [TITLE_GRAPHICS, SYNTH_TITLE_DEV, SYNTH_SEC_DEV_TOOLS]
            .into_iter()
            .chain(0x71000020..=0x7100002b)
        {
            assert!(!text_entry_fallback(h).is_null());
        }
        assert!(text_entry_fallback(0).is_null());
    }
    #[test]
    fn mismatched_version_no_access() {
        unsafe {
            install("unknown", 0, 0).unwrap();
        }
    }
}

// Native pause layout and UI events as described by JACK Mod SDK, game/gta6/
// mods_menu_hooks.cpp for this exact game build. No writes to the game files.
static DOCUMENT: AtomicUsize = AtomicUsize::new(0);
static EVENT: AtomicUsize = AtomicUsize::new(0);
unsafe extern "C" {
    fn iv_pc_pause(data: *const u8, size: i32, out: *mut *const u8, route: *mut u32) -> i32;
    #[cfg(test)]
    fn iv_pc_pause_test() -> i32;
}
unsafe extern "system" fn document(
    ctx: usize,
    out: usize,
    data: *const u8,
    bytes: i32,
    extension: usize,
    extra: usize,
) {
    type Reader = unsafe extern "system" fn(usize, usize, *const u8, i32, usize, usize);
    // SAFETY: this is the synchronous RBF reader. Only its document and
    // length change; non-pause data and unsupported layouts pass through.
    let reader: Reader = unsafe { std::mem::transmute(DOCUMENT.load(Ordering::Acquire)) };
    let mut menu = std::ptr::null();
    let mut route = 0u32;
    let result = if bytes >= 8
        && bytes <= 4 * 1024 * 1024
        && !data.is_null()
        && unsafe { data.cast::<[u8; 4]>().read_unaligned() } == *b"RBF0"
    {
        unsafe { iv_pc_pause(data, bytes, &mut menu, &mut route) }
    } else {
        0
    };
    if result > 0 && !menu.is_null() {
        tracing::info!(
            bytes,
            result,
            native_exit = (route & 1) != 0,
            native_icon = (route & 2) != 0,
            "Project IV pause: desktop exit after Settings"
        );
        unsafe { reader(ctx, out, menu, result, extension, extra) }
    } else {
        if result < 0 {
            tracing::warn!("Project IV: pause layout unsupported, stock menu kept");
        }
        unsafe { reader(ctx, out, data, bytes, extension, extra) }
    }
}
const fn action_id(s: &[u8]) -> u32 {
    let mut h = 0u32;
    let mut i = 0;
    while i < s.len() {
        h = h.wrapping_add(s[i] as u32);
        h = h.wrapping_add(h << 10);
        h ^= h >> 6;
        i += 1;
    }
    h = h.wrapping_add(h << 3);
    h ^= h >> 11;
    h.wrapping_add(h << 15)
}
fn pause_command(channel: u32, kind: u32, key: u32) -> Option<u8> {
    if channel != 0x01c46ad2 || kind != 0xb841988c {
        return None;
    }
    match key {
        x if x == action_id(b"ivpc_open_keys") => Some(1),
        x if x == action_id(b"ivpc_open_picture") => Some(2),
        x if x == action_id(b"ivpc_exit_game") => Some(5),
        _ => None,
    }
}
unsafe extern "system" fn event(manager: usize, channel: u32, payload: *const u32) -> u8 {
    // SAFETY: the pause-channel event packet is three 32-bit words. Other
    // channels are forwarded untouched. The input thread handles the UI.
    if channel == 0x01c46ad2 && !payload.is_null() {
        let [kind, _, key] = unsafe { payload.cast::<[u32; 3]>().read_unaligned() };
        if let Some(cmd) = pause_command(channel, kind, key) {
            tracing::info!(cmd, "Project IV pause action");
            OPEN.store(cmd, Ordering::Release);
            return 1;
        }
    }
    let post: unsafe extern "system" fn(usize, u32, *const u32) -> u8 =
        unsafe { std::mem::transmute(EVENT.load(Ordering::Acquire)) };
    unsafe { post(manager, channel, payload) }
}
#[test]
fn pause_only_recognises_our_actions() {
    assert_eq!(unsafe { iv_pc_pause_test() }, 1);
    assert_eq!(
        pause_command(0x01c46ad2, 0xb841988c, action_id(b"ivpc_exit_game")),
        Some(5)
    );
    assert_eq!(pause_command(0x01c46ad2, 0xb841988c, 0), None);
    assert_eq!(
        pause_command(0, 0xb841988c, action_id(b"ivpc_exit_game")),
        None
    );
}
