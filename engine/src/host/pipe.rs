//! Local request/reply. Only this I/O thread can wait for an editor.
//! The mixer answers via a one-slot, non-blocking channel and never writes a pipe.
use super::*;
use std::{
    fs::File,
    io::{BufRead, BufReader, Read, Write},
    mem::size_of,
    os::windows::io::{AsRawHandle, FromRawHandle},
    ptr::null_mut,
};
use windows_sys::Win32::{
    Foundation::*,
    Security::{Authorization::*, SECURITY_ATTRIBUTES},
    Storage::FileSystem::*,
    System::{Pipes::*, RemoteDesktop::ProcessIdToSessionId},
};
fn session(pid: u32) -> Option<u32> {
    let mut id = 0;
    unsafe { (ProcessIdToSessionId(pid, &mut id) != 0).then_some(id) }
}
pub fn serve(bus: SyncSender<Msg>, lab: bool) -> Option<()> {
    let sid = session(std::process::id())?;
    let prefix = if lab { "Lab" } else { "Live" };
    let name = wide(&format!(r"\\.\pipe\MiVol.09.{prefix}.{sid}"));
    // SAFETY: explicit owner-only DACL. The descriptor outlives CreateNamedPipe.
    // First-instance and remote rejection are mandatory. Never fall back to default ACLs.
    let pipe = unsafe {
        let mut sd = null_mut();
        if ConvertStringSecurityDescriptorToSecurityDescriptorW(
            wide("D:P(A;;GA;;;OW)").as_ptr(),
            SDDL_REVISION_1,
            &mut sd,
            null_mut(),
        ) == 0
        {
            return None;
        }
        let sa = SECURITY_ATTRIBUTES {
            nLength: size_of::<SECURITY_ATTRIBUTES>() as u32,
            lpSecurityDescriptor: sd,
            bInheritHandle: 0,
        };
        let h = CreateNamedPipeW(
            name.as_ptr(),
            PIPE_ACCESS_DUPLEX | FILE_FLAG_FIRST_PIPE_INSTANCE,
            PIPE_TYPE_BYTE | PIPE_WAIT | PIPE_REJECT_REMOTE_CLIENTS,
            1,
            65536,
            65536,
            500,
            &sa,
        );
        LocalFree(sd);
        if h == INVALID_HANDLE_VALUE {
            return None;
        }
        File::from_raw_handle(h)
    };
    let expected = std::env::current_exe().ok()?.with_file_name(if lab {
        "MiVol.SessionTests.exe"
    } else {
        "MiVol.exe"
    });
    let handle = pipe.as_raw_handle();
    loop {
        // SAFETY: the File owns the pipe for the entire loop. Connect is synchronous.
        unsafe {
            if ConnectNamedPipe(handle, null_mut()) == 0 {
                match GetLastError() {
                    ERROR_PIPE_CONNECTED => (),
                    ERROR_NO_DATA => {
                        DisconnectNamedPipe(handle);
                        continue;
                    }
                    _ => return None,
                }
            }
            let mut pid = 0;
            if GetNamedPipeClientProcessId(handle, &mut pid) != 0
                && session(pid) == Some(sid)
                && actions::image(pid).is_some_and(|p| {
                    p.to_string_lossy()
                        .eq_ignore_ascii_case(&expected.to_string_lossy())
                })
            {
                client(&pipe, &bus, pid);
                if bus.send(Msg::Detach).is_err() {
                    return Some(());
                }
            }
            DisconnectNamedPipe(handle);
        }
    }
}
fn client(mut stream: &File, bus: &SyncSender<Msg>, pid: u32) {
    let mut rd = BufReader::new(stream);
    let mut first = true;
    let mut line = Vec::new();
    loop {
        line.clear();
        if (&mut rd).take(131072).read_until(b'\n', &mut line).is_err()
            || line.last() != Some(&b'\n')
        {
            return;
        }
        let Ok(command) = serde_json::from_slice::<Value>(&line) else {
            return;
        };
        if first && command["hello"] != 1 {
            return;
        }
        let (tx, rx) = sync_channel(1);
        let quit = command["op"] == "quit";
        if bus.send(Msg::Command(pid, first, command, tx)).is_err() {
            return;
        }
        first = false;
        let Ok(reply) = rx.recv() else { return };
        let Ok(mut buf) = serde_json::to_vec(&reply) else {
            return;
        };
        buf.push(b'\n');
        let sent = stream.write_all(&buf);
        if quit {
            // DisconnectNamedPipe discards unread bytes. Drain only the last
            // reply on this transport thread, before the host may exit.
            if sent.is_ok() {
                // SAFETY: stream owns this synchronous server handle throughout.
                unsafe {
                    FlushFileBuffers(stream.as_raw_handle() as _);
                }
            }
            let _ = bus.send(Msg::Quit);
            return;
        }
        if sent.is_err() {
            return;
        }
    }
}
