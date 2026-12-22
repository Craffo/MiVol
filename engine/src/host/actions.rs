use super::wide;
use std::{
    collections::HashMap,
    mem::{size_of, zeroed},
    path::PathBuf,
    ptr::{null, null_mut},
};
use windows_sys::Win32::{
    Foundation::*,
    Graphics::Dwm::DwmGetWindowAttribute,
    System::{Diagnostics::ToolHelp::*, Threading::*},
    UI::{Input::KeyboardAndMouse::*, Shell::ShellExecuteW, WindowsAndMessaging::*},
};
pub fn image(pid: u32) -> Option<PathBuf> {
    // SAFETY: process handle is query-only, buffer length is in UTF-16 units.
    unsafe {
        let h = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, 0, pid);
        if h.is_null() {
            return None;
        }
        let mut buf = vec![0u16; 32768];
        let mut len = buf.len() as u32;
        let ok = QueryFullProcessImageNameW(h, 0, buf.as_mut_ptr(), &mut len);
        CloseHandle(h);
        (ok != 0).then(|| PathBuf::from(String::from_utf16_lossy(&buf[..len as usize])))
    }
}
pub fn app(pid: u32) -> Option<String> {
    Some(image(pid)?.file_stem()?.to_str()?.into())
}
pub fn foreground() -> u32 {
    unsafe {
        let mut pid = 0;
        GetWindowThreadProcessId(GetForegroundWindow(), &mut pid);
        pid
    }
}
pub fn running() -> HashMap<String, u32> {
    let mut out = HashMap::<String, u32>::new();
    // SAFETY: only use initialized entries during snapshot enumeration.
    unsafe {
        let h = CreateToolhelp32Snapshot(TH32CS_SNAPPROCESS, 0);
        if h == INVALID_HANDLE_VALUE {
            return out;
        }
        let mut row: PROCESSENTRY32W = zeroed();
        row.dwSize = size_of::<PROCESSENTRY32W>() as u32;
        let mut ok = Process32FirstW(h, &mut row);
        while ok != 0 {
            let name = super::text(&row.szExeFile).to_lowercase();
            let key = name.strip_suffix(".exe").unwrap_or(&name);
            let pid = row.th32ProcessID;
            out.entry(key.to_owned())
                .and_modify(|p| *p = (*p).min(pid))
                .or_insert(pid);
            ok = Process32NextW(h, &mut row);
        }
        CloseHandle(h);
    }
    out
}
// keys.txt is the named, non-modifier subset of System.Windows.Forms.Keys.
fn parse(name: &str) -> Option<Vec<u16>> {
    let mut parts = name
        .split('+')
        .map(|x| x.trim().to_ascii_lowercase())
        .peekable();
    let mut keys = vec![];
    while let Some(k) = parts.next() {
        let value = if parts.peek().is_some() {
            match k.as_str() {
                "ctrl" => 162,
                "alt" => 164,
                "shift" => 160,
                "win" => 91,
                _ => return None,
            }
        } else if k == "esc" {
            27
        } else if k.len() == 1 && k.as_bytes()[0].is_ascii_digit() {
            k.as_bytes()[0] as u16
        } else {
            include_str!("keys.txt")
                .lines()
                .filter_map(|x| x.split_once(' '))
                .find(|x| x.0 == k)?
                .1
                .parse()
                .ok()?
        };
        if keys.contains(&value) {
            return None;
        }
        keys.push(value);
    }
    Some(keys)
}
fn keys(name: &str, virtual_only: bool, editor: u32) -> bool {
    let Some(keys) = parse(name) else {
        return false;
    };
    // SAFETY: SendInput receives a contiguous, initialized slice. Releases are
    // sent in reverse order, including recovery after a partial injection.
    unsafe {
        let active = GetForegroundWindow();
        let mut pid = 0;
        let tid = GetWindowThreadProcessId(active, &mut pid);
        if tid == 0 {
            return false;
        }
        if pid == editor && !keys.contains(&91) && !keys.iter().any(|k| (166..=183).contains(k)) {
            return false;
        }
        let layout = GetKeyboardLayout(tid);
        let mut events = Vec::with_capacity(keys.len() * 2);
        for vk in keys {
            let mapped = MapVirtualKeyExW(vk as u32, 4, layout);
            let media = (166..=183).contains(&vk);
            let ext = mapped >> 8 == 224 || media || matches!(vk, 91 | 33..=40 | 45 | 46);
            let scan = !virtual_only
                && !media
                && mapped != 0
                && mapped >> 8 != 225
                && !matches!(vk, 19 | 44);
            let kb = KEYBDINPUT {
                wVk: if scan { 0 } else { vk },
                wScan: (mapped & 255) as u16,
                dwFlags: if scan { 8 } else { 0 } | u32::from(ext),
                time: 0,
                dwExtraInfo: 0,
            };
            events.push(INPUT {
                r#type: INPUT_KEYBOARD,
                Anonymous: INPUT_0 { ki: kb },
            });
        }
        for i in (0..events.len()).rev() {
            let mut up = events[i];
            up.Anonymous.ki.dwFlags |= KEYEVENTF_KEYUP;
            events.push(up);
        }
        if GetForegroundWindow() != active {
            return false;
        }
        let send = |slice: &[INPUT]| {
            SendInput(
                slice.len() as u32,
                slice.as_ptr(),
                size_of::<INPUT>() as i32,
            ) as usize
        };
        let done = send(&events);
        if done > 0 && done < events.len() {
            send(&events[done.max(events.len() - done)..]);
        }
        done == events.len()
    }
}
type Windows = Vec<(HWND, u32)>;
fn visible(h: HWND) -> bool {
    unsafe {
        let mut cloak = 0u32;
        IsWindowVisible(h) != 0
            && DwmGetWindowAttribute(h, 14, (&mut cloak as *mut u32).cast(), 4) == 0
            && cloak == 0
    }
}
unsafe extern "system" fn collect(h: HWND, ptr: LPARAM) -> i32 {
    // SAFETY: EnumWindows runs synchronously with a unique borrow of the vector.
    unsafe {
        let mut pid = 0;
        if IsIconic(h) == 0
            && IsWindowEnabled(h) != 0
            && GetWindow(h, GW_OWNER).is_null()
            && GetWindowLongW(h, GWL_STYLE) & 0x20000 != 0
            && GetWindowLongW(h, GWL_EXSTYLE) & 128 == 0
            && visible(h)
            && GetWindowThreadProcessId(h, &mut pid) != 0
        {
            (*(ptr as *mut Windows)).push((h, pid));
        }
    }
    1
}
fn candidates() -> Windows {
    let mut found = vec![];
    unsafe {
        EnumWindows(Some(collect), (&mut found as *mut Windows) as isize);
    }
    found
}
#[derive(Default)]
pub struct Desktop {
    hidden: Windows,
}
impl Desktop {
    pub fn send(&mut self, action: &str, virtual_only: bool, editor: u32) -> bool {
        if let Some(combo) = action.strip_prefix("key:") {
            return keys(combo, virtual_only, editor);
        }
        // SAFETY: only fixed actions are dispatched. Windows are checked again
        // against their original process before restoring them.
        unsafe {
            match action {
                "sys:capture" => {
                    for (root, file) in [
                        ("LOCALAPPDATA", r"Microsoft\WindowsApps\SnippingTool.exe"),
                        ("SystemRoot", r"System32\SnippingTool.exe"),
                    ] {
                        if let Some(base) = std::env::var_os(root) {
                            let path = PathBuf::from(base).join(file);
                            if path.is_file()
                                && std::process::Command::new(path)
                                    .arg("/clip")
                                    .spawn()
                                    .is_ok()
                            {
                                return true;
                            }
                        }
                    }
                    keys("Win+Shift+S", false, editor)
                }
                "sys:folder" => std::env::var("USERPROFILE").is_ok_and(|dir| {
                    ShellExecuteW(
                        null_mut(),
                        wide("open").as_ptr(),
                        wide(&dir).as_ptr(),
                        null(),
                        null(),
                        SW_SHOWNORMAL,
                    ) as usize
                        > 32
                }),
                "sys:desktop" => {
                    if self.hidden.is_empty() {
                        for (h, pid) in candidates() {
                            if ShowWindowAsync(h, SW_MINIMIZE) != 0 {
                                self.hidden.push((h, pid));
                            }
                        }
                    } else {
                        for (h, old) in self.hidden.drain(..).rev() {
                            let mut pid = 0;
                            if GetWindowThreadProcessId(h, &mut pid) != 0
                                && pid == old
                                && IsIconic(h) != 0
                                && visible(h)
                            {
                                ShowWindowAsync(h, SW_RESTORE);
                            }
                        }
                    }
                    true
                }
                "sys:previous" => {
                    let active = GetForegroundWindow();
                    if let Some((h, _)) = candidates().into_iter().find(|x| x.0 != active) {
                        if active != GetForegroundWindow() {
                            return false;
                        }
                        if SetForegroundWindow(h) != 0 {
                            return true;
                        }
                    }
                    active == GetForegroundWindow() && keys("Alt+Tab", false, editor)
                }
                _ => false,
            }
        }
    }
}
#[cfg(test)]
mod tests {
    use super::*;
    #[test]
    fn shortcuts() {
        assert_eq!(parse("Win+Shift+S").unwrap(), [91, 160, 83]);
        assert_eq!(parse("Ctrl+1").unwrap(), [162, 49]);
        assert!(parse("Ctrl+Ctrl+V").is_none());
        assert_eq!(parse("MediaPlayPause").unwrap(), [179]);
    }
}
