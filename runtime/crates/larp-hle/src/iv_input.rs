//! Project IV offline mod interface. Export only the context and the bound Ctrl edge.
//! A stale sample, UI, puzzle, radial wheel or controller-only frame must fail closed.
use std::sync::OnceLock;
use std::sync::atomic::{AtomicBool,AtomicU64,Ordering};
use std::time::Instant;

static START: OnceLock<Instant> = OnceLock::new();
static LIVE: AtomicBool = AtomicBool::new(false);
static SAMPLE: AtomicU64 = AtomicU64::new(0);
fn now() -> u64 { START.get_or_init(Instant::now).elapsed().as_millis() as u64 + 1 }

pub(crate) fn update(eligible: bool, ctrl: bool) {
    if !LIVE.load(Ordering::Relaxed) { return; }
    SAMPLE.store((now()<<2) | u64::from(eligible) | (u64::from(ctrl)<<1),Ordering::Release);
}
pub fn snapshot() -> u32 {
    LIVE.store(true,Ordering::Relaxed);
    let sample=SAMPLE.load(Ordering::Acquire);
    if sample==0 || now().saturating_sub(sample>>2)>180 { return 0; }
    (sample & 3) as u32
}

