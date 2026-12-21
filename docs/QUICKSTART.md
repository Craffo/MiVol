# MiVol · Quick start

MiVol is a Windows MIDI mixer with per-app volume, mute, keyboard shortcuts and programmable X-TOUCH MINI LEDs. Windows 10 or 11 x64 and .NET Framework 4.8 are required. Switch between English and Italian with the **EN / IT** button.

## Assign an app without opening the mixer

Focus the target app, choose A or B and hold an X-TOUCH MINI knob for one second. Wait for the app name, then release to save. Turn the knob while holding it to cancel. Switching apps or holding for six seconds also cancels. Start playback if the app has no audio session yet. For apps that play through a different process, use the app picker.

Tap to mute on release. Use the tray menu to restore the most recent quick assignment during this session or disable hold-to-assign for immediate mute. This gesture applies only to original knob and channel-mute pairs outside Setup, MIDI test and Edit mode. With the overlay disabled and the mixer hidden, Windows notifications provide feedback if allowed.

## Setup and diagnostics

Launch **MiVol.exe** for the first-run guide. Use **F1** to revisit it with an existing profile. MiVol detects the X-TOUCH MINI automatically and accepts manual selection for other MIDI inputs. Move a control in the guide to check reception safely. Keep your mappings or choose a direct fader for both layers. The review page includes a four-second LED test when MC mode is detected and lights are enabled.

Open **F2** to view the last 64 MIDI events, their mappings and outcomes. **Pause** freezes the log while controls keep working. **MIDI test** suspends actions until turned off, even if you close Diagnostics. Select a row to inspect it. Closing the window discards the log. It is never saved to disk.

Use Tab or Shift+Tab to select a control, Enter to edit, Space to mute a channel and Up or Down to change volume. Ctrl+1 and Ctrl+2 switch layers. Press Ctrl+, for settings.

## First connection

**Beta 5 is a tester pre-release.** Ten switches between two physical outputs are still pending. Keep hardware volume low on both outputs. Stop if levels jump. Newly opened sessions can briefly play at their original volume.

**Upgrading from Beta 4.** Lower hardware volume before exiting the old version via its tray menu. Back up the entire `%LOCALAPPDATA%\MiVol` folder. Both versions use it. If startup with Windows is enabled, disable it before changing folders and re-enable it from the new build. To revert, restore the affected channel levels with the hardware volume low, exit MiVol, and keep the v2 `channel-levels.json` and any `channel-levels.json.v1.bak` separate from Beta 4. The [previous ZIP](https://github.com/Craffo/MiVol/releases/tag/v0.6.1-beta.4) remains available.

1. Download the Windows ZIP from [Releases](https://github.com/Craffo/MiVol/releases/tag/v0.6.2-beta.5). Compare the published SHA-256 with the output of `Get-FileHash .\MiVol-0.6.2-beta.5-win-x64.zip` in PowerShell. This beta is unsigned. If you have doubts about the file, build from the tagged source.
2. Extract into a permanent folder. Close other MIDI tools using the same port. Use the X-TOUCH MINI in Mackie Control mode for LED feedback. MiVol never writes firmware or changes controller presets.
3. Before sending commands, run **Prova MIDI.cmd** with MiVol closed. It launches `MiVol.exe --monitor`. If MiVol is already running, click **MIDI test** in the mixer. Verify the orange **End test** button is visible. Turn a knob and move the fader. Check the blue values.
4. Lower your listening level. Click **End test** to activate controls. Right-click a knob, choose **Application → Choose app**, select a detected app and click **Save**. Start playback. **Waiting** means the app has no available audio session.
5. Press A or B to switch layers. Click a pad to edit its command. Focus the receiving app before pressing the hardware button. Some shell shortcuts, especially Win+V, can be ignored. Windows accepting an input event does not guarantee an action.

## Fader and fixed-volume devices

The fader in a new profile controls the Windows output immediately. **Pickup** waits until the lever reaches the current level. **Direct** takes effect at the first movement and can change the volume abruptly.

If Windows only switches between silence and 100%, choose **Edit → Fader → Software master → Direct → Save** on each desired layer. This attenuates channels in shared sessions on the default output while preserving each app's own volume and mute. Both layers share this gain. The Windows slider stays at the hardware setting. New sessions may briefly play at their original volume. Exclusive audio and other outputs are outside this control.

**Lower the hardware volume before exiting.** When switching outputs the fader keeps its value. Sessions still playing on the previous output may remain attenuated. To restore them, make that output the default again, reopen the affected apps and move the software fader to 100%. Exiting normally or removing the last software master restores the available, recognized channels.

After an interruption, MiVol retries recovery as apps return. If a session is ambiguous or its channel balance was changed externally, MiVol skips it. Keep the local `channel-levels.json` and any `.v1.bak` until recovery is complete. Older builds cannot read the v2 file. Back it up separately before reverting. Periodic saves run in the background. New sessions, returning to 100% and quitting can still wait for storage. Changes since the last completed save may be unavailable after a crash.

## Optional volume overlay

Choose **Volume overlay** in Settings or in the tray menu. Enable it and choose a display, one of nine positions, scale, margin and duration. **Test** shows a sample without changing volume. Click **Save** in the overlay dialog. This indicator responds to MiVol adjustments only, stays click-through and falls back to the primary monitor if the selected display is disconnected. Exclusive fullscreen games may cover the overlay. Preferences stay on the local PC.

## Lights and background mode

Open **Lights and effects**. Choose an animation, preview it on screen, then use **Test on X-TOUCH** to test the hardware. **After (s)** counts from controller input. **Rest after (s)** sets the time spent animating before the free LEDs go dark. Zero keeps the effect running. Mouse and keyboard activity do not restart the timer. **LED editor** lets you design individual frames.

**Background** and the window close button keep the mixer running. Reopen from the tray or launch MiVol again. In Settings, **Start in the background with Windows** is optional. Disable it before moving or deleting the executable. Exit via **Exit MiVol**. Profiles live in `%LOCALAPPDATA%\MiVol`. Export a backup before upgrading. Inspect any imported shortcuts before leaving monitor mode.

[Italian manual](https://github.com/Craffo/MiVol#guida-italiana) · [Report a problem](https://github.com/Craffo/MiVol/issues/new/choose)
