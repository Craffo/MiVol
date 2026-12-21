//! Pure MIDI domain. No shared buffers, callbacks, OS handles or heap allocation.
#![deny(unsafe_op_in_unsafe_fn)]
const PADS: [u8; 16] = [
    89, 90, 40, 41, 42, 43, 44, 45, 87, 88, 91, 92, 86, 93, 94, 95,
];
const MC: u64 = 1 << 40;

#[no_mangle]
pub extern "C" fn mivol_abi() -> u32 {
    1
}

// Bytes from low to high: kind, channel, number, value, signed delta,
// MC flag, pressed flag, reserved. Zero denotes an unsupported event.
fn packet(kind: u8, ch: u8, n: u8, v: u8, delta: i8, pressed: bool) -> u64 {
    u64::from_le_bytes([kind, ch, n, v, delta as u8, 0, pressed as u8, 0])
}

/// WinMM short message, mode 0 = standard, 1 = Mini, 2 = universal.
#[no_mangle]
pub extern "C" fn mivol_decode(data: u32, mode: u32, bank: u32) -> u64 {
    let status = data as u8;
    let n = (data >> 8) as u8 & 127;
    let v = (data >> 16) as u8 & 127;
    let ch = 1 + (status & 15);
    if mode > 2 || bank > 1 {
        return 0;
    }
    let b = bank as u8;
    if mode == 1 {
        match status {
            0xe8 => return MC | packet(1, 11, 9 + b, v, 0, v != 0),
            0xb0 if (16..=23).contains(&n) => {
                let step = (v & 63) as i8;
                if step == 0 {
                    return 0;
                }
                return MC
                    | packet(
                        1,
                        11,
                        n - 15 + 10 * b,
                        v,
                        if v >= 64 { -step } else { step },
                        true,
                    );
            }
            0x80 | 0x90 => {
                let down = status == 0x90 && v != 0;
                if n == 84 || n == 85 {
                    return MC | packet(4, 1, n - 84, v, 0, down);
                }
                let pos = if (32..=39).contains(&n) {
                    Some(n - 32)
                } else {
                    PADS.iter().position(|&x| x == n).map(|p| 8 + p as u8)
                };
                if let Some(i) = pos {
                    return MC | packet(2, 11, 24 * b + i, if down { v } else { 0 }, 0, down);
                }
            }
            _ => {}
        }
    }
    match status & 0xf0 {
        0xb0 => packet(1, ch, n, v, 0, v != 0),
        0x90 => packet(2, ch, n, v, 0, v != 0),
        0x80 => packet(2, ch, n, 0, 0, false),
        0xe0 if mode == 2 => packet(3, ch, 0, v, 0, v != 0),
        _ => 0,
    }
}

/// 0 = absolute, 1 = two's complement with neutral 64, 2 = signed MC delta.
#[no_mangle]
pub extern "C" fn mivol_position(
    start: f32,
    value: i32,
    mode: u32,
    step: i32,
    reverse: u32,
) -> f32 {
    let sign = if reverse == 0 { 1.0 } else { -1.0 };
    if mode == 0 {
        let v = value.clamp(0, 127);
        return (if reverse == 0 { v } else { 127 - v }) as f32 / 127.0;
    }
    let delta = match (mode, value) {
        (1, 0..=63) | (2, -63..=63) => value,
        (1, 65..=127) => value - 128,
        _ => 0,
    };
    (start + (delta * step.clamp(1, 10)) as f32 * sign / 100.0).clamp(0.0, 1.0)
}

#[cfg(test)]
mod tests {
    use super::*;
    #[test]
    fn generic() {
        for ch in 0..16 {
            for n in 0..128 {
                for v in [0, 1, 63, 64, 127] {
                    let raw = ch | (n << 8) | (v << 16);
                    let cc = mivol_decode(raw | 0xb0, 2, 0).to_le_bytes();
                    assert_eq!(
                        cc,
                        [1, ch as u8 + 1, n as u8, v as u8, 0, 0, (v > 0) as u8, 0]
                    );
                    assert_eq!(
                        mivol_decode(raw | 0x80, 2, 0),
                        mivol_decode((raw & 65535) | 0x90, 2, 0)
                    );
                    assert_eq!(mivol_decode(raw | 0xe0, 2, 0).to_le_bytes()[3], v as u8);
                }
            }
        }
        assert_eq!(mivol_decode(0xf8, 2, 0), 0);
        assert_eq!(mivol_decode(0xe8, 0, 0), 0);
    }
    #[test]
    fn mini() {
        for b in 0..2 {
            for (i, pad) in PADS.iter().enumerate() {
                let event = mivol_decode(0x7f0090 | ((*pad as u32) << 8), 1, b);
                assert_eq!(
                    event,
                    MC | packet(2, 11, 8 + 24 * b as u8 + i as u8, 127, 0, true)
                );
            }
            assert_eq!(mivol_decode(0x4010b0, 1, b), 0);
            assert_eq!(mivol_decode(0x4110b0, 1, b).to_le_bytes()[4], 255);
            assert_eq!(mivol_decode(0x7f00e8, 1, b).to_le_bytes()[2], 9 + b as u8);
        }
    }
    #[test]
    fn movement() {
        for v in 0..128 {
            assert_eq!(mivol_position(0.0, v, 0, 1, 1), (127 - v) as f32 / 127.0);
            for mode in 1..=2 {
                assert!((0.0..=1.0).contains(&mivol_position(0.5, v, mode, 10, 0)));
            }
        }
        assert_eq!(mivol_position(0.5, 64, 1, 1, 0), 0.5);
        assert_eq!(mivol_position(0.5, 127, 1, 5, 0), 0.45);
        assert_eq!(mivol_position(0.5, -1, 2, 5, 1), 0.55);
    }
}
