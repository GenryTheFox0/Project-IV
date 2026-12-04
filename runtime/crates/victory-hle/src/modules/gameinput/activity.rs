//! Project IV device selection from deliberate input at the existing poll.
//! The mouse position here accumulates captured relative motion; it is not
//! the Windows cursor position, so recentering cannot select the keyboard.
use super::{KeyState, MouseState, PadState, PADS};
use std::sync::atomic::{AtomicBool, Ordering};
use std::sync::{LazyLock, Mutex};

static KEYBOARD: AtomicBool = AtomicBool::new(true);
static PREVIOUS: Mutex<Activity> = Mutex::new(Activity { pads: [None; PADS], keys: Vec::new(), mouse: None });

/// Opt-in to Project IV's automatic prompt selection. Fixed keyboard and
/// gamepad modes retain their existing policy.
pub(super) fn enabled() -> bool {
    static ON: LazyLock<bool> = LazyLock::new(|| std::env::var_os("VICTORY_AUTO_INPUT").is_some_and(|v| v == "1"));
    *ON
}

pub(super) fn keyboard_active() -> bool { KEYBOARD.load(Ordering::Relaxed) }

pub(super) fn sample(pads: &[Option<PadState>; PADS], keys: &[KeyState], mouse: Option<MouseState>, menu_open: bool) {
    let changed = PREVIOUS.lock().unwrap_or_else(|e| e.into_inner()).changed(pads, keys, mouse);
    if !menu_open && let Some(keyboard) = changed {
        if KEYBOARD.swap(keyboard, Ordering::Relaxed) != keyboard {
            tracing::info!(keyboard, "Project IV active input changed");
        }
    }
}

#[derive(Default)]
struct Activity {
    pads: [Option<PadState>; PADS],
    keys: Vec<u8>,
    mouse: Option<MouseState>,
}

impl Activity {
    fn changed(&mut self, pads: &[Option<PadState>; PADS], keys: &[KeyState], mouse: Option<MouseState>) -> Option<bool> {
        let keyboard = keys.iter().any(|k| !self.keys.contains(&k.virtual_key));
        let mouse_used = mouse.is_some_and(|now| self.mouse.is_some_and(|old| {
            now.buttons & !old.buttons != 0
                || now.position_x.abs_diff(old.position_x).saturating_add(now.position_y.abs_diff(old.position_y)) >= 2
                || now.wheel_x != old.wheel_x || now.wheel_y != old.wheel_y
        }));
        let pad_used = pads.iter().zip(&self.pads).any(|(now, old)| {
            let Some(now) = now else { return false };
            let before = old.unwrap_or_default();
            let axis = |value: f32, old: f32| {
                value.abs() > 0.25 && (old.abs() <= 0.25 || (value - old).abs() > 0.08)
            };
            now.buttons & !before.buttons != 0
                || axis(now.left_x, before.left_x) || axis(now.left_y, before.left_y)
                || axis(now.right_x, before.right_x) || axis(now.right_y, before.right_y)
                || axis(now.left_trigger, before.left_trigger) || axis(now.right_trigger, before.right_trigger)
        });
        self.pads = *pads;
        self.keys.clear();
        self.keys.extend(keys.iter().map(|k| k.virtual_key));
        self.mouse = mouse;
        if keyboard || mouse_used { Some(true) } else if pad_used { Some(false) } else { None }
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn held_controls_drift_and_capture_reset_do_not_flip_the_device() {
        let mut activity = Activity::default();
        let mut pads = [None; PADS];
        pads[0] = Some(PadState::default());
        let mut mouse = MouseState::default();
        assert_eq!(activity.changed(&pads, &[], Some(mouse)), None);
        pads[0].as_mut().unwrap().right_x = 0.1;
        assert_eq!(activity.changed(&pads, &[], Some(mouse)), None);
        pads[0].as_mut().unwrap().buttons = super::super::A;
        assert_eq!(activity.changed(&pads, &[], Some(mouse)), Some(false));
        assert_eq!(activity.changed(&pads, &[], Some(mouse)), None);
        mouse.position_x = 4;
        assert_eq!(activity.changed(&pads, &[], Some(mouse)), Some(true));
        assert_eq!(activity.changed(&pads, &[], None), None);
        mouse.position_x = 10000;
        assert_eq!(activity.changed(&pads, &[], Some(mouse)), None);
        pads[0].as_mut().unwrap().left_trigger = 0.8;
        assert_eq!(activity.changed(&pads, &[], Some(mouse)), Some(false));
        let held = [KeyState { virtual_key: b'W', ..Default::default() }];
        assert_eq!(activity.changed(&pads, &held, Some(mouse)), Some(true));
        assert_eq!(activity.changed(&pads, &held, Some(mouse)), None);
    }

    #[test]
    fn a_slow_stick_crossing_the_dead_zone_selects_the_gamepad_once() {
        let mut activity = Activity::default();
        let mut pads = [None; PADS];
        pads[0] = Some(PadState::default());
        for value in [0.02, 0.08, 0.13, 0.18, 0.22, 0.25] {
            pads[0].as_mut().unwrap().right_x = value;
            assert_eq!(activity.changed(&pads, &[], None), None);
        }
        pads[0].as_mut().unwrap().right_x = 0.27;
        assert_eq!(activity.changed(&pads, &[], None), Some(false));
        for value in [0.29, 0.30, 0.28, 0.27, 0.29] {
            pads[0].as_mut().unwrap().right_x = value;
            assert_eq!(activity.changed(&pads, &[], None), None);
        }
        // Returning through neutral is not a new gamepad action. A gentle
        // push in the opposite direction does select it on crossing.
        for value in [0.21, 0.1, 0.0, -0.06, -0.12, -0.18, -0.24] {
            pads[0].as_mut().unwrap().right_x = value;
            assert_eq!(activity.changed(&pads, &[], None), None);
        }
        pads[0].as_mut().unwrap().right_x = -0.26;
        assert_eq!(activity.changed(&pads, &[], None), Some(false));
    }
}
