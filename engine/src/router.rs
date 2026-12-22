//! Compiled profile and gesture state. No Windows or editor dependencies.
use mivol_engine::{mivol_decode, mivol_position};
use serde_json::Value;
use std::collections::{HashMap, HashSet};
pub fn s<'a>(v: &'a Value, k: &str) -> &'a str {
    v[k].as_str().unwrap_or("")
}
pub fn n(v: &Value, k: &str, d: i64) -> i64 {
    v[k].as_i64().unwrap_or(d)
}
pub fn yes(v: &Value, k: &str, d: bool) -> bool {
    v[k].as_bool().unwrap_or(d)
}
pub fn array<'a>(v: &'a Value, k: &str) -> &'a [Value] {
    v[k].as_array().map(Vec::as_slice).unwrap_or_default()
}
pub fn mini(name: &str) -> bool {
    name.replace([' ', '-'], "")
        .to_ascii_uppercase()
        .contains("XTOUCHMINI")
}
pub fn match_input(want: &str, list: &[String]) -> Result<Option<usize>, ()> {
    let mut found = None;
    for (i, name) in list.iter().enumerate() {
        if !name.is_empty()
            && (if want.is_empty() {
                mini(name)
            } else {
                want.eq_ignore_ascii_case(name)
            })
        {
            if found.is_some() {
                return Err(());
            }
            found = Some(i);
        }
    }
    Ok(found)
}
fn address(text: &str) -> Option<u32> {
    let mut pieces = text.split(':');
    let kind = match pieces.next()? {
        "CC" => 1,
        "Note" => 2,
        "Pitch" => 3,
        _ => return None,
    };
    let ch = pieces.next()?.parse::<u32>().ok()?;
    let key = pieces.next()?.parse::<u32>().ok()?;
    if !(1..=16).contains(&ch) || key > 127 || pieces.next().is_some() || kind == 3 && key != 0 {
        return None;
    }
    Some(kind | (ch << 8) | (key << 16))
}
#[derive(Default, Clone)]
pub struct Link {
    pub map: Value,
    pub dial: bool,
    pub target: String,
    previous: Option<f32>,
    last: Option<f32>,
    source: String,
}
impl Link {
    pub fn reset(&mut self) {
        self.previous = None;
        self.last = None;
        self.source.clear();
    }
    pub fn position(&mut self, word: u64, now: f32, source: &str) -> Option<f32> {
        let value = (word >> 24) as u8 as i32;
        let delta = (word >> 32) as i8;
        let mode = if delta != 0 {
            2
        } else if s(&self.map, "Mode") == "Relative" {
            1
        } else {
            0
        };
        let pos = mivol_position(
            now,
            if mode == 2 { delta as i32 } else { value },
            mode,
            n(&self.map, "Step", 1) as i32,
            yes(&self.map, "Reverse", false) as u32,
        );
        if mode != 0 || s(&self.map, "Mode") == "Direct" {
            return Some(pos);
        }
        if self.source != source || self.last.is_some_and(|v| (v - now).abs() > 0.016) {
            self.reset();
            self.source.push_str(source);
        }
        let previous = self.previous.replace(pos);
        if self.last.is_none()
            && (pos - now).abs() >= 0.02
            && !previous.is_some_and(|p| (p - now) * (pos - now) <= 0.0)
        {
            return None;
        }
        self.last = Some(pos);
        Some(pos)
    }
}
#[derive(Default)]
pub struct Board {
    pub want: Option<String>,
    pub generic: bool,
    pub items: Vec<Link>,
    pub routes: HashMap<u32, usize>,
    pub down: HashSet<u32>,
}
impl Board {
    fn build(layout: &Value, generic: bool) -> Result<Self, &'static str> {
        let mut port = s(layout, "Port").to_owned();
        if generic && port.is_empty() {
            port = "\0".into()
        }
        let mut b = Self {
            want: Some(port),
            generic,
            ..Default::default()
        };
        let entries = array(layout, if generic { "Items" } else { "Slots" });
        if !generic && entries.len() != 66 || generic && entries.is_empty() {
            return Err("layout");
        }
        for (i, x) in entries.iter().enumerate() {
            let map = if generic { &x["Map"] } else { x };
            if !map.is_object() {
                return Err("binding");
            }
            let dial = if generic {
                match s(x, "Kind") {
                    "Knob" | "Fader" => true,
                    "Button" => false,
                    _ => return Err("kind"),
                }
            } else {
                i % 33 < 9
            };
            if !s(map, "Input").is_empty() {
                let key = address(s(map, "Input")).ok_or("address")?;
                if b.routes.insert(key, i).is_some() {
                    return Err("duplicate");
                }
            }
            b.items.push(Link {
                map: map.clone(),
                target: s(map, "Target").into(),
                dial,
                ..Default::default()
            });
        }
        Ok(b)
    }
    pub fn reset(&mut self) {
        self.down.clear();
        for item in &mut self.items {
            item.reset()
        }
    }
    pub fn lookup(&self, address_text: &str) -> Option<usize> {
        self.routes.get(&address(address_text)?).copied()
    }
    pub fn decode(&self, data: u32, bank: usize, is_mini: bool, learn: bool) -> u64 {
        mivol_decode(
            data,
            if self.generic || learn {
                2
            } else {
                is_mini as u32
            },
            bank as u32,
        )
    }
    pub fn knob(&self, index: usize) -> Option<usize> {
        let pos = index % 33;
        if self.generic || !(9..17).contains(&pos) {
            return None;
        }
        let k = pos - 9;
        let bank = index / 33;
        let slot = bank * 33 + k;
        (self.items[index].target == format!("channel:{k}")
            && self.lookup(&format!("Note:11:{}", 24 * bank + k)) == Some(index)
            && self.lookup(&format!("CC:11:{}", 1 + 10 * bank + k)) == Some(slot))
        .then_some(slot)
    }
    pub fn mute_target(&self, index: usize) -> Option<&str> {
        let t = &self.items.get(index)?.target;
        if let Some(target) = t.strip_prefix("mute:") {
            return Some(target);
        }
        let ch = t.strip_prefix("channel:")?.parse::<usize>().ok()?;
        if self.generic || ch > 7 {
            return None;
        }
        Some(&self.items[index / 33 * 33 + ch].target)
    }
}
pub fn compile(p: &Value) -> Result<[Board; 4], &'static str> {
    if !matches!(n(p, "Version", 0), 1..=3) {
        return Err("profile version");
    }
    let mut boards: [Board; 4] = Default::default();
    boards[0] = if yes(&p["Layout"], "Enabled", false) {
        Board::build(&p["Layout"], true)?
    } else {
        Board::build(p, false)?
    };
    if array(p, "Additional").len() > 3 {
        return Err("port count");
    }
    for (i, x) in array(p, "Additional").iter().enumerate() {
        if x.is_null() {
            continue;
        }
        let port = s(x, "Port");
        if !yes(x, "Enabled", false)
            || port.is_empty()
            || port.contains('\0')
            || boards.iter().any(|b| {
                b.want.as_ref().is_some_and(|other| {
                    other.eq_ignore_ascii_case(port) || other.is_empty() && mini(port)
                })
            })
        {
            return Err("ambiguous port");
        }
        boards[i + 1] = Board::build(x, true)?;
    }
    Ok(boards)
}
#[cfg(test)]
mod tests {
    use super::*;
    use serde_json::json;
    #[test]
    fn identical_addresses() {
        let pad = json!({"Enabled":true,"Port":"Pad","Items":[{"Kind":"Button","Map":{"Input":"CC:1:16","Target":"mute:mic"}}]});
        let mut p = json!({"Version":3,"Layout":{"Enabled":true,"Port":"Keys","Items":[{"Kind":"Fader","Map":{"Input":"CC:1:16","Target":"master"}}]},"Additional":[pad]});
        let b = compile(&p).unwrap();
        assert!(b[0].items[0].dial);
        assert_eq!(b[1].mute_target(0), Some("mic"));
        p["Additional"][0]["Port"] = json!("keys");
        assert!(compile(&p).is_err());
        assert!(match_input("Pad", &["pad".into(), "Pad".into()]).is_err());
    }
    #[test]
    fn pickup_reset() {
        let mut link = Link::default();
        let mut mv = |v: u64, name: &str| link.position(v << 24, 0.5, name);
        assert!(mv(10, "x").is_none());
        assert!(mv(90, "y").is_none());
        assert!(mv(40, "y").is_some());
    }
    #[test]
    fn v1() {
        let p: Value =
            serde_json::from_str(include_str!("../../tests/fixtures/v1/studio.json")).unwrap();
        let b = compile(&p).unwrap();
        assert_eq!(b[0].items.len(), 66);
        for layer in 0..2 {
            let word = b[0].decode(0x4300e8, layer, true, false);
            assert_eq!(b[0].routes[&(word as u32 & 0xffffff)], layer * 33 + 8);
        }
    }
}
