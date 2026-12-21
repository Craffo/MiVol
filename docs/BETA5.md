# MiVol 0.6.2 Beta 5 · Tester guide

[Download and checksum](https://github.com/Craffo/MiVol/releases/tag/v0.6.2-beta.5) · [Setup](QUICKSTART.md) · [Report a result](https://github.com/Craffo/MiVol/issues/new?template=beta5.md) · [Italiano](#italiano)

**Windows 10/11 x64, .NET Framework 4.8, unsigned ZIP.** Tested in the lab with simulated MIDI, simulated output changes, desktop checks and a silent Windows audio session on one output. **The ten switches between two physical outputs are still pending.** Start with low hardware volume. New sessions may initially play at their original level. Stop if levels jump.

![MiVol in English with an example X-TOUCH MINI profile and simulated sessions](mixer-en.png)

## Two-minute test with one output

1. Close any earlier version from the tray and back up the entire `%LOCALAPPDATA%\MiVol` folder. Extract to a different folder. Start with **Prova MIDI.cmd**. Check your Mini in MC mode. The fader should move on screen without changing the sound.
2. End MIDI test mode. With an app playing quietly in the foreground, hold a spare knob for one second. Release when you see its name. Turn down, tap to mute, tap again to unmute. You can undo the most recent assignment from the tray before exiting.
3. Hide the mixer and repeat with a second app. Report which step was unclear and whether volume, mute and LED feedback agreed. Mention any other app controlling the same MIDI port.

## Optional test with two outputs

Only proceed with both outputs turned down independently and playback paused. Select **Software master** on both layers, set it to about 20% and keep the fader still. Use a shared-mode session. Note the app's own volume, mute and channel balance first.

Change the Windows default output between headphones and speakers ten times, five in each direction. Log each switch. Check the displayed software gain before resuming quiet playback. Verify mute, channel balance and any unexpected level change. A session on the old output can remain attenuated. The same fader setting can sound different across devices. If anything jumps, stop and report the first failing step.

## Return to Beta 4

With hardware levels low, revisit affected outputs and restore recognized sessions via the software fader at 100%. Exit MiVol. Keep the v2 `channel-levels.json` and any `.v1.bak` separate from the [Beta 4](https://github.com/Craffo/MiVol/releases/tag/v0.6.1-beta.4) folder of settings. Never overwrite an unresolved recovery file. Keep the original backup. Disable startup before moving MiVol and re-enable it from the intended version.

## Italiano

**Versione di prova non firmata.** La prova Windows con una sessione silenziosa e una sola uscita è passata. Mancano ancora dieci cambi tra due uscite fisiche. Abbassa il volume fisico prima di iniziare. Le nuove sessioni possono partire per alcuni istanti al livello originale.

1. Esci dalla vecchia versione dal menu dell’icona e salva una copia di `%LOCALAPPDATA%\MiVol`. Estrai lo ZIP in una cartella diversa. Avvia **Prova MIDI.cmd** e verifica che la leva si muova sullo schermo senza modificare il volume.
2. Termina la prova. Con un’app in primo piano e audio basso, tieni premuta una manopola libera per un secondo e rilasciala quando compare il nome. Abbassa il volume e prova il mute due volte. Ripeti con una seconda app e MiVol in background.
3. Se disponi di due uscite, abbassale entrambe e sospendi la riproduzione. Annota volume dell’app, mute e bilanciamento. Con **Master software** sui due layer e fader fermo intorno al 20%, alterna le uscite predefinite dieci volte, cinque per direzione. Prima di riprendere l’audio a basso volume, verifica il valore in MiVol. Annota ogni cambio e fermati al primo salto inatteso. La vecchia uscita può restare attenuata.
4. Per il ritorno alla Beta 4, a volume fisico basso riapri le sessioni sulle rispettive uscite e riporta il fader software al 100%. Esci e conserva separatamente il registro v2 e la copia v1. Non sovrascrivere i dati ancora da recuperare. Disattiva l’avvio automatico prima di spostare MiVol e riattivalo dalla versione desiderata.

[Invia l’esito anche se tutto funziona](https://github.com/Craffo/MiVol/issues/new?template=beta5.md). Evita nomi privati, seriali, percorsi e file del profilo.
