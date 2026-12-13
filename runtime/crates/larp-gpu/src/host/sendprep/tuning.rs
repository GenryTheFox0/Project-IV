//! Project IV: change submission granularity, never resolution or detail.
//! The fixed planner still owns resource dependencies. The GPU gets the same
//! work in the same order. Only dependency-closed prefixes can go early.
use std::sync::OnceLock;
use std::sync::atomic::{AtomicU8, Ordering};

const NORMAL: u8 = 0;
const EARLY: u8 = 1;
const COARSE: u8 = 2;
static CURRENT: AtomicU8 = AtomicU8::new(NORMAL);

fn enabled() -> bool {
    static YES: OnceLock<bool> = OnceLock::new();
    *YES.get_or_init(|| {
        std::env::var("PROJECT_IV_ADAPT_SUBMIT").as_deref() == Ok("1")
            && std::env::var_os("LARP_SEND_AS_PREPARED_PARTS").is_none()
    })
}

pub(super) fn schedule(weight: u64, parts: usize, count: usize, graphics: bool) -> (u64, usize) {
    if !graphics || count < 3 {
        return (weight, parts);
    }
    choose(CURRENT.load(Ordering::Relaxed), weight, parts, count)
}

fn choose(profile: u8, base: u64, parts: usize, count: usize) -> (u64, usize) {
    match profile {
        EARLY => (
            (base.saturating_mul(2) / 3).max(128),
            if count >= 8 { 3 } else { parts },
        ),
        COARSE => (base.saturating_mul(3) / 2, 2),
        _ => (base, parts),
    }
}

#[derive(Clone, Copy, Debug, PartialEq)]
pub(crate) struct Scene {
    pub draws: u64,
    pub avg: u64,
    pub p95: u64,
    pub pso: u64,
    pub max: u64,
    pub queue: u64,
}
impl Scene {
    fn comparable(self, other: Self) -> bool {
        self.draws.abs_diff(other.draws) * 10 <= self.draws.min(other.draws)
    }
    fn score(self) -> u64 {
        self.avg * 2 + self.p95
    }
}

#[derive(Default)]
enum Phase {
    #[default]
    Ready,
    Probe(Scene),
    Check(Scene, Scene),
    Hold(u8, u64, u8),
}

#[derive(Default)]
pub(crate) struct Tuner {
    phase: Phase,
    next: u8,
}

impl Tuner {
    fn update(&mut self, scene: Option<Scene>) -> u8 {
        let Some(s) =
            scene.filter(|s| s.draws >= 4000 && s.max <= 125000 && s.pso < 1200 && s.queue < 3000)
        else {
            // Menus, initial loading and major stalls break a comparison.
            self.phase = Phase::Ready;
            return NORMAL;
        };
        let candidate = if self.next == COARSE { COARSE } else { EARLY };
        match self.phase {
            Phase::Ready if s.avg >= 31000 => {
                self.phase = Phase::Probe(s);
                candidate
            }
            Phase::Probe(a) if a.comparable(s) => {
                // Return to the reference for a third window. Compare A-B-A,
                // to avoid promoting a lighter camera view as an optimization.
                self.phase = Phase::Check(a, s);
                NORMAL
            }
            Phase::Check(a, b) if a.comparable(s) && b.comparable(s) => {
                let won = b.score() * 200 < (a.score() + s.score()) * 97
                    && b.p95 * 2 <= a.p95 + s.p95
                    && b.avg * 2 < a.avg + s.avg;
                self.next = if candidate == EARLY { COARSE } else { EARLY };
                let selected = if won { candidate } else { NORMAL };
                self.phase = Phase::Hold(if won { 15 } else { 3 }, s.draws, selected);
                tracing::info!(
                    candidate,
                    selected,
                    before_us = a.avg,
                    trial_us = b.avg,
                    after_us = s.avg,
                    "IV submit: matched scene comparison"
                );
                selected
            }
            Phase::Hold(n, draws, selected) if n > 0 && s.draws.abs_diff(draws) * 4 <= draws => {
                self.phase = Phase::Hold(n - 1, draws, selected);
                // Winning profile is stored independently of other rendering threads.
                selected
            }
            _ => {
                self.phase = Phase::Ready;
                NORMAL
            }
        }
    }

    pub(crate) fn report(&mut self, scene: Option<Scene>) -> u8 {
        if enabled() {
            let next = self.update(scene);
            CURRENT.store(next, Ordering::Relaxed);
            next
        } else {
            NORMAL
        }
    }
}

#[cfg(test)]
mod tests {
    use super::*;
    fn scene(draws: u64, avg: u64, p95: u64) -> Scene {
        Scene {
            draws,
            avg,
            p95,
            max: 70000,
            pso: 0,
            queue: 0,
        }
    }
    #[test]
    fn iv30_only_adopts_repeatable_wins_and_yields_on_pause() {
        let mut t = Tuner::default();
        let base = scene(8000, 39300, 47500);
        assert_eq!(t.update(Some(base)), EARLY);
        assert_eq!(t.update(Some(scene(7950, 36000, 41100))), NORMAL);
        assert_eq!(t.update(Some(base)), EARLY);
        assert_eq!(t.update(Some(base)), EARLY);
        assert_eq!(t.update(None), NORMAL);
        assert_eq!(t.update(Some(base)), COARSE);
        assert_eq!(t.update(Some(scene(8010, 37000, 49000))), NORMAL);
        assert_eq!(t.update(Some(base)), NORMAL);
        assert_eq!(t.update(Some(base)), NORMAL);
    }
    #[test]
    fn iv30_camera_jump_compile_or_stall_cannot_win() {
        let b = scene(8000, 40000, 48000);
        for x in [
            scene(5000, 30700, 35500),
            Scene { max: 200000, ..b },
            Scene { pso: 4000, ..b },
            Scene { queue: 4000, ..b },
        ] {
            let mut t = Tuner::default();
            assert_eq!(t.update(Some(b)), EARLY);
            assert_eq!(t.update(Some(x)), NORMAL);
            assert_eq!(t.update(None), NORMAL);
        }
        assert_eq!(choose(NORMAL, 384, 2, 12), (384, 2));
        assert_eq!(choose(EARLY, 384, 2, 12), (256, 3));
        assert_eq!(choose(COARSE, 384, 2, 12), (576, 2));
    }
}
