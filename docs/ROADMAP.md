# MiVOL · Roadmap verso la 1.0

**Piano del 21 dicembre 2026** · [Base verificata 0.6.1 Beta 4](https://github.com/Craffo/MiVol/releases/tag/v0.6.1-beta.4) · [Codice esaminato](https://github.com/Craffo/MiVol/tree/4cbe506f3a6edd559fed636d93c5133953fc2ed1) · MIT

## Percorso verso la prima beta 1.0

Il download pubblico resta la Beta 6 della serie 0.x. Il ramo di sviluppo usa `0.9.0-preview.2`. La prima beta del nuovo motore sarà `1.0.0-beta.1`, seguita da eventuali beta correttive, `1.0.0-rc.1` e `1.0.0`.

La [prima prova con quattro ingressi](MULTI.md) è stata seguita dal [motore Rust indipendente](ENGINE.md). La Preview 2 permette di ricollegare l’editor dopo un arresto del motore e verifica il guadagno del master con lo stesso codice Rust usato su Windows.

| Prima della beta | Stato e prova attesa |
| --- | --- |
| M15 · Motore separato | Verificati distacco e riapertura dell’editor sul banco. Restano sospensione e saturazione con dispositivi reali. |
| A14 · Master software | Dieci cambi simulati. Ripetere su due uscite fisiche, con mute e bilanciamento verificati prima e dopo. |
| Flussi di utilizzo | Provare primo avvio, MIDI Learn, assegnazione e recupero con Mini e controller generico. |
| Q10 · Durata | Sono disponibili prove ripetibili. Restano le sessioni complete di 8 e 72 ore con verifica di memoria, perdita di eventi e ripresa. |
| Q11 · Compatibilità | Confermare su due PC, Mini, un secondo controller fisico e una porta virtuale, con prove anche simultanee. |
| Distribuzione | Verificare la stessa revisione sulle tre piattaforme per il nucleo portabile e su Windows per lo ZIP. Controllare aggiornamento e ritorno alla versione precedente. |

Le sezioni successive conservano il piano originale, le stime e la situazione della Beta 4.

## Sintesi esecutiva

**Un controller anche sconosciuto deve poter regolare un’app in pochi minuti.** Una volta chiusa la finestra, ogni gesto deve continuare a funzionare e il controller deve mostrare lo stato reale quando l’hardware lo consente. La prova più importante è riprendere il lavoro dopo una disconnessione senza dover riconfigurare nulla.

**Mandato.** Any MIDI Controller. Your Computer. Your Rules. MiVOL diventa una piattaforma programmabile per il computer. L’audio Windows rimane la prima esperienza da rendere eccellente. Sono vincoli già stabiliti il funzionamento locale senza account, i dati sotto il controllo dell’utente, la compatibilità senza lista obbligatoria di modelli, un nucleo portabile e la priorità a latenza e affidabilità.

**D1 approvata · Windows eccellente, motore universale.** MiVOL 1.0 sarà un’app Windows con compatibilità MIDI generica e priorità all’affidabilità. Prima del rilascio, il motore dovrà superare gli stessi test su Windows, Linux e macOS. Per le app native successive, D4 dà la precedenza a macOS e poi a Linux.

**D3 approvata · Motore Rust e interfaccia C#.** La migrazione proposta mantiene la Beta 4 come riferimento e trasferisce il comportamento del mixer per gradi. Verificare prima la continuità del volume. Dimostrare poi un percorso completo su due ingressi simultanei, uno privo di preset.

| Orizzonte proposto | Risultato per chi usa MiVOL | Prova decisiva |
| --- | --- | --- |
| Prossima beta di manutenzione | Il master resta prevedibile quando cambia l’uscita | Cambio cuffie, uscita assente, nuove sessioni e ripresa |
| Beta del motore universale | Due controller possono inviare lo stesso CC con significati diversi | Un pad senza definizione e l’X-TOUCH lavorano insieme a finestra chiusa |
| Candidata 1.0 | Learn, mixer, media, scorciatoie, macro locali, preset e ripristino funzionano su altri PC | Migrazione reversibile, prove fisiche, consumi misurati, pacchetto verificato |
| Espansione | Backend nativi e integrazioni opzionali seguono prove indipendenti | Matrici per azione, piattaforma, dispositivo e versione |

**Automazioni nella 1.0 · D6 approvata.** Creare sequenze grafiche di azioni locali con ritardi, condizioni e simulazione. Mantenere i comandi MIDI reattivi durante le attese. Plugin e integrazioni esterne seguiranno dopo la 1.0.

**A10 completata sul banco isolato.** Il passaggio di uscita conserva il valore del fader. Nelle 160 simulazioni il nuovo codice evita il ripristino involontario osservato nella Beta 4. La verifica con dispositivi reali rimane aperta.

**Come leggere il piano.** “Verificato” indica una prova circoscritta o un fatto leggibile nel sorgente. “Rischio” indica un comportamento plausibile da riprodurre. Le scelte di disegno, i tempi e i criteri futuri sono proposte fino all’approvazione. Le etichette delle tappe non assegnano versioni o date di pubblicazione.

## Stato della Beta 4

Il repository effettivo è [Craffo/MiVol](https://github.com/Craffo/MiVol), nella cartella locale `outputs/MiVol`. L’audit parte da `main` allineato al tag `v0.6.1-beta.4`, con 22 file C# di prodotto e 3 di test. Non risultano istruzioni AGENTS.md aggiuntive nel progetto. Sono stati consultati anche lo studio Beta 2 e il verbale storico di prova fisica. I dati personali di quei materiali rimangono fuori dalla distribuzione.

| Area | Stato e prova | Limite della prova |
| --- | --- | --- |
| Distribuzione | ZIP pubblico da 94.849 byte, eseguibile x64 da 203.776 byte. Checksum locale coincidente con quello pubblicato | Beta portatile senza firma. Nessun aggiornamento automatico verificato |
| Compilazione | In questo audit, da archivio pulito del tag, `.\build.ps1 -Test` ha superato 1.081 controlli | [CI Windows](https://github.com/Craffo/MiVol/blob/4cbe506f3a6edd559fed636d93c5133953fc2ed1/.github/workflows/build.yml) compila, testa e verifica il pacchetto. Nessun controller in CI |
| Desktop e audio | La verifica precedente della Beta 4 ha superato 1.352 controlli totali, inclusi quelli di base, con una sessione silenziosa | Nessuna ripetizione hardware in questo audit. I conteggi comprendono iterazioni di casi parametrizzati |
| X-TOUCH MINI | Sul dispositivo di riferimento, manopola, pressione, cambio A/B, fader, mute, anelli, tasti illuminati e assegnazione rapida osservati in sessioni precedenti | La mappa completa dei tasti è verificata fisicamente sul layer A. Il comportamento di ogni controllo in ogni modalità resta da certificare |
| Volume e app | App locali, gruppi, primo piano, ingressi e uscite, master e mute. Master app verificato sui due layer con uscita a volume fisso | Non è un limitatore. Audio esclusivo e primi suoni di una nuova sessione possono sfuggire all’attenuazione |
| Comandi desktop | Media e combinazioni Ctrl provati. Cattura, cartella, desktop e cambio app hanno percorsi specifici | Win+V è stato accettato senza aprire Appunti. Una consegna al sistema non prova il risultato |
| Esperienza | Guida F1, diagnostica F2, 64 eventi in memoria, IT/EN, editor e regole LED, avvio opzionale, tray e indicatore multischermo | La chiusura nasconde la finestra. Il ciclo grafico è ancora necessario. Restano da verificare login reale, lettore di schermo e scale miste |
| Prestazioni | Campione storico di 15 s su un PC, circa 0,06% CPU complessiva e 50,6 MiB residenti. Scansione audio mediana circa 5,7 ms in un banco separato | Campioni brevi e condizioni diverse. Non sono soglie, né misure della latenza fisica tra gesto e suono |

Per il comportamento attuale fanno fede [manuale del tag](https://github.com/Craffo/MiVol/blob/4cbe506f3a6edd559fed636d93c5133953fc2ed1/README.md), [guida breve](https://github.com/Craffo/MiVol/blob/4cbe506f3a6edd559fed636d93c5133953fc2ed1/docs/QUICKSTART.md), [istruzioni di prova](https://github.com/Craffo/MiVol/blob/4cbe506f3a6edd559fed636d93c5133953fc2ed1/CONTRIBUTING.md) e test. Questo documento sostituisce la precedente lista di proposte e conserva i suoi criteri di verifica. L’HTML è una vista generata dello stesso piano.

## Audit tecnico

Oggi WinMM richiama un delegato. Il delegato accoda il pacchetto alla finestra con `BeginInvoke`. `Desk` decodifica, sceglie il layer, legge il profilo e invoca audio, tastiera o sistema. La scansione audio avviene su un thread di lavoro, ma il passaggio allo stato nuovo e le azioni avvengono sul thread grafico. Un altro thread scrive il feedback MIDI.

| Componente e fonte | Fatto verificato nel codice | Decisione proposta e rischio |
| --- | --- | --- |
| [Avvio e coordinamento](https://github.com/Craffo/MiVol/blob/4cbe506f3a6edd559fed636d93c5133953fc2ed1/src/Main.cs#L18-L50) | Mutex locale, finestra nascosta, tray, uscita con ripristino. Test desktop in una classe parziale della finestra | Conservare il contenitore Windows. Estrarre il proprietario dello stato e uno spegnimento ordinato prima di cambiare UI |
| [Ricezione WinMM](https://github.com/Craffo/MiVol/blob/4cbe506f3a6edd559fed636d93c5133953fc2ed1/src/Windows.cs#L10-L81) | Un handle, scelta per nome o primo Mini, enumerazione ogni 2,5 o 6 s, solo MIM_DATA. Ignorati timestamp nativo e provenienza nel delegato | Una sessione per porta, identità e generazione nel pacchetto. Un dispositivo omonimo o riaperto può altrimenti ricevere eventi vecchi |
| [Decodifica](https://github.com/Craffo/MiVol/blob/4cbe506f3a6edd559fed636d93c5133953fc2ed1/src/Profile.cs#L80-L120) | MC riscritto in indirizzi Standard in base al nome e al layer. Pitch del fader ridotto al byte alto. Note Off esplicito perde la velocity | Conservare i vettori come test di compatibilità. Spostare la traduzione dopo il parser universale e conservare il messaggio nativo |
| [Profili](https://github.com/Craffo/MiVol/blob/4cbe506f3a6edd559fed636d93c5133953fc2ed1/src/Profile.cs#L14-L79) | Versione 1, 66 slot, due banchi da 33, indice modulo 33 e indirizzo unico. Ricerca lineare. Validazione parziale del testo di target e modalità | Importatore v1 dedicato. Collezioni dinamiche e indice compilato. Validare tipi, riferimenti, limiti di risorse e semantica |
| [Learn ed editor](https://github.com/Craffo/MiVol/blob/4cbe506f3a6edd559fed636d93c5133953fc2ed1/src/Editor.cs#L196-L264) | Un evento per Learn, CC richiesto sui dial. Il salvataggio può spostare una mappa. [AppCatalog](https://github.com/Craffo/MiVol/blob/4cbe506f3a6edd559fed636d93c5133953fc2ed1/src/AppCatalog.cs#L117-L128) rimuove binding e regole mancanti durante l’importazione | Separare catalogo locale e archivio. Preservare le associazioni assenti in stato sospeso. Mostrare prima il confronto |
| [Scansione e azioni](https://github.com/Craffo/MiVol/blob/4cbe506f3a6edd559fed636d93c5133953fc2ed1/src/Main.cs#L307-L410) | Scansione ogni 1, 3 o 5 s quando prevista. Timer 250, 400 o 1.250 ms. Letture e scritture sincrone nella finestra. Nessuna coda MIDI esplicitamente limitata | Rischio di ritardi durante disegno, I/O e raffiche. Separare le code e misurarle. Un callback per pacchetto non garantisce il tempo di risposta |
| [Sessioni](https://github.com/Craffo/MiVol/blob/4cbe506f3a6edd559fed636d93c5133953fc2ed1/src/Audio.cs#L133-L221) | Raggruppamento per nome di processo. Sessioni sull’uscita predefinita identificate prima dall’identificatore della sessione e solo in collisione dall’istanza | Due processi omonimi possono unirsi. Un riordino può cambiare l’associazione con i canali salvati. Separare identità logica e istanza |
| [Master app](https://github.com/Craffo/MiVol/blob/4cbe506f3a6edd559fed636d93c5133953fc2ed1/src/SoftMaster.cs#L64-L128) | Guadagno per canale, base salvata e confronto con l’ultimo valore. Il ripristino imposta il guadagno a 1. [TakeOver](https://github.com/Craffo/MiVol/blob/4cbe506f3a6edd559fed636d93c5133953fc2ed1/src/Audio.cs#L83-L88) ripristina prima di seguire la nuova uscita | **K01 confermato da R00 in simulazione.** La perdita del 20% è ripetibile anche dopo una fase senza uscita |
| [Ripresa](https://github.com/Craffo/MiVol/blob/4cbe506f3a6edd559fed636d93c5133953fc2ed1/src/Main.cs#L312-L328) | Resume solo alla prima scansione utile al ramo `first` e solo fuori da Prova MIDI. La prima corrispondenza compatibile può determinare il guadagno | Rischio se le app arrivano dopo o i rapporti divergono. Introdurre riconciliazione per sessione e gestione dei conflitti |
| [Pressione lunga](https://github.com/Craffo/MiVol/blob/4cbe506f3a6edd559fed636d93c5133953fc2ed1/src/QuickAssign.cs#L10-L118) | Gesto da 1 s e scadenza a 6 s. Controllo di PID, annullamento, ripristino dell’ultima assegnazione. Dipendenza da CC, Note e indici Mini | Riutilizzare l’interazione. Generalizzare solo per coppie compatibili con rilascio affidabile. Le scelte personalizzate hanno precedenza |
| [Feedback](https://github.com/Craffo/MiVol/blob/4cbe506f3a6edd559fed636d93c5133953fc2ed1/src/Lights.cs#L95-L264) | Fotogramma da 26 valori, protezioni mute, scrittura differenziale, uscita per nome uguale, clock dedicato. [Sequenze](https://github.com/Craffo/MiVol/blob/4cbe506f3a6edd559fed636d93c5133953fc2ed1/src/Sequence.cs) a tempi distinti | Riutilizzare clock e confronto. Isolare i byte del Mini. Verificare che un cambio di porta chiuda davvero la destinazione precedente |
| [Scorciatoie](https://github.com/Craffo/MiVol/blob/4cbe506f3a6edd559fed636d93c5133953fc2ed1/src/Windows.cs#L83-L159) e [azioni](https://github.com/Craffo/MiVol/blob/4cbe506f3a6edd559fed636d93c5133953fc2ed1/src/SystemAction.cs) | Invio tramite SendInput, layout attivo e tentativo di rilascio su invio parziale. Percorsi diversi per quattro comandi di sistema | Conservare come adattatori Windows. Esporre separatamente rifiuto, invio e stato osservato. Verificare focus e blocco dei modificatori |
| [Persistenza](https://github.com/Craffo/MiVol/blob/4cbe506f3a6edd559fed636d93c5133953fc2ed1/src/Profile.cs#L65-L78) | Profilo con temporaneo, sostituzione e backup. Overlay e livelli separati. [Preferenze](https://github.com/Craffo/MiVol/blob/4cbe506f3a6edd559fed636d93c5133953fc2ed1/src/Language.cs) scritte direttamente. Nessuna transazione tra file | Non basta una copia .bak per il recupero. Proteggere le revisioni, distinguere configurazione e stato volatile, provare l’interruzione |
| [UI](https://github.com/Craffo/MiVol/blob/4cbe506f3a6edd559fed636d93c5133953fc2ed1/src/Surface.cs) e [accessibilità](https://github.com/Craffo/MiVol/blob/4cbe506f3a6edd559fed636d93c5133953fc2ed1/src/Navigation.cs) | Superficie disegnata su misura, griglia Mini e controlli accessibili virtuali. [Monitor](https://github.com/Craffo/MiVol/blob/4cbe506f3a6edd559fed636d93c5133953fc2ed1/src/Inspector.cs#L20-L36) ignora categorie di sistema anche se aperto | Conservare la vista Mini come scorciatoia. Tabella generica indipendente dal layout. Distinguere flusso assente, ignorato e non eseguibile |

**Debito e manutenzione.** Non emerge un pacchetto NuGet di terze parti da aggiornare. Il [build](https://github.com/Craffo/MiVol/blob/4cbe506f3a6edd559fed636d93c5133953fc2ed1/build.ps1) usa csc del Framework x64, file sorgente aggregati e System.Web.Extensions. Il vincolo più costoso è la dipendenza da WinForms, registro, WinMM e COM nello stesso eseguibile. Un controllo statico dei simboli non giustifica cancellazioni automatiche. I metodi COM apparentemente inutilizzati, come GetDb e Steps, preservano l’ordine della vtable. OwnChannel è usato nel banco audio. Separare gli ausili di prova e misurare la copertura prima di eliminare altro.

**Riuso per responsabilità.** Mantenere i test e i preset, la semantica di pickup, la logica temporale delle sequenze, la guida e l’overlay Windows. Adattare le sessioni Core Audio, la riconnessione, le azioni e le regole LED dietro contratti. Sostituire il formato di esecuzione a slot, il parser che fonde dispositivo e protocollo e il coordinamento dipendente dalla finestra. Una percentuale di riuso per righe nasconderebbe queste differenze.

## Architettura di destinazione

**D3 approvata · Motore in Rust, interfaccia in C#.** Il motore gestisce MIDI, profili attivi, mapping, audio, comandi, stato osservato e feedback. L’interfaccia presenta i dati e invia richieste di modifica. Il controllo della memoria è una motivazione della scelta. L’effetto su consumi, avvio e latenza va misurato sull’intero prodotto.

**Migrazione proposta.** Conservare per R00–A11 la Beta 4 in C# e i suoi test. Fissare prima le tracce di riferimento e la regola D2. Trasferire il comportamento per gruppi di funzioni. Riprodurre gli stessi ingressi nel motore Rust con uscite simulate e confrontare gli esiti con gli attesi, documentando le correzioni intenzionali. Durante il passaggio un solo motore possiede le porte e scrive nell’audio. Se una verifica fallisce, fermare il candidato prima di riattivare la versione precedente con il suo profilo.

| Soluzione | Beneficio | Costo e decisione |
| --- | --- | --- |
| Rust in un processo della sessione utente, editor C# separato | Il mixer può restare attivo se l’editor si chiude o si blocca | **Proposta da provare in T10.** Due cicli di vita, canale locale, negoziazione delle versioni e riconnessione |
| Libreria Rust caricata nell’app C# | Un solo processo e chiamate dirette | Alternativa di confronto. Vita del motore legata al processo grafico. Richiede regole esplicite per buffer, callback ed errori al confine tra [Rust](https://doc.rust-lang.org/nomicon/ffi.html) e [C#](https://learn.microsoft.com/en-us/dotnet/standard/native-interop/best-practices) |
| Tutto C# oppure tutto Rust | Un’unica catena di compilazione | Scartati per D3. Il primo conserva più codice del mixer, il secondo impone di ricostruire anche l’editor |
| [WinForms](https://learn.microsoft.com/en-us/dotnet/desktop/winforms/overview/) ora, confronto successivo con [Avalonia](https://docs.avaloniaui.net/docs/supported-platforms) | Riutilizzare l’editor durante la migrazione | Il framework della UI resta una proposta. Confrontare accessibilità, avvio, memoria, focus e distribuzione prima di sostituirlo |

**Build proposta.** Separare libreria Rust portabile, adattatori di sistema ed editor C#. Fissare versione Rust e dipendenze con Cargo.lock, verificare [build con --locked](https://doc.rust-lang.org/cargo/commands/cargo-build.html) e test del dominio su tre OS. Isolare le chiamate native e giustificare ogni blocco unsafe con invarianti di durata e test. Su Windows compilare anche la UI, verificare la coppia di versioni e confrontare le [modalità di pubblicazione .NET](https://learn.microsoft.com/en-us/dotnet/core/deploying/) includendo i prerequisiti nei costi. Distribuire e ripristinare insieme i componenti compatibili.

### Percorso dei dati

~~~text
Porte MIDI IN → backend OS → eventi con origine e tempo
                                   ↓
                     parser → normalizzazione → gesti
                                   ↓
                   regole compilate → richiesta di azione
                                   ↓
             audio · media · input · sistema · estensioni
                                   ↓
             esito e stato osservato ← notifiche del sistema
                       ↓                    ↓
           LED · display · MIDI OUT     overlay · monitor
~~~

**Esempio con Emby.** Il fader al 20% genera un evento nel motore Rust. Il motore calcola il guadagno della sessione, applica D2, legge lo stato e aggiorna i LED supportati. L’editor C# riceve una copia dello stato. Il percorso dalla leva all’audio non attende conferme dell’interfaccia.

**Contratto locale proposto per T10.** Il motore è l’unico proprietario delle revisioni salvate. L’editor apre una sessione indicando versione e capacità, legge una fotografia completa e riceve aggiornamenti numerati. Una modifica contiene ID univoco, revisione di partenza e campi modificati. Il motore convalida la bozza, salva e applica fra due eventi. Restituisce la nuova revisione o segnala il conflitto. Dopo un’interruzione l’editor rilegge lo stato. Non reinvia automaticamente azioni o modifiche incerte.

Su Windows provare una [named pipe con accesso ristretto alla sessione locale](https://learn.microsoft.com/en-us/windows/win32/ipc/named-pipe-security-and-access-rights). Rifiutare client remoti, versioni incompatibili e messaggi fuori limite. Nessun comando di shell generico. Limitare la coda della UI e accorpare solo aggiornamenti di stato sostituibili. Un client lento o disconnesso non deve bloccare il motore.

**Ciclo di vita proposto.** Il processo Rust parte nella sessione dell’utente. Il componente C# gestisce area di notifica, indicatore opzionale ed editor. Chiudendo l’editor, il componente può restare per mostrare l’indicatore. Se termina l’intero processo C#, mixer e LED continuano e l’indicatore torna alla riconnessione. Il comando esplicito “Esci da MiVOL” arresta entrambi dopo il rilascio delle risorse. Misurare separatamente motore solo, motore con indicatore e app completa.

| Confine | Possiede | Scambia e garantisce |
| --- | --- | --- |
| Backend MIDI e registro porte | Handle, identità, protocollo, generazione, orologi | Apertura, sospensione e chiusura per porta. Un callback copia il minimo, senza COM, file o attese sulla UI |
| Parser e normalizzatore | Stato del protocollo per sorgente, calibrazione, gesto | Evento tipizzato con originale, risoluzione e tempo monotono. Funziona con clock simulato |
| Motore di mapping | Revisione, profilo, layer, regole indicizzate | Una decisione spiegabile e un elenco ordinato di azioni. Nessun accesso diretto al sistema |
| Esecutori | Code per destinazione, autorizzazioni, risorse temporanee | Ricevono richieste indipendenti dal MIDI. Separano l’ordine di un singolo target dai ritardi di quelli indipendenti |
| Stato e feedback | Valore osservato, origine, revisione, freschezza | Fotogrammi differenziali e indicatori. Una scrittura accettata non è un’osservazione |
| Persistenza e UI | Configurazione, storia di migrazione, diagnostica locale | Il repository dei dati salva revisioni valide. La UI presenta e modifica bozze. Il nucleo non importa Form, registry, COM o path Windows |

**Contratti minimi.** L’evento porta sourceId, portId, generation, timestamp nativo e monotono, sequence, formato, gruppo, canale, tipo, indirizzo, valore, risoluzione, fase e riferimento ai dati originali. La richiesta porta actionId, versione, target, parametri, valore, correlationId e scadenza. La risposta distingue richiesta, consegna, risultato osservato ed errore. Una modifica esterna ha origine propria. Non si reinvia come nuovo input.

**Sovraccarico.** Ordinare per sorgente e sequenza, risolvendo parità fra sorgenti con un numero d’ingresso locale. Una coda limitata per porta impedisce a una sorgente di monopolizzare il runtime. Riservare spazio a rilascio, stop e disconnessione. Accorpare solo valori assoluti sostituibili dopo aver valutato soglie e pickup. Non fondere toggle, delta relativi o cambi di layer. Se la coda critica satura, disarmare la sorgente, liberare i tasti posseduti, segnalare la perdita e richiedere riallineamento. Mai ripetere una macro per recuperare.

## Strategia MIDI e hardware

La compatibilità è una proprietà di una funzione, di una porta e di una modalità. Un modello senza definizione deve restare utilizzabile. Un controller con solo ingresso non ha alcun obbligo di feedback.

| Livello | Esperienza | Evidenza minima per dichiararla |
| --- | --- | --- |
| L1 · Universale | Elenco porte, monitor, Learn e modifica manuale dei messaggi gestiti, tabella espandibile | Controllo sconosciuto configurato senza file modello. Messaggi non associabili visibili con motivazione |
| L2 · Assistita | Nomi, layout, encoder, preset suggeriti e parametri | Definizione dichiarativa validata. Rimuoverla lascia utilizzabili gli indirizzi universali |
| L3 · Nativa | Integrazione verificata in una modalità specifica, inclusi LED, display o motori se presenti | Cattura di ingresso e prova fisica di ciascuna uscita dichiarata con modalità e versione |
| L4 · Esterna | Definizioni di terzi, bridge e componenti facoltativi | Provenienza, permessi, isolamento e disinstallazione verificati. L1 continua senza estensione |

### Copertura del protocollo

| Famiglia | Beta 4 | Traguardo e prova |
| --- | --- | --- |
| Note On, Note Off, CC a 7 bit | Associazioni base. Note On a zero equivale al rilascio | 1.0. Conservare velocity di pressione e rilascio, canale e valore originale. Un CC zero è anche un valore continuo legittimo |
| Program Change, Channel Pressure, pressione polifonica | Nessuna azione generica | 1.0. Programma senza rilascio sintetico ripetuto, pressione per canale o per nota. Testare i canali 1 e 16 e i limiti |
| Pitch Bend | Eccezione Mini MC a 7 bit | 1.0. Calcolare LSB + 128 × MSB, centro 8192, estremi 0 e 16383. Conservare il dato anche con un dispositivo fisicamente meno preciso |
| System Common e Real-Time | F2 esclude gli status F | 1.0. Decodificare e contare, mostrare con filtri. Clock, sensing, reset e trasporto fuori da Learn e azioni per default. Nessuna raffica di comandi |
| SysEx | Mancano buffer lunghi WinMM | 1.0. Osservazione limitata per dimensione e tempo, contenuto nascosto per default. Gestire frammenti, interruzione e Real-Time intercalato. Pattern avanzati e invio esplicito successivi |
| Coppie CC a 14 bit, RPN e NRPN | Assenti | Dopo il primo percorso L1. Selezione per porta, generazione, gruppo e canale. CC 101/100 o 99/98, Data Entry 6/38 e incrementi 96/97. Testare null, ordine incompleto, timeout e messaggi intercalati. Evitare doppia azione sui componenti |
| MIDI 2.0 e UMP | Assenti | Sperimentali. Conservare parole e precisione originali, distinguere contenitore UMP e protocollo trasportato, negoziare solo dove documentato. Provare gruppi, valori ad alta risoluzione e fallback dichiarato |

Fonti normative e implementative · [MIDI 1.0](https://midi.org/summary-of-midi-1-0-messages), [CC e RPN](https://midi.org/midi-1-0-control-change-messages), [UMP e MIDI 2.0](https://midi.org/universal-midi-packet-ump-and-midi-2-0-protocol-specification), [MIM_DATA](https://learn.microsoft.com/en-us/windows/win32/multimedia/mim-data), [MIM_LONGDATA](https://learn.microsoft.com/en-us/windows/win32/multimedia/mim-longdata) e [buffer SysEx](https://learn.microsoft.com/en-us/windows/win32/api/mmeapi/nf-mmeapi-midiinaddbuffer).

### Porte e connessioni

- **Trasporti.** Delegare [USB](https://midi.org/usb-midi-2-0), DIN tramite interfaccia, [Bluetooth LE](https://midi.org/midi-over-bluetooth-low-energy-ble-midi), porte virtuali e [rete](https://midi.org/network-midi-2-0) al backend che li espone. Rilevare capacità reali, latenza e disponibilità. Un percorso di rete non concede il permesso di eseguire azioni sensibili.
- **Identità.** Distinguere dispositivo logico, porta IN, porta OUT e apertura corrente. Usare un ID stabile verificato se disponibile. Nome, produttore, percorso e topologia sono indizi. In caso di gemelli ambigui sospendere le sole regole coinvolte, chiedere “Tocca il controller di sinistra”, memorizzare l’alias e riconfermare alla successiva ambiguità. Non scegliere il primo nome coincidente.
- **Ciclo di vita.** Scoperta → selezione o riconnessione autorizzata → ascolto → attivo. Porta occupata o rimossa → rilascio delle risorse e tentativi con attesa crescente limitata. Al risveglio rileggere il catalogo, invalidare la vecchia generazione, annullare gesti e acquisire lo stato prima del feedback. Mostrare motivo e opzione Riprova.
- **Scalabilità.** Nessun massimo per modello. Consentire più porte e più controlli finché il backend offre risorse. Se una nuova apertura fallisce, preservare quelle attive e mostrare il limite rilevato. Con una DAW aperta distinguere condivisione riuscita, porta esclusiva e conflitto sull’uscita.

### X-TOUCH MINI come prima definizione

[Behringer](https://behringer.com/en/products/0808-AAF) documenta otto encoder con pressione, 16 pulsanti, fader da 60 mm e due layer. La [guida ufficiale, pp. 18–19](https://cdn-media.empowertribe.com/a2d3dedbd371482db5c9906c06d301f4/QSG_BE_0808-AAF_X-TOUCH-MINI_WW.pdf#page=10) documenta i preset e i comandi ricevibili. Per i byte MC usare anche le [catture riportate nel progetto](https://github.com/Craffo/MiVol/blob/4cbe506f3a6edd559fed636d93c5133953fc2ed1/README.md#x-touch-mini-in-mackie-control), il [decoder](https://github.com/Craffo/MiVol/blob/4cbe506f3a6edd559fed636d93c5133953fc2ed1/src/Profile.cs#L86-L120) e il [confronto indipendente](https://github.com/ryuhq/ryu-decks/blob/main/README.md#L676-L679).

| Modalità | Ingresso o uscita | Grado di conoscenza |
| --- | --- | --- |
| Standard A / B | Ch 11. Encoder CC 1–8 / 11–18, fader 9 / 10, pressioni Note 0–7 / 24–31, pulsanti 8–23 / 32–47 | Documentato per preset di fabbrica. Due layer osservati. Un preset modificato richiede conferma |
| MC ingresso | Ch 1, CC 16–23 relativi, direzione bit 6, pressioni Note 32–39, A/B 84 e 85. Fader Pitch Bend ch 9 | Confrontare tutti gli encoder, passi veloci e LSB del fader. Non inferire la risoluzione dalla larghezza del messaggio |
| MC pulsanti | 89, 90, 40–45 e 87, 88, 91, 92, 86, 93, 94, 95 | Verbale storico del layer A con 91 pressioni e 91 rilasci sui 16 tasti, valori 127 e 0. Esito della scorciatoia separato |
| MC uscita | Ch 1 CC 48–55 e Note di pulsanti e layer. Scala software di 11 passi | Anelli, tasti, onda e mute verificati. Non equiparare gli 11 passi della codifica ai 13 segmenti fisici |
| Standard uscita | Guida RX su canale globale, CC 1–8 per stile, 9–16 per indicazioni e Note 0–15 con velocity 0/1/2 | Da verificare separatamente. Non presumere che il canale globale sia 11. Nessun cambio automatico di modalità |

**Configurazione dedicata.** Riconoscere il nome come indizio, ascoltare un movimento e una pressione in modo passivo. Offrire preset audio modificabile oppure Learn. Se servono gli anelli, mostrare la [procedura MC manuale](https://cdn-media.empowertribe.com/a2d3dedbd371482db5c9906c06d301f4/QSG_BE_0808-AAF_X-TOUCH-MINI_WW.pdf#page=9), verificare la spia, quindi offrire il test LED. Non inviare CC 127 o SysEx di configurazione in automatico. Se la porta è occupata, offrire il nuovo tentativo e l’uso in solo ingresso.

### Definizioni e feedback

**Definizione JSON versionata** con schema, ID, revisione, origine, regole di riconoscimento, porte indipendenti, modalità, indirizzi, tipi di controllo, layer, opzioni di ritorno, geometrie e riferimenti ai preset. JSON riusa gli strumenti esistenti e consente validazione senza secondo parser. YAML è leggibile a mano, ma aggiunge dipendenza e ambiguità di tipo. Valutarlo solo come conversione esterna.

**Profilo utente separato.** Memorizza azioni, trasformazioni, preferenze e riferimenti a ID stabili di controllo, con indirizzo universale di riserva. Un aggiornamento della definizione propone un confronto. Validare dimensioni, riferimenti, duplicati, range e versioni prima dell’attivazione. Un file di comunità resta dichiarativo e in sola prova, senza codice, scritture proprietarie o acquisizione automatica di privilegi.

**Sincronizzazione.** Il sistema pubblica valore, mute, presenza e origine. Una modifica da mouse aggiorna anello e tasto. Un’app chiusa appare assente, distinta dal valore zero. Se manca OUT, usare l’overlay. Al rientro rileggere lo stato autoritativo e inviare uno snapshot. Priorità proposta a errore e mute protetto, poi stato e gesti, infine animazioni. L’inattività dipende dal controller, anche quando si usa il PC.

**Protezione.** Confrontare valori già quantizzati, accorpare fotogrammi e assegnare un budget per porta. Correlare ritorno, valore e tempo per filtrare un’eco nota senza sopprimere movimenti reali. Con flussi ambigui sospendere solo il ritorno. RGB, display e fader motorizzati richiedono un’uscita verificata. Un motore richiede anche rilevamento del tocco o protezione equivalente, limiti di corsa e stop su perdita di stato.

## Azioni, mapping e profili

**Percorso concreto.** L’utente sceglie “Volume Spotify”, muove una manopola da un controller sconosciuto e conferma l’anteprima. La regola salva il riferimento logico all’app e alla porta. A ogni rotazione il motore risolve le sessioni attive, invia il valore, rilegge l’esito e aggiorna gli indicatori. Se Spotify è chiuso, il binding rimane in attesa. Quando riapre, il motore legge il volume corrente senza applicare una vecchia rotazione.

### Contratto di azione

| Campo | Specifica proposta per un’azione di esempio |
| --- | --- |
| ID, versione e presentazione | `audio.app.volume.set@1`, categoria Audio, nome localizzato “Volume app”, descrizione “Imposta il livello delle sessioni associate” |
| Input e parametri | Numero normalizzato finito fra 0 e 1, riferimento app, uscita o insieme di uscite, politica di selezione delle sessioni. Rifiutare i parametri sconosciuti che cambiano la semantica |
| Compatibilità e permessi | Capacità `audio.session.write`, lettura opzionale, permesso OS, schema della piattaforma e stato del target |
| Lettura e feedback | Valore osservato per istanza, mute, disponibilità e timestamp. Se i livelli differiscono, indicare stato misto |
| Ripetibilità | Set assoluto idempotente, sostituibile entro la stessa revisione. Delta in ordine. Un toggle richiede un fronte valido e non si ritenta alla cieca |
| Esiti | In attesa, non supportata, permesso negato, conflitto, eseguita, inviata senza conferma, osservata, parziale, annullata o scaduta. Ogni esito ha motivo, correlazione e prossima azione utile |

Il catalogo registra descrittore ed esecutore separati. La UI costruisce i campi dal descrittore e prova l’azione su una destinazione simulata. Un nuovo esecutore non modifica il parser MIDI. Le capacità vengono rivalutate a import, cambio permessi, connessione o variazione del target.

### Catalogo e confini

| Famiglia | Azioni | Traguardo e vincolo |
| --- | --- | --- |
| Audio | Volume, delta e mute per uscita, ingresso, microfono, sessione, app, gruppo, primo piano e master | 1.0 Windows su oggetti realmente controllabili. Separare mute del microfono OS e mute interno di una chat |
| Instradamento | Scegli target di MiVOL, cambia ingresso o uscita predefiniti del sistema | 1.0 selezione interna. Cambiare il default OS solo con API pubblica verificata, ruolo e consenso espliciti |
| Media | Play/pausa, precedente, successivo, stop, seek e lettore specifico | 1.0 tasti trasporto di base. Stop, seek e sessione selezionata solo con capacità del lettore |
| Sistema | Cattura, desktop, finestra precedente, cartella utente. Poi luminosità, desktop virtuali, minimizza, massimizza e blocca | Conservare i quattro percorsi Windows attuali. Le nuove funzioni richiedono prova per sistema e conferma per blocco |
| Avvio e apertura | App, file, cartelle e URL | Per la 1.0 si propone solo l’avvio di app presenti nel catalogo locale e autorizzate. File, cartelle arbitrarie e URL dopo la 1.0. Nessuna esecuzione diretta di stringhe importate |
| Tastiera e mouse | Tasto, combinazione, modificatori, down/up, testo, scroll, movimento, clic | 1.0 tasto e combinazione completa. Input persistente e mouse dopo aver provato cancellazione e rilascio |
| Profili | Selezione, pagina, layer, blocco e profilo precedente | 1.0 scelta manuale e da MIDI. Shortcut e cambio automatico facoltativo con priorità esplicita nella fase successiva |
| Macro locali | Sequenze, ritardi, condizioni semplici e stop | 1.0 proposta. Editor grafico in C#, esecuzione in Rust anche a finestra chiusa. Solo azioni locali abilitate |
| Estensioni | Plugin, API pubbliche, integrazioni di rete e script opzionali | Dopo 1.0 con permessi locali, revoca e isolamento da verificare |

**Chiusura pulita.** Registrare ciascun modificatore effettivamente premuto dall’esecutore. Rilasciare in ordine inverso soltanto quelli di sua competenza su annullamento, errore parziale, cambio contesto, perdita USB, sospensione e uscita. Se un tasto è già premuto dall’utente non assumerne la proprietà. In caso di crash totale non è garantito il rilascio applicativo. Preferire combinazioni complete e limitare le pressioni persistenti.

### Learn e normalizzazione

1. Scegliere prima il risultato desiderato e armare l’ascolto passivo sulla porta scelta. Mostrare quale dispositivo sta parlando. Ignorare clock, sensing, reset ed eco.
2. Richiedere pressione e rilascio, oppure due rotazioni lente in versi opposti e un movimento rapido. Per un assoluto chiedere estremi e centro. Non indovinare il formato da un solo byte.
3. Proporre momentaneo o toggle, encoder relativo con direzione e codifica, potenziometro o fader assoluto. Con valori ambigui mostrare confronto e correzione manuale. Supportare pad, pedali, jog, touch strip e pressione come sorgenti discrete, continue o relative.
4. Mostrare valore originale, interpretazione, valore trasformato, conflitti, destinazione e capacità di feedback. Nessuna scrittura durante la prova. Conferma esplicita, annullamento e ripristino.

**Catena proposta.** Decodifica → identificazione del gesto → inversione e normalizzazione → zona morta o soglia con isteresi → sensibilità e accelerazione → curva → scala e offset → aggancio → quantizzazione, limiti finali e invio. Applicare antirimbalzo ai soli pulsanti e smoothing opzionale solo ai continui. Limitare la frequenza senza perdere il valore finale. Nessun filtro ritardante predefinito.

- Un assoluto 0–127 che controlla Spotify dal 20 al 70% usa `0,20 + 0,50 × curva(x/127)`. Con curva lineare 0, 64 e 127 producono circa 20%, 45,2% e 70%. Validare curve logaritmiche, esponenziali e personalizzate agli estremi.
- Un relativo accumula passi da 0,5, 2 o 5 punti percentuali con precisione frazionaria. Il pickup di un assoluto si arma al raggiungimento o all’attraversamento del livello osservato, si riattiva se cambia target, profilo o valore esterno. Il modo diretto resta scelto esplicitamente.
- Un controllo privo di rilascio affidabile non riceve gesti lunghi o doppi per inferenza. Il doppio clic introduce attesa per il singolo. Abilitarla solo quando assegnata e dichiararla nell’editor.

### Conflitti e spiegabilità

Prima di qualsiasi regola prevalgono blocco, prova passiva e permessi. Tra le regole valide il confronto proposto è lessicografico. Vince il profilo attivo rispetto al globale, poi dispositivo e porta specifici, layer fisico, pagina software, modificatore o combinazione più specifica, condizione di valore e priorità manuale. A parità irrisolta sospendere le regole in conflitto con spiegazione. Non dipendere dall’ordine del file.

| Caso | Esito previsto |
| --- | --- |
| Encoder 1 senza modificatore | Varia Spotify. La pressione breve cambia il suo mute |
| Shift + rotazione | Cambia il master. La regola più specifica consuma la rotazione |
| Due dispositivi, stesso CC | Le regole restano distinte. Se puntano alla stessa app, la coda del target serializza gli aggiornamenti |
| Un gesto, più azioni | Una sola regola vincente può avere una lista esplicita ordinata. Di default si interrompe al primo errore. Mostrare gli esiti parziali |
| Focus cambia durante una pressione | Congelare contesto e destinazione al fronte iniziale. Il rilascio termina quel gesto. Per l’assegnazione rapida, annullare se cambia app |

Il blocco manuale del profilo prevale sull’automazione. Senza blocco, selezione manuale fino al prossimo cambio di contesto ammesso, poi regola app esplicita, infine profilo predefinito. Il layer hardware appartiene al dispositivo, la pagina al profilo. Se il controller non comunica il layer, inferirlo solo da indirizzi distinti o lasciare la selezione manuale. F2 deve indicare versione, regola vincente, alternative escluse e motivo.

## Continuità audio e dati

**Il problema da risolvere prima.** Un solo valore oggi rappresenta sia il livello scelto sia quello applicato. Ripristinare i canali di una vecchia uscita può cancellare l’intenzione dell’utente. Separare livello desiderato per il master, livello osservato per sessione e base originale per canale. Il mute resta indipendente.

| Stato | Identità durevole | Dati temporanei |
| --- | --- | --- |
| Applicazione | ID del pacchetto quando disponibile, identità dell’eseguibile e regole esplicite per processi figli. Alias per OS | PID e finestra attiva. In caso di launcher o omonimi chiedere conferma |
| Dispositivo audio | ID del backend e ruolo con scelta fra “segui default” e “fissa uscita” | Indice di enumerazione, capacità correnti e generazione |
| Sessione audio | Profilo associato all’app e criterio per tutte o una specifica uscita | ID di istanza, insieme dei processi, canali, attività e livello. Non salvare il PID come identità |
| Recupero | Registro locale versionato di base, ultimo valore scritto e destinazione | Riferimenti COM, tempo dell’evento e operazioni pendenti. Nessuna esportazione del registro nel preset |

Su Windows [GetProcessId](https://learn.microsoft.com/en-us/windows/win32/api/audiopolicy/nf-audiopolicy-iaudiosessioncontrol2-getprocessid) può indicare una sessione multiprocesso e [GetSessionInstanceIdentifier](https://learn.microsoft.com/en-us/windows/win32/api/audiopolicy/nf-audiopolicy-iaudiosessioncontrol2-getsessioninstanceidentifier) identifica l’istanza. Una sessione condivisa da più processi non autorizza a trattare ogni scheda del browser come un mixer indipendente.

**Regola proposta per i gruppi.** Applicare una sola volta a ciascuna istanza risolta. Un delta comune mantiene differenze relative finché non interviene il limite, un valore assoluto allinea solo se esplicitamente selezionato. Mostrare stato misto e numero di successi. Il master software scala ogni canale rispetto alla sua base, preservando il rapporto tra canali. Non riattivare mai una sessione silenziata per modificarne il volume.

### Cambio di uscita · D2 approvata

| Master app al 20%, casse usate al 50% | Comportamento | Compromesso |
| --- | --- | --- |
| **Segui il fader · scelta approvata** | Master app resta al 20% anche passando dalle cuffie alle casse. Applicare il guadagno una sola volta alle sessioni gestibili, mantenendo mute e bilanciamento | Prevedibile sui layer A e B. La stessa percentuale può produrre livelli acustici diversi |
| Memoria per uscita · scartata | Riprendere il 50% e attendere che il fader raggiunga quel valore | Il cambio potrebbe aumentare il volume senza un gesto dell’utente |
| Entrambe le modalità · scartate per la 1.0 | Scegliere la regola per ogni uscita | Aggiunge impostazioni e casi di ripresa da verificare |

Quando manca l’uscita, mantenere l’intenzione in sospeso. Alla ricomparsa enumerare, deduplicare e leggere prima di scrivere. Se l’ultimo valore salvato non coincide con quello corrente, non riprodurre ciecamente il vecchio guadagno. Sospendere la sola sessione ambigua e consentire la scelta. Il ripristino della vecchia uscita può renderla più forte se vi resta audio instradato. Verificarlo separatamente e non aumentare sessioni ancora attive senza una regola approvata.

**Ciclo delle sessioni.** Prototipare un proprietario COM MTA fuori dalla UI, inizializzare enumerazione e GetCount, registrare [nuove sessioni](https://learn.microsoft.com/en-us/windows/win32/api/audiopolicy/nf-audiopolicy-iaudiosessionmanager2-registersessionnotification) e [cambi di dispositivo](https://learn.microsoft.com/en-us/windows/win32/api/mmdeviceapi/nn-mmdeviceapi-immnotificationclient), riconciliare ancora la lista per coprire la finestra di registrazione. I callback accodano ID e generazione. Eseguire letture e scritture sul proprietario. Usare scansioni lente di controllo soltanto se necessarie. Misurare il ritardo fino all’attenuazione. Nessuna garanzia sul primo campione o sui flussi esclusivi.

### Proprietà, migrazione e recupero

- **Offline.** Nessun account o rete per il funzionamento locale. Inventario app, nomi di processo e tracce restano locali. Telemetria disattivata per impostazione iniziale. Diagnostica esportabile su richiesta con anteprima, redazione di percorsi, identificativi, testo e payload sensibili.
- **Schema v2.** Dati distinti per binding, controlli logici, profili, contesti, azioni, definizioni e preferenze macchina. Migrare ogni slot v1 verso un ID deterministico con banca, indirizzo, modalità, label, gesto, target, parametri LED, sequenze e regole. Conservare sconosciuti come opachi inattivi. Preservare elementi non assegnati. Seconda importazione senza duplicati.
- **Transazione.** Prima copia immutabile del profilo v1. Convalidare la bozza, mostrare differenze e incompatibilità, salvare su file temporaneo nello stesso volume, sincronizzare, sostituire atomicamente ove supportato e verificare la rilettura. Revisioni correlate tramite manifesto pubblicato per ultimo. All’avvio scegliere l’ultima revisione completa e valida. In caso di dubbio partire in sola prova.
- **Esportazione completa.** Profili, layer, layout, definizioni referenziate, sequenze, regole e preferenze portabili. Preferenze macchina in sezione separata e facoltativa. Mai esportare credenziali, autorizzazioni, stato dei tasti o dati di recupero live. Importare in anteprima. Windows → Linux → Windows deve conservare le azioni sospese e le modifiche locali esplicite.
- **Ripristino.** Disattivare prima le azioni, liberare i tasti, ripristinare solo i livelli di cui si ha evidenza, quindi chiudere porte e notifiche. Non cancellare l’unica copia di recupero finché non è stata verificata. Dopo un crash ricontrollare anche le sessioni tardive. Nessun replay di eventi pendenti.

## Piattaforme e distribuzione

Verifica documentale al 21 dicembre 2026. **Solo Windows x64** è oggi oggetto di una build pubblica MiVol. Le altre celle indicano il percorso tecnico da validare. L’esistenza dell’API non equivale a una funzione disponibile in MiVOL.

| Funzione | Windows | macOS | Linux |
| --- | --- | --- | --- |
| MIDI | [WinMM](https://learn.microsoft.com/en-us/windows/win32/api/mmeapi/nf-mmeapi-midiinopen) per MIDI 1.0. [Windows MIDI Services](https://microsoft.github.io/MIDI/) per le estensioni rilevate | [Core MIDI](https://developer.apple.com/documentation/coremidi/midi-services), eventi di elenco e [MIDI 2 / UMP](https://developer.apple.com/documentation/coremidi/incorporating-midi-2-into-your-apps) | [ALSA Sequencer](https://www.alsa-project.org/alsa-doc/alsa-lib/seq.html) prima scelta. [PipeWire MIDI](https://docs.pipewire.org/page_midi.html) alternativo, senza doppio ascolto |
| Uscite e ingressi | [Core Audio](https://learn.microsoft.com/en-us/windows/win32/coreaudio/volume-controls) e MMDevice. Verificare range e ruolo. L’enumerazione non garantisce il cambio globale del default | [Core Audio](https://developer.apple.com/documentation/coreaudio/audiohardwaredevice), verificare se la proprietà è scrivibile. [Cambio uscita](https://developer.apple.com/documentation/coreaudio/audiohardwaresystem/setdefaultoutputdevice%28_%3A%29) documentato | [PipeWire](https://docs.pipewire.org/props_8h_source.html) e gestore della sessione. Adattatore [PulseAudio](https://www.freedesktop.org/software/pulseaudio/doxygen/introspect_8h.html) se disponibile |
| App e sessioni | ISimpleAudioVolume per sessioni condivise. [IChannelAudioVolume](https://learn.microsoft.com/en-us/windows/win32/api/audioclient/nn-audioclient-ichannelaudiovolume) per master software | [Processi audio](https://developer.apple.com/documentation/coreaudio/audiohardwareprocess) e [tap](https://developer.apple.com/documentation/CoreAudio/capturing-system-audio-with-core-audio-taps) per cattura autorizzata. Volume per app sperimentale, da escludere finché non provato | Controllo flussi PulseAudio o nodi con [metadati](https://docs.pipewire.org/group__pw__keys.html). Verificare permessi e versione di [WirePlumber](https://pipewire.pages.freedesktop.org/wireplumber/library/c_api/audio_mixer_api.html) |
| Media | [GSMTC](https://learn.microsoft.com/en-us/uwp/api/windows.media.control.globalsystemmediatransportcontrolssessionmanager) se supportata da pacchetto e lettore, altrimenti tasti media | [Scripting Bridge](https://developer.apple.com/documentation/ScriptingBridge/SBApplication) o Comandi Rapidi per lettori compatibili. [MPRemoteCommandCenter](https://developer.apple.com/documentation/MediaPlayer/MPRemoteCommandCenter) è per il ricevente | [MPRIS](https://specifications.freedesktop.org/mpris-spec/latest/Player_Interface.html) su D-Bus. Verificare CanPlay, CanControl e CanSeek |
| Desktop | [ShellExecute](https://learn.microsoft.com/en-us/windows/win32/api/shellapi/nf-shellapi-shellexecutew) per destinazioni validate. Comandi finestre soggetti al focus | [Comandi Rapidi](https://support.apple.com/guide/shortcuts-mac/run-shortcuts-from-the-command-line-apd455c82f02/mac) e [NSWorkspace](https://developer.apple.com/documentation/appkit/nsworkspace/frontmostapplication) | [Attivazione D-Bus](https://specifications.freedesktop.org/desktop-entry-spec/latest/dbus.html) e [OpenURI](https://flatpak.github.io/xdg-desktop-portal/docs/doc-org.freedesktop.portal.OpenURI.html). Se manca il focus globale proporre la lista delle app audio |
| Tastiera e mouse | [SendInput](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-sendinput), soggetto ai livelli d’integrità. Non elevare automaticamente | [Quartz](https://developer.apple.com/documentation/coregraphics/cgevent/post%28tap%3A%29) con permessi di Accessibilità, distinti dal consenso per Automazione | X11 [XTEST](https://www.x.org/releases/current/doc/libXtst/xtestlib.html). Wayland [GlobalShortcuts](https://flatpak.github.io/xdg-desktop-portal/docs/doc-org.freedesktop.portal.GlobalShortcuts.html) riceve shortcut. Per inviare serve un percorso autorizzato come [RemoteDesktop](https://flatpak.github.io/xdg-desktop-portal/docs/doc-org.freedesktop.portal.RemoteDesktop.html) |
| Sessione utente | [Run](https://learn.microsoft.com/en-us/windows/win32/setupapi/run-and-runonce-registry-keys) per utente, tray e [WM_POWERBROADCAST](https://learn.microsoft.com/en-us/windows/win32/power/wm-powerbroadcast) | [SMAppService](https://developer.apple.com/documentation/servicemanagement/smappservice), NSStatusItem e [didWakeNotification](https://developer.apple.com/documentation/AppKit/NSWorkspace/didWakeNotification) | [Autostart](https://specifications.freedesktop.org/autostart/latest/), portale Background per pacchetti confinati, tray se ospitata e [logind](https://www.freedesktop.org/software/systemd/man/latest/org.freedesktop.login1.html) se disponibile |

Il servizio MIDI presente in Windows 11 aggiornato e la nuova API applicativa hanno cicli distinti. La [Preview 17](https://github.com/microsoft/MIDI/releases/tag/inbox-preview-17) documenta ancora l’SDK preview. Prima di distribuirlo rivalutare [vincoli](https://github.com/microsoft/MIDI/releases/tag/inbox-preview-11) e [modalità Full, Legacy e Hybrid](https://microsoft.github.io/MIDI/sdk-reference/MidiApiModeEnum/). Una porta deve avere un solo proprietario. Non promettere BLE, rete o condivisione con una DAW per il solo fatto che la macchina è Windows 11.

**Proposta di supporto.** Primo binario stabile Windows 11 x64 dalla 25H2, su build [ancora supportate](https://learn.microsoft.com/en-us/lifecycle/products/windows-11-home-and-pro) e collaudate. La [fine del supporto ordinario di Windows 10 Home/Pro](https://learn.microsoft.com/en-us/lifecycle/products/windows-10-home-and-pro) non cambia retroattivamente la Beta 4. Windows ARM64 entra dopo driver e prove nativi. L’emulazione non basta.

**D4 approvata · Prima macOS, poi Linux.** Per avvicinarsi alle esigenze di musicisti e creativi, la prima prova nativa dopo Windows sarà X22 su macOS. Come banco iniziale si propone un Mac Apple Silicon con una DAW aperta, un controller MIDI e un’interfaccia audio. Verificare che un gesto destinato a MiVOL non generi anche un comando indesiderato nella DAW. Documentare separatamente il controllo dell’uscita e quello delle singole app. Provare le ultime due versioni stabili supportate disponibili in laboratorio. Intel solo su versioni ancora coperte con test fisico [del binario](https://developer.apple.com/documentation/apple-silicon/building-a-universal-macos-binary).

Seguirà X21 su Linux, inizialmente su [Ubuntu 26.04 LTS](https://ubuntu.com/about/release-cycle) amd64, poi arm64 e un secondo desktop. Dichiarare server audio, desktop e sessione X11 o Wayland. Riesaminare il supporto a ogni rilascio e annunciare il ritiro prima di eliminare una combinazione supportata.

**Capacità al posto di promesse.** Per azione e destinazione, verificare backend, versione, permesso, lettura, scrittura e feedback a ogni cambio rilevante. Un profilo Windows con volume app, Win+V e play importato in Wayland può attivare il volume su uno stream risolto e play via MPRIS, mantenendo Win+V inattivo e sostituibile. Il file originale resta esportabile. Nessun servizio con privilegi elevati o driver virtuale obbligatorio.

## Esperienza e automazione

**Quattro sezioni.** Mixer per controlli e profilo attivo. Dispositivi per porte, stato e test. Associazioni per tabella, Learn, profili e catalogo delle azioni. Preferenze per avvio, overlay, privacy ed estensioni. F2 apre il monitor da qualunque contesto. Le funzioni avanzate diventano visibili nel punto in cui servono.

| Tempo proposto | Con preset Mini | Senza definizione |
| --- | --- | --- |
| 0–1 minuto | Rilevare porte, modalità e uscita fissa. Proporre preset | Scegliere l’ingresso e verificare il primo segnale passivo |
| 1–2 minuti | Provare manopola, volume e mute di una sessione scelta | Selezionare Volume app, muovere il controllo, confrontare i due versi |
| 2–3 minuti | Scegliere fader e layer, anteprima in sicurezza | Accettare o correggere la calibrazione e salvare la prima riga |
| 3–5 minuti | Test LED esplicito, prova assegnazione rapida e chiusura | Verificare volume e mute se il gesto lo permette. Riaprire dal tray e verificare persistenza |

Obiettivo di usabilità proposto entro due minuti con preset, cinque senza. Con uscita mancante offrire test simulato chiaramente identificato. Non conteggiarlo come successo audio. Mostrare una sola azione successiva in caso di porta occupata, app silenziosa, permesso negato o impostazione incompatibile.

**Progressione.** Prima tabella accessibile di sorgente, gesto, azione, target ed esito. Il layout Mini seleziona la stessa riga. Poi pagine Gaming, Musica o Streaming con assegnazioni differenti. In seguito editor libero con aggiunta, posizione, dimensioni, tipo, nome e Learn. Ogni modifica visuale deve essere disponibile anche da tastiera. Mantenere IT/EN, focus visibile, nomi accessibili, testo oltre al colore, animazione riducibile, overlay senza focus e test al 100%, 150% e 200%.

### Macro grafiche locali nella 1.0

**Scenario proposto · Preparare una registrazione.** Un tasto dell’X-TOUCH avvia OBS se è installato, autorizzato e ancora chiuso. Dopo un ritardo impostato dall’utente, se esiste una sessione Windows di Discord, MiVOL ne disattiva l’audio in uscita. Se Emby è in riproduzione, ne regola il volume al 15%. Sul Mini in modalità MC, un effetto già configurato segnala la fine della sequenza. Non indica che OBS stia registrando. Il controllo interno di OBS e quello del microfono in Discord richiedono integrazioni distinte.

| Gesto nell’editor C# | Comportamento del motore Rust |
| --- | --- |
| Associa un tasto e aggiungi, riordina o elimina blocchi di azione, ritardo e condizione | Convalida il piano prima di attivarlo. Rifiuta cicli, macro annidate e azioni non ammesse |
| Scegli un’app dal catalogo locale | Risolvi la destinazione autorizzata. Se non è disponibile mostra perché il passo è bloccato. Mai eseguire percorsi o argomenti arbitrari importati |
| Seleziona “Simula” | Mostra passi previsti, condizioni vere e false, attese e motivi di esclusione senza inviare comandi al PC o al controller |
| Salva e chiudi l’editor | Il motore conserva la revisione e usa timer annullabili. Le manopole e il fader continuano a funzionare durante le attese |
| Premi Stop dal controller o dal menu dell’icona | Interrompi i passi futuri, libera gli input gestiti e mostra gli esiti parziali. Non ripristinare volumi o chiudere app già avviate senza un comando esplicito |

**Regole proposte.** Una sola esecuzione per macro. Ignorare le pressioni ripetute fino al termine e indicarlo in diagnostica. Condizione falsa significa saltare il blocco associato. Stato ignoto, permesso revocato, errore, cambio profilo o disconnessione della sorgente fermano la sequenza. Ogni attesa e l’intera sequenza hanno una durata massima. Nessuna ripresa automatica dopo un arresto. Le macro importate rimangono inattive fino alla revisione e all’autorizzazione locale. Registrare solo gli esiti necessari, senza percorsi privati.

**Dopo la 1.0.** Valutare OBS Studio per la prima integrazione con ritorno di stato. DAW, software creativo, Home Assistant, HTTP, webhook, OSC e MQTT richiedono adattatori separati, timeout, destinazioni circoscritte e segreti nel portachiavi del sistema. Plugin, script, shell e API pubbliche restano fuori dalla 1.0.

### Contratto di estensione

Separare file dichiarativi e codice. Una definizione descrive controlli e messaggi permessi, senza esecuzione. Un plugin eseguibile dichiara ID, autore, versione API minima e massima, piattaforme, dipendenze, azioni, trasformazioni, backend, feedback e permessi. Registro locale con installazione volontaria, verifica di provenienza, versioni bloccate e compatibilità controllata prima dell’avvio.

Provare un worker separato con messaggi versionati, heartbeat, limiti di tempo e memoria, annullamento e disattivazione dopo errori ripetuti. Il processo separato contiene un crash ma da solo non isola i privilegi. Richiedere meccanismi del sistema operativo prima di promettere esecuzione di codice non fidato. Senza isolamento adeguato consentire solo componenti fidati o definizioni dati. Nessun caricamento di codice da un preset.

Pubblicare SDK, esempi di input e output, test di conformità, registro dei cambiamenti incompatibili e piano di rollback solo dopo due integrazioni indipendenti riuscite. Discovery locale, caricamento su richiesta, avvio, arresto, revoca e disinstallazione devono essere verificabili offline. Valutare un catalogo condiviso dopo aver dimostrato aggiornamento e revoca.

## Confronto competitivo

Ricognizione del 21 dicembre 2026. Le versioni sotto sono pubblicazioni o pagine individuate, senza garanzia che siano le più recenti in assoluto. Le letture di usabilità sono inferenze dai flussi documentati. Nessun benchmark diretto dei concorrenti. “Non documentato” segnala un limite della verifica.

| Prodotto e stato osservato | Modello e piattaforme | Hardware, estensioni, audio e feedback | Esperienza e limite rilevante |
| --- | --- | --- | --- |
| [MIDI Mixer](https://www.midi-mixer.com/) · [canale storico](https://github.com/jpwilliams/midi-mixer-releases/releases) dopo 2.3.0, versione corrente incerta | Windows, [contributi e vantaggi](https://docs.midi-mixer.com/accounts/contribution) | Preset MIDI, app, mic, uscite, media, AutoHotkey, [plugin](https://docs.midi-mixer.com/plugins/overview), [LED e motori](https://docs.midi-mixer.com/terminology) | Confronto diretto. Preset e gruppi agevolano la partenza. I problemi di avvio riferiti su un PC non provano un limite generale |
| [MIDIberry](https://newbodyfresher.linclip.com/) · 1.4.0 documentata nel 2022 | Windows Store, prezzo e manutenzione recenti incerti | Ponte MIDI e BLE. La destinazione gestisce azioni e ritorno. Nessun mixer o ecosistema di plugin verificato | Due porte da selezionare. Il produttore segnala limiti con grandi SysEx |
| [Bome MIDI Translator Pro](https://www.bome.com/products/miditranslator) · 1.9.2, 2025 | Windows, Mac, [licenza e prova](https://www.bome.com/shop/bome-midi-translator-pro) | Porte virtuali, regole, MIDI in uscita, tastiera, mouse e BomeBox. Mixer per sessioni non documentato | Trasformazioni potenti. Costruire il ritorno di stato richiede conoscere regole e messaggi |
| [ControllerMate](https://www.orderedbytes.com/controllermate/) · 4.11.1 per Mojave | Mac, prova limitata e registrazione. Disponibilità attuale incerta | HID e MIDI, blocchi logici, AppleScript, tastiera e mouse virtuali, uscita MIDI. Mixer app non dimostrato | Grafo flessibile ma oneroso per una sola manopola. Compatibilità Mac recente da verificare |
| [SoundFlow](https://soundflow.org/) · 6.1 annunciata | Mac, [abbonamento](https://soundflow.org/pricing/personal) o edizioni incluse | [Macro e trigger](https://soundflow.org/docs/macros/create-your-first-macro), script e superfici per DAW, stato legato alle integrazioni | Azioni professionali pronte. I [requisiti](https://soundflow.org/docs/getting-started/install-soundflow/system-requirements) includono Internet |
| [Bitfocus Companion](https://companion.free/) · [5.1.4](https://github.com/bitfocus/companion/releases) | Windows, Mac, Linux, [MIT](https://bitfocus.io/legal/mit) | Superfici e pulsanti virtuali, azioni multiple, moduli AV e feedback. [Modulo MIDI](https://bitfocus.io/connections/generic-midi), audio dipendente dal modulo | Stati dinamici efficaci. Occorre configurare le connessioni |
| [Stream Deck +](https://www.elgato.com/us/en/p/stream-deck-plus) · [Volume Controller 3.0.0.211](https://marketplace.elgato.com/product/volume-controller-34d9aa59-a41a-4a4c-a853-202ca91409e1) | Windows, Mac, ecosistema commerciale | LCD, encoder, touch, app mobile, hotkey, plugin. Il controllo per app del plugin citato è dichiarato per Windows | Feedback visivo forte. La superficie dedicata cambia il costo per chi possiede già hardware MIDI |
| [deej](https://github.com/omriharel/deej) · [0.9.10](https://github.com/omriharel/deej/releases) | Windows, Linux, MIT | Arduino seriale, app e gruppi tramite YAML. Macro e ritorno MIDI generalisti non documentati | Pochi concetti in uso. Richiede assemblaggio e configurazione manuale |
| [Touch Portal](https://www.touch-portal.com/) · Windows 4.7 Build 2 visibile | Windows, Mac, [Linux beta](https://www.touch-portal.com/faq.php). Base gratis e Pro | Telefono/tablet, pagine, stati visivi, OBS, macro, [slider audio](https://touch-portal.com/blog/post/tutorials/create-your-first-slider.php) e plugin Pro | Personalizzazione visiva immediata. Richiede dispositivo mobile e collegamento locale |
| [Open Stage Control](https://framagit.org/jean-emmanuel/open-stage-control) · [tag 1.30.4](https://framagit.org/jean-emmanuel/open-stage-control/-/tags) | Libero, client web multipiattaforma. Pacchetti correnti da ricontrollare | OSC, MIDI, widget, script e ritorno gestito dal target. [Documentazione MIDI storica](https://v0.openstagecontrol.ammd.net/midi/) | Editor libero. L’utente deve comprendere indirizzi e destinazioni |
| [PowerToys Keyboard Manager](https://learn.microsoft.com/en-us/windows/powertoys/keyboard-manager) · [0.102 e preview](https://github.com/microsoft/PowerToys/releases) | Windows, [MIT](https://github.com/microsoft/PowerToys/blob/main/LICENSE) | Scorciatoie globali o per processo, testo e avvio. Il modulo non offre mixer, estensione MIDI o feedback hardware specifico | La tabella rende leggibili ambito e conflitti |
| [MIDI2LR](https://github.com/rsjaffe/MIDI2LR) · [6.3.1.0](https://github.com/rsjaffe/MIDI2LR/releases) | Windows, Mac, GPL-3.0 | App e plugin Lightroom Classic, controller MIDI, parametri e ritorno a fader motorizzati. Specializzazione fotografica | Mostra il valore del feedback di stato. Copertura legata all’applicazione |
| [Mideej](https://github.com/jimmyeao/Mideej) · [1.0.0.11](https://github.com/jimmyeao/Mideej/releases) | Windows, AGPL-3.0 | Otto canali, sessioni esclusive nel mapping, mute, solo, trasporti e LED. Prove dichiarate con Mini, Launchpad e SMC. Estensioni generiche da verificare | Canali facili da capire. Limite per chi vuole più superfici sulla stessa app |
| [SMC Mixer Control](https://github.com/degtev/smc_mixer_control) · [0.0.1](https://github.com/degtev/smc_mixer_control/releases) | Windows, gratuito, presentato come open source | Mixer, selettore app, storico, LED, animazioni, tray e definizioni YAML. Macro generali non verificate | Scelta grafica utile. Un nuovo modello richiede ancora la conoscenza di Note e CC |
| [tearoww/midi-mixer](https://github.com/tearoww/midi-mixer) · sviluppo recente incerto | Linux, GPL-3.0 | GUI Python, CC su ingressi app PulseAudio. Plugin, automazioni e LED non documentati | Il README segnala il riaggancio a ogni avvio, un caso da includere nelle prove |

**Ipotesi di differenziazione.** Preset, LED e macro esistono già. Il valore da provare è il percorso completo “hardware sconosciuto → volume dell’app → riapertura domani con le stesse associazioni”, senza account o finestra obbligatoria. Confrontare MiVOL, MIDI Mixer, Mideej e Bome sulla stessa macchina. Alternare l’ordine dei prodotti, contare passaggi, tempo, errori, riapertura e ricollegamento. Separare azioni assenti, non trovate e fallite. Non pubblicare primati senza risultati comparabili.

## Roadmap e backlog

**Stato del piano.** Piano approvato. R00, R01, R02, A10 e A11 concluse sul banco sintetico. Il rilascio richiede prove su dispositivi fisici. Le fasi raggruppano responsabilità. La sequenza di esecuzione segue le dipendenze, perciò l’audio urgente precede parte della fase MIDI.

| Fase | Entro 1.0 | Opzioni successive | Condizione di uscita |
| --- | --- | --- | --- |
| 0 · Recupero e misure | R00 · R01 · R02 | — | Caso audio ripetibile, riferimento misurato e profili di confronto |
| 1 · Motore MIDI | M10 · T10 · M11 · M12 · M13 · M14 · M15 | M20 | Due ingressi indipendenti e monitor diagnostico senza finestra obbligatoria |
| 2 · Audio | A10 · A11 · A14 · A12 · A13 | — | Livelli, mute, ripresa e sessioni tardive verificati |
| 3 · Mapping universale | P10 · P11 · P12 | P20 | Profili convertibili, indirizzi dinamici e conflitti spiegati |
| 4 · Comandi desktop | D10 · D11 · D12 · D21 | D20 | Macro locali interrompibili, attese senza blocchi e risultato osservabile dove possibile |
| 5 · Hardware | H10 · H11 | H20 | Prima definizione Mini estraibile, feedback verificato per modalità |
| 6 · Piattaforme | X10 | X20 · X22 · X21 · X23 | Test del motore su tre sistemi prima della 1.0 Windows, poi app nativa macOS e successivamente Linux |
| 7 · Estensioni | — | E20 · E21 | Due integrazioni reversibili prima della stabilizzazione dell’API |
| 8 · Esperienza e distribuzione | U10 · T11 · U14 · U11 · U12 · U13 | U20 | Primo volume, tastiera, accessibilità e ritorno alla versione precedente |
| 9 · Alpha e beta | Q10 · Q11 | — | Prove ripetibili su macchine e controller diversi |
| 10 · MiVOL 1.0 | V10 | — | Rilascio autorizzato per le sole combinazioni verificate |
| 11 · Evoluzione | — | L30 | Rivedere la coda dopo ogni rilascio, usando problemi riprodotti e domanda reale |

### Sequenza proposta

1. **Manutenzione della beta.** R00, R01 e R02 creano le prove di confronto. A10 e A11 restano isolabili su Windows. R00 ha confermato il rischio K01.
2. **Alpha interna.** Da M10 ad A13 e da D10 a H11 nell’ordine delle schede. Eseguire prima in sola osservazione. Il vecchio motore è l’unico a scrivere fino al passaggio controllato. Conservare il percorso di ritorno.
3. **Beta universale.** U10 prepara Learn. X10 verifica il nucleo Rust sui tre sistemi. T11 integra i componenti. U14 collega l’editor delle macro al motore D21 prima delle prove d’uso U11. Q10 verifica la tenuta. U12 prepara lo ZIP portatile e U13 convalida l’installer sugli stessi binari. Solo allora aprire Q11 a tester volontari.
4. **Candidata e stabile.** Correggere i difetti in finestre dedicate, ripetere i test interessati, congelare configurazione e artefatti. V10 richiede una decisione esplicita sul rilascio.
5. **Dopo la 1.0.** Per le piattaforme native dare precedenza a X22 (macOS), poi a X21 (Linux). È una priorità di prodotto. I due adattatori restano tecnicamente indipendenti. Usare L30 per riordinare le altre alternative. X20 e M20 possono essere studiate separatamente se un limite verificato blocca un caso reale. MIDI 2.0 completo, motori, protocolli proprietari, negozio di estensioni ed editor di curve restano in attesa di hardware, domanda e prove di sicurezza specifiche.

### Percorso critico e costo

**R02 → M10 → M11 → M13 → M15 → A14 → A12 → H11 → T11 → U14 → U12 → U13 → Q11 → V10** è la catena tecnica più lunga usando l’estremo superiore di ogni intervallo e ipotizzando disponibilità illimitata di persone. Pesa 89 giorni di lavoro in sequenza. Non comprende attese per tester, hardware o firma. Il recupero audio ha precedenza per rischio anche se dispone di margine nel grafo.

R01 e R02 sono indipendenti da R00. Dopo M11 si separano decodifica e porte. Dopo M10 si possono studiare il contratto delle azioni e, con i dati R01, il collegamento T10. U12 non attende Q10. A parità di risorse condivise, eseguire una sola scheda per finestra. Eventuale parallelismo richiede contratti congelati e un responsabile dell’integrazione.

**Stima di pianificazione.** Le 34 schede fino alla 1.0 sommano 106–197 giornate-persona. Le 12 opzioni successive sommano 41–76 giornate per i soli esperimenti indicati. Queste somme escludono correzioni impreviste, attese e sviluppo completo dei nuovi host. Le stime includono la migrazione Rust, l’installer, l’avvio di app autorizzate e le macro grafiche. Ricalibrare dopo R01 e T10. Una stima non fissa una data.

P0 protegge comportamento, dati e funzioni essenziali. P1 completa i criteri di rilascio. Una P1 esclusa richiede una revisione esplicita del perimetro. P2 è un’opzione successiva. P3 richiede prove di adozione. S indica lavoro isolato, M attraversa un contratto, L coinvolge più componenti o ambienti. Il rischio combina probabilità e danno potenziale.

**Criterio comune di completamento.** Per ogni scheda verificare i criteri di accettazione, riesaminare la modifica o la prova, eseguire i test di regressione pertinenti, allegare evidenze riproducibili, documentare i limiti e il ritorno allo stato precedente, aggiornare questa roadmap e fermarsi. Un esperimento può concludersi con esito negativo documentato. Non sblocca la funzionalità che non ha dimostrato.

## Milestone verificabili

### R00 · Cambio di uscita · Completata

**Fase 0 · P0 · M · Rischio alto · 1–2 giornate-persona**

**Dipendenze** —

- **Valore per l’utente** — Vedere dove può cambiare il volume.
- **Valore tecnico** — Congelare una regressione ripetibile.
- **Incluso** — Due sessioni finte, canali asimmetrici, 20%, A → nessuna → B e ritorno.
- **Escluso** — Correzione, driver e cambio reale di uscita.
- **Consegna** — Test di caratterizzazione con opzione `--r00`. Tracce ed esiti nella sezione Risultati R00.
- **Verifica** — Ripetere 10 cicli con ordine invertito e ripristino fallito.
- **Accettazione** — Stesso esito per la stessa traccia, primo punto di divergenza identificato o ipotesi smentita.
- **Completamento** — Esito verificato su due compilazioni isolate. Difetto confermato in 5 delle 8 tracce. Correzione in A10.

### R01 · Misurare la Beta 4 · Completata sul banco

**Fase 0 · P0 · M · Rischio medio · 2–4 giornate-persona**

**Dipendenze** —

- **Valore per l’utente** — Conoscere il tempo del primo gesto.
- **Valore tecnico** — Consentire confronti alla pari.
- **Incluso** — Benchmark separato con clock, contatori e hardware dichiarato.
- **Escluso** — Ottimizzazioni e obiettivi promessi.
- **Consegna** — Manifesto del banco e distribuzioni grezze locali.
- **Verifica** — Protocollo prestazioni con 3 repliche.
- **Accettazione** — Tutti gli indicatori riportano unità, ambiente e dispersione o motivazione del dato assente.
- **Completamento** — Quattro revisioni confrontate sul banco sintetico e due serie separate con file di recupero. Distribuzioni, condizioni, dati mancanti e dispersione in `docs/R01.md`. Budget locali proposti nella sezione risultati. Vale anche il criterio comune.

### R02 · Fissare i casi di compatibilità · Completata sul banco

**Fase 0 · P0 · S · Rischio basso · 1–2 giornate-persona**

**Dipendenze** —

- **Valore per l’utente** — Preservare i profili esistenti.
- **Valore tecnico** — Creare test di confronto prima dell’estrazione.
- **Incluso** — Profili sintetici v1, eventi Standard e MC, LED, overlay e gesti.
- **Escluso** — Pubblicare configurazioni personali.
- **Consegna** — Corpus anonimizzato e indice delle evidenze.
- **Verifica** — Ricaricare i profili ed eseguire le sequenze con il codice del tag.
- **Accettazione** — Tutti i 66 slot, due layer, regole e sequenze hanno un esito atteso.
- **Completamento** — `tests/fixtures/v1` contiene due profili sintetici, 360 eventi MIDI e 16 fotogrammi LED da 26 messaggi. Gli stessi dati sono stati verificati con i sorgenti del tag Beta 4 e con A11. Una destinazione alterata deliberatamente in una copia isolata ha fatto fallire la verifica. Nessun input fisico o invio di scorciatoie. Vale anche il criterio comune.

### A10 · Separare intenzione e ripristino · Completata sul banco

**Fase 2 · P0 · M · Rischio alto · 2–4 giornate-persona**

**Dipendenze** R00

- **Valore per l’utente** — Evitare salti nel cambio di uscita.
- **Valore tecnico** — Isolare la vecchia generazione audio.
- **Incluso** — Politica D2, uscita assente, errore parziale e nuovo endpoint.
- **Escluso** — Riorganizzare tutta la UI.
- **Consegna** — Transizione del master e test di regressione.
- **Verifica** — Ripetere R00 sui layer A e B, con passaggio diretto e con un intervallo senza uscita. Confrontare guadagno, bilanciamento e mute.
- **Accettazione** — A fader fermo al 20%, Master app conserva il 20% senza passaggi al 50% o al 100%. Nessun aumento automatico sulle sessioni della vecchia uscita ancora attive, nessuna doppia attenuazione. Mute e bilanciamento invariati, errori parziali visibili.
- **Completamento** — Il test D2 ha fallito prima della modifica con guadagno 1 invece di 0,2. Dopo la modifica, 160 casi superati, più due ordini con errore parziale sulla nuova uscita, fader senza uscita e 14 valori di prova ripartiti sui due layer. Nessun dispositivo fisico coinvolto. Vale anche il criterio comune.

### A11 · Recuperare sessioni tardive · Completata sul banco

**Fase 2 · P0 · L · Rischio alto · 3–6 giornate-persona**

**Dipendenze** A10

- **Valore per l’utente** — Conservare il bilanciamento dopo il riavvio.
- **Valore tecnico** — Separare istanza e identità logica.
- **Incluso** — Riconciliazione per canale, avvio senza app, ritorno tardivo, conflitti esterni.
- **Escluso** — Cambio di uscita globale OS.
- **Consegna** — Registro di recupero versionato e prova di riavvio.
- **Verifica** — 5 interruzioni controllate con app prima e dopo, due ID concorrenti.
- **Accettazione** — Nessun raddoppio di guadagno e nessuna sovrascrittura di dati ambigui.
- **Completamento** — Cinque riavvii simulati, due istanze riordinate, sessioni tardive, avvio passivo, modifica esterna, errore di lettura dopo una scrittura e salvataggio interrotto verificati in `tests/RecoveryTests.cs`. Le sessioni ambigue restano escluse e conservano le basi di recupero. Vale anche il criterio comune.

### M10 · Definire l’evento portabile

**Fase 1 · P0 · M · Rischio medio · 3–6 giornate-persona**

**Dipendenze** R02

- **Valore per l’utente** — Conservare la precisione del gesto.
- **Valore tecnico** — Eliminare riferimenti Windows dal dominio.
- **Incluso** — Evento, tempo, generazione, ingressi simulati, build Rust affiancata alla Beta 4 in C#.
- **Escluso** — Sostituire WinForms e WinMM.
- **Consegna** — Libreria Rust di dominio e build di test.
- **Verifica** — Compilare e riprodurre le stesse tracce su tre OS.
- **Accettazione** — Output logico identico e nessuna dipendenza GUI o COM del dominio.
- **Completamento** — Contratto compilabile senza riferimenti a Win32. Vale anche il criterio comune.

### T10 · Provare il collegamento fra Rust e C#

**Fase 1 · P0 · L · Rischio alto · 4–7 giornate-persona**

**Dipendenze** M10, R01

- **Valore per l’utente** — Continuare a regolare l’audio con l’editor bloccato.
- **Valore tecnico** — Verificare il confine fra motore ed editor prima di migrare le azioni.
- **Incluso** — Prototipo locale su Windows, stato iniziale, modifica con revisione, risposta e riconnessione su backend simulato.
- **Escluso** — Mixer reale e conversione dell’intero editor.
- **Consegna** — Contratto versionato con esempi di messaggi validi e rifiutati e rapporto sul costo della separazione.
- **Verifica** — Confrontare il motore isolato con il client attivo, lento, chiuso e riaperto dieci volte. Inviare duplicati, revisione obsoleta, dati malformati e versione errata.
- **Accettazione** — Nessuna modifica duplicata, stato riallineato dopo ogni riapertura, richieste incompatibili respinte e comandi del simulatore entro le soglie concordate.
- **Completamento** — Scelta del collegamento motivata dai risultati. Se fallisce, riesaminare la soluzione prima di M15. Vale anche il criterio comune.

### M11 · Creare il simulatore MIDI

**Fase 1 · P0 · M · Rischio medio · 2–4 giornate-persona**

**Dipendenze** M10

- **Valore per l’utente** — Provare un controllo senza acquistarlo.
- **Valore tecnico** — Riprodurre concorrenza e perdita di porte.
- **Incluso** — Sorgenti e sink finti, script, seed e clock virtuale.
- **Escluso** — Emulazione elettrica o driver.
- **Consegna** — Runner e tracce di riferimento.
- **Verifica** — Ripetere ogni traccia 100 volte anche fuori Windows.
- **Accettazione** — Identiche decisioni ordinate con clock virtuale, eventi ignorati contabilizzati.
- **Completamento** — Traccia riutilizzabile senza hardware. Vale anche il criterio comune.

### M12 · Decodificare messaggi di canale

**Fase 1 · P0 · M · Rischio medio · 2–5 giornate-persona**

**Dipendenze** M11

- **Valore per l’utente** — Usare pad, tastiere e fader sconosciuti.
- **Valore tecnico** — Rimuovere la normalizzazione Mini dal parser.
- **Incluso** — Note, CC, programma, pitch, pressioni e monitor universale.
- **Escluso** — RPN aggregati e protocollo MIDI 2.
- **Consegna** — Parser e adattatore Mini compatibile.
- **Verifica** — Vettori limite dei 16 canali, release e velocity.
- **Accettazione** — Tutti i vettori coincidono, fader nativo conserva entrambi i byte e il preset v1 mantiene il comportamento.
- **Completamento** — Vettori binari verificati in entrambe le direzioni del range. Vale anche il criterio comune.

### M13 · Isolare porte e riaperture

**Fase 1 · P0 · L · Rischio alto · 4–7 giornate-persona**

**Dipendenze** M11

- **Valore per l’utente** — Collegare due controller insieme.
- **Valore tecnico** — Impedire collisioni e azioni residue.
- **Incluso** — IN e OUT indipendenti, ID, alias, ambiguità, hot plug e standby.
- **Escluso** — Aggiungere trasporti di rete proprietari.
- **Consegna** — Registro e macchina a stati per porta.
- **Verifica** — Due dispositivi identici simulati, riordino, occupazione, 10 riaperture.
- **Accettazione** — Zero scambi silenziosi, generazioni scadute ignorate, altre porte operative.
- **Completamento** — Registro delle transizioni e chiusura senza risorse residue. Vale anche il criterio comune.

### M14 · Osservare messaggi di sistema

**Fase 1 · P1 · M · Rischio alto · 3–5 giornate-persona**

**Dipendenze** M12, M13

- **Valore per l’utente** — Diagnosticare hardware non riconosciuto.
- **Valore tecnico** — Limitare memoria e carico.
- **Incluso** — System Common, Real-Time, SysEx RX limitato e conteggi.
- **Escluso** — Invio SysEx automatico.
- **Consegna** — Filtri e monitor grezzo facoltativo.
- **Verifica** — Clock intercalato, buffer troncati e timeout.
- **Accettazione** — Nessuna azione da traffico ignorato, memoria entro il budget e buffer restituiti alla chiusura.
- **Completamento** — Contabilità dei messaggi esclusi allegata. Vale anche il criterio comune.

### M15 · Slegare runtime e finestra

**Fase 1 · P0 · L · Rischio alto · 5–9 giornate-persona**

**Dipendenze** M12, M13, R01, T10

- **Valore per l’utente** — Usare il mixer anche con editor lento.
- **Valore tecnico** — Controllare code, ordine e arresto.
- **Incluso** — Motore Rust, gestione della sessione, cancellazione e pubblicazione dello stato secondo T10.
- **Escluso** — Servizio di sistema e accesso remoto.
- **Consegna** — Motore della sessione utente indipendente dal ciclo grafico.
- **Verifica** — Bloccare il disegno nel banco, aprire e chiudere la UI, saturare una porta.
- **Accettazione** — Altra porta operativa entro il budget ratificato, nessun rilascio perso o comando duplicato.
- **Completamento** — Prova a editor distrutto allegata. Vale anche il criterio comune.

### A14 · Trasferire Master app e sessioni Windows in Rust

**Fase 2 · P0 · L · Rischio alto · 5–9 giornate-persona**

**Dipendenze** A11, M15

- **Valore per l’utente** — Mantenere il livello della leva e il mute quando cambia l’uscita.
- **Valore tecnico** — Trasferire la gestione delle risorse Core Audio senza dipendenze dalla UI.
- **Incluso** — Adattatore Windows, guadagno per canale, ciclo di vita delle sessioni e recupero.
- **Escluso** — Supporto audio di altri sistemi e modifiche ai profili personali.
- **Consegna** — Adattatore Rust con confronto delle tracce di R00, A10 e A11.
- **Verifica** — Ripetere le tracce su sessioni simulate e una sessione silenziosa isolata. Verificare chiusura, errori parziali e callback tardivi.
- **Accettazione** — Guadagno al 20% invariato al cambio, canali 6% e 12% nel caso D2, mute conservato e zero doppie scritture fra motori.
- **Completamento** — Confronto documentato con la Beta 4 e con gli esiti corretti attesi per D2. Vale anche il criterio comune.

### A12 · Risolvere app e gruppi dinamici

**Fase 2 · P0 · L · Rischio alto · 4–7 giornate-persona**

**Dipendenze** A14

- **Valore per l’utente** — Ritrovare Spotify, browser e giochi.
- **Valore tecnico** — Separare app, processi, sessioni e uscite.
- **Incluso** — Alias, sessioni multiple, stato misto e target assenti.
- **Escluso** — Promettere il volume per scheda.
- **Consegna** — Risolutore con snapshot per destinazione.
- **Verifica** — Riavvii con PID nuovi, nomi uguali, processi figli, due uscite.
- **Accettazione** — Una scrittura per istanza scelta, nessuna sulla destinazione ambigua, binding conservato.
- **Completamento** — Casi di rinomina e ambiguità documentati. Vale anche il criterio comune.

### A13 · Provare le notifiche Core Audio

**Fase 2 · P1 · L · Rischio alto · 3–6 giornate-persona**

**Dipendenze** A12, R01

- **Valore per l’utente** — Ridurre l’attesa per le nuove sessioni.
- **Valore tecnico** — Valutare eventi contro scansione.
- **Incluso** — Worker MTA, notifiche, riconciliazione e confronto con R01.
- **Escluso** — Driver audio e garanzia sul primo campione.
- **Consegna** — Confronto A/B e adattatore selezionato.
- **Verifica** — Ripetere arrivo tardivo e cambio endpoint sotto carico.
- **Accettazione** — Adottare notifiche solo se migliorano la metrica scelta senza regressioni. Altrimenti conservare scansione documentata.
- **Completamento** — Scelta fra notifiche e scansione motivata dai risultati. Vale anche il criterio comune.

### D10 · Disaccoppiare le azioni

**Fase 4 · P0 · M · Rischio medio · 3–5 giornate-persona**

**Dipendenze** M10, R02

- **Valore per l’utente** — Capire quando un comando è disponibile.
- **Valore tecnico** — Separare gesto ed esecutore.
- **Incluso** — Catalogo, capability, esiti e adapter delle azioni esistenti.
- **Escluso** — Macro, script, nuovi plugin.
- **Consegna** — Contratto v1 e provider finti.
- **Verifica** — Stessa azione da UI e MIDI simulati, permesso assente o revocato.
- **Accettazione** — Esiti distinti per rifiuto, invio e osservazione, nessun cambio al parser per aggiungere una finta azione.
- **Completamento** — Ogni azione inclusa ha un esito tipizzato. Vale anche il criterio comune.

### P10 · Migrare i profili

**Fase 3 · P0 · L · Rischio alto · 4–7 giornate-persona**

**Dipendenze** D10, R02

- **Valore per l’utente** — Aggiornare senza perdere le associazioni.
- **Valore tecnico** — Eliminare il limite dei due banchi.
- **Incluso** — Schema v2, copia v1, revisioni, import e rollback.
- **Escluso** — Generare layout fisici.
- **Consegna** — Importatore e validatore offline.
- **Verifica** — Round trip con app assente, azione sconosciuta, file corrotto e interruzione.
- **Accettazione** — V1 intatto, doppia importazione idempotente e ultima revisione valida recuperabile.
- **Completamento** — Copia v1 ripristinata con il lettore originale. Vale anche il criterio comune.

### P11 · Compilare regole deterministiche

**Fase 3 · P0 · L · Rischio medio · 3–6 giornate-persona**

**Dipendenze** P10, M15

- **Valore per l’utente** — Assegnare lo stesso controllo in più contesti.
- **Valore tecnico** — Sostituire la ricerca a slot.
- **Incluso** — Indice per porta e contesto, azione singola, layer e profilo manuale.
- **Escluso** — Automazione in base al focus e doppi gesti.
- **Consegna** — Compilatore e traccia di risoluzione.
- **Verifica** — 2 porte con CC identici, 500 binding, layer incrociati e pareggi.
- **Accettazione** — Esattamente un vincitore o conflitto esplicito, zero azioni sulla porta errata.
- **Completamento** — Casi di precedenza conservati nel corpus. Vale anche il criterio comune.

### P12 · Calibrare il controllo

**Fase 3 · P0 · M · Rischio medio · 3–5 giornate-persona**

**Dipendenze** P11

- **Valore per l’utente** — Regolare il volume senza salti.
- **Valore tecnico** — Normalizzare valori assoluti e relativi.
- **Incluso** — Due versi, range, passo, pickup, inversione, pressioni e correzione manuale.
- **Escluso** — Editor di curve libere.
- **Consegna** — Calibrazione e anteprima numerica.
- **Verifica** — Provare 20–70%, step 0,5 e soglie attraversate da entrambi i versi.
- **Accettazione** — Valori entro range, nessuna variazione prima del pickup, casi ambigui richiedono conferma.
- **Completamento** — Curva risultante verificata con replay. Vale anche il criterio comune.

### D11 · Mettere in sicurezza i comandi base

**Fase 4 · P0 · M · Rischio alto · 4–8 giornate-persona**

**Dipendenze** D10, M15

- **Valore per l’utente** — Evitare shortcut bloccati o ripetuti.
- **Valore tecnico** — Possedere e rilasciare le risorse.
- **Incluso** — Adattatore Rust per il desktop Windows, tasti completi, media e azioni Windows già presenti, diagnostica esito.
- **Escluso** — Shell arbitraria e mouse persistente.
- **Consegna** — Esecutore cancellabile e finestra bersaglio di prova.
- **Verifica** — Annullare dopo ogni evento di una combinazione, variare focus e privilegi.
- **Accettazione** — Zero modificatori di MiVOL trattenuti negli errori gestiti, nessun falso successo su Win+V.
- **Completamento** — Tastiera di prova libera al termine. Vale anche il criterio comune.

### D12 · Avviare app locali autorizzate

**Fase 4 · P1 · M · Rischio alto · 3–5 giornate-persona**

**Dipendenze** D11, P10

- **Valore per l’utente** — Preparare una sessione di lavoro con un tasto.
- **Valore tecnico** — Separare l’identità di un’app dal comando usato dal sistema per aprirla.
- **Incluso** — Avvio facoltativo di app presenti, riconosciute e autorizzate sul PC, controllo dello stato già aperto.
- **Escluso** — Argomenti arbitrari, shell, URL e controllo interno di OBS.
- **Consegna** — Azione tipizzata e selettore con indicazione dei limiti.
- **Verifica** — App presente, già aperta, rimossa, ambigua, permesso revocato e profilo importato.
- **Accettazione** — Zero avvii non autorizzati, nessun secondo avvio per un’app già riconosciuta come aperta. Stato incerto segnalato.
- **Completamento** — Prove di autorizzazione e revoca documentate. Vale anche il criterio comune.

### D21 · Eseguire macro locali interrompibili

**Fase 4 · P1 · L · Rischio alto · 4–7 giornate-persona**

**Dipendenze** D12, P11

- **Valore per l’utente** — Usare un tasto per più azioni anche con l’editor chiuso.
- **Valore tecnico** — Orchestrare i passi nel motore Rust senza bloccare il MIDI.
- **Incluso** — Sequenze tipizzate, condizioni locali, timer, limiti, stop e simulazione con orologio controllabile.
- **Escluso** — Plugin, rete, script, cicli e macro annidate.
- **Consegna** — Esecutore Rust e tracce ripetibili con esiti per passo.
- **Verifica** — Simulare condizioni vere, false e ignote. Annullare a ogni passo, scollegare il controller, ripetere il trigger e muovere il fader durante un ritardo.
- **Accettazione** — Nessun passo dopo lo stop, nessun input trattenuto o doppio avvio, nessun effetto reale in simulazione. Il fader rispetta la soglia fissata dopo R01.
- **Completamento** — Risultati confrontati con le tracce attese e diagnostica verificata. Vale anche il criterio comune.

### H10 · Importare definizioni aperte

**Fase 5 · P1 · M · Rischio medio · 3–5 giornate-persona**

**Dipendenze** P10, M12

- **Valore per l’utente** — Usare controller anche senza preset.
- **Valore tecnico** — Separare modello hardware e preferenze.
- **Incluso** — Schema JSON, convalida, un profilo Mini e un dispositivo generico.
- **Escluso** — Negozio e codice di terzi.
- **Consegna** — Schema, esempi e confronto revisioni.
- **Verifica** — Rimuovere la definizione e reimportarla, provare riferimenti ciclici o duplicati.
- **Accettazione** — L1 rimane accessibile, nessuna uscita automatica da definizione non verificata.
- **Completamento** — Definizione rimovibile con assegnazioni intatte. Vale anche il criterio comune.

### H11 · Riallineare il feedback

**Fase 5 · P0 · L · Rischio alto · 5–9 giornate-persona**

**Dipendenze** H10, A12, P11

- **Valore per l’utente** — Fidarsi di mute, anelli e layer.
- **Valore tecnico** — Separare stato osservato e messaggi in uscita.
- **Incluso** — Writer per porta, delta, protezione eco, priorità mute e preset X-TOUCH.
- **Escluso** — Movimento di motori e Standard TX non provato.
- **Consegna** — Adattatore MC e feedback simulato.
- **Verifica** — Cambio da mouse, eco virtuale, ritorno USB, inattività e due layer fisici.
- **Accettazione** — Zero loop o invii a porte estranee, stato riallineato dopo 10 cicli, evidenza separata per layer.
- **Completamento** — Traccia IN e OUT distinta per modalità. Vale anche il criterio comune.

### U10 · Completare Learn universale

**Fase 8 · P0 · L · Rischio medio · 4–7 giornate-persona**

**Dipendenze** P12, A12, H10

- **Valore per l’utente** — Ottenere il primo volume senza conoscere i CC.
- **Valore tecnico** — Unire tabella, calibrazione e preset.
- **Incluso** — Flusso guidato, tabella, modifica e ripristino, accessibilità IT/EN.
- **Escluso** — Designer hardware libero.
- **Consegna** — Percorso completo da nuovo profilo.
- **Verifica** — Con tastiera e controller ignoto creare una mappa, cambiare layer e riavviare.
- **Accettazione** — Volume osservato corretto, binding persistente, correzione possibile senza modificare JSON.
- **Completamento** — Flusso completato anche con hardware anonimo. Vale anche il criterio comune.

### X10 · Verificare la portabilità del core

**Fase 6 · P1 · M · Rischio medio · 2–4 giornate-persona**

**Dipendenze** P11, D10, D21

- **Valore per l’utente** — Trasferire profili senza perdere funzioni.
- **Valore tecnico** — Impedire dipendenze native nel dominio.
- **Incluso** — CI Windows, Linux e Mac, backend finti, contratti, import e ritorno.
- **Escluso** — Annunciare host Mac o Linux pronti.
- **Consegna** — Matrice CI e fixture per capacità.
- **Verifica** — Riprodurre le stesse tracce MIDI con backend simulati sui tre sistemi. Aprire e riesportare un profilo Windows con due insiemi ridotti di funzioni disponibili.
- **Accettazione** — A parità di capacità, stessi eventi normalizzati, associazioni e comandi sui tre sistemi. Le azioni non supportate sopravvivono al trasferimento senza essere eseguite.
- **Completamento** — Matrice allegata per ogni ambiente effettivamente provato. Vale anche il criterio comune.

### T11 · Collegare l’editor C# al motore Rust

**Fase 8 · P0 · L · Rischio alto · 4–8 giornate-persona**

**Dipendenze** U10, H11, D11, A13, X10

- **Valore per l’utente** — Riaprire MiVOL e ritrovare le impostazioni e i valori effettivi.
- **Valore tecnico** — Confermare che solo il motore scriva sul controller e sul mixer.
- **Incluso** — Collegamento del percorso principale, tray, indicatore, diagnostica e transizione reversibile dal vecchio motore.
- **Escluso** — Nuova veste grafica e supporto nativo per altri desktop.
- **Consegna** — Build integrata con procedura di passaggio e ritorno alla Beta 4.
- **Verifica** — Regolare un’app, chiudere l’editor, interrompere il client C#, cambiare il volume e riaprire. Provare due avvii simultanei, poi uscita esplicita e ritorno alla beta.
- **Accettazione** — Un solo proprietario delle porte, nessuna azione duplicata, mixer attivo senza client, valori coerenti alla riapertura e risorse liberate all’uscita.
- **Completamento** — Prove di passaggio e rollback allegate con versione di entrambi i componenti. Vale anche il criterio comune.

### U14 · Comporre e simulare macro nell’editor

**Fase 8 · P1 · M · Rischio medio · 4–7 giornate-persona**

**Dipendenze** T11, D21

- **Valore per l’utente** — Preparare una sequenza senza scrivere codice.
- **Valore tecnico** — Usare un solo validatore per anteprima ed esecuzione.
- **Incluso** — Editor C# con blocchi riordinabili anche da tastiera, condizioni, ritardi, salvataggio, simulazione ed esiti.
- **Escluso** — Editor di script, condivisione online e plugin.
- **Consegna** — Editor locale IT/EN con comando Stop e anteprima senza effetti.
- **Verifica** — Creare una sequenza, riordinarla, simularla, esportarla, reimportarla, riabilitarla e avviarla a editor chiuso.
- **Accettazione** — La sequenza conserva ordine e condizioni. Nessuna esecuzione automatica da importazione. Anteprima e risultati coincidono a parità di stato iniziale. Stop accessibile anche senza editor.
- **Completamento** — Percorso da tastiera e caso con app mancante documentati. Vale anche il criterio comune.

### U11 · Validare il primo utilizzo

**Fase 8 · P1 · M · Rischio medio · 2–4 giornate-persona**

**Dipendenze** U10, H11, T11, U14

- **Valore per l’utente** — Arrivare rapidamente al primo risultato.
- **Valore tecnico** — Quantificare attriti e regressioni UI.
- **Incluso** — 5 prime prove con preset e 5 senza, focus, Narrator e DPI misti.
- **Escluso** — Generalizzare statisticamente i risultati.
- **Consegna** — Schede anonime, difetti prioritari e nuove prove.
- **Verifica** — Misurare dal primo avvio al cambiamento reale al 100, 150 e 200%.
- **Accettazione** — Proposta di almeno 4 su 5 per gruppo entro 2 o 5 minuti, nessun blocco da tastiera.
- **Completamento** — Report per lingua e modalità di accesso disponibile. Vale anche il criterio comune.

### Q10 · Validare durata e carico

**Fase 9 · P0 · L · Rischio alto · 3–6 giornate-persona**

**Dipendenze** M14, T11, U14

- **Valore per l’utente** — Lavorare tutto il giorno senza riavviare.
- **Valore tecnico** — Provare i limiti concordati.
- **Incluso** — Stress, standby, disconnessioni, più dispositivi, recupero e profili migrati.
- **Escluso** — Nuove azioni.
- **Consegna** — Rapporto per configurazione e anomalie riproducibili.
- **Verifica** — Banco QA, sessione di 8 ore e prova estesa di 72 ore.
- **Accettazione** — Budget ratificati rispettati, nessuna perdita critica, nessun incidente irrisolto su volume o destinazione.
- **Completamento** — Rapporto durata completo e log ripulito. Vale anche il criterio comune.

### U12 · Preparare lo ZIP portatile e il ripristino

**Fase 8 · P1 · M · Rischio medio · 4–7 giornate-persona**

**Dipendenze** P10, X10, T11, U14

- **Valore per l’utente** — Aggiornare mantenendo i dati.
- **Valore tecnico** — Definire provenienza e recupero.
- **Incluso** — Coppia Rust e C# versionata, manifesti, guida, ZIP estraibile senza installazione, dati portatili separati dai binari e ritorno a v1.
- **Escluso** — Aggiornamenti silenziosi obbligatori.
- **Consegna** — ZIP candidato, elenco degli hash dei binari e procedura inversa.
- **Verifica** — Estrarre senza privilegi amministrativi. Spostare la cartella, provare un percorso non scrivibile, aggiornare, interrompere e ripristinare.
- **Accettazione** — Il profilo segue la cartella, i dati di un’installazione preesistente restano intatti. Nessun avvio automatico implicito. Se la cartella non è scrivibile, avviso esplicito senza salvataggi altrove.
- **Completamento** — Ripristino provato da utente standard. Vale anche il criterio comune.

### U13 · Verificare l’installer e il passaggio fra formati

**Fase 8 · P1 · M · Rischio medio · 3–5 giornate-persona**

**Dipendenze** U12

- **Valore per l’utente** — Installare MiVOL con una procedura guidata o passare dallo ZIP all’installer mantenendo le assegnazioni.
- **Valore tecnico** — Verificare che entrambe le distribuzioni eseguano la stessa versione del motore e dell’interfaccia.
- **Incluso** — Installazione per utente proposta, aggiornamento interrotto, riparazione, disinstallazione e trasferimento esplicito del profilo.
- **Escluso** — Microsoft Store, acquisto di certificati e aggiornamenti obbligatori.
- **Consegna** — Installer candidato basato sui binari di U12 e guida per entrambi i formati.
- **Verifica** — Due account standard puliti. Confrontare gli hash dei binari, eseguire le stesse tracce, passare da ZIP a installer e viceversa. Provare avvio simultaneo e rimozione di una copia.
- **Accettazione** — Stessi esiti MIDI e audio, un solo proprietario delle porte, nessuna sovrascrittura implicita di profili, nessun collegamento o avvio automatico orfano. La copia rimasta continua a funzionare.
- **Completamento** — Ripristino della versione e del profilo precedenti dimostrato su entrambi i percorsi. Vale anche il criterio comune.

### Q11 · Condurre beta esterna

**Fase 9 · P0 · L · Rischio alto · 3–6 giornate-persona**

**Dipendenze** Q10, U11, U12, U13

- **Valore per l’utente** — Confermare l’utilità fuori dal PC di sviluppo.
- **Valore tecnico** — Validare la matrice di supporto.
- **Incluso** — Tester volontari, hardware fisico distinto, feedback e retest.
- **Escluso** — Promesse per modelli non provati.
- **Consegna** — Verbale di compatibilità e candidato congelato.
- **Verifica** — Provare Mini, un secondo controller fisico senza definizione e una porta virtuale, anche simultanei.
- **Accettazione** — Prove su almeno due PC, nessun difetto bloccante aperto, limiti pubblicabili.
- **Completamento** — Verbale dei difetti e prova della correzione disponibili. Vale anche il criterio comune.

### V10 · Rilasciare 1.0 Windows

**Fase 10 · P0 · M · Rischio alto · 1–3 giornate-persona**

**Dipendenze** Q11

- **Valore per l’utente** — Installare un mixer affidabile e programmabile.
- **Valore tecnico** — Congelare contratti supportati e provenienza.
- **Incluso** — Tag, build pulita, note, documentazione, assistenza e rollback.
- **Escluso** — Parità completa con altre piattaforme.
- **Consegna** — Release stabile e manuale per l’utente.
- **Verifica** — Riscaricare installer e ZIP, confrontare gli hash pubblicati, verificare gli eseguibili e ripetere avvio e ripristino da un account pulito.
- **Accettazione** — Entrambi i formati verificati per la stessa versione, politica di firma definita e rispettata, consenso esplicito al rilascio.
- **Completamento** — Artefatti pubblicati verificati e rollback documentato. Vale anche il criterio comune.

### X20 · Provare un secondo backend MIDI

**Fase 6 · P2 · M · Rischio alto · 3–5 giornate-persona**

**Dipendenze** M14, X10

- **Valore per l’utente** — Usare porte UMP dove disponibili.
- **Valore tecnico** — Verificare trasporto e protocollo separati.
- **Incluso** — Windows MIDI Services dietro opzione con fallback WinMM.
- **Escluso** — Dipendenza dalla preview in 1.0.
- **Consegna** — Rapporto su tre modalità API e pacchetto SDK.
- **Verifica** — Confronto di porte legacy, ibride e nuove.
- **Accettazione** — Nessuna porta duplicata, winmm ancora usabile, decisione documentata di adozione o rinvio.
- **Completamento** — Esito motivato di adozione o scarto. Vale anche il criterio comune.

### X22 · Validare MIDI e audio su macOS

**Fase 6 · P2 · L · Rischio alto · 5–9 giornate-persona**

**Dipendenze** X10, V10

- **Valore per l’utente** — Regolare l’audio dal controller mentre si lavora in una DAW su Mac.
- **Valore tecnico** — Separare endpoint da mixer per app.
- **Incluso** — Apple Silicon, ingresso, volume dispositivo, consenso e fattibilità per app.
- **Escluso** — Driver o cattura attivati senza consenso.
- **Consegna** — Banco Mac e decisione sul livello di supporto.
- **Verifica** — Provare MIDI Learn con la DAW aperta, uscita regolabile e fissa, permessi negati e cambio di finestra.
- **Accettazione** — Nessun comando duplicato nella configurazione documentata, nessuna cattura implicita e risultati distinti per volume del dispositivo e volume per app.
- **Completamento** — Scheda Mac con permessi ed esclusioni. Vale anche il criterio comune.

### X21 · Validare audio e MIDI Linux

**Fase 6 · P2 · L · Rischio alto · 5–9 giornate-persona**

**Dipendenze** X10, V10

- **Valore per l’utente** — Usare una superficie su Linux.
- **Valore tecnico** — Verificare il controllo dei flussi audio e dei dispositivi MIDI nel desktop Linux scelto.
- **Incluso** — Ubuntu amd64, ALSA, stream PipeWire o Pulse, MPRIS e tray alternativa.
- **Escluso** — Iniezione indiscriminata su Wayland.
- **Consegna** — Prototipo verticale con matrice permessi.
- **Verifica** — Learn, volume, mute e riapertura app su un desktop dichiarato.
- **Accettazione** — Sequenza completa o blocco riproducibile con decisione esplicita, nessuna asserzione per distro non provate.
- **Completamento** — Scheda Linux limitata al desktop testato. Vale anche il criterio comune.

### X23 · Validare un’architettura aggiuntiva

**Fase 6 · P2 · M · Rischio medio · 3–5 giornate-persona**

**Dipendenze** V10

- **Valore per l’utente** — Scegliere un pacchetto nativo verificato.
- **Valore tecnico** — Distinguere compilazione e hardware.
- **Incluso** — Un solo target per iterazione, primo Windows ARM64.
- **Escluso** — Certificare per emulazione.
- **Consegna** — Pacchetto nativo e rapporto driver.
- **Verifica** — Ripetere il banco fisico sulla macchina di destinazione.
- **Accettazione** — Combinazione pubblicabile solo con test nativi e gate pertinenti superati.
- **Completamento** — Supporto limitato alla combinazione provata. Vale anche il criterio comune.

### M20 · Gestire parametri ad alta risoluzione

**Fase 1 · P2 · M · Rischio medio · 3–6 giornate-persona**

**Dipendenze** M14, P12

- **Valore per l’utente** — Usare superfici avanzate.
- **Valore tecnico** — Aggregare messaggi senza duplicazioni.
- **Incluso** — CC14, NRPN, RPN, incrementi e reset per sorgente.
- **Escluso** — Protocolli proprietari arbitrari.
- **Consegna** — Assemblatore selettivo e catture di riferimento.
- **Verifica** — Intercalare due porte e due canali, sequenze parziali e scadute.
- **Accettazione** — Nessuna contaminazione fra sorgenti, una sola azione per parametro completo.
- **Completamento** — Tracce dei selettori intercalati disponibili. Vale anche il criterio comune.

### P20 · Estendere gesti e profili

**Fase 3 · P2 · L · Rischio medio · 4–7 giornate-persona**

**Dipendenze** V10

- **Valore per l’utente** — Usare lo stesso controllo in più attività.
- **Valore tecnico** — Rendere esplicita la precedenza.
- **Incluso** — Shift, doppio gesto, condizioni, pagine e profilo bloccabile.
- **Escluso** — Script e azioni remote.
- **Consegna** — Tabella conflitti e modalità simulata.
- **Verifica** — Ripetere cambi di focus e layer durante una pressione.
- **Accettazione** — Nessun doppio invio, blocco rispettato e ragione visibile in F2.
- **Completamento** — Esito dei cambi di contesto conservato. Vale anche il criterio comune.

### D20 · Aggiungere azioni desktop autorizzate

**Fase 4 · P2 · M · Rischio alto · 2–4 giornate-persona**

**Dipendenze** D11, D12, V10

- **Valore per l’utente** — Automatizzare un’attività quotidiana.
- **Valore tecnico** — Provare i nuovi permessi.
- **Incluso** — Una famiglia per ciclo dopo l’avvio app di D12, iniziando da file e URL consentiti.
- **Escluso** — Comandi shell da profilo.
- **Consegna** — Provider e selettore tipizzato.
- **Verifica** — Negare il consenso, revocarlo e importare da altro OS.
- **Accettazione** — Nessuna azione senza permesso, alternativa esplicita e errore leggibile.
- **Completamento** — Revoca permessi ripetuta a caldo. Vale anche il criterio comune.



### H20 · Aggiungere feedback avanzato

**Fase 5 · P2 · M · Rischio alto · 3–6 giornate-persona**

**Dipendenze** H11, V10

- **Valore per l’utente** — Usare un dispositivo bidirezionale ulteriore.
- **Valore tecnico** — Provare estensione senza cambiare il core.
- **Incluso** — Un solo protocollo per ciclo, prima LED RGB su pad.
- **Escluso** — Motori senza sicurezza fisica.
- **Consegna** — Definizione e prova fisica registrata.
- **Verifica** — Porta errata, disconnessione, eco, cambi multipli.
- **Accettazione** — Aggiornamenti sul solo target e rimozione dell’estensione senza perdere L1.
- **Completamento** — Modalità fisica e revisione indicate. Vale anche il criterio comune.

### U20 · Comporre un layout personalizzato

**Fase 8 · P2 · M · Rischio medio · 4–7 giornate-persona**

**Dipendenze** U10, V10

- **Valore per l’utente** — Riconoscere visivamente controlli DIY.
- **Valore tecnico** — Condividere il modello della tabella.
- **Incluso** — Creazione, dimensioni, nome, Learn e salvataggio.
- **Escluso** — Editor grafico obbligatorio.
- **Consegna** — Layout opzionale e test accessibili.
- **Verifica** — Passare dalla tabella al disegno e viceversa.
- **Accettazione** — Stesse associazioni e nessuna perdita disattivando il layout.
- **Completamento** — Riapertura del layout senza dipendenze hardware. Vale anche il criterio comune.

### E20 · Isolare una prima integrazione

**Fase 7 · P2 · L · Rischio alto · 4–8 giornate-persona**

**Dipendenze** D11, V10

- **Valore per l’utente** — Leggere e comandare uno stato OBS.
- **Valore tecnico** — Verificare contratto e guasti.
- **Incluso** — Bridge OBS facoltativo, permessi, heartbeat e revoca.
- **Escluso** — Marketplace e script generici.
- **Consegna** — Prototipo di worker e modello di fiducia.
- **Verifica** — Simulare crash, timeout e perdita di rete durante un movimento.
- **Accettazione** — Il mixer locale prosegue e nessuna riconnessione ripete azioni.
- **Completamento** — Arresto forzato senza fermare il mixer verificato. Vale anche il criterio comune.

### E21 · Convalidare l’SDK

**Fase 7 · P3 · L · Rischio alto · 4–8 giornate-persona**

**Dipendenze** E20

- **Valore per l’utente** — Aggiungere estensioni indipendenti.
- **Valore tecnico** — Congelare una prima API stabile.
- **Incluso** — Seconda integrazione, compatibilità, esempi e disinstallazione.
- **Escluso** — Catalogo aperto non moderato.
- **Consegna** — Contratti versionati e test di conformità.
- **Verifica** — Provare un plugin incompatibile e uno lento.
- **Accettazione** — Entrambi isolati, rollback riuscito e due provider senza modifica al parser.
- **Completamento** — Due esempi indipendenti con versione API fissata. Vale anche il criterio comune.

### L30 · Selezionare la release successiva

**Fase 11 · P2 · S · Rischio basso · 1–2 giornate-persona**

**Dipendenze** V10

- **Valore per l’utente** — Investire nei problemi misurati.
- **Valore tecnico** — Revisione del supporto e dei costi.
- **Incluso** — Segnalazioni volontarie, matrice hardware e backlog.
- **Escluso** — Telemetria obbligatoria.
- **Consegna** — Classifica motivata e finestra seguente.
- **Verifica** — Riprodurre i primi tre casi segnalati o segnare le evidenze mancanti.
- **Accettazione** — Una sola prossima milestone autorizzabile, con prova e responsabile.
- **Completamento** — Criteri di scelta e motivi dei rinvii registrati. Vale anche il criterio comune.

## Verifica e prestazioni

Tutti i test in questa sezione sono pianificati. Le prove già eseguite sono registrate nello stato della Beta 4. Per ogni risultato conservare commit, build, sistema, architettura, modalità, trasporto, input anonimizzato, atteso, osservato e categoria di prova. Distinguere simulazione in memoria, porta virtuale, hardware fisico e prova dell’utente. Un test virtuale non certifica firmware, LED, motori o latenza percepita.

### Simulatore MIDI · M11

Il banco esistente fornisce casi di partenza. Serve un simulatore separato dall’eseguibile distribuito. Una traccia testuale versionata contiene seme, unità di tempo, capacità e identificativi fittizi. Ogni riga indica tempo relativo, sorgente, generazione, numero progressivo, operazione e byte. Uno scheduler con orologio sostituibile esegue a passi, in tempo reale o accelerato. Il backend audio finto rappresenta sessioni, livelli, mute, ritorni ritardati ed errori. Le uscite sono registratori di azioni, feedback e stato. Nessun input sintetico viene mandato al desktop reale nei test automatici.

| t in ms | Stimolo sintetico | Esito da confrontare |
| --- | --- | --- |
| 0 | Connetti A e B con nome uguale, ID distinti e due regole CC 7 | Due sorgenti, due destinazioni |
| 10 | A.1 · B0 07 40, B.1 · B0 07 00 | Solo l’app di A riceve 64/127, solo quella di B riceve zero |
| 11 | A.1 · 90 24 7F poi 90 24 00 | Una pressione e un rilascio, nessuna doppia azione |
| 20 | A.1 · tasto premuto, rimozione prima del rilascio | Annullare la pressione lunga e liberare risorse di A |
| 25 | Riapri A.2, consegna un vecchio CC di A.1 | Zero azioni obsolete. B continua |
| 40 | Stato audio esterno, messaggio LED riflesso, clock e burst | Aggiornamento deduplicato, nessun ciclo di ritorno |

Confrontare sequenza e stato finale con un oracolo fissato a mano. Riprodurre due volte lo stesso seme. Se divergono, ridurre la traccia al primo evento discordante. Generare anche dati incompleti, ordine invertito, rollover di timestamp, clock continuo, duplicati e disconnessioni. Eseguire lo stesso corpus con adattatori virtuali disponibili e poi ripetere una selezione su dispositivi fisici.

### Matrice hardware

| Famiglia | Caso minimo | Evidenza oggi | Prova ancora necessaria |
| --- | --- | --- | --- |
| Superficie X-TOUCH MINI | A/B, pressione, encoder, fader, mute, tasti, feedback | Parziale fisica storica, LED confermati in MC | Griglia completa per ciascuna modalità, disconnessione e riallineamento |
| Pad senza preset | Note, velocity, pressione e LED opzionale | Da provare | Learn generico, rilascio con velocity zero, contemporaneità con Mini |
| Tastiera | Accordi, sustain, pressione polifonica e di canale | Da provare | Nessuna confusione fra tasti e canali, rilascio durante cambio profilo |
| Banco fader | CC assoluti, pickup, inversione e fine corsa | Solo fader Mini osservato | Secondo dispositivo, spostamento esterno e riaggancio da entrambi i lati |
| DIY senza seriale | Porte con nome identico, ID instabile, eventi insoliti | Da provare | Scelta esplicita, indirizzo manuale e profilo recuperabile |
| Virtuale | Loopback, due porte, raffiche e clock | Piano M11 e M13 | Osservare anche la consegna nativa e il comportamento sotto carico |
| Bluetooth MIDI | Disconnessione, standby, ritardo variabile | Da provare per singolo OS | Ripresa senza doppia associazione e misure separate da USB |

### Livelli di test

| Quando | Prove obbligatorie proposte | Esito atteso |
| --- | --- | --- |
| Ogni modifica | Unitari e proprietà su decoder, range, conversioni, regole, conflitti, gesti, layer, pickup e coda | Risultato deterministico anche ai limiti, rilascio garantito nei percorsi gestiti |
| Ogni backend | Contratti su scoperta, capacità, autorizzazioni negate, cancellazione, chiusura e callback tardivi | Stessi errori tipizzati con backend finti e nativi, nessun fallback silenzioso |
| Ogni formato | Profilo v1, dati incompleti, versione futura, I/O interrotto, spazio esaurito, import ripetuto e rollback | Ultima revisione valida leggibile, azioni estranee inerti |
| Audio e integrazione | Riavvio app, sessioni multiple, mute esterno, gruppi sovrapposti, uscita fissa, rimozione, cambio predefinito, standby e crash | Nessuna doppia attenuazione, canali e mute conservati, ambiguità visibile |
| Azione e feedback | Focus diverso, Win+V, privilegi, eco MIDI, feedback indisponibile, uscita chiusa, annullamento a ogni passo della macro e fader attivo durante i ritardi | Distinguere richiesto, inviato e osservato. Nessun tasto trattenuto o effetto residuo nei casi gestiti |
| UI e installazione | IT/EN, tastiera, Narrator, contrasto, DPI 100/150/200%, due monitor, rimozione monitor, avvio automatico e aggiornamento interrotto | Primo volume e mute senza file, focus conservato, indicatori raggiungibili, rimozione pulita |
| Candidata | Windows con shell standard e alternativa, due PC, USB, controller diversi e profilo migrato, prova offline | Pubblicare solo le combinazioni effettivamente riuscite. Ripetere dopo ogni correzione pertinente |

### Banco prestazioni · R01 e Q10

1. **Riferimento.** Fissare tag, hash, macchina, OS, driver, runtime, piano energetico, alimentazione, interfacce, sessioni e profilo. Usare release senza debugger. Misurare il costo della strumentazione su un ciclo vuoto. Se la Beta 4 non espone un confine, indicare il dato mancante o usare una build strumentata distinta.
2. **Carichi.** Misurare 20 avvii separando il primo dopo riavvio dai successivi. Per ogni scenario ripetere almeno tre volte, con 60 s di riscaldamento e 10 minuti di campionamento. Confrontare tray senza eventi, LED attivi, editor aperto, overlay, 1/8/32 sessioni e 1/2/4 ingressi ove disponibili. Registrare quali sono simulati. Riprodurre la stessa traccia alternando baseline e candidata.
3. **Saturazione.** Usare flussi sintetici a 50, 200 e 1.000 eventi/s per sorgente, poi raddoppiare fino a saturazione o limite dichiarato del banco. Intercalare cambi assoluti, delta, pressioni e rilasci. Fermare una sorgente e misurare lo smaltimento. Tenere separati i limiti del trasporto fisico. Questi sono stimoli, non promesse di capacità.
4. **Tempi.** Assegnare un ID all’ingresso. t0 ricezione nel callback, t1 uscita dalla coda, t2 comando accettato, t3 stato effettivo letto o notificato, t4 feedback consegnato al backend. Rilevare t2−t0, t3−t0, t4−t3 e t1−t0 con clock monotono. Osservare separatamente il LED fisico con video sincronizzato e riportare la risoluzione. Non confondere accettazione con effetto.
5. **Rapporto.** Separare Rust e C# nei campioni e riportare anche il costo complessivo rispetto alla Beta 4, a funzioni equivalenti. Distinguere le pagine di memoria condivise ed evitare doppi conteggi. Per scenario riportare campioni, mediana, p95, p99, massimo e jitter come p95 meno mediana, in ms. CPU come tempo processo diviso tempo reale e numero di processori logici, memoria privata e working set in MiB, allocazioni, pause GC del client C#, handle e risvegli/s. Riportare eventi/s offerti, accettati, filtrati, aggregati, scartati e in coda, profondità massima e tempo di recupero. Verificare che ogni evento abbia una sola destinazione contabile.
6. **Ripresa.** Misurare avvio processo → prima azione valida e porta nuovamente visibile → prima azione corretta, oltre al tempo fisico di enumerazione. Eseguire dieci cicli per scenario. In 8 e 72 ore campionare memoria, handle, crescita code ed errori al minuto, con riconnessioni e cambi app periodici. Controllare il ritorno al regime iniziale a parità di carico.
7. **Soglie.** R01 propone budget distinti per scenario dopo aver calcolato variabilità e costo del banco. Fissare prima di Q10 limiti in ms, MiB, CPU ed eventi/s, con margini motivati e procedura di ripetizione. Una misura mancante resta aperta. Bloccare già ora perdita di rilasci, duplicazione di azioni discrete, scritture sulla destinazione errata o crescita illimitata. Per i delta aggregati conservare la somma e verificare anche la saturazione ai limiti.

## Registro dei rischi

Valutazioni proposte prima delle mitigazioni. Le responsabilità indicano ruoli da coprire. Un rischio resta aperto finché il relativo test non è documentato.

| ID e gravità | Segnale o causa | Contenimento e verifica | Responsabile |
| --- | --- | --- | --- |
| K01 · Critica | Perdita del guadagno confermata nella Beta 4 e corretta sul banco locale. Resta la prova fisica | A10 e A11. Verificare su due uscite reali con sessioni attive e mute, incluse le modifiche esterne | Audio |
| K02 · Critica | Una nuova sessione suona prima dell’attenuazione | A13. Misurare il ritardo, dichiarare il limite del mixer. Evitare promesse di protezione acustica | Audio |
| K03 · Alta | Due porte omonime si scambiano dopo lo standby | M13. Generazioni, conferma manuale e prova con ordine invertito | MIDI |
| K04 · Alta | Il log, i LED o la UI bloccano i comandi e si perdono rilasci | M15 e Q10. Code limitate, priorità ai rilasci, contatori e annullamento controllato | Runtime |
| K05 · Alta | Feedback riflesso causa un ciclo o modifica hardware sconosciuto | H10 e H11. Uscita esplicita, limiti, stop immediato e prova di loopback | MIDI |
| K06 · Critica | Import distruttivo, profilo ostile o nuova destinazione inattesa | P10 e D11. Anteprima inerte, limiti di parsing, conferma dei permessi e ritorno al backup | Dati |
| K07 · Alta | Scorciatoia inviata ma ignorata, oppure modificatore trattenuto | D11. Finestra bersaglio, test su due shell, rilasci in uscita e dopo interruzione gestita | Desktop |
| K08 · Alta | Il profilo esportato perde azioni non supportate dal nuovo host | X10. Viaggio di andata e ritorno con capacità ridotte e differenze spiegate | Piattaforme |
| K09 · Alta | Nuovo runtime o libreria peggiora avvio e consumi | R01 e Q10. Build parallela misurata, possibilità di conservare l’host attuale | Prestazioni |
| K10 · Media | Il primo utente non distingue ingressi, modalità e destinazioni | U10 e U11. Percorso guidato, prova passiva e rimedio immediato per ogni errore | UX |
| K11 · Alta | Un aggiornamento non verificabile altera installazione o profili | U12 e U13. Verifica di integrità per entrambi i formati, ripristino offline ed esercizio su account pulito | Release |
| K12 · Alta | Troppi backend, API o dispositivi senza manutentore | X21, X22, E21 e L30. Prototipi separati, limiti pubblici e criteri per sospendere il supporto | Prodotto |
| K13 · Alta | Integrazione esterna legge dati o invia comandi oltre i permessi | E20. Revoca e arresto del processo, test di limiti e accessi negati. Rinviare codice non fidato se l’isolamento non regge | Estensioni |
| K14 · Alta | Motore e interfaccia divergono o due istanze eseguono la stessa azione | T10, T11 e U12. Revisione dei messaggi, un solo proprietario, test con disconnessione e rollback congiunto | Runtime e UI |
| K15 · Alta | Una macro importata agisce senza consenso o continua dopo Stop | D12, D21, U14 e Q10. Anteprima inerte, autorizzazioni locali, test di interruzione a ogni passo e misure sulla latenza del fader | Runtime e UI |

## Registro delle decisioni

**Confermato dal mandato.** MIDI Learn e input generico hanno precedenza sulle integrazioni specifiche. Nessuna whitelist obbligatoria o griglia massima fissa. Il motore deve essere portabile, locale, estensibile e reattivo anche senza editor. Il software resta sotto controllo dell’utente. Il progetto pubblico ha già licenza MIT. Conservare il comportamento della configurazione personale con Master app su A e B, assegnazione rapida e indicatore configurabile. I percorsi personali non diventano impostazioni per tutti.

**D1 · Approvata.** La prima stabile è destinata a Windows. Il supporto MIDI generico deve funzionare anche senza un preset per il modello. X10 è obbligatoria per il rilascio e richiede prove del motore su Windows, Linux e macOS. Concentrare il primo rilascio su un solo desktop consente di dare la precedenza all’affidabilità del mixer. Le versioni minime di Windows e le architetture supportate restano proposte da validare.

**D2 · Approvata.** Master app segue il fader al cambio di uscita. Con il fader al 20%, il passaggio dalle cuffie alle casse mantiene il 20% anche se le casse erano state usate al 50%. Questo evita aumenti automatici dovuti al ripristino di un valore precedente. R00 ha dimostrato lo scostamento della Beta 4. A10 dovrà verificare la conformità alla scelta.

**D3 · Approvata.** Motore in Rust e interfaccia in C#. L’obiettivo è controllare meglio memoria e risorse mantenendo il lavoro sull’editor. Il costo aggiuntivo comprende due strumenti di compilazione, la migrazione degli adattatori Windows e le verifiche di compatibilità. La modalità di comunicazione proposta sarà valutata con T10. Nessun miglioramento prestazionale è ancora dimostrato.

**D4 · Approvata.** Dopo Windows, dare priorità a macOS per servire musicisti e creativi. La prova nativa su Linux seguirà quella su Mac. Restano obbligatori i test del motore Rust su tutti e tre i sistemi prima della 1.0 Windows. Il controllo del volume per app su macOS resta da dimostrare.

**D5 · Approvata.** La versione Windows 1.0 sarà disponibile con installer guidato e ZIP portatile. Entrambi conterranno la stessa coppia di eseguibili Rust e C#. Microsoft Store resta fuori dal perimetro della 1.0.

**Firma digitale · da decidere prima della distribuzione.** Si propone di firmare gli eseguibili di entrambi i formati e l’installer. La scelta dei formati non autorizza spese o acquisti. Prima del rilascio definire la politica di firma, l’identità del firmatario ed eventuali costi.

**D6 · Approvata.** Includere nella 1.0 un editor grafico di macro locali con azioni, ritardi e condizioni. Rinviare plugin, API pubbliche, script e integrazioni esterne. L’avvio di app autorizzate in D12 rende possibile l’esempio con OBS.

**Decisioni operative successive.** Concordare le soglie con R01, reclutare tester solo con autorizzazione, ottenere un via libera per ogni distribuzione. Alla caratterizzazione R00 è seguita una finestra autonoma di due ore per lo sviluppo e le prove locali.

## Criteri di rilascio

| Passaggio | Condizioni minime | Se manca la prova |
| --- | --- | --- |
| Beta di manutenzione | R00–R02, A10, A11. Ripetere le verifiche di base del tag, la sessione silenziosa e dieci cambi fra due uscite con bilanciamento e mute invariati | Conservare la Beta 4 disponibile e descrivere il limite |
| Alpha interna | Confrontare affiancati i risultati di vecchio e nuovo motore senza doppio invio. Profilo v1 recuperabile e input generico funzionante senza definizione | Restare in sola lettura per il nuovo percorso |
| Beta esterna | Q10, U11, U12 e U13. Autorizzazione alla distribuzione. Primo volume e mute entro due minuti con preset o cinque senza, secondo il campione U11 | Correggere il primo punto di blocco e ripetere la prova |
| Candidata | Q11. Controller e PC distinti, shell e modalità dichiarate, migrazione e rollback verificati. Congelare codice, contratto dati e dipendenze | Ridurre esplicitamente le dichiarazioni di compatibilità o riprovare |
| Stabile 1.0 Windows | X10 superata su Windows, Linux e macOS per la revisione candidata. Tutti i criteri P0 e P1 del perimetro approvato. Zero difetti aperti su volume inatteso, destinazioni errate, perdita dati, tasti trattenuti e arresti bloccanti. Installer e ZIP collaudati, politica di firma verificata e consenso al rilascio | Restare candidata. Ripetere le verifiche dopo ogni nuova build |
| Nuovo host o hardware | Stesso corpus portabile, permessi, prove native e fisiche per le funzioni dichiarate, manuale e responsabile di supporto | Etichettare il livello provato o ritirare la dichiarazione |

**Consegna.** Mantenere i tag SemVer e identificare le prerelease. Non assegnare un numero definitivo prima di valutare incompatibilità del formato. Compilare da checkout pulito, fissare versioni degli strumenti, registrare origine e licenze delle dipendenze. Preparare una sola volta gli eseguibili, applicare la politica di firma concordata e verificare i file finali. Generare installer e ZIP dagli stessi binari e pubblicare un hash SHA-256 per ciascun pacchetto. Pubblicare requisiti, lingua, piattaforme effettive, limitazioni, guida rapida IT/EN, changelog, recupero, rimozione e controlli di integrità. Verificare anche le due copie scaricate.

**Aggiornamento e rimozione.** Nessun controllo di rete indispensabile all’avvio. Prima di aggiornare creare una copia completa e arrestare il runtime in modo controllato. In caso di errore riaprire la versione e la revisione dati precedenti insieme. Provare interruzione, riparazione e disinstallazione dell’installer con account standard. Per lo ZIP aggiornare i binari separatamente dai dati. Proporre importazione esplicita con anteprima e backup quando si passa da un formato all’altro. Pulire avvio automatico e collegamenti. Offrire conservazione o cancellazione esplicita dei dati. Se emerge un problema grave, sospendere la distribuzione, avvisare nella pagina di rilascio e indicare il ritorno all’ultima versione verificata.

**Assistenza.** Usare i modelli esistenti per [problema](https://github.com/Craffo/MiVol/blob/4cbe506f3a6edd559fed636d93c5133953fc2ed1/.github/ISSUE_TEMPLATE/bug.md) e [controller](https://github.com/Craffo/MiVol/blob/4cbe506f3a6edd559fed636d93c5133953fc2ed1/.github/ISSUE_TEMPLATE/controller.md) dalla [pagina delle segnalazioni](https://github.com/Craffo/MiVol/issues/new/choose). Chiedere versione, build OS, modalità, uscita, primo passo fallito, risultato manuale e riproducibilità. Oscurare nomi privati, seriali, percorsi, app estranee e payload. Trasformare i casi riproducibili in tracce di regressione prima della chiusura.

## Risultati e prove del mixer

**A10 completata sul banco.** Il fader conserva il 20% in tutte le 160 ripetizioni, senza alzare i vecchi canali. Il guadagno viene applicato alle nuove sessioni disponibili. Una scrittura respinta su una sessione in arrivo è segnalata e ritentata, senza riscrivere quella già regolata. Il cambio di uscita non richiama più il ripristino esplicito. Gli output non più predefiniti possono conservare l’attenuazione. I test sintetici usano il percorso audio effettivo e due layer MC con valori MIDI discreti. La verifica hardware resta separata.

**Canali multipli.** In `tests/MultichannelTests.cs` una sequenza di 2.048 movimenti attraversa tutti i 128 valori su entrambi i layer. Si alternano gruppi da 1, 2, 6 e 8 canali, con intervalli senza uscita, nomi di sessione uguali e almeno un canale a zero nei gruppi multicanale. I controlli prima e dopo ciascun gesto verificano la scala dei canali attivi e l’invarianza delle altre uscite. Alterare il sesto canale in una copia isolata ha fatto fallire la prova.

Il comando `./build.ps1 -Test` esegue le regressioni. Per leggere le sequenze dettagliate usare `.\bin\MiVol.SessionTests.exe --r00`. Il checkpoint storico `c5275b1` conserva la versione dello stesso comando che riproduce il problema iniziale.

### R01 · Prestazioni del master software

**Local.2 · Risultati sintetici.** A 1.000 gesti/s con 32 sessioni, il 95% dei movimenti impiega al massimo 0,0096 ms nella replica mediana. La Beta 4 richiede 0,0070 ms. Il percorso aggiornato impiega più tempo per ogni movimento. La prima attenuazione e il ritorno al 100% beneficiano invece del salvataggio comune delle basi.

| Tempo del chiamante | Confronto · p95 | Local.2 · p95 | Massimo local.2 |
| --- | ---: | ---: | ---: |
| Gesto in memoria · 32 sessioni | Beta 4 · 0,0070 ms | 0,0096 ms | 1,3508 ms |
| Prima attenuazione su disco | Beta 4 · 120,8713 ms | 1,1486 ms | 1,6477 ms |
| Ritorno al 100% su disco | Beta 4 · 170,2077 ms | 0,3675 ms | 0,4561 ms |
| Scansione periodica su disco | A11 sincrona · 258,0688 ms | 0,1279 ms | 0,2502 ms |

Ogni valore p95 è la mediana delle tre repliche. Massimo su tutte e tre. La scansione periodica ora restituisce il controllo mentre la scrittura può essere ancora in corso. L’intervallo dei tre p95 è 0,1262–0,1415 ms nella local.2 e 9,7025–611,3395 ms in A11. Le sessioni su disco operano a 50 movimenti/s. Per le prime attenuazioni e i ripristini ci sono solo 10 campioni per replica. Il p95 per ciascuna coincide con il massimo della replica.

Nel caso in memoria a 1.000 gesti/s e 32 sessioni il processo di prova local.2 ha usato il 0,0482% della CPU totale e 22,43 MiB privati. Il banco copre 1.687.500 gesti per revisione, quattro revisioni e due confronti separati su disco. I processi hanno condiviso la macchina. I risultati misurano il codice con canali simulati e non forniscono la latenza hardware o i consumi dell’app nell’area di notifica.

**Avvio del processo di prova.** Ripetendo il confronto in 20 coppie ad ordine alternato, il tempo mediano dalla chiamata di PowerShell alla prima azione sintetica passa da 41,03 a 47,95 ms. Verificare l’avvio del mixer reale prima della prossima distribuzione.

**Budget proposti sullo stesso PC.** Con 32 sessioni a 1.000 gesti/s, approfondire se il p95 in memoria supera 0,020 ms, la CPU supera 0,10% o la memoria privata supera 32 MiB. Sono soglie di indagine con margine sul costo del banco e sulla dispersione. Per il salvataggio periodico, approfondire oltre 1 ms di p95 sul chiamante e segnalare ogni attesa oltre 16 ms alle transizioni. Ripetere tre volte senza altri banchi, invertendo l’ordine. Fermarsi per scritture errate, perdita di gesti o crescita non limitata, anche sotto soglia.

**Riproduzione e limiti.** Ambiente, variabilità, avvii, tempi per fase, contatori e prove mancanti sono in `docs/R01.md`. Protocollo e comandi in `tests/bench/README.md`. Il banco si esegue a parte. Restano da misurare la coda UI, i driver, l’editor, i LED, il tray e le prove di durata di 8 e 72 ore.

### R00 · Situazione prima della correzione

**R00 completata.** Nel cambio simulato da cuffie a casse, Master app passa dal 20% al 100% durante il ripristino della vecchia uscita. Il difetto è riproducibile nel codice della Beta 4. A10 conserva il test come regressione.

### Risultati sul banco isolato

Sono state eseguite otto tracce in due ordini di inserimento delle sessioni, dieci volte ciascuna. Le 160 esecuzioni di Audio.TakeOver hanno dato risultati ripetibili. In 100 casi su 160 il guadagno finale si è discostato dal 20% richiesto. Sono casi sintetici scelti per isolare i rami del codice. Il conteggio non stima la frequenza su un PC reale.

| Traccia · 20 esecuzioni ciascuna | Guadagno finale | Osservazione |
| --- | --- | --- |
| Same · A → A | 20% | Nessuna riscrittura su canali già attenuati |
| SameLate · nuova sessione su A | 20% | Una sola scrittura per la sessione tardiva |
| Direct · A → B | 100% | La sessione ancora attiva su A risale da 6% e 12% a 30% e 60%. Zero scritture su B |
| GapReturn · A → nessuna → B → A | 100% | La perdita avviene già alla scomparsa di A e persiste al ritorno |
| Late · B inizialmente senza sessioni | 100% | Le sessioni apparse dopo il cambio restano al livello di base |
| Partial · una scrittura su A fallisce | 100% | Basta il successo sull’altra sessione. L’errore resta visibile e B non viene attenuata |
| Failed · entrambe le scritture su A falliscono | 20% | Il guadagno resta al 20% e B viene attenuata. Il successivo Set cancella l’errore |
| FailedGap · fallimento totale, poi nessuna uscita → B | 100% | Il 20% sopravvive alla rimozione di A. Al ritorno di B, Restore sulla collezione vuota imposta il guadagno a 1 |

**Prima divergenza.** Nel caso Direct, [Audio.TakeOver](https://github.com/Craffo/MiVol/blob/4cbe506f3a6edd559fed636d93c5133953fc2ed1/src/Audio.cs#L83-L88) passa lo stesso oggetto SoftMaster alla nuova uscita. [Restore](https://github.com/Craffo/MiVol/blob/4cbe506f3a6edd559fed636d93c5133953fc2ed1/src/SoftMaster.cs#L122-L128) chiama Set sui vecchi canali con valore 1. La prima scrittura rialza i canali su A. Poi [Set aggiorna Gain](https://github.com/Craffo/MiVol/blob/4cbe506f3a6edd559fed636d93c5133953fc2ed1/src/SoftMaster.cs#L95-L102) anche dopo un successo parziale o con zero canali. Follow trova Gain uguale a 1 e non scrive su B. Il 100% riguarda il moltiplicatore di Master app. Il banco non misura il volume fisico delle cuffie.

**Metodo.** Due sessioni simulate per uscita, una muta, valori stereo iniziali 30% e 60%. B era stata usata al 50% e ripristinata alla chiusura precedente. Al 20% i canali attesi sono 6% e 12%. Tolleranza assoluta 0,000001 sulla scala 0–1 per gli arrotondamenti float. Bilanciamento e mute invariati nelle simulazioni. A e B indicano le uscite audio, non i layer MIDI.

Il test usa l’implementazione originale di TakeOver su oggetti in memoria. Per localizzare la divergenza, una seconda esecuzione indipendente richiama i singoli metodi Restore e Follow e ne annota ingresso e uscita. Per ogni traccia confronta tentativi di scrittura, errori e stato con il percorso reale. Il banco non chiama Refresh, non apre dispositivi e non usa il file di recupero. Restano da verificare driver, persistenza su disco e comportamento acustico.

### Riproduzione

Usare il codice di prodotto del tag `v0.6.1-beta.4` con `tests/OutputChangeTests.cs` e il comando `--r00` in `tests/Tests.cs` di questo checkpoint. Da una copia di lavoro separata su Windows x64, con .NET Framework 4.8 e PowerShell 7, eseguire dalla radice del progetto.

~~~powershell
.\build.ps1 -Test
.\bin\MiVol.SessionTests.exe --r00 > trace.txt
if ($LASTEXITCODE -ne 0) { throw 'R00' }
Get-Content trace.txt -Tail 1
~~~

Verificato su Windows build 26300. I 1.081 controlli di base sono passati. Una compilazione da archivio del tag con i soli file di test aggiornati e una da copia del workspace hanno prodotto tracce identiche. Il file riporta ogni sequenza una volta dopo aver confrontato dieci ripetizioni. Il risultato OK conferma la riproduzione del difetto della Beta 4. Quando si implementerà A10, gli attesi dovranno diventare quelli di D2.

**Checkpoint storico R00.** La caratterizzazione iniziale non modificava l’audio o i sorgenti di prodotto. A10 ha successivamente reso obbligatoria la verifica di D2 nella suite standard. Il parametro `--r00` abilita la traccia dettagliata.

### Protocollo eseguito per R00

| Passo | Azione circoscritta |
| --- | --- |
| 1 · Leggere | Ultimo checkpoint, R00, K01, D2 e stato Git. Confermare la revisione di partenza e conservare modifiche estranee |
| 2 · Selezionare | R00 soltanto. Verificare che prova e revisione rientrino nel tempo disponibile |
| 3 · Ispezionare | [Audio.TakeOver](https://github.com/Craffo/MiVol/blob/4cbe506f3a6edd559fed636d93c5133953fc2ed1/src/Audio.cs#L83-L88), [SoftMaster.Set, Follow e Restore](https://github.com/Craffo/MiVol/blob/4cbe506f3a6edd559fed636d93c5133953fc2ed1/src/SoftMaster.cs#L64-L128), [test di bilanciamento](https://github.com/Craffo/MiVol/blob/4cbe506f3a6edd559fed636d93c5133953fc2ed1/tests/Tests.cs#L45-L47) e comando di build |
| 4 · Pianificare | Uscita A → A come controllo, A → B, A → nessuna → B → A. Simulare cuffie A e casse B usate in precedenza al 50%. Confrontare il comportamento osservato con D2 approvata |
| 5 · Preparare | Solo un test di caratterizzazione in ambiente isolato. Due sessioni simulate, una muta, canali 30% e 60%, guadagno 20%. Niente scritture sul mixer reale. Se serve cambiare codice di produzione per il test, registrare la dipendenza e fermarsi |
| 6 · Provare | Attesi Master app al 20%, canali al 6% e 12% e mute intatto. Registrare ogni scrittura e il guadagno prima e dopo Restore e Follow per individuare anche aumenti transitori. Includere vecchia uscita ancora attiva, errore parziale, sessione tardiva e ordine inverso. Dieci cicli per traccia, tolleranza del test motivata |
| 7 · Riesaminare | Identificare la prima divergenza o smentire l’ipotesi. Verificare che il banco non copi la logica che dovrebbe testare |
| 8 · Documentare | Annotare atteso, osservato, limiti, comando, revisione e dati sintetici. Nessuna certificazione hardware |
| 9 · Salvare | Aggiornare questa scheda con esito, prove, problemi, rollback, eventuali scostamenti da D2 e prossima scheda candidata |
| 10 · Fermarsi | Nessuna correzione, nuova milestone o pubblicazione automatica |

**Protocollo per le finestre successive.** Ripetere la sequenza con una sola scheda. Leggere solo il contesto cambiato e i file pertinenti. Al passo 5 implementare esclusivamente il perimetro autorizzato. Motivare ogni dipendenza aggiuntiva. Se manca tempo, scegliere prima una prova più piccola e autonoma o chiudere con un checkpoint coerente. Non lasciare percorsi a metà attivi.

### A11 · Recupero con sessioni simulate

Prima della modifica, il test falliva al riavvio senza sessioni visibili. Ora la scansione riprova al ritorno delle app. La chiave combina uscita, ID logico e [istanza della sessione](https://learn.microsoft.com/en-us/windows/win32/api/audiopolicy/nf-audiopolicy-iaudiosessioncontrol2-getsessioninstanceidentifier). Con due istanze non identificabili in modo univoco, MiVOL conserva i dati senza intervenire sulla sessione dubbia.

Il registro v2 conserva la base prima della prima scrittura e raggruppa le variazioni successive fino alla scansione. Se un arresto interrompe questa finestra e i valori divergono, MiVOL evita il recupero automatico della sessione. Il test copre anche il passaggio dal vecchio file con salvataggio della copia v1, la rimozione dei dati risolti e sei esempi di file danneggiati o incompatibili.

**Verifica dello zero.** Con una base di 0,00004 e 0,00008 la tolleranza di lettura poteva lasciare un piccolo segnale con il fader a zero. Il test di regressione ha riprodotto il difetto. Ora lo zero richiede una corrispondenza esatta. Un azzeramento esterno successivo a un guadagno molto basso resta intatto anche al riavvio e al ripristino. La tolleranza ordinaria rimane sui livelli diversi da zero.

**Correzione emersa in R01.** Nella prima prova su disco con 32 sessioni la scansione periodica di A11 ha toccato 4,66 s. Ora un solo salvataggio periodico può essere attivo. Riceve una copia dei dati senza riferimenti audio. Durante una scrittura lunga, i movimenti aggiornano lo stato più recente per la scansione successiva. Le nuove basi, il ritorno al 100% e l’uscita attendono ancora il disco per garantire l’ordine. Le prove bloccano lo scrittore durante 128 movimenti, una nuova sessione e l’uscita. Iniettano anche un errore temporaneo, verificando l’avviso e il recupero.

**Checkpoint Beta 5.** R00, R01, R02, A10 e A11 concluse sul banco. La sessione silenziosa e i test desktop sono passati su Windows con una sola uscita. Per questa pre-release è stata autorizzata la distribuzione ai tester con la prova dei dieci cambi tra due uscite fisiche ancora aperta. La Beta 4 rimane disponibile. Questo non chiude K01 sul campo né cambia i criteri per la stabile. Il registro v2 deve restare separato dalla copia v1 in caso di ritorno alla Beta 4. La prossima scheda del motore è M10, da verificare su Windows, Linux e macOS.
