# R01 · Banco del master software

Prova facoltativa per Windows x64 con .NET Framework 4.8, verificata con PowerShell 7.
Compila gli stessi sorgenti della build ottimizzata con un punto d’ingresso
di prova. Non apre finestre, porte MIDI, sessioni audio o profili personali.
Usa cartelle nuove su un disco locale. I file grezzi restano lì.

## Riproduzione

Dalla radice del repository esporta le revisioni da confrontare. Per la prima
misura la candidata è `f6f0322`. Ripeti con `0d0f984` per la versione local.2.
Il riferimento usa il formato v1 e la candidata il v2.

```powershell
$ErrorActionPreference = 'Stop'
$root = Join-Path $env:TEMP ('MiVol-R01-' + [guid]::NewGuid().ToString('N'))
$versions = [ordered]@{ base = 'v0.6.1-beta.4'; candidate = 'f6f0322' }
foreach ($key in $versions.Keys) {
    $dir = New-Item -ItemType Directory -Path (Join-Path $root $key)
    $export = Join-Path $dir.FullName 'src.zip'
    git archive --format=zip -o $export $versions[$key] src
    if ($LASTEXITCODE) {throw 'git archive failed'}
    Expand-Archive -LiteralPath $export -DestinationPath $dir.FullName
    Copy-Item -LiteralPath 'tests' -Destination $dir.FullName -Recurse
    & (Join-Path $dir.FullName 'tests\bench\Run.ps1') -OutputPath (Join-Path $dir.FullName 'full') -Revision $versions[$key]
}
$base = Join-Path $root 'base\full'
$next = Join-Path $root 'candidate\full'
$io = Join-Path $root 'journal'
.\tests\bench\Run-Journal.ps1 -Reference $base -Candidate $next -OutputPath $io
.\tests\bench\Summarize.ps1 -RunPath $base | Format-Table
.\tests\bench\Summarize.ps1 -RunPath $next | Format-Table
.\tests\bench\Summarize-Journal.ps1 -RunPath $io | Format-Table
.\tests\bench\Compare-Launch.ps1 -Reference $base -Candidate $next -OutputPath (Join-Path $root 'paired-launch.csv')
```

Per una prova di funzionamento aggiungi `-Quick` alle due invocazioni di
`Run` e `Run-Journal`. Le fasi da un secondo servono a verificare il banco.
Con i tempi predefiniti la sequenza sopra richiede circa 264 minuti.
La prima raccolta locale ha sovrapposto i due processi del fader e il banco
del registro. Per ridurre le interferenze si consiglia la sequenza riportata
qui e di ripetere a ordine inverso. Annota piano energetico, alimentazione,
versione del runtime e altri carichi oltre al manifesto automatico.

## Cosa misura

* **FaderBench** esegue venti nuovi processi. Il tempo include il lancio da
  PowerShell e termina dopo la verifica del primo gesto sintetico. Seguono
  tre ripetizioni per 1, 8 e 32 sessioni stereo, ruotando l’ordine. Ogni
  processo esegue 60 secondi di riscaldamento e quattro fasi da 150 secondi
  a 0, 50, 200 e 1.000 gesti/s. I gesti arrivano a gruppi ogni 100 ms.
  L’intervallo misurato va da `Packet.Decode` al ritorno di `Audio.Write`,
  inclusi mapping, pickup e verifica interna dei canali in memoria.
  I layer si alternano. Il valore MIDI va da 0 a 126. Il test esclude
  il rilascio del master al 100%, il disco e l’attesa del gruppo successivo.
  Ogni evento è verificato prima di avanzare. Il tempo CPU include le verifiche.
* **JournalBench** usa le stesse revisioni, controllate con gli hash dei sorgenti.
  Esegue tre coppie, invertendo la seconda. Ogni processo usa 32 sessioni,
  60 secondi di riscaldamento e 600 secondi a 50 movimenti/s. Ogni secondo
  richiama `Follow`. Ogni minuto torna al 100% e riparte al 20%. Cronometra
  separatamente `move`, `scan`, `unity` e `attach`. Si scrive un registro
  temporaneo reale. Nella local.2 `scan` misura il ritorno al chiamante.
  La scrittura può risultare ancora in corso. Il ritorno al 100% comprende
  le attese per il salvataggio precedente. La chiusura non è cronometrata.
  Il passaggio al 100% riattiva le basi sintetiche.
  Non è una riconnessione USB. Le coppie di letture del clock a vuoto
  (`empty`) stimano il costo del timer e rimangono nei risultati.
* **Riepiloghi**. I due script convalidano la conclusione della prova,
  i conteggi e le frequenze e salvano `samples.csv` per ogni ripetizione.
  Il primo salva anche `startup.csv`. Percentile di rango superiore,
  indice da 1 pari a ceil(p × N). Jitter pari a p95 meno mediana. Le
  tabelle a video usano la mediana delle tre statistiche e il massimo
  assoluto per `max_us`. Gli intervalli min e max del p95 descrivono
  la dispersione fra ripetizioni. Unità in microsecondi, avvio in ms.
  CPU in percentuale dell’intera macchina, memoria privata e insieme di
  lavoro a fine fase in MiB. I valori `run_*` del registro sono relativi
  all’intero processo e vanno contati una volta per ripetizione. Una CPU
  pari a zero può dipendere dalla risoluzione del contatore.

Un fallimento interrompe la prova. Conserva manifesto, log e CSV per la
diagnosi. Non distribuire eseguibili della prova o dati personali. I test
non quantificano apertura della porta, coda UI, latenza acustica, LED,
scansione COM, tenuta prolungata o capacità massima del controller.
