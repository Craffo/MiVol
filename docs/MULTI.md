# MiVol 0.8.0 Preview 1 · Quattro ingressi MIDI

Questa è una versione di sviluppo. [Beta 6](https://github.com/Craffo/MiVol/releases/tag/v0.7.0-beta.6) rimane il download pubblico. Per provarla abbassa il volume fisico, chiudi MiVol dall’icona accanto all’orologio ed estrai tutto lo ZIP in una cartella nuova. Mantieni insieme `MiVol.exe` e `mivol_engine.dll`. Avvia **Prova MIDI.cmd**.

## Dal controller all’app

1. Per il Mini con LED MC, layer e pressione lunga scegli il percorso dedicato sull’ingresso 1. Per un controller generico usa **F3**.
2. In **F4 → Aggiungi** scegli una porta diversa. Apri **Libreria** o disegna il layout. Gli ingressi 2–4 interpretano MIDI generico, anche se il modello è un secondo Mini. Servono nomi di porta distinguibili. Per due Mini con nomi diversi scegli esplicitamente la porta principale.
3. Con **MIDI Learn** muovi un controllo alla volta. Seleziona una casella e premi **Assegna app o azione**. Conferma la singola modifica, poi **Salva e prova** per conservare tutto il layout. Le modifiche in bozza si possono annullare.
4. Chiudi F4. In **F2** verifica numero di ingresso, messaggio e assegnazione. Le azioni restano sospese per tutti durante la configurazione e in Prova MIDI. **Termina prova** abilita tutti gli ingressi. Restano attivi anche con la finestra principale nascosta.
5. Il mixer a schermo visualizza l’ingresso principale. Configura gli altri con F4 anche dal menu dell’icona. In F2 il resoconto usa `#ingresso.sessione`. Ogni porta mantiene un contatore di sessione indipendente.

Il profilo locale in `%LOCALAPPDATA%\MiVol-Preview08` può importare i formati v1 e v2. Il formato v3 conserva anche le assegnazioni aggiuntive e richiede questa preview. Per tornare alla Beta 6 riapri la versione precedente con i suoi dati. Conserva separati gli archivi di recupero audio e attiva l’avvio automatico in una sola versione.

## Misure locali in background

[Revisione del codice 6bd7a3b](https://github.com/Craffo/MiVol/commit/6bd7a3ba73fa015f60d2aa1c630ce04c721277ed). Windows x64 build 26300, 16 processori logici, Rust 1.88.0 MSVC, .NET Framework 4.8. [Banco ripetibile](../tests/InputBench.cs) con finestra nascosta, icona attiva, scansione audio periodica, overlay e LED spenti. Un processo per scenario, esecuzione in sequenza sullo stesso PC.

| Ingressi simulati | Eventi | CPU a riposo | CPU attiva | Privata / residente a fine prova | p50 | p95 | p99 | Massimo |
| ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 1 | 1.500 | 0,029% | 0,122% | 28,43 / 50,09 MiB | 0,979 ms | 1,591 ms | 1,974 ms | 2,844 ms |
| 2 | 3.000 | 0,048% | 0,313% | 28,56 / 50,29 MiB | 1,056 ms | 1,760 ms | 2,377 ms | 4,979 ms |
| 4 | 6.000 | 0,019% | 0,274% | 28,82 / 50,57 MiB | 1,158 ms | 1,965 ms | 2,370 ms | 4,695 ms |

- Un evento di riscaldamento per porta, circa 10 secondi a riposo e 15 sotto carico a 100 movimenti/s per porta. Tutti i fader in modalità Diretta scrivono sulla stessa sessione Windows del test, che riproduce silenzio. Campioni raccolti da una coda per porta. Sono entrati e usciti tutti i 10.500 eventi previsti. Picco di due eventi in attesa per porta, zero saturazioni e zero scarti. Il banco verifica il primo e l’ultimo valore effettivo.
- I tempi vanno dall’ingresso nella coda al ritorno del gestore, compresa la chiamata a Core Audio. Escludono trasporto USB, driver, avvio a freddo e uscita acustica. CPU media del processo inclusi generatore e misure, normalizzata sul totale della macchina. Memoria rilevata a fine fase. Zero raccolte di generazione 0 durante queste finestre. Le finestre brevi sono sensibili alla pianificazione di Windows.
- Una precedente compilazione con runtime C dinamico e le stesse ottimizzazioni ha registrato su quattro ingressi 0,487% CPU, p95 di 2,059 ms e massimo di 10,212 ms. Questi campioni non consentono di attribuire la differenza al tipo di collegamento né di classificare due ingressi come più onerosi di quattro. Ripetere per prove lunghe e con dispositivi reali.
- A mixer aperto **F2** calcola ogni secondo CPU e memoria residente del processo. Per i tempi interni usa gli ultimi 512 eventi per ingresso, inclusi quelli di prova. Il registro visibile contiene 64 eventi. Chiudendo F2 si interrompono il campionamento del processo e il calcolo dei percentili. Le code conservano solo tempi e contatori limitati oltre ai messaggi in attesa.

### Riproduzione

Dalla radice del progetto, con i [prerequisiti di compilazione](../README.md#compilazione-e-verifiche), usa un desktop interattivo con uscita audio disponibile.

```powershell
.\build.ps1 -Desktop -AudioTest
foreach ($n in 1,2,4) {
    .\bin\MiVol.SessionTests.exe --bench-inputs $n
    if ($LASTEXITCODE) { throw "Errore con $n ingressi" }
}
```

## Componenti e limiti

- [Rust](../engine/src/lib.rs) interpreta Note, CC, Pitch Bend e controlli MC, e calcola posizioni assolute e relative. Nessuna dipendenza Cargo esterna. Il [collegamento C#](../src/Engine.cs) verifica versione e due risultati campione prima di acquisire le porte. Passano solo valori numerici. Il motore è una libreria nello stesso processo. Non è necessario installare Rust per usare lo ZIP.
- [Windows](../src/Windows.cs) gestisce un thread di scansione per tutti gli ingressi. Ogni porta ha un handle, una [coda](../src/MidiInbox.cs) di 1.024 messaggi, un identificatore di sessione e uno stato per pressioni e aggancio. L’ordine è garantito per ingresso. Se due controlli agiscono sulla stessa sorgente prevale l’ultima scrittura elaborata. Una saturazione sospende tutte le azioni in Prova MIDI. Una notifica generale di cambio hardware può riaprire tutte le porte.
- L’interfaccia, le assegnazioni, le sessioni audio, le azioni Windows e l’uscita LED restano in C#. La consegna usa ancora il ciclo dei messaggi della finestra. Un comando lento può rallentare gli altri ingressi. Il confronto con un servizio separato e la migrazione del mixer audio restano aperti.
- [Test aggiuntivi](../tests/MultiTests.cs) con quattro ingressi, 400.000 messaggi ordinati, dieci riaperture, selezione del MIDI Learn, salvataggio, blocco delle porte ambigue e ripresa. Su una sessione silenziosa lo stesso CC viene usato come volume dal primo ingresso e mute dal secondo. Un rilascio del primo lascia invariata la pressione del secondo.

**Prossima verifica hardware.** Con due controller fisici prova indirizzi uguali su destinazioni diverse, anche in background. Scollega e ricollega un controller mentre usi l’altro, poi prova la sospensione. Controlla in F2 i contatori e i rilasci. Restano da verificare i LED dopo il risveglio, dieci cambi di uscita audio fisica e la stabilità prolungata.
