use super::{actions, *};
use crate::router::{array, match_input, mini, n, s, yes};
use std::{
    mem::{size_of, zeroed},
    ptr::null_mut,
    sync::atomic::{AtomicUsize, Ordering},
};
use windows_sys::Win32::Media::Audio::*;
pub static PENDING: [AtomicUsize; 4] = [const { AtomicUsize::new(0) }; 4];
pub static DROPS: [AtomicUsize; 4] = [const { AtomicUsize::new(0) }; 4];
pub fn enqueue(port: usize, session: usize, data: u32) {
    if (data & 240) == 240 {
        return;
    }
    if PENDING[port].fetch_add(1, Ordering::Relaxed) >= 1024
        || BUS.get().is_none_or(|tx| {
            tx.try_send(Msg::Midi(port, session, data, Instant::now()))
                .is_err()
        })
    {
        PENDING[port].fetch_sub(1, Ordering::Relaxed);
        DROPS[port].fetch_add(1, Ordering::Relaxed);
    }
}
// Cookie is a number, never a borrowed pointer. A late callback therefore
// cannot dereference a released device. No calls back into WinMM here.
unsafe extern "system" fn input(_: HMIDIIN, msg: u32, cookie: usize, word: usize, _: usize) {
    if msg == 0x3c3 {
        enqueue(cookie & 3, cookie >> 2, word as u32)
    }
}
fn name(index: usize, out: bool) -> String {
    // SAFETY: local caps buffers have the documented size. Copy packed fields.
    unsafe {
        if out {
            let mut caps: MIDIOUTCAPSW = zeroed();
            if midiOutGetDevCapsW(index, &mut caps, size_of::<MIDIOUTCAPSW>() as u32) == 0 {
                let a = caps.szPname;
                return text(&a);
            }
        } else {
            let mut caps: MIDIINCAPSW = zeroed();
            if midiInGetDevCapsW(index, &mut caps, size_of::<MIDIINCAPSW>() as u32) == 0 {
                let a = caps.szPname;
                return text(&a);
            }
        }
    }
    String::new()
}
pub fn devices(out: bool) -> Vec<String> {
    let count = unsafe {
        if out {
            midiOutGetNumDevs()
        } else {
            midiInGetNumDevs()
        }
    };
    (0..count).map(|i| name(i as usize, out)).collect()
}
#[derive(Default)]
pub struct Port {
    handle: HMIDIIN,
    pub online: bool,
    pub session: usize,
    pub label: String,
    pub conflict: HashSet<String>,
    pub pending_confirm: bool,
    pub stale: usize,
    pub peak: usize,
    pub drops: usize,
    pub index: usize,
}
impl Port {
    pub fn close(&mut self) {
        self.online = false;
        if !self.handle.is_null() {
            // SAFETY: this type is the sole owner of its WinMM input handle.
            unsafe {
                midiInStop(self.handle);
                midiInReset(self.handle);
                midiInClose(self.handle);
            }
            self.handle = null_mut();
        }
    }
    pub fn poll(
        &mut self,
        slot: usize,
        want: Option<&str>,
        names: &[String],
        force: bool,
        confirm: bool,
        lab: bool,
    ) -> bool {
        let old = (self.label.clone(), self.online, self.session);
        let w = want.unwrap_or("\0");
        let key = w.to_lowercase();
        if confirm {
            self.conflict.remove(&key);
        }
        let found = match_input(w, names);
        if found.is_err() {
            self.conflict.insert(key.clone());
        }
        self.pending_confirm = self.conflict.contains(&key);
        let index = found.ok().flatten().filter(|_| !self.pending_confirm);
        if !force && self.online && index == Some(self.index) && names[self.index] == self.label {
            return false;
        }
        self.close();
        self.label = if self.pending_confirm {
            "F2 · Ricollega / Reconnect".into()
        } else if w == "\0" {
            "—".into()
        } else {
            format!(
                "Offline · {}",
                if w.is_empty() { "X-TOUCH MINI" } else { w }
            )
        };
        if let Some(i) = index {
            self.session += 1;
            self.index = i;
            if lab {
                self.online = true
            } else {
                // SAFETY: validated index, callback has process lifetime, slot in 0..4.
                unsafe {
                    let r = midiInOpen(
                        &mut self.handle,
                        i as u32,
                        input as *const () as usize,
                        (self.session << 2) | slot,
                        CALLBACK_FUNCTION,
                    );
                    if r == 0 {
                        self.online = name(self.handle as usize, false) == names[i]
                            && midiInStart(self.handle) == 0;
                    } else {
                        self.handle = null_mut();
                    }
                    if !self.online {
                        self.close();
                    }
                }
            }
            self.label = if self.online {
                names[i].clone()
            } else {
                "MIDI busy / errore".into()
            };
        }
        old != (self.label.clone(), self.online, self.session)
    }
}
impl Drop for Port {
    fn drop(&mut self) {
        self.close()
    }
}
#[derive(Default)]
pub struct Output {
    handle: HMIDIOUT,
    sent: [u8; 26],
    pub connected: bool,
    port: String,
}
impl Output {
    pub fn reset(&mut self) {
        if !self.handle.is_null() {
            unsafe {
                midiOutClose(self.handle);
            }
            self.handle = null_mut();
        }
        self.connected = false;
        self.port.clear();
    }
    pub fn open(&mut self, port: &str) {
        if self.connected && self.port == port {
            return;
        }
        self.reset();
        let names = devices(true);
        let Ok(Some(index)) = match_input(port, &names) else {
            return;
        };
        // SAFETY: synchronous short messages only, no retained buffers.
        unsafe {
            if midiOutOpen(&mut self.handle, index as u32, 0, 0, 0) != 0 {
                self.handle = null_mut();
                return;
            }
        }
        if name(self.handle as usize, true) != names[index] {
            self.reset();
            return;
        }
        self.sent = [255; 26];
        self.port = port.into();
        self.connected = true;
    }
    pub fn send(&mut self, values: &[u8; 26]) {
        if !self.connected {
            return;
        }
        const NOTES: [u32; 18] = [
            89, 90, 40, 41, 42, 43, 44, 45, 87, 88, 91, 92, 86, 93, 94, 95, 84, 85,
        ];
        for (i, &v) in values.iter().enumerate() {
            if v == self.sent[i] {
                continue;
            }
            let raw = if i < 8 {
                0xb0 | ((48 + i as u32) << 8)
            } else {
                0x90 | (NOTES[i - 8] << 8)
            };
            if unsafe { midiOutShortMsg(self.handle, raw | ((v as u32) << 16)) } != 0 {
                self.reset();
                return;
            }
            self.sent[i] = v;
        }
    }
}
impl Drop for Output {
    fn drop(&mut self) {
        self.reset()
    }
}
#[derive(Default)]
pub struct Lights {
    pub out: Output,
    pub mc: bool,
    pub standard: bool,
    pub touched: u64,
    pub preview: Option<[u8; 26]>,
    pub effect: i64,
    pub rule: Option<i64>,
    prev: HashMap<String, u32>,
    until: HashMap<String, u64>,
    origin: u64,
    base: [u8; 26],
    reserved: [bool; 16],
    pub dirty: bool,
    next_base: u64,
    next_rule: u64,
}
impl Lights {
    pub fn reset(&mut self) {
        self.out.reset();
        self.mc = false;
        self.standard = false;
        self.dirty = true;
        self.preview = None;
    }
    pub fn render(
        &mut self,
        cfg: &Value,
        b: &Board,
        port: &Port,
        bank: usize,
        audio: &Audio,
        ms: u64,
        lab: bool,
    ) -> u64 {
        if lab
            || b.generic
            || !port.online
            || !mini(&port.label)
            || (!yes(cfg, "Enabled", true) && self.preview.is_none())
            || !(self.mc
                || !self.standard && (yes(cfg, "Instant", false) || self.preview.is_some()))
        {
            self.out.reset();
            return 1000;
        }
        self.out.open(&port.label);
        if !self.out.connected {
            return 2000;
        }
        if let Some(frame) = self.preview {
            self.out.send(&frame);
            return 250;
        }
        if ms >= self.next_rule {
            self.rule = None;
            self.next_rule = ms + 1200;
            let rules = array(cfg, "Rules");
            if !rules.is_empty() {
                let focus = actions::app(actions::foreground())
                    .unwrap_or_default()
                    .to_lowercase();
                let list = if rules.iter().any(|r| n(r, "Trigger", 0) != 0) {
                    actions::running()
                } else {
                    HashMap::new()
                };
                for rule in rules {
                    let app = s(rule, "App").to_lowercase();
                    let pid = list.get(&app).copied().unwrap_or(0);
                    let last = self.prev.insert(app.clone(), pid);
                    if pid != 0 && last.is_some_and(|p| p != pid) {
                        self.until.insert(app.clone(), ms + 8000);
                    }
                    let active = match n(rule, "Trigger", 0) {
                        0 => focus == app,
                        1 => pid != 0,
                        _ => pid != 0 && self.until.get(&app).is_some_and(|&v| v > ms),
                    };
                    if active && self.rule.is_none() {
                        self.rule = Some(n(rule, "Effect", 0));
                    }
                }
            }
        }
        let idle = ms.saturating_sub(self.touched) as i64;
        let start = n(cfg, "Seconds", 60).clamp(5, 3600) * 1000;
        let rest = n(cfg, "RestSeconds", 0).clamp(0, 86400) * 1000;
        let effect = if idle < 5000 {
            0
        } else if let Some(rule) = self.rule {
            rule
        } else if idle < start || n(cfg, "Idle", 0) == 0 {
            0
        } else if rest > 0 && idle >= start + rest {
            6
        } else {
            n(cfg, "Idle", 0)
        };
        if self.effect != effect {
            self.effect = effect;
            self.origin = ms;
        }
        if self.dirty || ms >= self.next_base {
            self.next_base = ms + 300;
            self.dirty = false;
            self.base = [0; 26];
            self.reserved = [false; 16];
            self.base[24 + bank] = 127;
            let mut cache = HashMap::new();
            let mut read = |id: &str| {
                *cache
                    .entry(id.to_owned())
                    .or_insert_with(|| audio.get(&resolve(id)))
            };
            for i in 0..8 {
                if let Some(index) = b.lookup(&format!("CC:11:{}", 1 + bank * 10 + i)) {
                    let item = &b.items[index];
                    if let Some((v, m)) = read(&item.target) {
                        let style = match n(&item.map, "Ring", 0) {
                            0 => n(cfg, "Style", 0) + 1,
                            x => x,
                        };
                        if v > 0.0 && style != 3 && (!m || !yes(cfg, "DarkMuted", false)) {
                            self.base[i] = (11.0 * v).round_ties_even().clamp(1.0, 11.0) as u8
                                + if style == 2 { 0 } else { 32 };
                        }
                    }
                }
            }
            for i in 0..16 {
                if let Some(index) = b.lookup(&format!("Note:11:{}", 8 + bank * 24 + i)) {
                    let lamp = n(&b.items[index].map, "Lamp", 0);
                    let target = match lamp {
                        1 => Some(""),
                        2..=10 => {
                            Some(b.items[index / 33 * 33 + lamp as usize - 2].target.as_str())
                        }
                        11 => Some("mic"),
                        12 => Some("master"),
                        _ => b.mute_target(index),
                    };
                    if let Some(id) = target {
                        self.reserved[i] = true;
                        let mode = n(cfg, "Mute", 0);
                        if read(id).is_some_and(|(_, mute)| mute != (mode == 1)) {
                            self.base[8 + i] = if mode == 2 { 1 } else { 127 };
                        }
                    }
                }
            }
        }
        let mut values = self.base;
        let delay = animate(cfg, effect, ms - self.origin, &mut values, &self.reserved);
        self.out.send(&values);
        delay
    }
}
fn animate(cfg: &Value, e: i64, ms: u64, values: &mut [u8; 26], reserved: &[bool; 16]) -> u64 {
    if e == 0 {
        return 250;
    }
    if e >= 7 {
        let Some(seq) = array(cfg, "Sequences").get((e - 7) as usize) else {
            return 250;
        };
        let frames = array(seq, "Frames");
        let duration = |x: &Value| n(x, "Ms", 250).clamp(50, 30000) as u64;
        let total = frames.iter().map(duration).sum::<u64>().max(1);
        let mut t = if yes(seq, "Loop", true) {
            ms % total
        } else {
            ms
        };
        for f in frames {
            if t < duration(f) {
                for (i, r) in array(f, "Rings").iter().take(8).enumerate() {
                    let v = r.as_i64().unwrap_or(0).clamp(-11, 11);
                    values[i] = if v > 0 { 32 + v as u8 } else { (-v) as u8 };
                }
                for i in 0..16 {
                    if !reserved[i] || !yes(seq, "Protect", true) {
                        values[i + 8] = if n(f, "Keys", 0) & (1 << i) != 0 {
                            127
                        } else {
                            0
                        };
                    }
                }
                return (duration(f) - t).min(250);
            }
            t -= duration(f);
        }
        return 250;
    }
    let t = ms as f64 * n(cfg, "Speed", 100) as f64 / 100000.0;
    for i in 0..8 {
        let phi = t * 2.0 - i as f64 * 0.78;
        let a = match e {
            1 => 0.5 + 0.5 * phi.sin(),
            2 => 0.5 - 0.5 * (t * 1.8).cos(),
            3 => (1.0 - (3.5 - 3.5 * (t * 1.65).cos() - i as f64).abs() * 0.65).max(0.0),
            4 => 0.5 + 0.5 * (phi * 1.4).sin(),
            5 => (1.0 - ((t * 0.48 + (8 - i) as f64 * 0.125) % 1.0)).powi(2),
            _ => 0.0,
        };
        let steps = (11.0 * a).round_ties_even() as u8;
        values[i] = if steps == 0 || e == 4 {
            steps
        } else {
            32 + steps
        };
        for row in 0..2 {
            let j = i + row * 8;
            if !reserved[j] && yes(cfg, "AnimateKeys", true) {
                values[8 + j] = if a > if row == 0 { 0.78 } else { 0.44 } {
                    127
                } else {
                    0
                };
            }
        }
    }
    if e == 6 {
        250
    } else {
        60
    }
}
