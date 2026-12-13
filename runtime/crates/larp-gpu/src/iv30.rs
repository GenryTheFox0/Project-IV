//! Project IV. Measure title presents before frame generation. The game thread alone
//! may apply a distance request, via its existing live-settings transaction.
//! The default and the measurement profile never change image quality.
use std::sync::OnceLock;
use std::sync::atomic::{AtomicU8, Ordering};

#[derive(Clone, Copy, PartialEq, Eq, Debug)]
enum Mode {
    Off,
    Measure,
    Auto30,
}
fn mode() -> Mode {
    static MODE: OnceLock<Mode> = OnceLock::new();
    *MODE.get_or_init(
        || match std::env::var("PROJECT_IV_PERF").unwrap_or_default().trim() {
            "auto30" => Mode::Auto30,
            "measure" => Mode::Measure,
            _ => Mode::Off,
        },
    )
}

// The tuner requires clean continuous intervals. The player report must
// include the difficult frames, including a one-second stall or a short
// foreground interval interrupted by a menu. Count each present separately.
#[derive(Default)]
pub(crate) struct Live {
    previous_active: bool,
    frames: u64,
    draws: u64,
    elapsed: u64,
    within: u64,
    slow: u64,
    worst: u32,
}
impl Live {
    pub(crate) fn push(&mut self, active:bool, dt:u32, draws:u64) {
        let was_active=std::mem::replace(&mut self.previous_active,active);
        // An interval that crossed focus belongs to neither side.
        if !active || !was_active || draws < 3000 || dt == 0 {return;}
        self.frames+=1;
        self.draws+=draws;
        self.elapsed+=u64::from(dt);
        self.within+=u64::from(dt<=33_333);
        self.slow+=u64::from(dt>50_000);
        self.worst=self.worst.max(dt);
    }
    pub(crate) fn flush(&mut self) {
        if self.frames==0 {return;}
        tracing::info!(frames=self.frames, elapsed_us=self.elapsed,
            base_fps=format_args!("{:.2}",self.frames as f64*1e6/self.elapsed as f64),
            draws=self.draws/self.frames, within_33ms=self.within, over_50ms=self.slow,
            max_us=self.worst, "IV gameplay");
        *self=Self{previous_active:self.previous_active,..Self::default()};
    }
}
#[test]
fn iv30_measures_real_stalls_across_menus_without_background_cap() {
    let mut m=Live::default();
    m.push(false,66667,7500);
    m.push(true,66667,7500);
    m.push(true,33333,5000);
    m.push(true,14000,250);
    m.push(true,1100000,8250);
    m.push(true,33334,3200);
    m.push(false,165000,6500);
    assert_eq!((m.frames,m.elapsed,m.worst,m.within,m.slow),(3,1166667,1100000,1,1));
    m.flush();
    m.push(true,66667,7000);
    m.push(true,25000,7000);
    assert_eq!(m.frames,1);
}

const FULL: u8 = 100;
const MIN: u8 = 90;
static REQUEST: AtomicU8 = AtomicU8::new(FULL);
static APPLIED: AtomicU8 = AtomicU8::new(FULL);
static MANUAL: AtomicU8 = AtomicU8::new(0);

/// An explicit F10, ini or environment distance always takes precedence.
/// Don't write the temporary scale to the player profile.
pub fn distance_request() -> Option<u8> {
    let want = REQUEST.load(Ordering::Acquire);
    (APPLIED.load(Ordering::Relaxed) != want && MANUAL.load(Ordering::Relaxed) == 0).then_some(want)
}
pub fn applied_distance() -> Option<f64> {
    let applied = APPLIED.load(Ordering::Relaxed);
    (applied < FULL).then_some(f64::from(applied) / 100.)
}
pub fn confirm_distance(percent: u8) {
    APPLIED.store(percent, Ordering::Release);
}
pub fn manual_distance() {
    if mode() != Mode::Auto30 {
        return;
    }
    MANUAL.store(1, Ordering::Release);
    APPLIED.store(FULL, Ordering::Release);
    REQUEST.store(FULL, Ordering::Release);
}

#[derive(Default, Debug)]
struct Control {
    high: u8,
    low: u8,
    settle: u8,
}

impl Control {
    // At least two sustained windows before shedding a single step and
    // four with headroom before raising it. Do not chase shader compilation.
    fn step(&mut self, current: u8, valid: bool, median: u32, p90: u32, pso: u64) -> u8 {
        if !valid || pso >= 2000 || self.settle > 0 {
            self.high = 0;
            self.low = 0;
            self.settle = self.settle.saturating_sub(1);
            return current;
        }
        self.high = if median > 34_500 && p90 > 36_000 {
            self.high.saturating_add(1)
        } else {
            0
        };
        self.low = if median < 30_800 && p90 < 34_000 {
            self.low.saturating_add(1)
        } else {
            0
        };
        let next = if self.high >= 2 {
            current.saturating_sub(5).max(MIN)
        } else if self.low >= 4 {
            (current + 5).min(FULL)
        } else {
            current
        };
        if next != current {
            self.high = 0;
            self.low = 0;
            self.settle = 2;
        }
        next
    }
}

#[derive(Default)]
struct Sample {
    times: Vec<u32>,
    elapsed: u64,
    draws: u64,
    non_scene: usize,
    discontinuity: bool,
    prep: u64,
    pso: u64,
    wait: u64,
    thin: u64,
    reflex: u64,
    pacing: u64,
}
impl Sample {
    fn push(&mut self, dt: u32, draws: u64, prep: u64, pso: u64, wait: u64) {
        self.elapsed += u64::from(dt);
        if draws < 3000 || dt == 0 || dt > 1_000_000 {
            self.discontinuity |= dt == 0 || dt > 1_000_000 || draws < 600;
            self.non_scene += 1;
            return;
        }
        self.times.push(dt);
        self.draws += draws;
        self.prep += prep;
        self.pso += pso;
        self.wait += wait;
    }
    fn valid(&self, foreground: bool, startup: bool) -> bool {
        // A brief view towards the sky can have fewer than 3000 draws.
        // Skip these frames without discarding the whole four-second interval.
        // A pause, loading frame or a true gap still invalidates it.
        foreground
            && !startup
            && !self.discontinuity
            && self.times.len() >= 30
            && self.non_scene.saturating_mul(20) <= self.times.len()
    }
}

pub(crate) struct Meter {
    mode: Mode,
    window: Sample,
    control: Control,
    submit: crate::host::sendprep::tuning::Tuner,
}
impl Meter {
    pub(crate) fn new() -> Self {
        let mode = mode();
        if mode != Mode::Off {
            tracing::info!(
                ?mode,
                "IV30: base presents only, hardware counters may overlap, no generated frames"
            );
        }
        Self {
            mode,
            window: Sample::default(),
            control: Control::default(),
            submit: Default::default(),
        }
    }
    #[inline]
    pub(crate) fn record(&mut self, us: u32, draws: u64, prep: u64, pso: u64, wait: u64, extra: [u64; 3]) {
        if self.mode != Mode::Off {
            let before = self.window.times.len();
            self.window.push(us, draws, prep, pso, wait);
            if self.window.times.len() != before {
                self.window.thin += extra[0];
                self.window.reflex += extra[1];
                self.window.pacing += extra[2];
            }
        }
    }
    pub(crate) fn due(&self) -> bool {
        self.window.elapsed >= 3_900_000
    }
    pub(crate) fn report(&mut self, foreground: bool, startup: bool) {
        let w = &mut self.window;
        let n = w.times.len();
        let valid = w.valid(foreground, startup);
        if n > 0 {
            w.times.sort_unstable();
            let pct = |p: usize| w.times[((n - 1) * p + 50) / 100];
            let applied = APPLIED.load(Ordering::Acquire);
            let manual = MANUAL.load(Ordering::Acquire) != 0;
            let requested = if self.mode == Mode::Auto30
                && !manual
                && REQUEST.load(Ordering::Relaxed) == applied
            {
                let next = self
                    .control
                    .step(applied, valid, pct(50), pct(90), w.pso / n as u64);
                if next != applied {
                    REQUEST.store(next, Ordering::Release);
                }
                next
            } else {
                applied
            };
            let (used, budget) =
                crate::cardmem::figures().map_or((0, 0), |f| (f.used >> 20, f.budget >> 20));
            let total = w.times.iter().map(|&v| u64::from(v)).sum::<u64>();
            let over = w.times.partition_point(|&us| us <= 33_334);
            let submit_mode = self.submit.report(valid.then(|| crate::host::sendprep::tuning::Scene {
                draws: w.draws/n as u64, avg: total/n as u64, p95: u64::from(pct(95)),
                pso: w.pso/n as u64, max: u64::from(pct(100)), queue: w.wait/n as u64,
            }));
            tracing::info!(
                valid,
                foreground,
                frames = n,
                excluded = w.non_scene,
                base_fps = format_args!("{:.2}", n as f64 * 1e6 / total as f64),
                p50_us = pct(50),
                p95_us = pct(95),
                p99_us = pct(99),
                max_us = pct(100),
                within_33ms = over,
                next_submit = submit_mode,
                draws = w.draws / n as u64,
                prep_us = w.prep / n as u64,
                pso_wait_us = w.pso / n as u64,
                queue_wait_us = w.wait / n as u64,
                thin_submit_us = w.thin / n as u64,
                reflex_us = w.reflex / n as u64,
                pacing_us = w.pacing / n as u64,
                within_16ms = w.times.partition_point(|&us| us <= 16_667),
                over_50ms = n - w.times.partition_point(|&us| us <= 50_000),
                vram_mib = used,
                budget_mib = budget,
                applied,
                requested,
                manual,
                "IV30 scene"
            );
        } else {
            self.control = Control::default();
        }
        if n == 0 { self.submit.report(None); }
        let mut times = std::mem::take(&mut w.times);
        times.clear();
        *w = Sample {
            times,
            ..Sample::default()
        };
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn iv30_only_count_submission_times_of_sampled_frames() {
        let mut meter = Meter {mode: Mode::Measure, window: Sample::default(), control: Control::default(),submit: Default::default()};
        meter.record(33000, 6400, 100, 1, 2, [300, 400, 500]);
        meter.record(67000, 83, 900, 0, 0, [10000, 10000, 10000]);
        assert_eq!((meter.window.thin, meter.window.reflex, meter.window.pacing), (300, 400, 500));
    }
    #[test]
    fn iv30_a_light_view_does_not_cancel_four_seconds_of_world_frames() {
        let mut w = Sample::default();
        for _ in 0..100 {
            w.push(36500, 6400, 0, 0, 0);
        }
        for _ in 0..4 {
            w.push(20500, 2700, 0, 0, 0);
        }
        assert!(w.valid(true, false));
        w.push(16500, 82, 0, 0, 0);
        assert!(!w.valid(true, false));
    }
    #[test]
    fn iv30_filters_pause_loads_and_background() {
        let mut w = Sample::default();
        for _ in 0..120 {
            w.push(33333, 6000, 1000, 0, 25);
        }
        assert!(w.valid(true, false));
        assert!(!w.valid(false, false));
        assert!(!w.valid(true, true));
        w.push(16667, 82, 0, 0, 0);
        w.push(2_000_000, 7000, 0, 0, 0);
        assert!(!w.valid(true, false));
        assert_eq!((w.times.len(), w.non_scene, w.draws), (120, 2, 720000));
    }
    #[test]
    fn iv30_hysteresis_and_full_recovery() {
        let mut c = Control::default();
        let mut x = FULL;
        let mut step = |us| {
            x = c.step(x, true, us, us + 2000, 0);
            x
        };
        assert_eq!(step(37000), 100);
        assert_eq!(step(37000), 95);
        for _ in 0..150 {
            assert!(step(50000) >= 90);
        }
        assert_eq!(step(28000), 90);
        for _ in 0..15 {
            step(28000);
        }
        assert_eq!(x, 100);
    }
    #[test]
    fn iv30_spikes_do_not_change_range() {
        let mut c = Control::default();
        for _ in 0..6 {
            assert_eq!(c.step(100, true, 50000, 70000, 0), 100);
            assert_eq!(c.step(100, false, 50000, 70000, 0), 100);
            assert_eq!(c.step(100, true, 50000, 70000, 8000), 100);
            assert_eq!(c.step(100, true, 32600, 95000, 0), 100);
        }
    }
}
