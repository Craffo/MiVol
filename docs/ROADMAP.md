# MiVol roadmap

Beta 4 adds quick assignment from the X-TOUCH MINI and reduces background work during audio scans and LED updates. The following milestones still need validation. The beta is for people willing to test their own Windows audio and MIDI setup.

| Priority | Goal | Acceptance test |
| --- | --- | --- |
| First run | Validate setup with more MIDI controllers and audio devices | A new user controls an app and verifies mute in under two minutes without editing a file |
| Audio reliability | Handle default-device swaps, shared sessions starting late, sleep and crash recovery | Switch between speakers and USB headphones ten times. Verify balance and mute before and after each switch |
| Diagnostics | Validate event reporting with more Windows shells | A user can tell a missing packet from an unavailable session, fixed endpoint or ignored shortcut |
| Controls | Test Narrator, contrast and scaling across screens in both languages | Complete an assignment by keyboard at 100%, 150% and 200% DPI in both languages |
| Community presets | Validate a second controller and provide a safe profile preview | Import, inspect, resolve missing apps and undo without changing the existing profile |
| Distribution | Signed releases, update instructions and a tested uninstall flow | Verify publisher, clean upgrade, profile retention and cleanup on a new Windows account |

## What to report

A good test is one complete setup on a machine other than the original development PC. Include the controller model, mode, Windows build, output type, first action that failed and whether the same action works manually. Omit private paths and unrelated application names. [Open an issue](https://github.com/Craffo/MiVol/issues/new/choose).
