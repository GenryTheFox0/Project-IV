//! The title's first-person view, which no control of its reaches
//! (`larp_game::hooks::FirstPerson`): the settings' `first_person`, its
//! row of the menu, or F7.
//!
//! The title's own test for that view is true when its view mode is 2; its
//! camera selector then picks the first-person camera. While the option is
//! on, the mode is kept at 2 from the selector's entry ([`selecting`]),
//! which runs on the title's camera thread; switched off, the value found
//! there is put back. A short black cut, as when the title changes view.
//! The hook: `apps/larp` `hooks.rs` `first_person`.

use std::sync::atomic::{AtomicBool, AtomicU32, Ordering};

const FIRST_PERSON: u32 = 2;

static ON: AtomicBool = AtomicBool::new(false);
/// The mode is ours, and what the title's was.
static HELD: AtomicBool = AtomicBool::new(false);
static SAVED: AtomicU32 = AtomicU32::new(0);

#[derive(Clone, Copy, PartialEq, Eq)]
enum VehicleView {
    Follow,
    Exterior,
    Interior,
}

fn requested(manual: bool, seated: bool, cinema: bool, policy: VehicleView) -> bool {
    if cinema {
        return false;
    }
    if !seated {
        return manual;
    }
    match policy {
        VehicleView::Follow => manual,
        VehicleView::Exterior => false,
        VehicleView::Interior => true,
    }
}

fn active_view() -> bool {
    static POLICY: std::sync::OnceLock<VehicleView> = std::sync::OnceLock::new();
    let policy =
        *POLICY.get_or_init(
            || match std::env::var("PROJECT_IV_VEHICLE_VIEW").as_deref() {
                Ok("exterior") => VehicleView::Exterior,
                Ok("interior") => VehicleView::Interior,
                _ => VehicleView::Follow,
            },
        );
    let manual = on();
    if !manual && policy != VehicleView::Interior {
        return false;
    }
    let cinema = crate::vehicle::is_true_cinematic_camera_active();
    let seated =
        policy != VehicleView::Follow && crate::vehicle::seat() != crate::vehicle::Seat::None;
    requested(manual, seated, cinema, policy)
}

/// The option's value (`crate::settings`).
pub fn set(on: bool) {
    ON.store(on, Ordering::Release);
    larp_gpu::framewarp::set_first_person(on);
}

pub fn on() -> bool {
    ON.load(Ordering::Acquire)
}

// A persistent user choice belongs to the selector. A transient request
// was repeatedly consumed and reset by the game (353 releases for 3 changes).
// Do not touch the request, transition or audio fields here.
/// At the entry of the title's camera selector: the view mode at `mode`
/// is made first person while the option is on, and the title's own again
/// once it is off.
///
/// # Safety
/// `mode` is the title's view mode, readable and writable, on the thread
/// that selects the camera.
pub unsafe fn selecting(mode: *mut u32) {
    // SAFETY: the caller's view mode.
    let now = unsafe { mode.read_unaligned() };
    if active_view() {
        if now != FIRST_PERSON {
            if !HELD.swap(true, Ordering::Relaxed) {
                SAVED.store(now, Ordering::Relaxed);
            }
            // SAFETY: as above.
            unsafe { mode.write_unaligned(FIRST_PERSON) };
        }
    } else if HELD.swap(false, Ordering::Relaxed) {
        // SAFETY: as above.
        // A scene or the vehicle camera may already have picked a fresh view.
        // Only give back a value that the layer is still overriding.
        if now == FIRST_PERSON {
            unsafe { mode.write_unaligned(SAVED.load(Ordering::Relaxed)) };
        }
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn project_iv_view_transitions() {
        use VehicleView::*;
        assert!(requested(true, false, false, Exterior));
        assert!(!requested(true, true, false, Exterior));
        assert!(requested(true, true, false, Follow));
        assert!(!requested(false, true, false, Follow));
        assert!(requested(false, true, false, Interior));
        assert!(!requested(false, false, false, Interior));
        for policy in [Follow, Interior, Exterior] {
            assert!(!requested(true, true, true, policy));
            assert!(!requested(true, false, true, policy));
        }
    }

    #[test]
    fn holds_first_person_and_gives_the_titles_mode_back() {
        let mut mode = 1u32;
        // SAFETY: a u32 of the test's own.
        let mut select = || unsafe {
            selecting(&mut mode);
            mode
        };
        assert_eq!(select(), 1);
        set(true);
        assert_eq!(select(), FIRST_PERSON);
        // Long holds must not turn a transient game request on and off.
        for _ in 0..512 {
            assert_eq!(select(), FIRST_PERSON);
        }
        set(false);
        assert_eq!(select(), 1);
        assert_eq!(select(), 1);
        // A vehicle/scene taking ownership before V is released wins.
        set(true);
        assert_eq!(select(), FIRST_PERSON);
        mode = 0;
        set(false);
        unsafe { selecting(&mut mode) };
        assert_eq!(mode, 0);
    }
}
