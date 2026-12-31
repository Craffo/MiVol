mod actions;
mod audio;
mod midi;
mod pipe;
mod tray;
use crate::router::{array, compile, mini, n, s, yes, Board};
use crate::storage::{atomic, read};
use audio::Audio;
use serde_json::{json, Value};
use std::{
    collections::{HashMap, HashSet, VecDeque},
    fs,
    path::PathBuf,
    sync::{
        atomic::Ordering,
        mpsc::{sync_channel, RecvTimeoutError, SyncSender},
        OnceLock,
    },
    time::{Duration, Instant},
};
use windows::Win32::System::Com::{CoInitializeEx, CoUninitialize, COINIT_MULTITHREADED};
use windows_sys::Win32::{Foundation::*, System::Threading::*};

static BUS: OnceLock<SyncSender<Msg>> = OnceLock::new();
enum Msg {
    Midi(usize, usize, u32, Instant),
    Command(u32, bool, Value, SyncSender<Value>),
    Detach,
    Scan,
    Sleep(bool),
    Quit,
}
fn wide(t: &str) -> Vec<u16> {
    t.encode_utf16().chain([0]).collect()
}
fn text(t: &[u16]) -> String {
    String::from_utf16_lossy(&t[..t.iter().position(|&x| x == 0).unwrap_or(t.len())])
}
fn resolve(target: &str) -> String {
    if target == "focus" {
        actions::app(actions::foreground())
            .map(|x| format!("app:{x}"))
            .unwrap_or_default()
    } else {
        target.to_owned()
    }
}
struct Hold {
    slot: usize,
    pid: u32,
    start: u64,
    key: u32,
    app: Option<String>,
}
struct Host {
    dir: PathBuf,
    profile: Value,
    boards: [Board; 4],
    ports: [midi::Port; 4],
    names: Vec<String>,
    audio: Audio,
    lights: midi::Lights,
    desktop: actions::Desktop,
    bank: usize,
    editor: u32,
    wake_window: usize,
    monitor: bool,
    dialog: bool,
    valid: bool,
    sleeping: bool,
    lab: bool,
    since: Instant,
    scan_due: u64,
    audio_due: u64,
    led_due: u64,
    save_due: u64,
    barrier: Instant,
    quick: bool,
    hold: Option<Hold>,
    blocked: Option<(u32, u32, u64)>,
    undo: Option<(usize, Value)>,
    events: VecDeque<Value>,
    lost: usize,
    seen: u64,
    times: Vec<u64>,
    dirty: bool,
    status_due: u64,
    preview: Option<(usize, String)>,
    learn_raw: bool,
    result: String,
    changed: Option<(String, f32, bool)>,
    follow: bool,
    lab_target: String,
}
impl Host {
    fn new(dir: PathBuf, lab: bool, monitor: bool) -> Self {
        let mut host = Self {
            audio: Audio::new(dir.join("engine-levels.json")),
            dir,
            profile: Value::Null,
            boards: Default::default(),
            ports: Default::default(),
            names: vec![],
            lights: Default::default(),
            desktop: Default::default(),
            bank: 0,
            editor: 0,
            wake_window: 0,
            monitor,
            dialog: false,
            valid: false,
            sleeping: false,
            lab,
            since: Instant::now(),
            scan_due: 0,
            audio_due: 0,
            led_due: 0,
            save_due: 0,
            barrier: Instant::now(),
            quick: true,
            hold: None,
            blocked: None,
            undo: None,
            events: VecDeque::with_capacity(128),
            lost: 0,
            seen: 0,
            times: Vec::with_capacity(512),
            dirty: true,
            status_due: 0,
            preview: None,
            learn_raw: false,
            result: String::new(),
            changed: None,
            follow: false,
            lab_target: "app:MiVol.SessionTests".into(),
        };
        host.reload();
        host
    }
    fn ms(&self) -> u64 {
        self.since.elapsed().as_millis() as u64
    }
    fn cancel(&mut self) {
        self.hold = None;
        self.blocked = None;
        for b in &mut self.boards {
            b.reset()
        }
        self.barrier = Instant::now();
        self.events.clear();
        self.dirty = true;
    }
    fn emit(&mut self, event: Value) {
        if self.editor == 0 {
            return;
        }
        // Post only an empty -> nonempty edge. Delivery can fail or be delayed
        // without blocking the mixer. The editor also has a slow heartbeat.
        if self.events.is_empty() && self.wake_window != 0 {
            use windows_sys::Win32::UI::WindowsAndMessaging::{
                GetWindowThreadProcessId, PostMessageW,
            };
            let hwnd = self.wake_window as HWND;
            let mut pid = 0;
            unsafe {
                GetWindowThreadProcessId(hwnd, &mut pid);
                if pid == self.editor {
                    PostMessageW(hwnd, 0x8110, 0, 0);
                }
            }
        }
        if self.events.len() == 128 {
            self.events.pop_front();
            self.lost += 1;
        }
        self.events.push_back(event)
    }
    fn reload(&mut self) {
        self.preview = None;
        self.lights.preview = None;
        let p = read(&self.dir.join("profile.json")).unwrap_or(Value::Null);
        let Ok(boards) = compile(&p) else {
            self.valid = false;
            self.monitor = true;
            self.cancel();
            self.result = "Profilo non valido / Invalid profile".into();
            return;
        };
        self.valid = true;
        if self.profile != p {
            self.undo = None;
            self.bank = 0;
        }
        self.profile = p;
        self.boards = boards;
        self.quick = !fs::read_to_string(self.dir.join("interface.ini"))
            .unwrap_or_default()
            .lines()
            .nth(2)
            .is_some_and(|v| v == "hold-off");
        self.follow = self
            .boards
            .iter()
            .any(|b| b.items.iter().any(|x| x.target == "softmaster"));
        if !self.monitor && !self.follow {
            self.audio.restore()
        }
        self.cancel();
        self.scan(false, None);
        self.audio_due = 0;
        self.led_due = 0;
        self.lights.dirty = true;
    }
    fn scan(&mut self, force: bool, confirm: Option<usize>) {
        if self.sleeping {
            return;
        }
        let list = if self.lab {
            (0..4).map(|i| format!("Lab{}", i + 1)).collect()
        } else {
            midi::devices(false)
        };
        if list != self.names {
            self.dirty = true;
            self.names = list
        }
        let mut ready = true;
        for i in 0..4 {
            let b = &mut self.boards[i];
            let want = if let Some((_, ref name)) =
                self.preview.as_ref().filter(|(index, _)| *index == i)
            {
                Some(name.as_str())
            } else {
                b.want.as_deref()
            };
            let enabled = want.is_some_and(|w| w != "\0");
            let reconnect = confirm == Some(i) || confirm == Some(4);
            if self.ports[i].poll(
                i,
                want,
                &self.names,
                force || reconnect,
                reconnect,
                self.lab,
            ) {
                b.reset();
                self.dirty = true;
                if i == 0 {
                    self.hold = None;
                    self.blocked = None;
                    self.lights.reset();
                    self.led_due = 0;
                }
            }
            if enabled && !self.ports[i].online {
                ready = false
            }
        }
        self.scan_due = self.ms() + if ready { 6000 } else { 2500 };
    }
    fn mode(&mut self, monitor: bool) {
        self.monitor = monitor || !self.valid;
        self.cancel();
        self.audio_due = 0;
        if !self.monitor && !self.follow {
            self.audio.restore()
        }
    }
    fn change(&mut self, slot: usize, map: Value) -> bool {
        if self.lab || self.boards[0].generic || slot >= 66 {
            return false;
        }
        let file = self.dir.join("profile.json");
        if read(&file).as_ref() != Some(&self.profile) {
            return false;
        }
        let mut next = self.profile.clone();
        next["Slots"][slot] = map;
        let Ok(mut boards) = compile(&next) else {
            return false;
        };
        if !atomic(&file, &next) {
            return false;
        }
        self.boards[0].items[slot] = std::mem::take(&mut boards[0].items[slot]);
        self.profile = next;
        self.dirty = true;
        self.led_due = 0;
        self.lights.dirty = true;
        self.emit(json!({"reload":true}));
        true
    }
    fn check_hold(&mut self, ms: u64) {
        let Some(h) = self.hold.as_mut() else { return };
        if ms - h.start >= 6000 {
            self.hold = None;
            self.emit(json!({"hint":"Tempo scaduto / Timed out"}));
            return;
        }
        if h.app.is_none() && ms - h.start >= 1000 {
            let app = actions::app(h.pid).unwrap_or_default();
            if actions::foreground() != h.pid
                || app.is_empty()
                || app.contains(',')
                || h.pid == self.editor
                || matches!(
                    app.to_lowercase().as_str(),
                    "dwm"
                        | "shellexperiencehost"
                        | "applicationframehost"
                        | "startmenuexperiencehost"
                        | "lockapp"
                        | "logonui"
                )
            {
                self.hold = None;
                self.emit(json!({"hint":"Assegnazione annullata / Cancelled"}));
                return;
            }
            h.app = Some(app.clone());
            self.emit(json!({"hint":app,"hold":true}));
        }
    }
    fn finish_hold(&mut self, ms: u64) {
        let Some(h) = self.hold.take() else { return };
        let old = self.boards[0].items[h.slot].map.clone();
        if ms - h.start < 1000 {
            self.toggle(s(&old, "Target"));
            return;
        }
        if ms - h.start >= 6000 || h.pid != actions::foreground() {
            return;
        }
        let Some(app) = h.app else { return };
        if actions::app(h.pid) != Some(app.clone())
            || s(&old, "Target") == "softmaster" && self.audio.master.gain < 1.0
        {
            return;
        }
        let mut next = old.clone();
        next["Name"] = json!(app
            .trim_end_matches(".Client.WinUI")
            .chars()
            .take(18)
            .collect::<String>());
        next["Target"] = json!(format!("app:{app}"));
        if self.change(h.slot, next) {
            self.undo = Some((h.slot, old));
            self.emit(json!({"hint":format!("OK · {app}")}));
        }
    }
    fn write(&mut self, target: &str, value: Option<f32>, mute: Option<bool>) {
        if self.monitor || self.dialog || self.sleeping || self.lab && target != self.lab_target {
            return;
        }
        let ok = self.audio.set(target, value, mute);
        if !ok {
            self.result = "Sorgente non disponibile / Source unavailable".into();
            return;
        }
        if target == "softmaster" {
            self.audio_due = self.audio_due.min(self.ms() + 1000);
        }
        self.lights.dirty = true;
        self.led_due = self.led_due.min(self.ms() + 16);
        if self.editor != 0 {
            let (level, m) = self
                .audio
                .get(target)
                .unwrap_or((value.unwrap_or(0.0), mute.unwrap_or(false)));
            self.changed = Some((target.to_owned(), level, m));
            self.result = if m {
                "Mute".into()
            } else {
                format!("{:.0}%", level * 100.0)
            };
        }
    }
    fn toggle(&mut self, target: &str) {
        let id = resolve(target);
        if let Some((_, m)) = self.audio.get(&id) {
            self.write(&id, None, Some(!m))
        } else {
            self.result = "Offline".into();
        }
    }
    fn dispatch(&mut self, i: usize, index: usize, word: u64, key: u32, ms: u64) {
        let down = (word >> 48) != 0;
        let b = &mut self.boards[i];
        let item = &mut b.items[index];
        if item.dial {
            let id = resolve(&item.target);
            if id.is_empty() {
                return;
            }
            let actual = if s(&item.map, "Mode") == "Direct" && (word >> 32) as u8 == 0 {
                0.0
            } else if let Some((x, _)) = self.audio.get(&id) {
                x
            } else {
                self.result = "Offline".into();
                return;
            };
            if let Some(v) = item.position(word, actual, &id) {
                self.write(&id, Some(v), None)
            } else {
                self.result = format!("Pickup · {:.0}%", actual * 100.0)
            }
            return;
        }
        if !down {
            b.down.remove(&key);
            return;
        }
        if !b.down.insert(key) {
            return;
        }
        if i == 0 && self.quick && !self.lab && mini(&self.ports[0].label) {
            if let Some(slot) = b.knob(index) {
                self.hold = Some(Hold {
                    slot,
                    key,
                    pid: actions::foreground(),
                    start: ms,
                    app: None,
                });
                return;
            }
        }
        if let Some(target) = b.mute_target(index).map(str::to_owned) {
            self.toggle(&target);
            return;
        }
        let item = &b.items[index];
        if !self.lab && !item.target.is_empty() {
            self.result = if self.desktop.send(
                &item.target,
                yes(&item.map, "VirtualKeys", false),
                self.editor,
            ) {
                "OK"
            } else {
                "Errore / Failed"
            }
            .into();
        }
    }
    fn gesture(&mut self, i: usize, word: u64, raw: u32, ms: u64) -> i32 {
        let down = word >> 48 != 0;
        let addr = word as u32 & 0xffffff;
        let key = if word as u8 == 2 { raw & 0xff0f } else { addr };
        if i == 0 {
            self.lights.touched = ms;
            self.led_due = self.led_due.min(ms + 16);
            if word >> 40 & 1 == 1 {
                self.lights.mc = true;
                self.lights.standard = false;
            } else if word >> 8 & 255 == 11 {
                self.lights.standard = true;
                self.lights.mc = false;
            }
            if word as u8 == 4 {
                if down && !self.dialog {
                    self.hold = None;
                    self.bank = (word >> 16 & 255) as usize;
                    self.lights.dirty = true;
                    self.dirty = true;
                }
                return -1;
            }
            if let Some((button, dial, until)) = self.blocked {
                if ms >= until || key == button {
                    self.blocked = None;
                } else if key == dial {
                    return -1;
                }
            }
            if let Some(h) = self.hold.as_ref() {
                if key == h.key {
                    if !down {
                        self.boards[0].down.remove(&key);
                        self.finish_hold(ms);
                    }
                    return -1;
                }
                if down || word as u8 == 1 {
                    let turned = self.boards[0].routes.get(&addr) == Some(&h.slot);
                    if turned {
                        self.blocked = Some((h.key, key, h.start + 6000));
                    }
                    self.hold = None;
                    self.emit(json!({"hint":"Annullato / Cancelled"}));
                    if turned {
                        return -1;
                    }
                }
            }
        }
        let Some(&index) = self.boards[i].routes.get(&addr) else {
            return -1;
        };
        if !self.dialog {
            if i == 0
                && !self.boards[0].generic
                && (down || self.boards[0].items[index].dial)
                && self.bank != index / 33
            {
                self.bank = index / 33;
                self.lights.dirty = true;
                self.dirty = true;
            }
            if !self.monitor {
                self.dispatch(i, index, word, key, ms);
            }
        }
        index as i32
    }
    fn receive(&mut self, i: usize, session: usize, raw: u32, at: Instant) {
        let p = &mut self.ports[i];
        p.peak = p.peak.max(midi::PENDING[i].fetch_sub(1, Ordering::Relaxed));
        if self.sleeping || !p.online || p.session != session || at < self.barrier {
            p.stale += 1;
            return;
        }
        let word = self.boards[i].decode(
            raw,
            self.bank,
            i == 0 && mini(&p.label),
            self.learn_raw && self.preview.as_ref().is_some_and(|(slot, _)| *slot == i),
        );
        self.changed = None;
        self.result.clear();
        let index = if word == 0 {
            -1
        } else {
            self.gesture(i, word, raw, self.ms())
        };
        let elapsed = at.elapsed().as_micros() as u64;
        if self.times.len() < 512 {
            self.times.push(elapsed)
        } else {
            self.times[self.seen as usize % 512] = elapsed
        }
        self.seen += 1;
        if self.editor != 0 {
            self.emit(json!({"i":i,"raw":raw,"word":word,"idx":index,"bank":self.bank,"result":self.result,"change":self.changed,"us":elapsed,"session":session}));
        }
    }
    fn status(&self) -> Value {
        let ports: Vec<_> = self
            .ports
            .iter()
            .enumerate()
            .map(|(i, p)| {
                json!({
                    "online":p.online, "name":p.label, "session":if p.online {p.session} else {0},
                    "conflict":p.pending_confirm, "stale":p.stale, "peak":p.peak,
                    "drops":p.drops, "pending":midi::PENDING[i].load(Ordering::Relaxed)
                })
            })
            .collect();
        let mut samples = self.times.clone();
        samples.sort_unstable();
        let perc = |p: usize| {
            samples
                .get((samples.len() * p).div_ceil(100).saturating_sub(1))
                .copied()
                .unwrap_or_default()
        };
        json!({
            "ports":ports, "names":self.names, "gain":self.audio.master.gain,
            "applied":self.audio.master.applied, "audioError":self.audio.master.error,
            "invalidProfile":!self.valid, "mc":self.lights.mc, "standard":self.lights.standard,
            "led":self.lights.out.connected, "effect":self.lights.effect,
            "undo":self.undo.as_ref().map(|x|x.0 as i32).unwrap_or(-1),
            "seen":self.seen, "missed":self.lost, "p50":perc(50), "p95":perc(95)
        })
    }
    #[cfg(feature = "lab")]
    fn exercise(&mut self, cmd: &Value) {
        let count = n(cmd, "count", 1).clamp(1, 10000) as usize;
        let interval = n(cmd, "interval", 0).clamp(0, 100) as u64;
        let raw = n(cmd, "raw", 0x3010b0) as u32;
        let slots: Vec<_> = self
            .ports
            .iter()
            .enumerate()
            .filter(|(i, p)| {
                p.online && (n(cmd, "slot", -1) < 0 || *i == n(cmd, "slot", -1) as usize)
            })
            .map(|(i, p)| (i, p.session))
            .collect();
        std::thread::spawn(move || {
            let start = Instant::now();
            for j in 0..count {
                let target = Duration::from_millis(interval * j as u64);
                if let Some(wait) = target.checked_sub(start.elapsed()) {
                    std::thread::sleep(wait);
                }
                for &(i, session) in &slots {
                    midi::enqueue(
                        i,
                        session,
                        if count > 1 {
                            (((j + 1) % 128) as u32) << 16 | 0x10b0
                        } else {
                            raw
                        },
                    );
                }
            }
        });
    }
    fn command(&mut self, pid: u32, first: bool, cmd: &Value) -> Value {
        if first {
            self.editor = pid;
            self.wake_window = cmd["window"].as_u64().unwrap_or(0) as usize;
            self.dirty = true;
            self.events.clear();
            self.lost = 0;
            if !self.lab {
                tray::visible(false);
            }
            if yes(cmd, "monitor", false) {
                self.mode(true);
                if yes(cmd, "recover", false) {
                    self.reload();
                }
            }
        }
        let slot = n(cmd, "slot", -1) as usize;
        match s(cmd, "op") {
            "window" => self.wake_window = cmd["window"].as_u64().unwrap_or(0) as usize,
            "monitor" => self.mode(yes(cmd, "enabled", true)),
            "pause" => {
                self.dialog = true;
                self.cancel();
            }
            "resume" => {
                self.dialog = false;
                self.reload();
            }
            "reconnect" => {
                self.scan(true, Some(4));
                self.cancel();
            }
            "learn" if self.dialog && slot < 4 => {
                self.learn_raw = yes(cmd, "raw", true);
                self.preview = Some((slot, s(cmd, "name").to_owned()));
                self.scan(false, yes(cmd, "confirm", false).then_some(slot));
                self.cancel();
            }
            "led" if self.dialog => {
                self.lights.preview = array(cmd, "values")
                    .iter()
                    .map(|x| x.as_u64().unwrap_or(0).min(127) as u8)
                    .collect::<Vec<_>>()
                    .try_into()
                    .ok();
                self.led_due = 0;
            }
            "layer" if slot < 2 => {
                self.bank = slot;
                self.hold = None;
                self.lights.dirty = true;
                self.led_due = 0;
            }
            "quick" => {
                self.quick = yes(cmd, "enabled", true);
                self.hold = None;
            }
            "undo" if !self.dialog && !self.monitor => {
                if let Some((index, old)) = self.undo.take() {
                    self.change(index, old);
                }
            }
            "write" if !self.dialog && !self.monitor => {
                let id = s(cmd, "target");
                let val = cmd["value"].as_f64().map(|v| v as f32);
                let mute = cmd["mute"].as_bool();
                if val.is_some() || mute.is_some() {
                    self.changed = None;
                    self.result.clear();
                    self.write(id, val, mute);
                    self.emit(json!({"change":self.changed,"result":self.result,"manual":true,"idx":n(cmd,"channel",-1)}));
                    self.dirty = true;
                }
            }
            // The pipe sends Msg::Quit after acknowledging the request.
            #[cfg(feature = "lab")]
            "lab" if self.lab => self.exercise(cmd),
            _ => {}
        }
        let mut reply = json!({"protocol":1,"monitor":self.monitor,"layer":self.bank,"events":self.events.drain(..).collect::<Vec<_>>()});
        if self.dirty || self.ms() >= self.status_due || yes(cmd, "status", false) {
            reply["state"] = self.status();
            self.dirty = false;
            self.status_due = self.ms() + 500;
        }
        reply
    }
    fn tick(&mut self) -> u64 {
        let now = self.ms();
        for i in 0..4 {
            let dropped = midi::DROPS[i].load(Ordering::Relaxed);
            if dropped != self.ports[i].drops {
                self.ports[i].drops = dropped;
                self.mode(true);
                self.emit(json!({"hint":"MIDI overflow · Prova MIDI / Test"}));
            }
        }
        if self.sleeping {
            return 60000;
        }
        if now >= self.scan_due {
            self.scan(false, None);
        }
        if now >= self.audio_due {
            if self.ports.iter().any(|port| port.online)
                || self.editor != 0
                || self.audio.master.gain < 1.0
                || now < 1000
            {
                self.audio.scan(!self.lab && !self.monitor && self.follow);
            }
            self.audio_due = now
                + if self.audio.master.gain < 1.0 {
                    1000
                } else {
                    5000
                };
        }
        if now >= self.save_due {
            self.audio.master.save();
            self.save_due = now + 1000;
        }
        self.check_hold(now);
        if now >= self.led_due {
            self.led_due = now
                + self.lights.render(
                    &self.profile["Lights"],
                    &self.boards[0],
                    &self.ports[0],
                    self.bank,
                    &self.audio,
                    now,
                    self.lab,
                );
        }
        let mut next = self
            .scan_due
            .min(self.audio_due)
            .min(self.led_due)
            .min(self.save_due);
        if let Some(h) = &self.hold {
            next = next.min(h.start + if h.app.is_some() { 6000 } else { 1000 })
        }
        next.saturating_sub(self.ms()).max(1)
    }
    fn run(&mut self, rx: std::sync::mpsc::Receiver<Msg>) {
        loop {
            let wait = self.tick();
            match rx.recv_timeout(Duration::from_millis(wait)) {
                Ok(Msg::Midi(i, g, d, at)) => self.receive(i, g, d, at),
                Ok(Msg::Command(pid, first, c, reply)) => {
                    let _ = reply.try_send(self.command(pid, first, &c));
                }
                Ok(Msg::Detach) => {
                    self.editor = 0;
                    self.wake_window = 0;
                    self.events.clear();
                    if self.dialog {
                        self.dialog = false;
                        self.monitor = true;
                        self.reload();
                    }
                    if !self.lab {
                        tray::visible(true);
                    }
                }
                Ok(Msg::Sleep(v)) => {
                    self.sleeping = v;
                    self.cancel();
                    self.lights.reset();
                    self.audio.master.save();
                    for port in &mut self.ports {
                        port.close()
                    }
                    self.scan_due = 0;
                    self.audio_due = 0;
                }
                Ok(Msg::Scan) => {
                    self.scan(true, None);
                    self.audio_due = 0;
                }
                Ok(Msg::Quit) | Err(RecvTimeoutError::Disconnected) => break,
                Err(RecvTimeoutError::Timeout) => {}
            }
        }
        for p in &mut self.ports {
            p.close();
        }
        self.lights.out.send(&[0; 26]);
        self.lights.out.reset();
        self.audio.restore();
        self.audio.master.save();
    }
}
pub fn run() {
    let args: Vec<_> = std::env::args().collect();
    let lab = cfg!(feature = "lab");
    let Some(base) = std::env::var_os("LOCALAPPDATA") else {
        return;
    };
    let dir = if lab {
        std::env::temp_dir().join("MiVol.EngineLab09")
    } else if cfg!(feature = "studio-profile") {
        PathBuf::from(base).join("MiVol-Studio04")
    } else {
        PathBuf::from(base).join("MiVol-Preview09")
    };
    if fs::create_dir_all(&dir).is_err() {
        return;
    }
    // SAFETY: mutex ownership and COM initialization span exactly the engine lifetime.
    unsafe {
        let name = if lab {
            r"Local\MiVol.Lab09"
        } else {
            r"Local\MiVol.Main"
        };
        let lock = CreateMutexW(std::ptr::null(), 1, wide(name).as_ptr());
        if lock.is_null() || GetLastError() == ERROR_ALREADY_EXISTS {
            return;
        }
        if CoInitializeEx(None, COINIT_MULTITHREADED).is_err() {
            return;
        }
        let (tx, rx) = sync_channel(4224);
        let _ = BUS.set(tx.clone());
        if !lab && !tray::start() {
            return;
        }
        std::thread::spawn(move || {
            let _ = pipe::serve(tx.clone(), lab);
            let _ = tx.send(Msg::Quit);
        });
        {
            let mut host = Host::new(dir, lab, args.iter().any(|a| a == "--monitor"));
            if args.iter().any(|a| a == "--mc") {
                host.lights.mc = true;
            }
            if !lab {
                tray::visible(true);
            }
            host.run(rx);
        }
        if !lab {
            tray::stop();
        }
        CoUninitialize();
        ReleaseMutex(lock);
        CloseHandle(lock);
    }
}
