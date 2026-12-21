# Run after both measurements, using only trusted local FaderBench builds.
param(
    [Parameter(Mandatory=$true)][string]$Reference,
    [Parameter(Mandatory=$true)][string]$Candidate,
    [Parameter(Mandatory=$true)][string]$OutputPath
)
$ErrorActionPreference='Stop'
if(Test-Path -LiteralPath $OutputPath){throw 'Use a fresh output file'}
$builds=@{}
$clock=[Diagnostics.Stopwatch]::Frequency
foreach($role in 'reference','candidate') {
    $dir=if($role -eq 'reference'){$Reference}else{$Candidate}
    $info=Get-Content -Raw -LiteralPath (Join-Path $dir 'manifest.json') | ConvertFrom-Json
    if($info.clock -ne $clock -or $info.benchmark_sha256 -ne (Get-FileHash (Join-Path $PSScriptRoot 'FaderBench.cs')).Hash) {
        throw 'Different benchmark or clock'
    }
    $builds[$role]=@{revision=$info.revision;exe=(Resolve-Path -LiteralPath (Join-Path $dir 'FaderBench.exe')).Path}
}
$results=foreach($pair in 1..20) {
    $order=if($pair%2){'reference','candidate'}else{'candidate','reference'}
    foreach($role in $order) {
        $exe=$builds[$role].exe
        $start=[Diagnostics.Stopwatch]::GetTimestamp()
        $end=& $exe --first
        if($LASTEXITCODE -or [long]$end -le $start){throw 'Invalid startup sample'}
        [pscustomobject]@{
            pair=$pair;role=$role;revision=$builds[$role].revision;clock=$clock
            first_action_ticks=[long]$end-$start
        }
    }
}
$results | Export-Csv -Encoding UTF8 -NoTypeInformation -LiteralPath $OutputPath
$results | Group-Object role | ForEach-Object {
    $ms=@($_.Group | ForEach-Object {1000.0*$_.first_action_ticks/$clock} | Sort-Object)
    [pscustomobject]@{role=$_.Name;median_ms=$ms[9];p95_ms=$ms[18];max_ms=$ms[19]}
}
