# Independent Rust mixer · 0.9.0 Preview 2

## Using it on Windows

Extract both executables and run **MiVol.exe**. It starts the matching **MiVolEngine.exe** if necessary. Exit other versions first. Configure your controls in the editor and use **F2** to check engine performance.

| Action | What stays active |
| --- | --- |
| Close the window with the overlay disabled | Rust mixer and native tray icon |
| Close with the volume overlay enabled | Rust mixer and hidden C# editor for the overlay |
| Choose **Engine only** / **Solo motore** | Rust mixer and native tray icon, regardless of the overlay preference |
| Click the native tray icon or launch MiVol again | The editor connects to the running engine |
| Choose **Exit** / **Esci** | The mixer releases MIDI and attempts to restore available software-master channels |

Lower the physical volume before exiting. Keep the two executables together. Do not mix builds. The Studio 04 package uses `%LOCALAPPDATA%\MiVol-Studio04` and a separate Windows startup entry. For upgrades, export your profile from the old version and import it in Settings. Keep recovery files local and separate. The new `engine-levels.json` contains endpoint and session instance identifiers, original channel levels and the last gain. New sessions are checkpointed before attenuation. Conflicting channel values are skipped. A disappeared session or device may remain attenuated.

## Responsibilities

* Rust owns up to four WinMM inputs, the primary Mini's MIDI output, Core Audio writes, software master, mapping and pickup state, quick assignment, actions, LED rules and animations. One worker serializes mixer state. The native tray thread handles USB and power notifications. The mixer waits for work or the next deadline.
* The editor manages configuration, application selection, graphics, LED previews, diagnostics and the optional overlay. It can read audio levels for display. The Windows build defines `EDITOR` to exclude the old WinMM implementation, DLL imports, injected keystrokes and audio writes. The reference implementation is still built for compatibility tests.
* A local named pipe accepts one client in the same Windows session. Both sides check the executable path. The pipe rejects remote clients and uses an owner-only access list. Requests are newline-delimited JSON, capped at 128 KiB. Protocol 1 starts with a handshake. The transport thread handles blocking reads and writes. The mixer only queues replies.
* Each input has a limit of 1,024 pending messages and a generation number. Old callbacks are discarded. An input overrun suspends actions in MIDI test mode. Display events have a separate 128-item limit. A slow editor can miss visual updates without holding up audio. An empty-to-nonempty transition posts a wake-up to the editor. A slow timer refreshes status even when no events arrive.
* Settings dialogs pause actions. On resume the engine reloads the saved profile and clears pending gesture state. If the editor disappears mid-configuration the engine stays in MIDI test mode. Reopen the editor and verify the profile before enabling actions. If the engine exits unexpectedly, choose **Reconnect**. The editor connects in the background, starts a new process if needed and checks the saved profile. The mixer stays passive until you end MIDI test mode. This requires the editor to be running. If both processes exited, launch MiVol again.

## Reproducible checks

Run from the repository root in PowerShell 7 on Windows x64 with the toolchain listed in the [README](../README.md).

```powershell
.\build.ps1 -Test
.\build.ps1 -Desktop -AudioTest -EngineTest
.\package.ps1
```

The first command includes a passive pipe test with four simulated inputs and a disconnect during MIDI Learn. The second needs an interactive desktop and a working output. Its separate lab executable uses synthetic ports, a temporary profile, a separate mutex and pipe, and a silent Windows audio session. Only the test application's session volume is addressed. The package excludes the lab engine, test executable and reference DLL.

### Software master regression tests

The production Windows adapter implements the channel interface in `engine/src/master.rs`. The portable suite exercises the same gain and persistence logic with fake sessions. Ten simulated switches alternate headphones and speakers, separated by empty snapshots. At 20% gain, original speaker channels at 30% and 60% must read 6% and 12%. The tests check that repeated scans avoid duplicate writes, including after a restart at zero gain. They cover failed checkpoints, modified channels, missing sessions and partial writes. Actual Core Audio enumeration and device behavior still need hardware verification.

### Extended transport test

After `.\build.ps1 -Test`, run the isolated test executable on an interactive Windows machine. For a short check use one minute. Use 480 or 4320 minutes for longer runs.

```powershell
.\bin\MiVol.SessionTests.exe --soak-minutes 1
```

The client disconnects for each minute while four simulated inputs send 100 CC messages per second each in MIDI test mode. The test reconnects to check the process ID, port generations, pending input, loss and replay. CSV output includes CPU, private bytes, working set, handles and the last 512 dispatch timings. No volume changes or physical controllers are involved. A successful transport run covers only part of the end-to-end endurance plan.

### Local Windows sample · Preview 2

With four synthetic sources sending to one silent Core Audio session, the detached lab processed **6,000 of 6,000** events in 15.3 seconds including settling. The process used 0.051% of the machine's CPU across 16 logical processors (0.82% of one core). Its final working set was 12.40 MiB and its private bytes were 2.78 MiB. The last 512 dispatches measured p50 0.397 ms and p95 0.636 ms. This is a single sample with the same exclusions as the earlier run below. It cannot establish a performance trend.

The recovery test terminated the lab engine, called the reconnect handler twice and checked that a single replacement resumed in passive mode with all four inputs and zero queued actions. Fifteen subsequent transport runs passed, including orderly exit. A separate 60.11-second passive test delivered all 24,000 simulated messages with no input overflows or stale events. Longer endurance tests remain open. The new package check compares the exact file list and verifies every archived byte against its source file.

### Local Windows sample · Preview 1

The editor disconnected after requesting 1,500 CC messages per port at 100 Hz on four ports. All four targeted the same silent session. The client reconnected to the same PID and checked the final volume and input counters. A separate phase stopped reading display messages until the display queue overflowed and verified that audio still reached the final value.

| Engine-only measurement | Result |
| --- | ---: |
| Input events processed in 15.3 s including the settling interval | 6,000 / 6,000 |
| Input overflows | 0 |
| CPU on 16 logical processors | 0.083% total, 1.33% of one core |
| Resident working set at the end | 13.63 MiB |
| Private bytes at the end | 2.79 MiB |
| Queue to dispatch completion, last 512 events | p50 0.615 ms, p95 1.073 ms |

This is one local run. Timings include the session write and exclude USB, driver latency before enqueue, display and acoustic output. The lab disables hardware LEDs, real MIDI drivers, the native tray and shortcut injection. The CPU sample excludes the editor. Repeat with the overlay enabled to measure total desktop cost. The portable Rust decoder and router are tested separately from the Windows host.

### Hardware checks still needed

1. On a Mini in MC mode verify both layers, ring levels, mute lamps, held-knob assignment and a custom LED sequence after closing the editor.
2. Connect several real controllers with distinct port names. Check simultaneous fader moves, unplug/replug and sleep/resume. Reopen the editor and check F2 for overruns and stale inputs.
3. At low physical volume switch the default output ten times between two real devices. Confirm that the software master follows the fader and that mute and channel balance are preserved. Check restore on both endpoints.
4. Verify shortcuts against the actual Windows shell, and run a longer idle and sustained-load measurement with and without the overlay.
