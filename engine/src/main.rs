#![cfg_attr(windows, windows_subsystem = "windows")]
#[cfg(windows)]
mod host;
mod router;
#[cfg(windows)]
fn main() {
    host::run()
}
#[cfg(not(windows))]
fn main() {}
