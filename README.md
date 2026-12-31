# MiVol

**Use your MIDI controller as a Windows mixer.** Adjust app volumes without switching windows, map shortcuts and draw LED sequences on the controller. Choose English or Italian in the mixer. Press **F1** for setup or **F2** for live MIDI diagnostics.

**Assign an app without opening the mixer on X-TOUCH MINI** · Focus an app and hold a knob for one second. Release to assign it or turn while holding to cancel. A short tap toggles mute on release. Undo the last assignment from the tray menu.

[**Download Studio 04 for Windows x64**](https://github.com/Craffo/MiVol/releases/download/v0.9.0-preview.2/MiVol-0.9.0-preview.2-win-x64.zip) · [Release notes and SHA-256](https://github.com/Craffo/MiVol/releases/tag/v0.9.0-preview.2) · [Quick start](docs/QUICKSTART.md) · [Send feedback](https://github.com/Craffo/MiVol/issues/new?title=%5BStudio%2004%5D%20Feedback)

Windows 10 or 11 x64 · .NET Framework 4.8 · MIT · unsigned pre-release · no installer or telemetry

## Studio 04 · 0.9.0 Preview 2

**Map a controller and check it in the editor.** Open **F3** to arrange faders, knobs and buttons, then use **MIDI Learn**, **Assign** and **Test**. Try the optional mini display in Settings. **F2 → Feedback** prepares a report you can review and copy. **F3 → Test → Share layout** lets you propose just the hardware mapping. You choose whether to post. [Controller setup and sharing](docs/QUICKSTART.md).

![Studio 04 test view with a simulated five-fader, three-button controller](docs/studio04-test.png)

**The mixer runs independently in Rust.** Launch `MiVol.exe` to configure the mixer. Choose **Engine only** from the tray to unload the C# editor and its overlay. MIDI, audio, shortcuts and controller LEDs continue in `MiVolEngine.exe`. Reopen the editor from the tray. **Exit** stops the mixer. [How it works, measurements and limitations](docs/ENGINE.md).

**F4 → Controllers** adds up to three generic layouts alongside the main mixer. The same CC can control different apps on different ports. Test all four inputs together in **F2**, which also reports engine CPU, memory and internal MIDI timing. Keep `MiVol.exe` and `MiVolEngine.exe` together. The preview stores its own settings in `%LOCALAPPDATA%\MiVol-Studio04`. [Previous multi-input benchmarks](docs/MULTI.md) · [Session recovery](docs/MIDI-RECOVERY.md).

![F4 controller manager with two simulated MIDI inputs](docs/multi-inputs.png)

## Try your controller

I have an X-TOUCH MINI. The **Korg nanoKONTROL2**, **Akai APC mini mk2** and **Novation Launchpad Mini MK3** profiles have only been tested with simulated MIDI. Other controllers are welcome too.

With MiVol closed, run **Prova MIDI.cmd**. Check that the mixer says **End test** and leave test mode on. Press **F3**, select the input, then **Save and test**. Open **F2**, try a fader or knob and a button, or two opposite pads. Select **Feedback** to prepare a report or [open an issue](https://github.com/Craffo/MiVol/issues/new?title=%5BStudio%2004%5D%20Feedback). No app assignments or volume changes required.

New layouts use MIDI port names to suggest profiles. **F3 → Library** works offline. **Community** contacts GitHub only on request. [Browse profiles or contribute one](profiles/README.md).

![MiVol controller library with a simulated nanoKONTROL2 input](docs/controller-library.png)

Exit other MiVol builds from the tray first. This build uses its own settings folder, shared with earlier Studio 04 test builds. [Previous Beta 6 release](https://github.com/Craffo/MiVol/releases/tag/v0.7.0-beta.6)

## Guida italiana

**0.9.0 Preview 2** · Se il motore si arresta, usa **F2 → Ricollega**. Verifica gli ingressi prima di scegliere **Termina prova**. Avvia `MiVol.exe`. Dal menu dell’icona accanto all’orologio scegli **Solo motore** per chiudere l’editor e l’indicatore a schermo. `MiVolEngine.exe` continua a gestire MIDI, audio, scorciatoie e LED. Riapri MiVol dall’icona per modificare le assegnazioni. Se l’indicatore è disattivato, anche la X libera l’editor. **Esci** arresta il mixer. La preview salva i dati in `%LOCALAPPDATA%\MiVol-Studio04`. Esporta il profilo dalla versione precedente e importalo dalle impostazioni. Conserva separati i file di recupero. Il motore usa `engine-levels.json`.

Premi **F4 → Aggiungi** per configurare altri tre controller oltre a quello principale. Scegli una porta, avvia MIDI Learn, seleziona un controllo e premi **Assegna app o azione**. Dopo **Salva e prova** chiudi F4 e controlla i segnali in F2. [Misure e istruzioni di prova](docs/ENGINE.md).

[**Scarica Studio 04 · 0.9.0 Preview 2**](https://github.com/Craffo/MiVol/releases/download/v0.9.0-preview.2/MiVol-0.9.0-preview.2-win-x64.zip) · [Note e SHA-256](https://github.com/Craffo/MiVol/releases/tag/v0.9.0-preview.2). Estrai tutto lo ZIP. Esci dalle altre versioni e attiva l’avvio con Windows su una sola versione.

Avvia **Prova MIDI.cmd** con MiVol chiuso. Lascia attiva la prova. Premi **F3** per controllare porta e modello, scegli **Salva e prova** e usa **F2 → Feedback** per preparare il testo. Da **F3 → Prova → Condividi layout** puoi proporre il solo layout MIDI. Controlla l’anteprima e decidi tu se pubblicare. [Guida in italiano](docs/STUDIO04.txt) · [Segnala il risultato](https://github.com/Craffo/MiVol/issues/new?title=%5BStudio%2004%5D%20Feedback)

**Pre-release per tester, senza firma digitale.** Restano da verificare dieci cambi tra due uscite fisiche. Tieni il volume basso su entrambe e leggi la [procedura di prova e ripristino](docs/BETA5.md).

MiVol collega un controller MIDI ai volumi e alle scorciatoie di Windows. Le manopole regolano app e dispositivi, la pressione attiva il mute e i tasti inviano combinazioni alla finestra in primo piano.

![Mixer con un esempio di assegnazioni per giochi, browser e musica](docs/mixer.png)

*Esempio di profilo personalizzato. I preset iniziali dipendono dalle app e dai dispositivi rilevati.*

## Assegna un’app senza aprire il mixer · dalla beta 4

Con l’X-TOUCH MINI puoi assegnare un’app anche mentre MiVol funziona in background.

1. Porta in primo piano l’app, per esempio Emby, e scegli il layer A o B.
2. Tieni premuta una manopola per un secondo. Attendi che compaia il nome dell’app nell’indicatore.
3. Rilascia per salvare, oppure ruota la manopola mentre è premuta per annullare. Se l’app cambia o la pressione supera sei secondi, MiVol annulla l’operazione.
4. Muovi la manopola per regolare l’audio. Se la sessione è ancora assente, avvia la riproduzione.

L’assegnazione riguarda l’eseguibile della finestra in primo piano. Alcuni giochi, browser e launcher usano un altro processo per l’audio. In questi casi usa **Modifica → Applicazione**. Dal menu dell’icona accanto all’orologio puoi ripristinare l’ultima assegnazione rapida finché MiVol resta aperto e il controllo non viene modificato.

La pressione breve attiva il mute al rilascio. Per tornare al mute immediato disattiva **Tieni premuta una manopola per collegare l’app** nel menu dell’icona. Con l’indicatore spento, a mixer nascosto, MiVol usa una notifica di Windows che può essere silenziata dalle impostazioni di sistema.

Il gesto funziona sulle coppie originali manopola e pressione mute del canale. Le pressioni con azioni personalizzate rimangono invariate. Il gesto è sospeso in **Prova MIDI**, durante la modifica e nella guida.

## Guida e diagnostica

Al primo avvio di **MiVol.exe** scegli **Controller MIDI** oppure il percorso dedicato all’X-TOUCH MINI. Puoi scegliere anche un altro ingresso MIDI, muovere un controllo senza eseguire azioni e decidere cosa fa il fader su entrambi i layer. Se Windows segnala un’uscita a volume fisso, la guida suggerisce **Master app**. La scelta iniziale mantiene le assegnazioni. Nella pagina finale puoi provare i LED per quattro secondi con X-TOUCH MINI in MC e luci attive.

![Guida al collegamento MIDI](docs/setup.png)

Con un profilo esistente la guida è facoltativa. Premi **F1** per riaprirla. Il pulsante **IT / EN** cambia la lingua. La preferenza e il completamento della guida restano nel file interface.ini sotto %LOCALAPPDATA%\MiVol-Beta6 su questo PC.

Apri **Diagnostica** con **F2** e muovi un controllo. Il dettaglio mostra il segnale fisico, l’indirizzo del profilo e il risultato. Il rilascio del tasto rimane nella cronologia senza coprire l’esito della pressione. **Pausa** ferma il registro, **Prova MIDI** sospende i comandi e rimane attiva anche chiudendo la diagnostica. Per provare davvero una combinazione, porta in primo piano l’app destinataria.

![Diagnostica MIDI in modalità prova](docs/diagnostics.png)

Il registro mostra gli ultimi 64 eventi. Chiudendo la finestra si elimina la cronologia. Gli eventi non vengono scritti su disco. Un volume letto dopo la regolazione mostra il valore osservato. Per le scorciatoie, «Inviato» conferma l’invio degli eventi a Windows. L’app o la shell potrebbero ignorarli.

### Tastiera nel mixer

| Comando | Funzione |
| --- | --- |
| Tab e Maiusc+Tab, frecce orizzontali | Sposta la selezione |
| Invio | Apri l’editor del controllo o attiva il comando selezionato |
| Spazio su un canale | Attiva o disattiva il mute |
| ↑ e ↓, + e − | Regola il volume di due punti |
| Ctrl+1 e Ctrl+2 | Cambia layer |
| Ctrl+, | Apri le impostazioni |
| Esc | Esci dalla selezione o chiudi guida e diagnostica |

## Prima prova

1. Usa Windows 10 o 11 x64 con .NET Framework 4.8. Avvia **MiVol.exe** senza privilegi di amministratore.
2. Collega l’X-TOUCH MINI in modalità **Standard** con preset di fabbrica oppure in **Mackie Control** (MC). Se un altro programma occupa la porta, chiudilo e scegli **Ricollega MIDI** dal menu dell’icona accanto all’orologio.
3. Per provare senza hardware, trascina una manopola o usa la rotellina. Un clic attiva il mute. Il fader controlla l’uscita predefinita. Il mouse modifica i volumi reali di Windows.
4. Per il primo test fisico scegli **Prova MIDI**. Quando vedi **Termina prova**, i valori azzurri seguono l’ingresso MIDI e la scritta **Win** indica il volume effettivo. Gli encoder relativi simulano una posizione partendo dal volume corrente o dal 50% se la sorgente manca. Le azioni audio e da tastiera sono sospese. Scegli **Termina prova** per attivare i comandi. Puoi avviare un nuovo processo in modalità prova con `MiVol.exe --monitor`. Se è già aperto, usa il pulsante nella finestra.
5. Scegli **In background**, riduci la finestra o premi **×**. Mixer, LED e tasti restano attivi. Se sei in Prova MIDI, le azioni restano sospese. Riapri la stessa istanza con un clic sull’icona vicino all’orologio o avviando di nuovo `MiVol.exe`. Per terminare scegli **Esci da MiVol** nell’ingranaggio o **Esci** dal menu dell’icona.

### Avvio con Windows

Nell’ingranaggio seleziona **Avvia con Windows in background** e premi **Salva**. Puoi attivare o disattivare la stessa opzione con il tasto destro sull’icona vicino all’orologio. La preferenza riguarda solo l’utente Windows corrente. Inizialmente è disattivata. Al login Windows esegue `MiVol.exe --tray`. Dopo uno spostamento del file, riattiva l’opzione dal nuovo percorso.

## Indicatore volume

![Indicatore del fader](docs/overlay.png) ![Indicatore del microfono silenziato](docs/overlay-mute.png)

Apri **⚙ → Indicatore volume** o scegli la stessa voce dal menu dell’icona accanto all’orologio. Attiva l’indicatore e scegli il monitor principale, un monitor specifico oppure **Segui il puntatore**. La griglia offre nove posizioni. Puoi regolare dimensione, distanza dal bordo e durata fra 0,5 e 6 secondi. **Prova** mostra una simulazione senza scrivere sull’audio. Premi **Salva** nella finestra dell’indicatore.

Il riquadro compare per volume e mute comandati da MiVol, anche in background. Lascia passare i clic e non prende il focus. Le modifiche fatte fuori da MiVol non generano notifiche. Se un monitor manca, MiVol usa il principale. Alcuni giochi a schermo intero esclusivo possono coprire il riquadro. L’opzione è disattivata sui nuovi PC e viene salvata in `%LOCALAPPDATA%\MiVol-Beta6\overlay.json`, separata dal profilo MIDI.

## Master software e cuffie USB

**Dalla Beta 5** il fader conserva il suo valore anche cambiando uscita. I canali ancora attivi sulla vecchia uscita possono restare attenuati. Per recuperarli, riseleziona l’uscita, riapri le app e porta il fader al 100% con il volume fisico basso. MiVol non sovrascrive i canali ambigui o modificati esternamente. Il registro di recupero v2 è locale. Prima di tornare alla Beta 4 conserva a parte `channel-levels.json` e l’eventuale `.v1.bak`. Le versioni precedenti non leggono il formato v2.

Se il volume di Windows cambia solo fra zero e cento, apri **Modifica → Fader → Master software → Diretto → Salva**. Ripeti sull’altro layer se necessario. Windows resta al livello hardware. Il fader riduce il volume dei canali delle sessioni condivise dell’uscita predefinita, mantenendo il bilanciamento e i cursori delle singole app. Il mute del fader usa l’uscita di Windows. Le due assegnazioni condividono lo stesso livello.

- Parti con le cuffie a volume basso. Al 100% il master software restituisce il livello originale. Anche **Esci** e la rimozione dell’ultima assegnazione ripristinano i canali disponibili. **In background** mantiene la regolazione.
- Le sessioni appena aperte vengono rilevate periodicamente. I primi suoni potrebbero partire prima dell’attenuazione. I flussi in modalità esclusiva o su altre uscite restano esclusi. Evita di usare il fader come limite di sicurezza.
- Windows conserva i livelli dei canali. In caso di interruzione, riapri MiVol con la stessa uscita e le app interessate, abbassa il volume fisico e porta **Master app** al 100%. Il file locale `channel-levels.json` conserva i livelli iniziali con identificatori derivati dalle sessioni. Non condividerlo. [Come funzionano i livelli di sessione](https://learn.microsoft.com/en-us/windows/win32/api/audioclient/nn-audioclient-ichannelaudiovolume).

## Profili e controlli

Se Windows espone l’uscita Sonar Media e non è presente una configurazione salvata, MiVol propone questa mappa per il layer A.

| Controllo | Sorgente |
| --- | --- |
| 1 e 2 | SteelSeries Sonar Media e Chat |
| 3, 4 e 5 | Brave, Discord e Spotify |
| 6 | Suoni di sistema |
| 7 | App in primo piano |
| 8 | Microfono predefinito |
| Fader | Uscita predefinita di Windows |

Il profilo generico parte con app in primo piano, Chrome, Spotify, Discord, Teams, VLC, sistema e microfono. Il layer B include altre app e comandi per navigazione e finestre. I pulsanti Layer A e B sullo schermo cambiano la vista. Quando arriva un messaggio assegnato, la vista segue il relativo layer.

### Tasti predefiniti del layer A

Conta da sinistra, prima la fila superiore e poi quella inferiore. Le azioni dirette si possono scegliere anche in **Modifica**. I profili già salvati mantengono le proprie assegnazioni.

| Tasto | Azione |
| --- | --- |
| 1 e 2 | Mute del microfono e dell’uscita predefinita |
| 3, 4 e 5 | Traccia precedente, play o pausa, traccia successiva |
| 6 | Cattura schermo con lo Strumento di cattura. Esc annulla la selezione. |
| 7 | Apre la cartella utente nel gestore file predefinito |
| 8 | Riduce le finestre visibili che si possono minimizzare. Alla seconda pressione ripristina quelle ridotte da MiVol ancora presenti sul desktop corrente. |
| 9–13 | Copia, Incolla, Annulla, Ripeti e Salva nell’app attiva |
| 14 | Appunti con Win+V. Alcune configurazioni della shell ignorano la combinazione simulata. |
| 15 | Cerca con Ctrl+F nell’app attiva |
| 16 | Attiva la finestra precedente tra quelle visibili e riducibili. Se Windows rifiuta l’attivazione o manca una candidata, prova Alt+Tab. |

Per inviare sempre la combinazione originale scegli **Scorciatoia da tastiera** e inserisci i tasti desiderati, per esempio `Alt+Tab`. Windows può [limitare l’attivazione di una finestra](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-setforegroundwindow). La conferma dell’invio indica che Windows ha accettato gli eventi.

**In attesa** indica che manca una sorgente audio. Avvia la riproduzione e attendi qualche secondo. Per ogni eseguibile MiVol regola insieme le sessioni trovate su tutte le uscite. Mostra il volume più alto e indica il mute se tutte le sessioni sono silenziate. Le schede dello stesso browser condividono il controllo. Il microfono è quello predefinito di Windows. Un’app che usa un ingresso diverso potrebbe continuare a sentirti.

## Personalizzazione

- Apri **Modifica** e seleziona una manopola, il pulsante sotto di essa, un tasto o il fader. Puoi usare anche il clic destro. Un clic sui tasti a schermo apre sempre l’editor.
- Per associare un’app a manopola o fader scegli **Applicazione → Scegli app**. Cerca ad esempio **Emby**, seleziona la riga, premi **Scegli** e **Salva**. Puoi modificare anche il nome sul mixer. Per il mute su una pressione o un tasto scegli **Mute applicazione**.
- L’elenco unisce processi in esecuzione e applicazioni locali che Windows associa a un eseguibile, inclusi i pacchetti Store identificabili. Le applicazioni portatili o prive di un collegamento riconosciuto potrebbero comparire solo dopo l’apertura. Premi **Aggiorna** per ripetere la ricerca. Il profilo salva il nome del processo, quindi un’app installata può essere assegnata anche da chiusa. Il volume sarà controllabile alla comparsa di una sessione audio.
- Nei preset iniziali le sorgenti assenti risultano **Libero**. Quando importi un profilo, MiVol indica quante assegnazioni, gruppi o regole LED verranno esclusi per app mancanti. Puoi annullare prima del salvataggio. I profili locali già salvati mantengono le proprie assegnazioni.
- Per le scorciatoie scrivi una combinazione come `Ctrl+Shift+S`, `Win+E` o `Alt+Left`. Sono supportati Ctrl, Alt, Shift e Win con un tasto di Windows Forms. Windows può bloccare l’invio verso finestre con privilegi superiori.
- Per un altro controller, scegli la porta in **F3 → Layout**. Nell’editor premi **MIDI Learn**, muovi o premi un controllo e salva. A parità di canale, tipo e numero, l’assegnazione viene spostata dal controllo precedente. **Scollega** rimuove l’associazione MIDI. Durante l’apertura di una finestra di configurazione le azioni MIDI sono sospese.
- Con **Aggancio** il volume segue il controllo dopo che questo ha raggiunto o attraversato il valore corrente. I layout generici partono da **Aggancio**. Il preset Mini usa **Diretto** sul fader. Il valore 0–127 si applica al primo movimento, con possibili salti. **Relativo** usa 1 per aumentare e 127 per diminuire.
- Le impostazioni sono locali in `%LOCALAPPDATA%\MiVol-Beta6\profile.json`. Dopo un nuovo salvataggio, la copia precedente rimane in `profile.json.bak`. Per ripartire dai preset, esci da MiVol e rinomina il file principale.

- Per controllare più app con una manopola, scegli **Gruppo di app**. Premi **Scegli app** e spunta almeno due applicazioni, anche con ricerche successive. Per silenziarle da un tasto usa **Mute gruppo di app**. Le sessioni attive ricevono lo stesso livello e lo stesso mute. Il concetto di gruppo è ispirato a [deej](https://github.com/omriharel/deej).
- Puoi invertire la direzione e scegliere un passo relativo da 1 a 10 punti percentuali per unità MIDI. Dal menu impostazioni usa **Esporta profilo** e **Carica profilo** per conservare configurazioni separate. Al caricamento premi **Salva**. Le assegnazioni entrano in Prova MIDI per consentire il controllo delle scorciatoie. Usa solo profili di provenienza affidabile.

## Editor LED

![Editor con otto fotogrammi della sequenza Marea](docs/editor.png)

Nel mixer scegli **Editor LED** in basso a destra. Se la libreria è vuota, trovi **Marea**, un esempio modificabile. L’editor sospende le azioni MIDI mentre disegni. L’anteprima fisica richiede X-TOUCH MINI in MC e LED attivi in **Luci ed effetti**.

1. Scegli **+ Nuova** per cominciare al buio oppure **Copia** per partire da un effetto già presente. Assegna un nome univoco.
2. Scegli **Barra** o **Punto** e clicca su uno degli 11 segmenti di ogni anello. Il centro imposta il massimo. Trascina sui tasti per dipingere più luci, usa il tasto destro per spegnerle. Con **Live su X-TOUCH** il fotogramma viene inviato subito alla superficie. Disattiva Live per lavorare solo a schermo.
3. Lascia **Proteggi spie mute** selezionato per mantenere le segnalazioni riservate. Un puntino verde su una spia riservata indica un tasto acceso nel disegno. Disattiva la protezione per controllare tutti i 16 tasti, anche quelli del mute. Le spie A/B indicano sempre il layer.
4. Imposta **Durata (ms)** da 50 a 30.000 per il fotogramma corrente. Con **Duplica** crei il passaggio successivo partendo dal precedente. **+ Vuoto** lo crea spento. Sposta, rimuovi o seleziona i fotogrammi dalle miniature. **Annulla** ripristina le modifiche ai fotogrammi della sequenza corrente.
5. **Riproduci** parte dall’inizio, **Pausa** si ferma sul fotogramma visualizzato, **Stop** torna al primo. Con **Ripeti** la sequenza continua in ciclo. Lo spazio controlla la riproduzione, le frecce cambiano fotogramma, Ctrl+D duplica e Ctrl+Z annulla.
6. Scegli eventualmente **Usa durante l’inattività**, poi **Salva sequenze**. Trovi gli effetti anche negli elenchi di **Luci ed effetti** per giochi e programmi. I tempi personalizzati sono indipendenti dalla velocità globale. Una sequenza senza ripetizione nelle regole lascia spazio al mixer dopo l’ultimo fotogramma.

Il profilo salva fino a 48 sequenze di 128 fotogrammi ciascuna. L’esportazione del profilo comprende tutta la libreria. Le regole associate a una sequenza eliminata tornano a Mixer al salvataggio.

## Se un comando sembra fermo

- **Fader**. In modalità Aggancio il cursore azzurro segue la posizione MIDI. Le tacche arancioni e la freccia segnalano il volume da raggiungere per prendere il controllo. Scegli **Diretto** nell’editor del fader se preferisci cambiare volume al primo movimento.
- **Manopole**. Per controllare una sessione serve un’app che abbia aperto un flusso audio. **In attesa** indica che puoi provare l’ingresso ma non c’è un livello Windows da modificare.
- **Scorciatoie**. Chiudi gli editor e verifica che sia visibile **Prova MIDI** anziché **Termina prova**. Porta in primo piano l’app di destinazione. MiVol mostra l’invio in basso. Una combinazione accettata da Windows può comunque non essere gestita dall’app. I tasti multimediali richiedono un lettore che risponda ai controlli di sistema. Prova **Compatibilità** nell’editor del singolo tasto per inviare tasti virtuali al posto dei codici fisici. Per le limitazioni tra livelli di privilegio vedi [Microsoft SendInput](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-sendinput).

## Luci ed effetti

![Anteprima con due regole di esempio](docs/lights.png)

In modalità MC premi A o B per iniziare. MiVol usa l’uscita X-TOUCH MINI con lo stesso nome dell’ingresso. Per accendere le luci subito dopo l’avvio, abilita **Invia subito all’avvio** se il dispositivo rimane in MC. L’opzione `--mc` presume MC per la sessione corrente. Nessuna delle due opzioni modifica il firmware, i preset o la modalità del controller.

Apri **Luci ed effetti** in basso a destra. La scelta dell’effetto aggiorna l’anteprima a schermo. Premi **Prova su X-TOUCH** per inviarlo anche al controller. **Ferma prova** interrompe la dimostrazione. **Salva** applica le modifiche. **Prova MIDI** lascia attive le luci ma sospende volume e scorciatoie.

| Impostazione | Funzione |
| --- | --- |
| Anelli | Barra o punto per il volume corrente. Un canale assente o a zero resta spento. Puoi oscurare gli anelli dei canali silenziati. |
| Spie mute | Accese quando il canale è muto, accese quando è attivo o lampeggianti se muto. La spia mostra lo stato letto da Windows. |
| Riposo | **Riposo dopo (s)** imposta la durata della fase animata. Con 0 continua senza riposo. I valori 60 e 300 danno un minuto di mixer, cinque di effetto e poi anelli e tasti liberi spenti. Restano le spie riservate al mute e al layer. |
| Inattività | L’impostazione iniziale è Onda dopo 60 secondi. Solo i messaggi del controller riavviano il conto alla rovescia. Puoi continuare a usare mouse e tastiera. Scegli tra 5 e 3600 secondi e velocità dal 25 al 200%. |
| Effetti | Onda, Respiro, Scanner, Orbita e Cascata. Mixer mantiene i livelli, Buio spegne l’animazione. Le spie assegnate al mute e al layer restano disponibili. |
| Giochi e programmi | Premi **Scegli app** e cerca il programma. Seleziona un evento e l’effetto, poi Aggiungi e Salva. Si conserva soltanto il nome. MiVol non avvia il programma. |

Le regole si applicano in ordine dall’alto. **In primo piano** segue la finestra attiva. **In esecuzione** vale anche in background. **All’avvio** riproduce un’introduzione di 8 secondi alla comparsa di un processo dopo la prima scansione. Per esempio, metti Scanner all’avvio di un gioco sopra Respiro quando lo stesso gioco è in primo piano. Ogni tocco del controller interrompe l’effetto e mostra il mixer per almeno 5 secondi. Se nessuna regola è attiva, vale il tempo di inattività. Il controllo dei processi rimane locale e si attiva solo se sono presenti regole.

Con **Modifica** puoi scegliere lo stile di ogni anello e la spia di ogni tasto. Un tasto può mantenere la sua scorciatoia e indicare il mute di una manopola, del fader, del microfono o dell’uscita. Con **Automatico** un tasto mute segue la propria sorgente. Un normale shortcut non comunica a Windows lo stato del mute interno di un’app.

Il protocollo MC usa CC 48–55 per gli anelli e Note sul canale 1 per tasti e layer. MiVol invia solo le variazioni. Riferimenti tecnici [xtouchmini](https://github.com/walfie/xtouchmini) e [Bome](https://forum.bome.com/t/behringer-x-touch-mini/5124). In caso di riavvio del controller premi A o B. Se le luci restano spente, usa **Ricollega MIDI** nell’area di notifica.

## Supporto MIDI nella Beta 6

### X-TOUCH MINI in Mackie Control

MiVol riconosce i messaggi MC sulle porte X-TOUCH MINI. Premi A o B per scegliere il layer. Le manopole regolano il volume attuale di un punto percentuale per unità MIDI con le impostazioni iniziali. Con una rotazione veloce il controller può inviare più unità in un solo messaggio. Il fader segue la leva nei nuovi preset. I profili salvati conservano la modalità scelta.

| Controllo | Messaggio MC |
| --- | --- |
| Manopole | Canale 1, CC 16–23, direzione nel bit 6 |
| Pressione | Canale 1, note 32–39 |
| Fila superiore | Note 89, 90, 40–45 |
| Fila inferiore | Note 87, 88, 91, 92, 86, 93, 94, 95 |
| Layer A e B | Note 84 e 85 |
| Fader | Pitch Bend sul canale 9, 7 bit superiori |

MiVol converte i segnali MC negli indirizzi del profilo Standard. Le due modalità condividono le stesse assegnazioni. L’editor mostra gli indirizzi del profilo, mentre **Prova MIDI** mostra il segnale fisico. La mappa dei tasti è stata confrontata con [la documentazione di ryu-decks](https://github.com/ryuhq/ryu-decks/blob/main/README.md). Provati su hardware la prima manopola, la sua pressione, i 16 tasti del layer A, i cambi di layer, il fader e il feedback LED. La ricezione MIDI e il risultato delle scorciatoie sono verifiche distinte. Win+V e il cambio di finestra possono dipendere dalla shell attiva.

### X-TOUCH MINI in modalità Standard

| Layer | Encoder | Fader | Pressione encoder | Tasti |
| --- | --- | --- | --- | --- |
| A | CC 1–8 | CC 9 | Note 0–7 | Note 8–23 |
| B | CC 11–18 | CC 10 | Note 24–31 | Note 32–47 |

Il preset usa il canale MIDI 11. Riferimenti per la mappa di fabbrica [guida X-TOUCH MINI, pp. 14–15](https://img.audiomania.ru/data/behringer_x-touch_mini.pdf#page=8) e [tabella dei controlli](https://openaudiovisual.com/controllers/behringer-x-touch-mini/).

La Beta 6 gestisce un ingresso alla volta. La preview 0.9.0 accetta fino a quattro ingressi con nomi distinti. MIDI Learn riconosce CC a 7 bit per le manopole e Note o CC momentanei per i tasti. I tasti devono inviare un rilascio, Note Off o valore 0. I layout generici accettano anche i sette bit superiori del Pitch Bend. Il feedback LED è specifico per X-TOUCH MINI in MC. SysEx e MIDI a 14 bit non sono gestiti.

## Compilazione e verifiche

Per la preview servono PowerShell 7, .NET Framework 4.8, Rust 1.88.0 x64 MSVC con Cargo, Visual Studio Build Tools con C++ e Windows SDK. Con rustup, `rust-toolchain.toml` seleziona la versione. Esegui i comandi dalla cartella del repository.

```powershell
.\build.ps1 -StudioProfile -Test
.\build.ps1 -Desktop -AudioTest -EngineTest
```

Il primo comando compila `bin\MiVol.exe` e `bin\MiVolEngine.exe` e verifica mappe, messaggi, aggancio, combinazioni e persistenza. Il secondo verifica il motore separato con quattro porte simulate a 100 Hz e scollega l’editor durante le scritture. Esegue anche la prova dell’area di notifica e la prova locale con un flusso di silenzio. Richiede un desktop interattivo e un’uscita audio. Modifica soltanto la sessione dell’eseguibile di prova e ne ripristina i livelli. I test usano messaggi MIDI simulati. La verifica con l’hardware e l’invio di scorciatoie ad altre finestre restano manuali.

Il codice usa WinForms e GDI+ per la superficie, WinMM per l’ingresso MIDI, Core Audio per dispositivi e sessioni e SendInput per le scorciatoie. Il rilevamento MIDI e la scansione audio avvengono in background. Quando la finestra è nascosta e il controller è scollegato, la scansione audio periodica si ferma.

La compilazione locale crea il pacchetto `0.9.0-preview.2` tramite `.\package.ps1`. I [banchi del master](tests/bench/README.md) sono facoltativi e usano sessioni simulate. Non fanno parte dell’eseguibile. Consulta le [misure locali e i limiti delle prove](docs/R01.md).

[Licenza MIT](LICENSE) · [Roadmap](docs/ROADMAP.md) · [Contribuire](CONTRIBUTING.md)

Progetto indipendente. I nomi dei dispositivi indicano la compatibilità prevista.
