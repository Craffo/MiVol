//! A native tray icon remains available with no CLR or editor process.
use super::*;
use std::{
    mem::{size_of, zeroed},
    ptr::{null, null_mut},
    sync::atomic::{AtomicUsize, Ordering},
};
use windows_sys::Win32::{
    Foundation::*,
    System::LibraryLoader::GetModuleHandleW,
    UI::{Shell::*, WindowsAndMessaging::*},
};
static WINDOW: AtomicUsize = AtomicUsize::new(0);
const TRAY: u32 = WM_APP + 10;
const SHOW: u32 = WM_APP + 11;
fn editor() -> PathBuf {
    std::env::current_exe()
        .unwrap_or_default()
        .with_file_name("MiVol.exe")
}
pub fn visible(show: bool) {
    let handle = WINDOW.load(Ordering::Acquire);
    if handle != 0 {
        unsafe {
            PostMessageW(handle as HWND, SHOW, show as usize, 0);
        }
    }
}
fn icon(hwnd: HWND, show: bool) {
    // SAFETY: the Shell copies the icon synchronously. Stock fallback is shared.
    unsafe {
        let mut data: NOTIFYICONDATAW = zeroed();
        data.cbSize = size_of::<NOTIFYICONDATAW>() as u32;
        data.hWnd = hwnd;
        data.uID = 1;
        data.uFlags = NIF_ICON | NIF_TIP | NIF_MESSAGE;
        data.uCallbackMessage = TRAY;
        let mut own = null_mut();
        if show {
            ExtractIconExW(
                wide(&editor().to_string_lossy()).as_ptr(),
                0,
                null_mut(),
                &mut own,
                1,
            );
        }
        data.hIcon = if own.is_null() {
            LoadIconW(null_mut(), IDI_APPLICATION)
        } else {
            own
        };
        let tip = wide("MiVol  ·  Rust");
        data.szTip[..tip.len()].copy_from_slice(&tip);
        Shell_NotifyIconW(if show { NIM_ADD } else { NIM_DELETE }, &data);
        if !own.is_null() {
            DestroyIcon(own);
        }
    }
}
fn send(m: Msg) {
    if let Some(bus) = BUS.get() {
        let _ = bus.try_send(m);
    }
}
unsafe extern "system" fn proc(h: HWND, msg: u32, w: WPARAM, l: LPARAM) -> LRESULT {
    // SAFETY: window and transient popup are owned by this notification thread.
    unsafe {
        match msg {
            SHOW => {
                icon(h, w != 0);
                SetWindowLongPtrW(h, GWLP_USERDATA, w as isize);
                return 0;
            }
            TRAY => {
                let action = match l as u32 {
                    WM_LBUTTONUP => 1,
                    WM_RBUTTONUP => {
                        let menu = CreatePopupMenu();
                        let mut pt = zeroed();
                        GetCursorPos(&mut pt);
                        AppendMenuW(menu, MF_STRING, 1, wide("Apri / Open MiVol").as_ptr());
                        AppendMenuW(menu, MF_STRING, 2, wide("Esci / Exit").as_ptr());
                        SetForegroundWindow(h);
                        let result = TrackPopupMenu(
                            menu,
                            TPM_RETURNCMD | TPM_RIGHTBUTTON,
                            pt.x,
                            pt.y,
                            0,
                            h,
                            null(),
                        );
                        DestroyMenu(menu);
                        result
                    }
                    _ => 0,
                };
                if action == 1 {
                    let _ = std::process::Command::new(editor()).spawn();
                }
                if action == 2 {
                    send(Msg::Quit);
                }
                return 0;
            }
            WM_DEVICECHANGE if w == 7 => send(Msg::Scan),
            WM_POWERBROADCAST if w == 4 || w == 7 || w == 18 => send(Msg::Sleep(w == 4)),
            WM_ENDSESSION if w != 0 => send(Msg::Quit),
            WM_CLOSE => {
                icon(h, false);
                DestroyWindow(h);
                PostQuitMessage(0);
                return 0;
            }
            _ => {
                if msg >= 0xc000
                    && GetWindowLongPtrW(h, GWLP_USERDATA) != 0
                    && msg == RegisterWindowMessageW(wide("TaskbarCreated").as_ptr())
                {
                    icon(h, true);
                }
            }
        }
        DefWindowProcW(h, msg, w, l)
    }
}
pub fn start() -> bool {
    let (tx, rx) = sync_channel(1);
    std::thread::spawn(move || {
        // SAFETY: class and window are created on the same thread that runs their pump.
        unsafe {
            let name = wide("MiVolEngine09");
            let mut c: WNDCLASSW = zeroed();
            c.hInstance = GetModuleHandleW(null());
            c.lpfnWndProc = Some(proc);
            c.lpszClassName = name.as_ptr();
            if RegisterClassW(&c) == 0 {
                return;
            }
            let h = CreateWindowExW(
                0,
                name.as_ptr(),
                name.as_ptr(),
                0,
                0,
                0,
                0,
                0,
                null_mut(),
                null_mut(),
                c.hInstance,
                null(),
            );
            if h.is_null() {
                return;
            }
            WINDOW.store(h as usize, Ordering::Release);
            let _ = tx.send(());
            let mut msg = zeroed();
            while GetMessageW(&mut msg, null_mut(), 0, 0) > 0 {
                DispatchMessageW(&msg);
            }
        }
    });
    rx.recv_timeout(Duration::from_secs(3)).is_ok()
}
pub fn stop() {
    let h = WINDOW.load(Ordering::Acquire);
    if h != 0 {
        unsafe {
            SendMessageTimeoutW(h as HWND, WM_CLOSE, 0, 0, SMTO_ABORTIFHUNG, 300, null_mut());
        }
    }
}
