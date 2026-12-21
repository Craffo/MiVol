# Ripresa MIDI · 0.7.1 Preview 1

Questa build di sviluppo usa una porta alla volta e conserva la UI e il percorso audio C# della Beta 6. Copre parte dei rischi M13 e M15 della [roadmap](ROADMAP.md). La separazione del motore Rust e il supporto simultaneo di due ingressi restano aperti.

## Cosa cambia

- Ogni apertura riceve un nuovo identificatore in [midiInOpen](https://learn.microsoft.com/en-us/windows/win32/api/mmeapi/nf-mmeapi-midiinopen). I messaggi di connessioni precedenti vengono ignorati. La verifica del nome sull’handle aperto riduce il rischio di usare un indice USB riassegnato.
- Quando più porte corrispondono allo stesso nome, o più Mini corrispondono alla scelta automatica, occorre una scelta esplicita. Per ingressi omonimi lascia collegato solo quello desiderato e conferma con **F2 → Ricollega**. La conferma è richiesta anche se una porta scompare dopo il conflitto. L’avviso è in memoria fino alla chiusura. Due dispositivi identici scambiati senza che Windows li mostri insieme restano indistinguibili dal solo nome.
- La [callback WinMM](https://learn.microsoft.com/en-us/previous-versions/dd798460%28v%3Dvs.85%29) deposita i dati in una coda di 1.024 interi. Il primo evento richiede un messaggio alla finestra. Ogni turno consegna al massimo 64 eventi, con verifica del tempo trascorso dopo ciascuna azione e un obiettivo di 4 ms. Un singolo comando sincrono può superare questo intervallo.
- Nessuna aggregazione dei movimenti. Se la coda si satura, l’intero gruppo viene annullato ed entra in funzione **Prova MIDI**. Si azzerano pressioni, agganci e assegnazioni in corso. Le azioni già consegnate a Windows non sono reversibili.
- In F2, sessione 0 indica una porta inattiva. Picco, scarti e saturazioni sono cumulativi dal lancio. Gli scarti comprendono gli eventi cancellati per cambio modalità, disconnessione o saturazione e quelli arrivati da sessioni scadute. Il resoconto distingue le due categorie. Non misura gli eventi persi nel driver prima della callback.
- Il resoconto è un’istantanea in inglese. Riporta indirizzi, valori e stati essenziali degli ultimi 64 eventi del registro, senza nomi di app, porte o tasti assegnati. Il pulsante di copia usa gli appunti di Windows. Le note possono descrivere ciò che hai suonato. Controlla il testo prima di condividerlo.

## Verifiche ripetibili

Esegui `.\build.ps1 -Test` per simulare dieci riaperture con indici invertiti, arrivi tardivi, porte occupate o omonime, sospensione, apertura annullata e saturazione. Il banco consegna 100 serie da 1.000 messaggi numerati, poi verifica 20.000 messaggi fra due thread. Il numero di notifiche dipende dalla durata del turno. Queste prove misurano ordine e integrità della coda, non latenza fisica, consumo CPU o velocità del controller.

Con `.\build.ps1 -Desktop -AudioTest` vengono provati anche la consegna alla finestra nascosta, l’annullamento del gesto di pressione lunga e il resoconto con dati sintetici. Il banco audio modifica soltanto la propria sessione silenziosa.

## Da verificare su hardware

1. Abbassa il volume fisico, chiudi altre versioni e avvia **Prova MIDI.cmd**. Con **Termina prova** in arancione apri F2 e annota la sessione.
2. Scollega e ricollega il controller dieci volte, anche con una pressione in corso. Verifica che il numero di sessione cambi, che il primo gesto sia visibile e che nessun rilascio precedente venga eseguito.
3. Prova la sospensione del PC con il mixer nascosto, poi riapri la finestra e controlla la porta. Sul Mini in MC controlla anche il ritorno dei LED.
4. Se hai due porte omonime, verifica il blocco e la ripresa solo dopo conferma. Segnala eventuali anomalie indicando modello e modalità a parte. Se il volume cambia in modo inatteso interrompi la prova.
