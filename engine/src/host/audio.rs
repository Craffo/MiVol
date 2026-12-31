//! All Core Audio objects live on the engine's initialized MTA thread.
use super::actions;
use crate::master::{ChannelVolume, Master};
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
impl ChannelVolume for IChannelAudioVolume {
    fn read(&self, storage: &mut [f32; 128]) -> Option<usize> {
        // SAFETY: pass the actual channel count in a checked buffer.
        unsafe {
            let count = self.GetChannelCount().ok()? as usize;
            if count == 0 {
                return None;
            }
            self.GetAllVolumes(storage.get_mut(..count)?).ok()?;
            Some(count)
        }
    }
    fn write(&self, levels: &[f32]) -> bool {
        // SAFETY: channel count and original balance were checked immediately before writing.
        unsafe { self.SetAllVolumes(levels, null()).is_ok() }
    }
}

pub struct Audio {
    snapshot: Snapshot,
    pub master: Master,
}
impl Audio {
    pub fn new(file: PathBuf) -> Self {
        Self {
            snapshot: Snapshot::default(),
            master: Master::new(file),
        }
    }
    pub fn scan(&mut self, active: bool) {
        self.snapshot = Snapshot::scan();
        if active {
            self.master.follow(&self.snapshot.channels);
        }
    }
    pub fn restore(&mut self) {
        self.master.restore(&self.snapshot.channels);
    }
    pub fn get(&self, key: &str) -> Option<Level> {
        if key == "softmaster" {
            return Some((self.master.gain, self.get("master").is_some_and(|x| x.1)));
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
            if value.is_some_and(|v| !self.master.apply(&self.snapshot.channels, v)) {
                return false;
            }
            return mute.is_none() || self.set("master", None, mute);
        }
        let mut ok = false;
        self.snapshot.visit(key, |t| ok |= t.set(value, mute));
        ok
    }
}
