# MiVol roadmap

These are proposed milestones. The beta is for people willing to test their own Windows audio and MIDI setup.

| Priority | Goal | Acceptance test |
| --- | --- | --- |
| First run | Guided controller detection, mode, fader and LED test | A new user controls an app and verifies mute in under two minutes without editing a file |
| Audio reliability | Handle default-device swaps, shared sessions starting late, sleep and crash recovery | Switch between speakers and USB headphones ten times. Verify balance and mute before and after each switch |
| Diagnostics | Show incoming MIDI, matched action and its observed result separately | A user can tell a missing packet from an unavailable session, fixed endpoint or ignored shortcut |
| Controls | Improve keyboard access, scaling, high contrast and English UI | Complete an assignment by keyboard at 100%, 150% and 200% DPI in both languages |
| Community presets | Validate a second controller and provide a safe profile preview | Import, inspect, resolve missing apps and undo without changing the existing profile |
| Distribution | Signed releases, update instructions and a tested uninstall flow | Verify publisher, clean upgrade, profile retention and cleanup on a new Windows account |

## What to report

A good test is one complete setup on a machine other than the original development PC. Include the controller model, mode, Windows build, output type, first action that failed and whether the same action works manually. Omit private paths and unrelated application names. [Open an issue](https://github.com/Craffo/MiVol/issues/new/choose).
