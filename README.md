# MiVol

A small Windows MIDI mixer and shortcut controller. Built for the X-TOUCH MINI, with MIDI Learn for other CC and Note controllers. Italian interface. One executable, no installer, network access or third-party packages.

MiVol collega un controller MIDI ai volumi e alle scorciatoie di Windows. Le manopole regolano app e dispositivi, la pressione attiva il mute e i tasti inviano combinazioni alla finestra in primo piano.

![Schermata del mixer con profilo Sonar](docs/mixer.png)

## Prima prova

1. Usa Windows 10 o 11 x64 con .NET Framework 4.8. Avvia **MiVol.exe** senza privilegi di amministratore.
2. Collega l’X-TOUCH MINI in modalità **Standard** con preset di fabbrica e LED MC spento. Se un altro programma occupa la porta, chiudilo e scegli **Ricollega MIDI** dal menu dell’icona accanto all’orologio.
3. Per provare senza hardware, trascina una manopola o usa la rotellina. Un clic attiva il mute. Il fader controlla l’uscita predefinita. Il mouse modifica i volumi reali di Windows.
4. Per il primo test fisico, seleziona il layer A e avvia l’audio in un’app assegnata. Gira lentamente la manopola fino a raggiungere il livello indicato sullo schermo. La barra in basso mostra l’ultimo evento. Premi la manopola due volte per verificare mute e ripristino.
5. Con **×** l’app resta attiva nell’area di notifica. Per terminare, clic destro sull’icona e **Esci**. L’avvio con Windows è facoltativo e disattivato di default. Se sposti il file dopo averlo abilitato, disattivalo e riattivalo nel nuovo percorso.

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

**In attesa** indica che manca una sorgente audio. Avvia la riproduzione e attendi qualche secondo. Per ogni eseguibile MiVol regola insieme le sessioni trovate su tutte le uscite. Mostra il volume più alto e indica il mute se tutte le sessioni sono silenziate. Le schede dello stesso browser condividono il controllo. Il microfono è quello predefinito di Windows. Un’app che usa un ingresso diverso potrebbe continuare a sentirti.

## Personalizzazione

- Apri **Modifica** e seleziona una manopola, il pulsante sotto di essa, un tasto o il fader. Puoi usare anche il clic destro. Un clic sui tasti a schermo apre sempre l’editor.
- Scegli una sessione, un dispositivo o **Applicazione** e scrivi il nome del processo, per esempio `brave.exe`. Modifica anche il nome sul mixer.
- Per le scorciatoie scrivi una combinazione come `Ctrl+Shift+S`, `Win+E` o `Alt+Left`. Sono supportati Ctrl, Alt, Shift e Win con un tasto di Windows Forms. Windows può bloccare l’invio verso finestre con privilegi superiori.
- Per un altro controller, scegli la porta nell’ingranaggio. Nell’editor premi **MIDI Learn**, muovi o premi un controllo e salva. A parità di canale, tipo e numero, l’assegnazione viene spostata dal controllo precedente. **Scollega** rimuove l’associazione MIDI. Durante l’apertura di una finestra di configurazione le azioni MIDI sono sospese.
- Con **Aggancio** il volume segue il controllo dopo che questo ha raggiunto o attraversato il valore corrente. È la scelta iniziale. **Assoluto immediato** applica subito 0–127, con possibili salti. **Relativo** usa 1 per aumentare e 127 per diminuire.
- Le impostazioni sono locali in `%LOCALAPPDATA%\MiVol\profile.json`. Dopo un nuovo salvataggio, la copia precedente rimane in `profile.json.bak`. Per ripartire dai preset, esci da MiVol e rinomina il file principale.

## Supporto MIDI nella versione 0.1

| Layer | Encoder | Fader | Pressione encoder | Tasti |
| --- | --- | --- | --- | --- |
| A | CC 1–8 | CC 9 | Note 0–7 | Note 8–23 |
| B | CC 11–18 | CC 10 | Note 24–31 | Note 32–47 |

Il preset usa il canale MIDI 11. Riferimenti per la mappa di fabbrica [guida X-TOUCH MINI, pp. 14–15](https://img.audiomania.ru/data/behringer_x-touch_mini.pdf#page=8) e [tabella dei controlli](https://openaudiovisual.com/controllers/behringer-x-touch-mini/).

Una porta MIDI di ingresso alla volta. MIDI Learn riconosce CC a 7 bit per le manopole e Note o CC momentanei per i tasti. I tasti devono inviare un rilascio, Note Off o valore 0. Questa versione non gestisce Mackie Control, SysEx, pitch bend, MIDI a 14 bit o ritorno LED. Non cambia la configurazione del controller.

## Compilazione e verifiche

Da PowerShell nella cartella del repository, con il compilatore x64 di .NET Framework disponibile.

```powershell
.\build.ps1 -Test
.\build.ps1 -Desktop -AudioTest
```

Il primo comando compila `bin\MiVol.exe` e verifica mappe, messaggi, aggancio, combinazioni e persistenza. Il secondo esegue anche la prova dell’area di notifica e la prova locale con un flusso di silenzio. Richiede un desktop interattivo e un’uscita audio. Modifica soltanto la sessione dell’eseguibile di prova e ne ripristina i livelli. I test usano messaggi MIDI simulati. La verifica con l’hardware e l’invio di scorciatoie ad altre finestre restano manuali.

Il codice usa WinForms e GDI+ per la superficie, WinMM per l’ingresso MIDI, Core Audio per dispositivi e sessioni e SendInput per le scorciatoie. Il rilevamento MIDI e la scansione audio avvengono in background. Quando la finestra è nascosta e il controller è scollegato, la scansione audio periodica si ferma.

Progetto indipendente. I nomi dei dispositivi indicano la compatibilità prevista.
