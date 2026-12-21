# MiVol 0.7.0 Beta 6 · MIDI controller testing

**Windows 10/11 x64 · .NET Framework 4.8 · unsigned pre-release · MIT**

Download **MiVol-0.7.0-beta.6-win-x64.zip** under Assets and extract all files. The matching SHA-256 file is provided separately. The source archives do not include the executable.

## Can you test one control?

1. Exit other copies of MiVol from the tray. Close any DAW holding the MIDI input. Run **Prova MIDI.cmd** and check for the orange **End test** button. Leave it on.
2. Open **F3**, select the MIDI input and check the suggested model. Choose **Save and test**. For X-TOUCH MINI owners testing the dedicated Mini layout, stay on the main mixer.
3. Press **F2**. Move a fader or knob, then press and release a button. On a pad grid, try the top-left and bottom-right pads. You can report an unrecognized device without mapping anything.
4. [Report the result](https://github.com/Craffo/MiVol/issues/new?template=beta6.md) with the model, Windows version, mode and port name. A successful test helps too. Please leave out private names, full profiles and logs. Exit via the tray when done.

## What changed since Beta 5

- Build a mixer from faders, knobs and buttons. Drag to reorder, split rows and learn controls in sequence. Hardware controls on other pages stay active.
- A unique MIDI port name match can suggest a profile for a new layout. Existing layouts take priority. Select the correct hardware mode yourself.
- Built-in profiles for **Korg nanoKONTROL2** (CC, channel 1, channel strips only), **Akai APC mini mk2** (Clip, channel 1) and **Novation Launchpad Mini MK3** (Programmer, MIDI port). These three mappings have been tested with simulated input only.
- **F3 → Library** imports and exports controller-only files. App assignments, personal labels and shortcuts stay private. Review public model and alias fields before sharing. **Community** reads the catalogue from GitHub on request. [Profiles and submission guide](https://github.com/Craffo/MiVol/tree/main/profiles)
- X-TOUCH MINI retains its dedicated A/B layout, MC LEDs and hold-to-assign gesture. Generic layouts support one MIDI input at a time, CC, notes and the upper seven bits of pitch bend. No native Stream Deck integration.

## Upgrading and known limits

Lower hardware volume before exiting, changing outputs or enabling actions. Back up your previous settings. Beta 6 keeps its own folder at `%LOCALAPPDATA%\MiVol-Beta6`. Export a personal profile from the older app and import it in Beta 6 Settings. Keep the versions’ audio recovery files separate. Enable Windows startup for one version only. To go back, exit Beta 6 and reopen [Beta 5](https://github.com/Craffo/MiVol/releases/tag/v0.6.2-beta.5) with its original settings. Beta 5 cannot read custom layouts.

Ten switches between two physical audio outputs remain unverified. New sessions may briefly play at their original volume. Stop testing if a level jumps. No audio switching is needed for the MIDI test.

[Quick start](https://github.com/Craffo/MiVol/blob/v0.7.0-beta.6/docs/QUICKSTART.md) · [Guida italiana](https://github.com/Craffo/MiVol/blob/v0.7.0-beta.6/docs/LEGGIMI.txt)

**Italiano** · Con MiVol chiuso avvia **Prova MIDI.cmd** e lascia visibile **Termina prova** in arancione. Verifica la porta e il modello con **F3 → Salva e prova**. In **F2** prova un controllo e un tasto oppure due pad opposti. [Raccontaci come è andata](https://github.com/Craffo/MiVol/issues/new?template=beta6.md), anche in italiano. La Beta 6 è separata dalla Beta 5. Abbassa il volume fisico prima di uscire o abilitare i comandi.
