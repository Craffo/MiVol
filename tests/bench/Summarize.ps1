# Summarize completed FaderBench runs without expanding per-tick histograms.
param([Parameter(Mandatory=$true)][string]$RunPath)
$ErrorActionPreference='Stop'
$root=(Resolve-Path -LiteralPath $RunPath).Path
$log=@(Get-Content -LiteralPath (Join-Path $root 'progress.log'))
if ($log.Count -ne 10 -or $log[-1] -notmatch ' DONE$') {
    throw 'Incomplete run. Wait for all nine samples before computing quantiles.'
}
$m=Get-Content -LiteralPath (Join-Path $root 'manifest.json') -Raw | ConvertFrom-Json
if($m.clock -le 0 -or $m.logical_processors -le 0 -or $m.phase_seconds -lt 1 -or $m.warmup -lt 1) {
    throw 'Invalid measurement metadata'
}
function Get-WeightedTick([object[]]$Series,[long]$Count,[double]$Fraction) {
    $rank=[math]::Ceiling($Count*$Fraction)
    $seen=0L
    foreach($row in $Series) {
        $seen+=[long]$row.events
        if($seen -ge $rank) {return [long]$row.ticks}
    }
    throw 'Missing histogram observations'
}
function Get-Microseconds([object[]]$Series,[long]$Count,[double]$Fraction) {
    $tick=Get-WeightedTick -Series $Series -Count $Count -Fraction $Fraction
    return [math]::Round(1000000.0*$tick/$m.clock,3)
}
$launch=@(Import-Csv -LiteralPath (Join-Path $root 'launch.csv'))
if($launch.Count -ne 20 -or ($launch.index -join ',') -ne ((1..20) -join ',') -or
   @($launch|Where-Object {[long]$_.first_action_ticks -le 0}).Count) {
    throw 'Incomplete startup sample'
}
$times=@($launch | ForEach-Object {[long]$_.first_action_ticks*1000.0/$m.clock} | Sort-Object)
[pscustomobject]@{
    revision=$m.revision;count=20;min_ms=$times[0];median_ms=$times[9];p95_ms=$times[18]
    p99_ms=$times[19];max_ms=$times[19];jitter_ms=$times[18]-$times[9]
} | Export-Csv -NoTypeInformation -Encoding UTF8 -LiteralPath (Join-Path $root 'startup.csv')
$values=foreach($n in 1,8,32) {
    foreach ($rep in 1..3) {
        $prefix=Join-Path $root "r$rep-s$n"
        $data=@(Import-Csv -LiteralPath "$prefix-metrics.csv")
        $histogram=@(Import-Csv -LiteralPath "$prefix-ticks.csv")
        if($data.Count -ne 4 -or @($histogram|Where-Object {
            $_.phase -notin '1','2','3' -or $_.events -notmatch '^[1-9][0-9]*$' -or $_.ticks -notmatch '^[0-9]+$'
        }).Count) { throw "Invalid sample $prefix" }
        foreach($phase in 0..3) {
            $row=$data[$phase]
            $events=[long]$row.events
            $rate=@(0,50,200,1000)[$phase]
            if([long]$row.frequency -ne $m.clock -or [int]$row.phase -ne $phase -or
                [int]$row.rate -ne $rate -or $events -ne $rate*$m.phase_seconds -or [double]$row.seconds -lt ($m.phase_seconds-0.01) -or
                [double]$row.cpu_ms -lt 0 -or [long]$row.private_bytes -lt 1 -or [long]$row.working_bytes -lt 1) {
                throw "Unexpected load $prefix phase $phase"
            }
            $median=$p95=$p99=$maximum=$jitter=$null
            if($events) {
                $series=@($histogram|Where-Object {[int]$_.phase -eq $phase}|Sort-Object {[long]$_.ticks})
                $count=($series|Measure-Object -Property events -Sum).Sum
                if($events -ne $count) {throw "Mismatch $prefix phase $phase, $count of $events events"}
                $median=Get-Microseconds $series $events 0.50
                $p95=Get-Microseconds $series $events 0.95
                $p99=Get-Microseconds $series $events 0.99
                $maximum=Get-Microseconds $series $events 1
                $jitter=[math]::Round($p95-$median,3)
            }
            [pscustomobject][ordered]@{
                revision=$m.revision;rep=$rep;sessions=$n;rate=$rate;events=$events
                seconds=[double]$row.seconds;events_s=[math]::Round($events/[double]$row.seconds,2)
                median_us=$median;p95_us=$p95;p99_us=$p99;max_us=$maximum;jitter_us=$jitter
                cpu_percent=[math]::Round([double]$row.cpu_ms/(10.0*[double]$row.seconds*[int]$m.logical_processors),6)
                private_mib=[math]::Round([double]$row.private_bytes/1MB,3)
                working_mib=[math]::Round([double]$row.working_bytes/1MB,3)
                handles=[int]$row.handles;gc0=[int]$row.gc0;gc1=[int]$row.gc1;gc2=[int]$row.gc2
            }
        }
    }
}
$values | Export-Csv -NoTypeInformation -Encoding UTF8 -LiteralPath (Join-Path $root 'samples.csv')
$values | Group-Object sessions,rate | ForEach-Object {
    $rows=$_.Group
    $p95=$rows.p95_us | Sort-Object
    [pscustomobject]@{
        sessions=$rows[0].sessions; rate=$rows[0].rate; events=($rows.events|Measure-Object -Sum).Sum
        median_p95_us=$(if($rows[0].rate){$p95[1]})
        median_us=$(if($rows[0].rate){($rows.median_us|Sort-Object)[1]})
        p99_us=$(if($rows[0].rate){($rows.p99_us|Sort-Object)[1]})
        jitter_us=$(if($rows[0].rate){($rows.jitter_us|Sort-Object)[1]})
        max_us=$(if($rows[0].rate){($rows.max_us|Sort-Object)[2]})
        min_p95_us=$(if($rows[0].rate){$p95[0]})
        max_p95_us=$(if($rows[0].rate){$p95[2]})
        cpu_percent=($rows.cpu_percent|Sort-Object)[1]
        private_mib=($rows.private_mib|Sort-Object)[1]
        working_mib=($rows.working_mib|Sort-Object)[1]
        events_s=($rows.events_s|Sort-Object)[1]
    }
}
