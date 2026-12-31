# MiVol · Quick start

**MiVol Studio 04 · 0.9.0 Preview 2** · Extract the entire ZIP into a new folder. Keep both executables together. Choose **Exit** from the tray in any other MiVol version before starting. Use **MiVol.exe** for setup or **Prova MIDI.cmd** for the test below.

MiVol is a Windows MIDI mixer with per-app volume, mute, keyboard shortcuts and programmable X-TOUCH MINI LEDs. Windows 10 or 11 x64 and .NET Framework 4.8 are required. Switch between English and Italian with the **EN / IT** button.

## 0.9.0 Preview 2 · Test your controller

This unsigned preview uses `%LOCALAPPDATA%\MiVol-Studio04`. It shares settings with earlier Studio 04 test builds. It is separate from Beta 6 and the standard Preview 1 build. Back up existing settings before upgrading. Keep recovery files separate. Enable Windows startup for only one version.

If the editor loses contact with the engine, use **Reconnect** in the main window, **F2 → Reconnect** or **Reconnect engine** in the tray. Check the port and profile, then choose **End test** to enable actions again. The interrupted command is never retried automatically.

**Quick hardware check** · With MiVol closed, start **Prova MIDI.cmd**. This skips the welcome screen. Make sure the mixer shows **End test** and leave test mode on. Press **F3**, select the correct port and choose **Save and test**. Press **F2**, move one fader or knob and press and release a button. On a pad controller try two opposite corners. No app assignment is needed. Use **Feedback** to prepare your reply or [open an issue](https://github.com/Craffo/MiVol/issues/new?title=%5BStudio%2004%5D%20Feedback). If you get stuck, tell us where. Omit private names and logs.

## Multiple controllers

Extract the entire ZIP. Keep **MiVol.exe** and **MiVolEngine.exe** in the same folder. Launch **MiVol.exe**. It starts or reconnects to the separate Rust mixer. This preview can read existing profiles. Keep a backup for older versions before saving a multi-input profile.

1. Choose your main controller with F1 or F3. Use the dedicated X-TOUCH MINI layout here for MC LEDs, layers and hold-to-assign.
2. Open **F4 → Add**. Assign a distinct Windows MIDI port to each of the three optional inputs. Use **Library** or build a layout from scratch. These inputs use generic MIDI.
3. Use **MIDI Learn** on the selected input. Select a cell and choose **Assign app or action**. Save the mapping, then **Save and test** to commit the whole layout. Closing the layout without that last step discards draft edits.
4. Close F4. **F2** identifies each event by input number. Try the same CC on two ports and check the mapping. The report uses `#input.session`. CPU is Rust engine process time across all logical processors, RAM is the working set, and p50/p95 cover recent queue-to-dispatch times. They exclude hardware and sound output.
5. Choose **End test** to enable all inputs. The main panel shows the primary layout. Edit other layouts from F4. Closing the main window keeps all configured inputs active in the tray.

## Reconnect and diagnostics

Disconnecting an input or suspending Windows cancels pending gestures. With a single matching port, MiVol retries automatically. If two ports share a name or multiple Minis match automatic mode, pick an unambiguous port or leave only the intended controller connected. Check the name in F2 and choose **Reconnect**. MIDI output to duplicate LED port names is disabled.

**F2 → Report** previews up to 64 recorded events, oldest first. Click **Copy text** only to copy the preview to the Windows clipboard. It omits application names, shortcuts, local labels and device names. Review the MIDI notes before sharing them. **Clear** removes recorded events. Session and queue statistics cover the current app run.

If the MIDI queue fills, MiVol discards the burst and switches to MIDI test. Stop the incoming stream, check F2 and release any held buttons. Use **End test** when you are ready to resume. Real hardware disconnect and sleep tests are still needed.

## Customize your mixer

1. Choose a starting layout on first launch or press **F3**. For an unknown device, use **5 faders + 3 buttons** or **Empty grid**. Select one MIDI input. Layout editing also works offline.
2. In **Layout**, use the 5+3 board or **Presets** to start empty. Drop controls into gaps or swap controls of equal height. Ctrl + arrows moves a control, Delete removes it and Ctrl + Z undoes layout edits. Choose **Use rows** for multipage devices. Existing row layouts remain available.
3. **MIDI Learn** highlights the next control in amber. Move one physical control at a time. Confirmed controls turn green. Pause, skip or undo the last link as needed. Selecting an individual control restarts listening there. A duplicate never overwrites another mapping. To transfer an address, open the individual control editor.
4. In **Assign**, pick an audio source or action. Double-click for advanced settings. In **Test**, check incoming MIDI positions, then choose a profile name. **Save and test** commits your draft with actions still suspended.
5. Choose **End test** to enable actions. Page Up and Page Down change the visible page. Physical controls on every page keep working in the background.
6. Use **Layout** to return to the Mini and reopen your custom layout later. Export a profile before replacing a layout with another one.

Generic mode supports CC and Pitch Bend (upper seven bits) for continuous controls and notes or momentary CC with zero on release for buttons. Stream Deck requires a MIDI bridge. Hardware LED output, A/B layers and hold-to-assign are Mini features.

## Profile library and automatic detection

Open **F3 → Library**. MiVol compares MIDI input names with local aliases. A unique match can fill a new draft. Choose a port or variant when more than one matches. Existing layouts stay in place. Check the mode shown against the hardware, then use **Save and test**. For X-TOUCH MINI layers and LEDs use the dedicated Mini option.

**Community** requests the public list on GitHub. Select a model, download its preview, then choose **Use in layout** to keep a local copy. No network connection is needed afterwards. **Import** adds a controller file from disk. **Export layout** creates a shareable `.mivol.json` with MIDI data only. Keep full Settings backups private.

### Studio 04 · Feedback and profiles

Choose **Feedback** during setup, in F2 diagnostics or in **F3 → Test**. The Settings and tray menus also open **Feedback and profiles**. Check the detected model and Windows version, choose the test outcome and describe one control or the point where you got stuck. The text selector changes report labels between English and Italian. Notes stay in your language. MIDI actions pause while you fill in the form.

For hardware mappings, use **Share layout** from the Test tab or Library. It takes a snapshot of the editor draft, including unsaved mappings. Open an additional controller from F4 to share its draft. Alternatively open an exported `.mivol.json` file. This replaces only the proposed layout. Port aliases are omitted unless explicitly entered. A mapped address and a detected signal are different from a verified physical control. Specify which controls you tested, especially button release. Check the file before consenting. Public credit is optional.

Free positioning uses MiVol.Controller/2. **Beta 6 row copy** exports MiVol.Controller/1 with the same MIDI controls in list order and omits free positions from the copy. The editor keeps the original. You can save the hardware layout locally without submitting anything. For JSON over 48,000 characters, save the file and follow the GitHub guide to open a pull request.

**Copy text** copies the draft. **Copy and open GitHub** copies the latest text and opens the destination without including your data in the URL. Paste, check for private information and decide whether to post. GitHub and Reddit submissions are public. Closing the window discards the draft. Windows may keep clipboard history.

## Assign an app without opening the mixer

Focus the target app, choose A or B and hold an X-TOUCH MINI knob for one second. Wait for the app name, then release to save. Turn the knob while holding it to cancel. Switching apps or holding for six seconds also cancels. Start playback if the app has no audio session yet. For apps that play through a different process, use the app picker.

Tap to mute on release. Use the tray menu to restore the most recent quick assignment during this session or disable hold-to-assign for immediate mute. This gesture applies only to original knob and channel-mute pairs outside Setup, MIDI test and Edit mode. With the overlay disabled and the mixer hidden, Windows notifications provide feedback if allowed.

## Setup and diagnostics

Launch **MiVol.exe** for the first-run guide. With a new profile, MIDI test is on. **Later** keeps setup available next time. After saving a layout, MIDI test stays on across normal restarts until **End test**. Use **F1** to revisit it with an existing profile. MiVol detects the X-TOUCH MINI automatically and accepts manual selection for other MIDI inputs. Move a control in the guide to check reception safely. Keep your mappings or choose a direct fader for both layers. The review page includes a four-second LED test when MC mode is detected and lights are enabled.

Open **F2** to view the last 64 MIDI events, their mappings and outcomes. **Pause** freezes the log while controls keep working. **MIDI test** suspends actions until turned off, even if you close Diagnostics. Select a row to inspect it. Closing the window discards the log. It is never saved to disk.

Use Tab or Shift+Tab to select a control, Enter to edit, Space to mute a channel and Up or Down to change volume. Ctrl+1 and Ctrl+2 switch layers. Press Ctrl+, for settings.

## First connection

Ten switches between two physical outputs are still pending. Keep hardware volume low on both outputs. Stop if levels jump. Newly opened sessions can briefly play at their original volume.

1. Verify the ZIP with the supplied SHA-256 file. This is an unsigned pre-release.
2. Extract into a permanent folder. Close other MIDI tools using the same port. Use the X-TOUCH MINI in Mackie Control mode for LED feedback. MiVol never writes firmware or changes controller presets.
3. Before sending commands, run **Prova MIDI.cmd** with MiVol closed. It launches `MiVol.exe --monitor`. If MiVol is already running, click **MIDI test** in the mixer. Verify the **End test** button is visible. Turn a knob and move the fader. Check the blue values.
4. Lower your listening level. Click **End test** to activate controls. Right-click a knob, choose **Application → Choose app**, select a detected app and click **Save**. Start playback. **Waiting** means the app has no available audio session.
5. On the X-TOUCH MINI, press A or B to switch layers. Click a pad to edit its command. Focus the receiving app before pressing the hardware button. Some shell shortcuts, especially Win+V, can be ignored. Windows accepting an input event does not guarantee an action.

## Fader and fixed-volume devices

The default X-TOUCH MINI fader controls the Windows output immediately. **Pickup** waits until the lever reaches the current level. **Direct** takes effect at the first movement and can change the volume abruptly.

If Windows only switches between silence and 100%, choose **Edit → Fader → Software master → Direct → Save** on each desired layer. This attenuates channels in shared sessions on the default output while preserving each app's own volume and mute. Both layers share this gain. The Windows slider stays at the hardware setting. New sessions may briefly play at their original volume. Exclusive audio and other outputs are outside this control.

**Lower the hardware volume before exiting.** When switching outputs the fader keeps its value. Sessions still playing on the previous output may remain attenuated. To restore them, make that output the default again, reopen the affected apps and move the software fader to 100%. Exiting normally or removing the last software master restores the available, recognized channels.

Keep the local `engine-levels.json` in this preview's data folder. It contains endpoint and session identifiers and channel levels. Do not share it. The engine saves the original channel balance before attenuating a new session. Later changes are checkpointed periodically. If an interruption or an external adjustment leaves conflicting levels, the engine skips the affected channels. Check the warning in the editor. Older builds use separate recovery files.

## Optional volume overlay

Choose **Set up mini display** in Settings or **Mini display** in the tray menu. Compact shows the source icon, Studio shows the input context and Minimal takes the least space. **Smaller layout** is selected for fresh display settings. Existing settings keep the previous layout. Enable it and choose a display, a position, scale, margin and duration. **Test** shows a sample without changing volume. Click **Save** in the overlay dialog. This indicator responds to MiVol adjustments only, stays click-through and falls back to the primary monitor if the selected display is disconnected. Exclusive fullscreen games may cover the overlay. Preferences stay on the local PC.

- **Appearance** lets you drag the sample, click anywhere on the illustrated desktop or use the nine alignment buttons. With the preview focused, use arrow keys to move 1% or hold Shift to move 5%. Coordinates are relative to the available travel inside the margin. Enlarging the preview leaves the output size unchanged. Transparency ranges from 0% (opaque) to 80% with a 3% default. Windows high contrast keeps the display opaque.
- **Events** has six independent filters, all selected initially. Volume, mute and unmute, pickup, layer, assignments and warnings affect only the popup. Cancellations and timeouts are warnings. Select **View** to inspect a sample. **Test** also works for an excluded event.
- **Gaming** is optional. Browse for a game or enter a filename ending in .exe and click **Add**. Only the executable name is saved. The rule applies to every matching name, regardless of folder or case. When enabled with a nonempty list, MiVol checks the foreground process for eligible popups and briefly while the display is visible. A match suppresses the popup while the game has focus. Adjustments continue. An unreadable process leaves the display available. The next eligible event after switching away can show the popup again.

## Lights and background mode

Open **Lights and effects**. Choose an animation, preview it on screen, then use **Test on X-TOUCH** to test the hardware. **After (s)** counts from controller input. **Rest after (s)** sets the time spent animating before the free LEDs go dark. Zero keeps the effect running. Mouse and keyboard activity do not restart the timer. **LED editor** lets you design individual frames.

**Background** and the window close button keep the mixer running. If the volume overlay is enabled the hidden editor displays it. Otherwise the editor exits. Choose **Engine only** from the tray to unload the editor and overlay immediately. The native tray menu can reopen the editor or stop the mixer. If the editor disconnects during configuration, check **MIDI test** before resuming. Reopen from the tray or launch MiVol again. In Settings, **Start in the background with Windows** is optional. Disable it before moving or deleting the executable. Exit via **Exit MiVol**. Profiles live in `%LOCALAPPDATA%\MiVol-Studio04`. Export a backup before upgrading. Inspect any imported shortcuts before leaving monitor mode.

[Italian manual](https://github.com/Craffo/MiVol#guida-italiana) · [Report a problem](https://github.com/Craffo/MiVol/issues/new/choose)
