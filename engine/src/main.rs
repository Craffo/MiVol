#![cfg_attr(windows, windows_subsystem = "windows")]
#[cfg(windows)]
mod host;
#[cfg(any(windows, test))]
mod master;
mod router;
#[cfg(any(windows, test))]
mod storage;
#[cfg(windows)]
fn main() {
    host::run()
}
#[cfg(not(windows))]
fn main() {}
