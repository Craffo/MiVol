param([Parameter(Mandatory=$true)][string]$RunPath)
$ErrorActionPreference='Stop'
$root=(Resolve-Path -LiteralPath $RunPath).Path
$log=@(Get-Content -LiteralPath (Join-Path $root 'progress.log'))
if($log.Count -ne 7 -or $log[-1] -notmatch ' DONE$'){throw 'Incomplete journal run'}
$m=Get-Content -LiteralPath (Join-Path $root 'manifest.json') -Raw | ConvertFrom-Json
if($m.seconds -lt 1 -or $m.warmup -lt 1){throw 'Invalid durations'}
$cycles=[math]::Ceiling($m.seconds/60)
$expected=[ordered]@{empty=100000;unity=$cycles;attach=$cycles;move=50*$m.seconds;scan=$m.seconds}
$values=foreach($name in 'base','candidate'){
    foreach($rep in 1..3) {
        $prefix=Join-Path $root "r$rep-$name"
        $data=@(Import-Csv -LiteralPath "$prefix-metrics.csv")
        $row=$data[0]
        if($data.Count -ne 1 -or [long]$row.clock -le 0 -or [int]$row.logical_processors -le 0 -or
           [double]$row.seconds -lt ($m.seconds-0.01) -or [long]$row.private_bytes -le 0 -or [double]$row.cpu_ms -lt 0) {
            throw "Malformed metrics $prefix"
        }
        $groups=@{}
        foreach($key in $expected.Keys){ $groups[$key]=New-Object 'System.Collections.Generic.List[long]' }
        $first=$true
        foreach($line in [IO.File]::ReadLines("$prefix-timings.csv")){
            if($first -and $line -eq 'action,ticks'){$first=$false;continue}
            if($line -cnotmatch '^(empty|unity|attach|move|scan),([0-9]+)$'){throw "Malformed observation $prefix"}
            $groups[$Matches[1]].Add([long]$Matches[2])
        }
        foreach($key in $expected.Keys){
            $ticks=$groups[$key]
            $n=$ticks.Count
            if($first -or $n -ne $expected[$key]){throw "Observation count $prefix $key = $n"}
            $ticks.Sort()
            $scale=1000000.0/[long]$row.clock
            $p50=$ticks[([math]::Ceiling($n*.50)-1)]
            $p95=$ticks[([math]::Ceiling($n*.95)-1)]
            $p99=$ticks[([math]::Ceiling($n*.99)-1)]
            [pscustomobject][ordered]@{
                revision=$m.$name;rep=$rep;action=$key;events=$n
                median_us=[math]::Round($p50*$scale,3);p95_us=[math]::Round($p95*$scale,3)
                p99_us=[math]::Round($p99*$scale,3);max_us=[math]::Round($ticks[$n-1]*$scale,3)
                jitter_us=[math]::Round(($p95-$p50)*$scale,3)
                run_cpu_percent=[math]::Round([double]$row.cpu_ms/(10.0*[double]$row.seconds*[int]$row.logical_processors),6)
                run_private_mib=[math]::Round([double]$row.private_bytes/1MB,3)
                run_working_mib=[math]::Round([double]$row.working_bytes/1MB,3)
                run_handles=[int]$row.handles
            }
        }
    }
}
$values | Export-Csv -NoTypeInformation -Encoding UTF8 -LiteralPath (Join-Path $root 'samples.csv')
$values | Group-Object revision,action | ForEach-Object {
    $rows=$_.Group
    $p95=$rows.p95_us | Sort-Object
    [pscustomobject]@{
        revision=$rows[0].revision;action=$rows[0].action;events=($rows.events|Measure-Object -Sum).Sum
        median_us=($rows.median_us|Sort-Object)[1];median_p95_us=$p95[1]
        min_p95_us=$p95[0];max_p95_us=$p95[2];p99_us=($rows.p99_us|Sort-Object)[1]
        max_us=($rows.max_us|Sort-Object)[2];jitter_us=($rows.jitter_us|Sort-Object)[1]
    }
}
