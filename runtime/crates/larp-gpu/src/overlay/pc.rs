//! PC sub-pages for the native pause menu. Images are cached by the same
//! D3D12 presenter as the performance panel. No second window or swap chain.
use super::{NUMBER, Picture, Place};
use std::sync::{
    Arc, Mutex,
    atomic::{AtomicBool, Ordering},
};
type Finished = (u64, Arc<Picture>, usize, usize);
struct Render {
    scene: Option<(u64, Arc<Scene>)>,
    size: (u32, u32),
    request: bool,
    ready: Option<Finished>,
}
static RENDER: Mutex<Render> = Mutex::new(Render {
    scene: None,
    size: (0, 0),
    request: false,
    ready: None,
});
static WAKE: std::sync::Condvar = std::sync::Condvar::new();
static STARTED: std::sync::OnceLock<bool> = std::sync::OnceLock::new();
fn paint_worker() {
    loop {
        let (version, page, (w, h)) = {
            let mut r = RENDER.lock().unwrap_or_else(|e| e.into_inner());
            while !r.request || r.scene.is_none() || r.size.0 == 0 {
                r = WAKE.wait(r).unwrap_or_else(|e| e.into_inner());
            }
            r.request = false;
            let (n, s) = r.scene.as_ref().unwrap();
            (*n, s.clone(), r.size)
        };
        let Some(image) = page.image(w, h, true) else {
            continue;
        };
        let mut r = RENDER.lock().unwrap_or_else(|e| e.into_inner());
        // A more recent scene may already be queued. Discard old-size
        // images and never flash an old tab or an exit confirmation.
        if r.size == (w, h) && r.scene.as_ref().is_some_and(|(_, s)| s.tab == page.tab) {
            r.ready = Some((version, Arc::new(image), page.tab, page.focus));
        }
    }
}
static ACTIVE: AtomicBool = AtomicBool::new(false);
#[derive(Default)]
pub struct Scene {
    pub pad: bool,
    pub tab: usize,
    pub index: usize,
    pub count: usize,
    pub focus: usize,
    pub list: Vec<(String, String)>,
    pub title: String,
    pub tip: String,
    pub note: String,
    pub bind: String,
    pub listening: bool,
    pub dirty: bool,
    pub memory: (u32, u32),
}
pub fn memory() -> (u32, u32) {
    crate::cardmem::figures().map_or((0, 0), |f| ((f.used >> 20) as u32, (f.budget >> 20) as u32))
}
pub fn present(scene: Scene) {
    let number = NUMBER.fetch_add(1, Ordering::Relaxed) + 1;
    STARTED.get_or_init(|| {
        std::thread::Builder::new()
            .name("iv-menu".into())
            .spawn(paint_worker)
            .is_ok()
    });
    let mut r = RENDER.lock().unwrap_or_else(|e| e.into_inner());
    if r.scene
        .as_ref()
        .is_none_or(|(_, page)| page.tab != scene.tab)
    {
        r.ready = None;
    }
    r.scene = Some((number, Arc::new(scene)));
    r.request = true;
    drop(r);
    WAKE.notify_one();
    ACTIVE.store(true, Ordering::Release);
    super::mark_shown(Place::Middle);
}
pub(super) fn dismiss() {
    if ACTIVE.swap(false, Ordering::AcqRel) {
        let mut r = RENDER.lock().unwrap_or_else(|e| e.into_inner());
        r.scene = None;
        r.ready = None;
        r.request = false;
    }
}
pub fn active() -> bool {
    ACTIVE.load(Ordering::Acquire)
}
pub(super) fn new_picture(previous: u64, w: u32, h: u32) -> Option<Finished> {
    let mut r = RENDER.lock().unwrap_or_else(|e| e.into_inner());
    if r.size != (w, h) {
        r.size = (w, h);
        r.request = true;
        r.ready = None;
        WAKE.notify_one();
    }
    if STARTED.get() == Some(&false) {
        let (n, p) = r.scene.clone()?;
        drop(r);
        if n == previous {
            return None;
        }
        return p
            .image(w, h, true)
            .map(|img| (n, Arc::new(img), p.tab, p.focus));
    }
    r.ready
        .as_ref()
        .filter(|(version, ..)| *version != previous)
        .cloned()
}
pub(super) fn ready_for_display() -> bool {
    let r = RENDER.lock().unwrap_or_else(|e| e.into_inner());
    r.ready.is_some() || STARTED.get() == Some(&false)
}
unsafe extern "C" {
    fn iv30_page(w: u32, h: u32, dst: *mut u8, params: *const u32, text: *const *const u16) -> i32;
}
impl Scene {
    fn image(&self, w: u32, h: u32, runtime: bool) -> Option<Picture> {
        if !(320..=8192).contains(&w) || !(200..=4320).contains(&h) {
            return None;
        }
        let mut pixels = vec![[0u8; 3]; w as usize * h as usize];
        let params = [
            self.tab as u32,
            self.index as u32,
            self.count as u32,
            self.focus as u32,
            self.list.len().min(11) as u32,
            self.listening as u32,
            self.dirty as u32,
            self.memory.0,
            self.memory.1,
            u32::from(runtime),
        ];
        let data: Vec<Vec<u16>> = [&self.title, &self.tip, &self.note, &self.bind]
            .into_iter()
            .chain(self.list.iter().take(11).flat_map(|(a, b)| [a, b]))
            .map(|s| s.encode_utf16().chain([0]).collect())
            .collect();
        let pointers: Vec<_> = data.iter().map(|v| v.as_ptr()).collect();
        // SAFETY: the C++ renderer is synchronous, takes ten parameters and
        // four strings plus two per visible row. It writes exactly w*h RGB pixels.
        let ok = unsafe {
            iv30_page(
                w,
                h,
                pixels.as_mut_ptr().cast(),
                params.as_ptr(),
                pointers.as_ptr(),
            )
        };
        (ok == 1).then_some(Picture {
            width: w,
            height: h,
            pixels,
        })
    }
    /// Export the same surface the presenter consumes for UI regression tests.
    #[doc(hidden)]
    pub fn preview_rgb(&self) -> Option<Vec<[u8; 3]>> {
        self.image(1600, 900, false).map(|v| v.pixels)
    }
}
