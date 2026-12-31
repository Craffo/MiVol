//! Software master. The only writable interface is channel gain on a known session.
//! Mute, endpoint volume and the application slider are outside this contract.
use crate::storage::{atomic, read};
use serde_json::{json, Value};
use std::{collections::HashMap, path::PathBuf};

pub trait ChannelVolume {
    fn read(&self, storage: &mut [f32; 128]) -> Option<usize>;
    fn write(&self, levels: &[f32]) -> bool;
}
fn levels<'a>(ch: &impl ChannelVolume, buf: &'a mut [f32; 128]) -> Option<&'a [f32]> {
    let count = ch.read(buf)?;
    let v = buf.get(..count)?;
    (!v.is_empty() && v.iter().all(|x| (0.0..=1.0).contains(x))).then_some(v)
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
pub struct Master {
    pub gain: f32,
    pub applied: usize,
    pub error: bool,
    file: PathBuf,
    baseline: HashMap<String, Entry>,
    dirty: bool,
    uncommitted: bool,
    invalid: bool,
    engaged: bool,
}
impl Master {
    pub fn new(file: PathBuf) -> Self {
        let mut a = Self {
            gain: 1.0,
            applied: 0,
            error: false,
            file,
            baseline: HashMap::new(),
            dirty: false,
            uncommitted: false,
            invalid: false,
            engaged: false,
        };
        if a.file.try_exists().unwrap_or(true) && a.resume().is_none() {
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
        if !self.dirty {
            self.uncommitted = false;
        }
        self.error |= self.dirty;
        !self.dirty
    }
    pub fn follow<C: ChannelVolume>(&mut self, channels: &HashMap<String, C>) {
        if self.gain < 1.0 || !self.baseline.is_empty() {
            self.apply(channels, self.gain);
        }
    }
    pub fn restore<C: ChannelVolume>(&mut self, channels: &HashMap<String, C>) {
        if self.engaged {
            self.apply(channels, 1.0);
            self.save();
        }
    }
    pub fn apply<C: ChannelVolume>(&mut self, channels: &HashMap<String, C>, gain: f32) -> bool {
        if self.invalid || !(0.0..=1.0).contains(&gain) {
            return false;
        }
        self.engaged = true;
        self.error = false;
        self.applied = 0;
        self.dirty |= self.gain != gain;
        self.gain = gain;
        let mut buffer = [0.0; 128];
        let mut fresh = false;
        if gain < 1.0 {
            for (key, ch) in channels {
                if !self.baseline.contains_key(key) {
                    if let Some(original) = levels(ch, &mut buffer) {
                        let base = original.to_vec();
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
            self.uncommitted = true;
        }
        if self.uncommitted && !self.save() {
            return false;
        }
        let mut done = Vec::new();
        for (key, ch) in channels {
            let Some(entry) = self.baseline.get_mut(key) else {
                continue;
            };
            let Some(now) = levels(ch, &mut buffer) else {
                self.error = true;
                continue;
            };
            if !scaled(now, &entry.base, gain) {
                if !scaled(now, &entry.base, entry.last) {
                    self.error = true;
                    continue;
                }
                let target = &mut buffer[..entry.base.len()];
                for (out, &v) in target.iter_mut().zip(&entry.base) {
                    *out = v * gain;
                }
                if !ch.write(target)
                    || !levels(ch, &mut buffer).is_some_and(|got| scaled(got, &entry.base, gain))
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
}

#[cfg(test)]
#[path = "master_tests.rs"]
mod tests;
