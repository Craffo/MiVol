# MiVol · Quick start

MiVol is a Windows MIDI mixer with per-app volume, mute, keyboard shortcuts and programmable X-TOUCH MINI LEDs. Windows 10 or 11 x64 and .NET Framework 4.8 are required. The beta interface is in Italian.

## First connection

1. Download the Windows ZIP from [Releases](https://github.com/Craffo/MiVol/releases). Compare the published SHA-256 with the output of `Get-FileHash .\MiVol-0.5.1-beta.2-win-x64.zip` in PowerShell. This beta is unsigned. If you have doubts about the file, build from the tagged source.
2. Extract into a permanent folder. Close other MIDI tools using the same port. Use the X-TOUCH MINI in Mackie Control mode for LED feedback. MiVol never writes firmware or changes controller presets.
3. Before sending commands, run **Prova MIDI.cmd** with MiVol closed. It launches `MiVol.exe --monitor`. If MiVol is already running, click **Prova MIDI** in the mixer. Verify the orange **Termina prova** button is visible. Turn a knob and move the fader. Check the blue values.
4. Lower your listening level. Click **Termina prova** to activate controls. Right-click a knob, choose **Applicazione → Scegli app**, select a detected app and click **Salva**. Start playback. **In attesa** means the app has no available audio session.
5. Press A or B to switch layers. Click a pad to edit its command. Focus the receiving app before pressing the hardware button. Some shell shortcuts, especially Win+V, can be ignored. Windows accepting an input event does not guarantee an action.

## Fader and fixed-volume devices

The fader in a new profile controls the Windows output immediately. **Aggancio** waits until the lever reaches the current level. **Diretto** takes effect at the first movement and can change the volume abruptly.

If Windows only switches between silence and 100%, choose **Modifica → Fader → Master software → Diretto → Salva** on each desired layer. This attenuates channels in shared sessions on the default output while preserving each app's own volume and mute. Both layers share this gain. The Windows slider stays at the hardware setting. New sessions may briefly play at their original volume. Exclusive audio and other outputs are outside this control.

**Lower the hardware volume before exiting.** Going to 100%, exiting normally or removing the last software master restores available channels. After an interruption, reopen the affected apps on the same output and return the software fader to 100% to restore the saved balance. Keep the local channel-levels.json file until recovery is complete.

## Optional volume overlay

Choose **Indicatore volume** in Settings or in the tray menu. Enable it and choose a display, one of nine positions, scale, margin and duration. **Prova** shows a sample without changing volume. Click **Salva** in the overlay dialog. This indicator responds to MiVol adjustments only, stays click-through and falls back to the primary monitor if the selected display is disconnected. Exclusive fullscreen games may cover the overlay. Preferences stay on the local PC.

## Lights and background mode

Open **Luci ed effetti**. Choose an animation, preview it on screen, then use **Prova su X-TOUCH** to test the hardware. **Dopo (s)** counts from controller input. **Riposo dopo (s)** sets the time spent animating before the free LEDs go dark. Zero keeps the effect running. Mouse and keyboard activity do not restart the timer. **Editor LED** lets you design individual frames.

**In background** and the window close button keep the mixer running. Reopen from the tray or launch MiVol again. In Settings, **Avvia con Windows in background** is optional. Disable it before moving or deleting the executable. Exit via **Esci da MiVol**. Profiles live in `%LOCALAPPDATA%\MiVol`. Export a backup before upgrading. Inspect any imported shortcuts before leaving monitor mode.

[Italian manual](https://github.com/Craffo/MiVol#guida-italiana) · [Report a problem](https://github.com/Craffo/MiVol/issues/new/choose)
