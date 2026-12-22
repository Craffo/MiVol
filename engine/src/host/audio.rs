//! All Core Audio objects live on the engine's initialized MTA thread.
use super::{actions, atomic, read};
use serde_json::{json, Value};
use std::{collections::HashMap, path::PathBuf, ptr::null};
use windows::{
    core::{Interface, PWSTR},
    Win32::{
        Devices::FunctionDiscovery::PKEY_Device_FriendlyName,
        Media::Audio::{Endpoints::IAudioEndpointVolume, *},
        System::Com::*,
    },
};
fn owned(p: PWSTR) -> String {
    // SAFETY: IMMDevice and IAudioSessionControl2 return owned task-allocated strings.
    unsafe {
        let text = p.to_string().unwrap_or_default();
        CoTaskMemFree(Some(p.0.cast()));
        text
    }
}
pub type Level = (f32, bool);
#[derive(Clone)]
enum Target {
    Device(IAudioEndpointVolume),
    Session(ISimpleAudioVolume),
}
impl Target {
    fn get(&self) -> Option<Level> {
        // SAFETY: COM references are held by the snapshot until this call returns.
        unsafe {
            Some(match self {
                Self::Device(d) => (
                    d.GetMasterVolumeLevelScalar().ok()?,
                    d.GetMute().ok()?.as_bool(),
                ),
                Self::Session(d) => (d.GetMasterVolume().ok()?, d.GetMute().ok()?.as_bool()),
            })
        }
    }
    fn set(&self, value: Option<f32>, mute: Option<bool>) -> bool {
        // SAFETY: value and mute are passed by value. Event context is optional.
        unsafe {
            match self {
                Self::Device(d) => {
                    value.is_none_or(|v| d.SetMasterVolumeLevelScalar(v, null()).is_ok())
                        && mute.is_none_or(|m| d.SetMute(m, null()).is_ok())
                }
                Self::Session(d) => {
                    value.is_none_or(|v| d.SetMasterVolume(v, null()).is_ok())
                        && mute.is_none_or(|m| d.SetMute(m, null()).is_ok())
                }
            }
        }
    }
}
type Channels = HashMap<String, IChannelAudioVolume>;
#[derive(Default)]
struct Snapshot {
    targets: HashMap<String, Vec<Target>>,
    channels: Channels,
}
impl Snapshot {
    fn add(&mut self, key: &str, v: Target) {
        self.targets.entry(key.to_lowercase()).or_default().push(v)
    }
    fn scan() -> Self {
        let mut out = Self::default();
        // SAFETY: this method runs only after CoInitializeEx. COM wrappers release
        // their own references. Absent or invalidated devices are skipped.
        unsafe {
            let Ok(devices): windows::core::Result<IMMDeviceEnumerator> =
                CoCreateInstance(&MMDeviceEnumerator, None, CLSCTX_ALL)
            else {
                return out;
            };
            for flow in [eRender, eCapture] {
                let current = devices
                    .GetDefaultAudioEndpoint(flow, eMultimedia)
                    .and_then(|d| d.GetId())
                    .map(owned)
                    .unwrap_or_default();
                let Ok(list) = devices.EnumAudioEndpoints(flow, DEVICE_STATE_ACTIVE) else {
                    continue;
                };
                for i in 0..list.GetCount().unwrap_or(0) {
                    let Ok(device) = list.Item(i) else { continue };
                    let Ok(id) = device.GetId().map(owned) else {
                        continue;
                    };
                    if let Ok(ep) = device.Activate::<IAudioEndpointVolume>(CLSCTX_ALL, None) {
                        out.add(&format!("device:{id}"), Target::Device(ep.clone()));
                        if id == current {
                            out.add(
                                if flow == eRender { "master" } else { "mic" },
                                Target::Device(ep.clone()),
                            );
                        }
                        if flow == eRender {
                            let name = device
                                .OpenPropertyStore(STGM_READ)
                                .and_then(|s| s.GetValue(&PKEY_Device_FriendlyName))
                                .map(|v| v.to_string().to_lowercase())
                                .unwrap_or_default();
                            for bus in ["gaming", "chat", "media", "aux"] {
                                if name.contains(&format!("sonar - {bus}")) {
                                    out.add(&format!("sonar:{bus}"), Target::Device(ep.clone()));
                                }
                            }
                        }
                    }
                    if flow != eRender {
                        continue;
                    }
                    let Ok(sessions) = device
                        .Activate::<IAudioSessionManager2>(CLSCTX_ALL, None)
                        .and_then(|m| m.GetSessionEnumerator())
                    else {
                        continue;
                    };
                    for j in 0..sessions.GetCount().unwrap_or(0) {
                        let Ok(session) = sessions
                            .GetSession(j)
                            .and_then(|x| x.cast::<IAudioSessionControl2>())
                        else {
                            continue;
                        };
                        if session.GetState().ok() == Some(AudioSessionStateExpired) {
                            continue;
                        }
                        let Ok(pid) = session.GetProcessId() else {
                            continue;
                        };
                        let key = if session.IsSystemSoundsSession().0 == 0 {
                            "system".into()
                        } else if let Some(app) = actions::app(pid) {
                            format!("app:{app}")
                        } else {
                            continue;
                        };
                        if let Ok(simple) = session.cast::<ISimpleAudioVolume>() {
                            out.add(&key, Target::Session(simple));
                        }
                        if id == current {
                            if let (Ok(ch), Ok(instance)) = (
                                session.cast::<IChannelAudioVolume>(),
                                session.GetSessionInstanceIdentifier().map(owned),
                            ) {
                                if !instance.is_empty() {
                                    out.channels.insert(format!("{id}\n{instance}"), ch);
                                }
                            }
                        }
                    }
                }
            }
        }
        out
    }
    fn visit(&self, key: &str, mut f: impl FnMut(&Target)) {
        let key = key.to_lowercase();
        if let Some(group) = key.strip_prefix("group:") {
            for app in group.split(',') {
                if let Some(items) = self.targets.get(&format!("app:{}", app.trim())) {
                    for item in items {
                        f(item)
                    }
                }
            }
        } else if let Some(items) = self.targets.get(&key) {
            for item in items {
                f(item)
            }
        }
    }
}
fn levels(ch: &IChannelAudioVolume) -> Option<Vec<f32>> {
    // SAFETY: the generated binding passes the exact slice length.
    unsafe {
        let count = ch.GetChannelCount().ok()?;
        if !(1..=128).contains(&count) {
            return None;
        }
        let mut v = vec![0.0; count as usize];
        ch.GetAllVolumes(&mut v).ok()?;
        v.iter().all(|x| (0.0..=1.0).contains(x)).then_some(v)
    }
}
fn scaled(now: &[f32], base: &[f32], gain: f32) -> bool {
    now.len() == base.len()
        && now.iter().zip(base).all(|(&x, &b)| {
            let y = b * gain;
            x == y || (x > 0.0 && y > 0.0 && (x - y).abs() <= 0.0001)
        })
}
fn valid(x: &Value) -> Option<f32> {
    x.as_f64()
        .filter(|v| (0.0..=1.0).contains(v))
        .map(|v| v as f32)
}
struct Entry {
    base: Vec<f32>,
    last: f32,
}
pub struct Audio {
    snapshot: Snapshot,
    pub gain: f32,
    pub applied: usize,
    pub error: bool,
    file: PathBuf,
    baseline: HashMap<String, Entry>,
    dirty: bool,
    invalid: bool,
    engaged: bool,
}
impl Audio {
    pub fn new(file: PathBuf) -> Self {
        let mut a = Self {
            snapshot: Snapshot::default(),
            gain: 1.0,
            applied: 0,
            error: false,
            file,
            baseline: HashMap::new(),
            dirty: false,
            invalid: false,
            engaged: false,
        };
        if a.file.exists() && a.resume().is_none() {
            a.invalid = true;
            a.error = true;
            a.baseline.clear();
            a.gain = 1.0;
        }
        a
    }
    fn resume(&mut self) -> Option<()> {
        let state = read(&self.file)?;
        if state["version"] != 1 {
            return None;
        }
        self.gain = valid(&state["gain"])?;
        for (key, entry) in state["entries"].as_object()? {
            let base: Vec<f32> = entry["base"]
                .as_array()?
                .iter()
                .map(valid)
                .collect::<Option<_>>()?;
            if !(1..=128).contains(&base.len()) {
                return None;
            }
            self.baseline.insert(
                key.clone(),
                Entry {
                    base,
                    last: valid(&entry["last"])?,
                },
            );
        }
        Some(())
    }
    pub fn save(&mut self) -> bool {
        if self.invalid {
            return false;
        }
        if !self.dirty {
            return true;
        }
        let mut entries = json!({});
        for (k, v) in &self.baseline {
            entries[k] = json!({"base":v.base,"last":v.last});
        }
        self.dirty = !atomic(
            &self.file,
            &json!({"version":1,"gain":self.gain,"entries":entries}),
        );
        self.error |= self.dirty;
        !self.dirty
    }
    pub fn scan(&mut self, active: bool) {
        self.snapshot = Snapshot::scan();
        if active && (self.gain < 1.0 || !self.baseline.is_empty()) {
            self.master(self.gain);
        }
    }
    pub fn restore(&mut self) {
        if self.engaged {
            self.master(1.0);
            self.save();
        }
    }
    fn master(&mut self, gain: f32) -> bool {
        if self.invalid {
            return false;
        }
        self.engaged = true;
        self.error = false;
        self.applied = 0;
        self.dirty |= self.gain != gain;
        self.gain = gain;
        let mut fresh = false;
        if gain < 1.0 {
            for (key, ch) in &self.snapshot.channels {
                if !self.baseline.contains_key(key) {
                    if let Some(base) = levels(ch) {
                        self.baseline.insert(key.clone(), Entry { base, last: 1.0 });
                        fresh = true;
                    } else {
                        self.error = true
                    }
                }
            }
        }
        // Never attenuate a new session before its original channel balance is durable.
        if fresh {
            self.dirty = true;
        }
        if (fresh || self.baseline.values().any(|e| e.last == 1.0)) && !self.save() {
            return false;
        }
        let mut done = Vec::new();
        for (key, ch) in &self.snapshot.channels {
            let Some(entry) = self.baseline.get_mut(key) else {
                continue;
            };
            let Some(now) = levels(ch) else {
                self.error = true;
                continue;
            };
            if !scaled(&now, &entry.base, gain) {
                if !scaled(&now, &entry.base, entry.last) {
                    self.error = true;
                    continue;
                }
                let new: Vec<_> = entry.base.iter().map(|x| x * gain).collect();
                // SAFETY: channel count and original balance were verified immediately above.
                if unsafe { ch.SetAllVolumes(&new, null()) }.is_err()
                    || !levels(ch).is_some_and(|got| scaled(&got, &entry.base, gain))
                {
                    self.error = true;
                    continue;
                }
            }
            self.applied += 1;
            if gain == 1.0 {
                done.push(key.clone());
            }
            self.dirty |= entry.last != gain;
            entry.last = gain;
        }
        for key in done {
            self.baseline.remove(&key);
            self.dirty = true;
        }
        if gain == 1.0 {
            self.save();
        }
        !self.error || self.applied != 0
    }
    pub fn get(&self, key: &str) -> Option<Level> {
        if key == "softmaster" {
            return Some((self.gain, self.get("master").is_some_and(|x| x.1)));
        }
        let mut value = None;
        self.snapshot.visit(key, |v| {
            if let Some((x, m)) = v.get() {
                let (old, mute) = value.unwrap_or((0.0f32, true));
                value = Some((old.max(x), mute && m));
            }
        });
        value
    }
    pub fn set(&mut self, key: &str, value: Option<f32>, mute: Option<bool>) -> bool {
        if value.is_some_and(|v| !(0.0..=1.0).contains(&v)) {
            return false;
        }
        if key == "softmaster" {
            if value.is_some_and(|v| !self.master(v)) {
                return false;
            }
            return mute.is_none() || self.set("master", None, mute);
        }
        let mut ok = false;
        self.snapshot.visit(key, |t| ok |= t.set(value, mute));
        ok
    }
}
#[cfg(test)]
mod tests {
    use super::*;
    #[test]
    fn balance() {
        assert!(scaled(&[0.1, 0.2], &[0.5, 1.0], 0.2));
        assert!(!scaled(&[0.00001], &[1.0], 0.0));
        assert!(!scaled(&[0.1], &[0.5, 1.0], 0.2));
    }
}
