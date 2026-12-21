# MiVol controller library

[Italiano](#contribuire-in-italiano) · [Community files](community) · [Report a device](https://github.com/Craffo/MiVol/issues/new?template=controller.md)

Open **F3 → Library** in 0.7.0 Preview 2 or later. A new draft can pick the only matching profile. MiVol compares Windows MIDI input names with aliases, ignoring case, spacing, punctuation such as hyphens and numeric Windows prefixes. A match suggests a layout. It cannot determine the current firmware preset or MIDI channel. Check both with **F2** and **Save and test**. When several ports or variants match, choose manually. A saved layout takes priority.

| Built-in model | Required mode | Controls in this version | Verification |
| --- | --- | --- | --- |
| Behringer X-TOUCH MINI | Dedicated Mini option, Standard or MC | A/B, fader, encoders, pushes and buttons. LEDs in MC | Original hardware tested in MC |
| [Korg nanoKONTROL2](korg-nanokontrol2.mivol.json) | CC, channel 1 | Eight knobs, eight faders, 24 strip buttons. Transport omitted | Simulated |
| [Akai APC mini mk2](akai-apc-mini-mk2.mivol.json) | Clip, channel 1 | Nine faders, track and scene buttons, Shift, 64 pads | Simulated |
| [Novation Launchpad Mini MK3](novation-launchpad-mini-mk3.mivol.json) | Programmer, MIDI port, channel 1 | 64 pads and 16 edge buttons | Simulated |

MIDI references for the [Korg parameter guide](https://cdn.korg.com/us/support/download/files/c8d0cd6808e12d3672845cadcdbbfe9b.pdf), [Korg strip examples](https://gist.github.com/seb776/feacf6776b86b6b02f2dc84f76bba703), [Akai protocol, pp. 15–16](https://cdn.inmusicbrands.com/akai/attachments/APC%20mini%20mk2%20-%20Communication%20Protocol%20-%20v1.0.pdf#page=15) and [Novation MIDI implementation](https://fael-downloads-prod.focusrite.com/customer/prod/s3fs-public/downloads/Launchpad%20Mini%20User%20Guide.pdf#page=22). Adjust differences with MIDI Learn. MiVol never changes the hardware mode.

## Share a controller

1. Set up the hardware in **F3**, then choose **Library → Export layout**. Enter a public model and mode. Supply a generic Windows port alias only if it identifies the model. Leave this blank for manual templates.
2. Open the exported file to review its contents. It omits app assignments, local labels, shortcuts, LED rules and local settings. Share the file directly for offline use. The recipient chooses **F3 → Library → Import**.
3. For inclusion in the public catalogue, fork this repository. Add `profiles/community/brand-model-mode.mivol.json` and add `"brand-model-mode"` to [index.json](community/index.json). Use lowercase letters, digits and hyphens. Keep each variant separate. Start from the [5 + 3 example](community/five-plus-three.mivol.json).
4. Run `.\build.ps1 -Test` on Windows. The tests read every indexed file. Open a pull request with the model, hardware mode, firmware if known, mapping source and controls tested. Clearly distinguish real hardware from simulated messages. If you prefer, [open a controller issue](https://github.com/Craffo/MiVol/issues/new?template=controller.md) with the reviewed JSON in a code block.
5. After review and merge to main, the profile appears when users request **Community**. The app reads the index and the chosen file from GitHub over HTTPS. It never uploads a profile. Use **Download preview → Use in layout** to keep a local copy. Click a preview to browse its pages. Removing a local copy keeps the active layout.

## Format

Use UTF-8 JSON up to 256 KiB. Only the following fields belong in a controller file.

| Field | Allowed values |
| --- | --- |
| Format | `MiVol.Controller/1` |
| Model, Mode | Public text, up to 64 and 48 characters respectively |
| Ports | Zero to twelve distinct model aliases, up to 64 characters each |
| Columns | Integer 1–8 |
| Controls | 1–512 entries in surface order |
| Kind | `Fader`, `Knob`, `Button` |
| Input | Unique `CC:channel:number`, `Note:channel:number` for buttons, or `Pitch:channel:0` for continuous controls. Channel 1–16 and number 0–127. Empty string for unlinked controls |
| Optional control fields | `NewRow` and `Reverse` booleans, `Step` from 1 to 10, `Response` set to `Pickup` (default), `Direct` or `Relative` |

## Contribuire in italiano

Con **F3 → Libreria → Esporta layout** crea una copia pubblica della disposizione. Specifica modello e modalità. Indica un nome di porta generico solo se identifica il controller. Controlla il file prima di condividerlo. Il backup completo delle impostazioni è personale.

Per provarlo su un altro PC basta **F3 → Libreria → Importa**. Per proporlo al catalogo, aggiungi il file in `profiles/community` e il nome senza `.mivol.json` in [index.json](community/index.json). Apri una pull request indicando la modalità, i controlli verificati e se hai usato hardware reale. Puoi anche [aprire una segnalazione](https://github.com/Craffo/MiVol/issues/new?template=controller.md) allegando solo i dati pubblici del controller. La pubblicazione avviene dopo revisione.

Il catalogo parte con due esempi generici del progetto. I tre modelli inclusi nel programma sono stati provati con messaggi simulati. Per il Mini usa il percorso dedicato. Le altre superfici gestiscono l’ingresso MIDI e richiedono la verifica della modalità direttamente sul dispositivo.
