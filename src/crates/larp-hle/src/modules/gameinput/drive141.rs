//! Driving response from DualSense Enhanced 1.4.1. Gamepad audio, lights and mic are separate.
use super::{
    PadState,
    playstation::{Trigger, Triggers, encode_multi_position},
};
use std::sync::{
    LazyLock,
    atomic::{AtomicU32, AtomicU64, Ordering::Relaxed},
};
use std::time::Instant;
const BOOST: u8 = 3;
const DETAIL: u8 = 1;
static START: LazyLock<Instant> = LazyLock::new(Instant::now);
pub(super) fn ms() -> u64 {
    START.elapsed().as_millis() as u64 + 1
}
// Keep the existing audio/surface gate strictly land-only.
static PILOT: AtomicU64 = AtomicU64::new(0);
pub(super) fn set_seat(seat: crate::vehicle::Seat, kind: Option<u32>) {
    use crate::vehicle::Seat;
    let pilot = matches!(seat, Seat::BoatDriver | Seat::AircraftPilot);
    vehicle(matches!(seat, Seat::Driver), kind);
    PILOT.store(if pilot { ms() } else { 0 }, Relaxed);
}
static DRIVER: AtomicU64 = AtomicU64::new(0);
static PEAK: AtomicU32 = AtomicU32::new(0);
static TYPE: AtomicU32 = AtomicU32::new(0);
pub(super) fn vehicle(active: bool, kind: Option<u32>) {
    TYPE.store(kind.unwrap_or(u32::MAX), Relaxed);
    driving(active)
}
fn driving(active: bool) {
    DRIVER.store(if active { ms() } else { 0 }, Relaxed);
}
fn fresh(now: u64, last: u64, ttl: u64) -> bool {
    last != 0 && now.saturating_sub(last) < ttl
}
// Accumulate the largest haptics sample between polls. Never block the audio thread.
pub(super) fn surface(frames: &[[f32; 2]], channels: usize, out: &mut [f32]) {
    if channels < 4 || !fresh(ms(), DRIVER.load(Relaxed), 200) {
        return;
    }
    let detail = DETAIL as f32;
    for (src, dst) in frames.iter().zip(out.chunks_exact_mut(channels)) {
        for i in 0..2 {
            // Mild expansion of low-level detail; preserve peaks and stereo separation.
            let x = dst[i + 2];
            if src[i].is_finite() && x.abs() < 0.45 {
                dst[i + 2] = x * (1. + 0.22 * detail * (1. - x.abs() / 0.45));
            }
        }
    }
}
pub(super) fn audio(frames: &[[f32; 2]]) {
    if DRIVER.load(Relaxed) == 0 {
        return;
    }
    let peak = frames.iter().flatten().fold(0f32, |p, x| p.max(x.abs()));
    PEAK.fetch_max((peak * 800.0).min(255.0) as u32, Relaxed);
}

fn profile(kind: u32, brake: bool, strength: u8) -> u8 {
    match kind {
        2 if !brake => strength.saturating_add(1).min(4),
        7 if !brake => strength.saturating_sub(1),
        8 => 0,
        _ => strength,
    }
}
#[derive(Default)]
struct Load {
    steady: u64,
    last: u64,
    reference: u8,
    sampled: u64,
}
impl Load {
    fn update(&mut self, now: u64, accel: bool, old: u8, new: u8) -> bool {
        if !accel {
            self.steady = 0;
            self.reference = 0;
            self.sampled = 0;
            self.last = 0;
            return false;
        }
        if self.steady == 0 {
            self.steady = now;
        }
        // A falling edge can span several 16 ms samples. Only consider a
        // drop under sustained throttle, never a shift on a fixed timer.
        if !fresh(now, self.sampled, 96) || old >= self.reference {
            self.reference = old;
            self.sampled = now;
        }
        let reference = self.reference;
        if !fresh(now, self.steady, 360)
            && !fresh(now, self.last, 740)
            && (19..=180).contains(&reference)
            && u16::from(new) * 2 < u16::from(reference)
            && reference.saturating_sub(new) >= 12
        {
            self.reference = 0;
            self.sampled = 0;
            self.last = now;
            self.steady = now;
            return true;
        }
        false
    }
}
fn pedal(t: Trigger, brake: bool, boost: u8, dip: u8, pulse: bool) -> Trigger {
    if !matches!(t[0], 0 | 0x21) {
        return t;
    }
    // Do not inherit the end-only zone mask used by the title for R2.
    if pulse {
        return encode_multi_position(0x26, [0, 6, 7, 7, 7, 7, 7, 7, 7, 7], 24);
    }
    let base: [u8; 10] = if brake {
        [0, 1, 2, 3, 3, 4, 4, 4, 4, 4]
    } else {
        [0, 1, 2, 2, 3, 3, 3, 3, 3, 3]
    };
    let flags = u16::from_le_bytes([t[1], t[2]]);
    let bits = u32::from_le_bytes(t[3..7].try_into().unwrap());
    let zones = std::array::from_fn(|i| {
        if i == 0 {
            return 0;
        }
        let game = if flags & (1 << i) != 0 {
            1 + ((bits >> (3 * i)) & 7) as u8
        } else {
            0
        };
        (base[i] + boost)
            .max(game)
            .min(7)
            .saturating_sub(dip)
            .max(1)
    });
    encode_multi_position(0x21, zones, 0)
}
#[derive(Default)]
pub(super) struct Road {
    brake: f32,
    gas: f32,
    ripple: u64,
    last_peak: u64,
    spikes: u8,
    tick: u64,
    kind: u32,
    accel: bool,
    load: Load,
    drops: u32,
    force: u8,
    last_log: u64,
    count: u32,
    max_signal: u8,
    max_audio: u8,
    previous: u8,
    last_hit: u64,
    dip: u8,
    last_wave: u64,
    peak: u8,
    pub pressed: [bool; 2],
    active: bool,
}
impl Road {
    pub fn update(
        &mut self,
        raw: Triggers,
        motors: (u16, u16),
        levels: Triggers,
        allowed: bool,
    ) -> Triggers {
        let now = ms();
        let pilot = fresh(now, PILOT.load(Relaxed), 200);
        let active = allowed && (pilot || fresh(now, DRIVER.load(Relaxed), 200));
        let kind = TYPE.load(Relaxed);
        if !active || self.kind != kind || !self.active {
            self.ripple = 0;
            self.last_peak = 0;
            self.spikes = 0;
            self.kind = kind;
            self.load = Load::default();
            self.active = false;
            self.dip = 0;
            self.last_hit = 0;
            self.previous = 0;
            self.peak = 0;
            PEAK.store(0, Relaxed);
            if !active {
                return raw;
            }
        }
        if !self.active {
            tracing::debug!(pilot, "DualSense Enhanced: driver active");
            self.active = true;
            tracing::info!(kind, "DualSense Enhanced: vehicle profile");
        }
        let level = |t: Trigger| {
            if t[0] == 0x26 {
                (((t[3] & 7) as u16 + 1) * 30) as u8
            } else {
                0
            }
        };
        let signal = ((motors.0.max(motors.1) >> 8) as u8)
            .max(level(levels.left))
            .max(level(levels.right));
        self.peak = self.peak.max(signal);
        if now.saturating_sub(self.tick) >= 16 {
            self.tick = now;
            let a = PEAK.swap(0, Relaxed) as u8;
            let peak = self.peak.max(a);
            if (self.brake > 0.52 || self.gas > 0.65)
                && (30..160).contains(&peak)
                && peak > self.previous.saturating_add(17)
            {
                self.spikes = if fresh(now, self.last_peak, 175) {
                    self.spikes.saturating_add(1)
                } else {
                    1
                };
                self.last_peak = now;
                if self.spikes >= 2 && !fresh(now, self.ripple, 175) {
                    self.ripple = now;
                }
            }
            self.max_signal = self.max_signal.max(self.peak);
            self.max_audio = self.max_audio.max(a);
            if !fresh(now, self.last_log, 5000) {
                tracing::info!(
                    l2 = raw.left[0],
                    r2 = raw.right[0],
                    audio = self.max_audio,
                    rumble = self.max_signal,
                    pulses = self.count,
                    load_dips = self.drops,
                    kind,
                    "DualSense Enhanced: drive"
                );
                self.last_log = now;
                self.max_signal = 0;
                self.max_audio = 0;
            }
            self.peak = 0;
            if self.pressed.iter().any(|x| *x)
                && ((self.pressed[0] && matches!(raw.left[0], 0 | 0x21))
                    || (self.pressed[1] && matches!(raw.right[0], 0 | 0x21)))
                && impact(peak, self.previous, now, self.last_hit)
            {
                self.last_hit = now;
                self.force = peak;
                self.count = self.count.saturating_add(1);
                tracing::info!(peak, "DualSense Enhanced: short road pulse");
            }

            if !fresh(now, self.last_wave, 40) {
                self.dip = if peak > self.previous.saturating_add(12) {
                    (peak / 38 + 1).min(3)
                } else {
                    0
                };
                self.last_wave = now;
            }
            if self.load.update(
                now,
                !pilot
                    && self.accel
                    && matches!(kind, 0 | 2 | 7)
                    && !fresh(now, self.last_hit, 300),
                self.previous,
                peak,
            ) {
                self.drops = self.drops.saturating_add(1);
                tracing::info!(kind, peak, "DualSense: estimated shift pulse");
            }
            self.previous = peak;
        }
        let pulse = fresh(now, self.last_hit, if self.force > 165 { 155 } else { 108 });
        let side = |t: Trigger, i: usize| {
            if t[0] == 0 && !self.pressed[i] {
                return t;
            }
            // Pilot controls may receive continuous generic trigger rumble.
            // Only replace that fallback while this pedal is physically held.
            let t = if pilot
                && self.pressed[i]
                && t[0] == 0x26
                && t == if i == 0 { levels.left } else { levels.right }
            {
                [0; 11]
            } else {
                t
            };
            if self.pressed[i] && matches!(t[0], 0 | 0x21) {
                if pulse {
                    return kick(self.force, i == 0);
                }
                if !pilot && i == 1 && self.accel && fresh(now, self.load.last, 85) {
                    return encode_multi_position(0x26, [0, 5, 6, 7, 7, 7, 7, 7, 7, 7], 23);
                }
                if fresh(now, self.ripple, 72)
                    && ((i == 0 && self.brake > 0.52) || (i == 1 && self.gas > 0.65))
                {
                    return encode_multi_position(
                        0x26,
                        [0, 2, 2, 3, 3, 3, 3, 3, 3, 3],
                        if i == 0 { 16 } else { 29 },
                    );
                }
            }
            pedal(
                t,
                i == 0,
                profile(kind, i == 0, BOOST),
                if i == 1 && self.accel && fresh(now, self.load.last, 125) {
                    3
                } else if self.pressed[i] {
                    self.dip
                } else {
                    0
                },
                pulse && self.pressed[i],
            )
        };
        Triggers {
            left: side(raw.left, 0),
            right: side(raw.right, 1),
        }
    }
    pub(super) fn input(&mut self, state: &PadState) {
        self.brake = state.left_trigger;
        self.gas = state.right_trigger;
        self.accel = state.right_trigger > 0.60 && state.left_trigger < 0.08;
        self.pressed = [state.left_trigger > 0.10, state.right_trigger > 0.10];
    }
}
fn kick(peak: u8, brake: bool) -> Trigger {
    let force = (5 + peak / 40).min(8);
    let mut zones = [force; 10];
    zones[0] = 0;
    encode_multi_position(
        0x26,
        zones,
        if brake {
            21 + peak / 32
        } else {
            25 + peak / 24
        },
    )
}
fn impact(peak: u8, prev: u8, now: u64, last: u64) -> bool {
    peak >= 70 && peak.saturating_sub(prev) >= 36 && !fresh(now, last, 230)
}
#[cfg(test)]
mod tests {
    use super::*;
    #[test]
    fn pilot_triggers_do_not_change_surface_or_passengers() {
        use crate::vehicle::Seat;
        let mut road = Road::default();
        road.pressed = [true, true];
        let empty = Triggers::default();
        for (seat, kind) in [
            (Seat::BoatDriver, 9),
            (Seat::AircraftPilot, 1),
            (Seat::AircraftPilot, 6),
        ] {
            set_seat(seat, Some(kind));
            let t = road.update(empty, (0, 0), empty, true);
            assert_eq!(t.left[0], 0x21);
            assert_eq!(t.right[0], 0x21);
            assert_eq!(DRIVER.load(Relaxed), 0);
            assert_eq!(road.update(empty, (0, 0), empty, false), empty);
        }
        set_seat(Seat::Passenger, Some(9));
        assert_eq!(road.update(empty, (0, 0), empty, true), empty);
        set_seat(Seat::None, None);
    }
    #[test]
    fn stronger_pedals_and_impact() {
        for brake in [false, true] {
            let t = pedal([0; 11], brake, BOOST, 0, false);
            assert_eq!((t[3] >> 3) & 7, 3);
            assert_eq!(kick(200, brake)[3] >> 3 & 7, 7);
        }
    }
    #[test]
    fn shift_pulse_only_on_held_land_throttle() {
        use crate::vehicle::Seat;
        let mut road = Road::default();
        let mut state = PadState::default();
        state.right_trigger = 0.9;
        road.input(&state);
        let empty = Triggers::default();
        for (seat, kind, expect) in [
            (Seat::Driver, 0, 0x26),
            (Seat::BoatDriver, 9, 0x21),
            (Seat::AircraftPilot, 1, 0x21),
        ] {
            set_seat(seat, Some(kind));
            road.update(empty, (0, 0), empty, true);
            road.load.last = ms();
            let t = road.update(empty, (0, 0), empty, true);
            assert_eq!(t.right[0], expect);
            assert_eq!(t.left, empty.left);
        }
        set_seat(Seat::None, None);
    }
    #[test]
    fn multi_sample_shift_and_cooldown() {
        let mut l = Load::default();
        assert!(!l.update(1, true, 31, 31));
        assert!(!l.update(420, true, 31, 25));
        assert!(!l.update(440, true, 25, 18));
        assert!(l.update(460, true, 18, 10));
        assert!(!l.update(900, true, 31, 10));
        assert!(!l.update(1500, false, 31, 10));
        assert!(!l.update(1600, true, 31, 10));
    }
    #[test]
    fn surface_preserves_peaks_and_speaker() {
        driving(true);
        let mut out = [0.1, 0.2, 0.1, -0.8];
        surface(&[[0.1, -0.8]], 4, &mut out);
        driving(false);
        assert_eq!(out[..2], [0.1, 0.2]);
        assert_eq!(out[3], -0.8);
        assert!(out[2] > 0.1);
    }
    #[test]
    fn distinguish_load_and_impact() {
        let mut l = Load::default();
        assert!(!l.update(1, true, 90, 90));
        assert!(l.update(500, true, 90, 12));
        assert!(!l.update(1000, true, 90, 12));
        assert!(!l.update(1500, false, 90, 12));
        assert!(!l.update(1600, true, 190, 12));
        assert_eq!([0, 2, 7, 8].map(|i| profile(i, false, 2)), [2, 3, 1, 0]);
    }
    #[test]
    fn driver_signal_pulse_and_exit() {
        let mut road = Road::default();
        road.pressed = [false, true];
        let input = Triggers::default();
        assert_eq!(road.update(input, (0, 0), input, false), input);
        driving(true);
        let pedals = road.update(input, (0, 0), input, true);
        assert_eq!(pedals.left, input.left);
        assert_eq!(pedals.right[0], 0x21);
        std::thread::sleep(std::time::Duration::from_millis(20));
        driving(true);
        let hit = road.update(input, (26000, 0), input, true);
        assert_eq!(hit.right[0], 0x26);
        assert_eq!(hit.left, input.left);
        assert_eq!(road.count, 1);
        std::thread::sleep(std::time::Duration::from_millis(115));
        driving(true);
        let steady = road.update(input, (26000, 0), input, true);
        assert_eq!(steady.right[0], 0x21);
        assert_eq!(road.count, 1);
        driving(false);
        assert_eq!(road.update(input, (26000, 0), input, true), input);
    }

    #[test]
    fn restore_end_only_and_empty_pedals_from_last_drive() {
        let mut road = Road::default();
        let mut state = PadState::default();
        state.right_trigger = 1.0;
        road.input(&state);
        let mut raw = Triggers::default();
        raw.right = [33, 128, 0, 0, 0, 0, 0, 0, 0, 0, 0];
        vehicle(true, Some(0));
        let result = road.update(raw, (0, 0), Triggers::default(), true);
        assert_eq!(&result.right[..3], &[33, 254, 3]);
        assert_eq!(result.left, [0; 11]);
        state.left_trigger = 1.;
        state.right_trigger = 0.;
        road.input(&state);
        let pedals = road.update(Triggers::default(), (0, 0), Triggers::default(), true);
        assert_eq!(pedals.right, [0; 11]);
        assert_eq!(&pedals.left[..3], &[33, 254, 3]);
        vehicle(false, None);
        assert_eq!(road.update(raw, (0, 0), Triggers::default(), true), raw);
    }
}
