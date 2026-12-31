use serde_json::Value;
use std::{fs, path::Path};

pub fn read(path: &Path) -> Option<Value> {
    if fs::metadata(path).ok()?.len() > 4 * 1024 * 1024 {
        return None;
    }
    let bytes = fs::read(path).ok()?;
    serde_json::from_slice(bytes.strip_prefix(&[239, 187, 191]).unwrap_or(&bytes)).ok()
}
pub fn atomic(file: &Path, v: &Value) -> bool {
    let temp = file.with_extension("engine.tmp");
    serde_json::to_vec(v).is_ok_and(|data| {
        data.len() <= 4 * 1024 * 1024
            && fs::write(&temp, data)
                .and_then(|_| fs::rename(temp, file))
                .is_ok()
    })
}
