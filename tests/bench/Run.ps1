# Run from a disposable checkout, with a different output path for each run.
# For the reference, copy tests/bench into a checkout of v0.6.1-beta.4.
param(
    [Parameter(Mandatory=$true)][string]$OutputPath,
    [Parameter(Mandatory=$true)][string]$Revision,
    [switch]$Quick,
    [int]$Warmup=60,
    [int]$PhaseSeconds=150
)
$ErrorActionPreference='Stop'
if ($Quick) { $Warmup=1; $PhaseSeconds=1 }
if ($Warmup -lt 1 -or $PhaseSeconds -lt 1) { throw 'Expected positive durations' }
$out=(New-Item -ItemType Directory -Path $OutputPath).FullName
$compiler=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$exe=Join-Path $out 'FaderBench.exe'
$sources=Get-ChildItem -LiteralPath (Join-Path $root 'src') -Filter '*.cs' -File | Sort-Object Name
if (Test-Path (Join-Path $root 'engine/Cargo.toml')) {
    & (Join-Path $root 'build.ps1')
    Copy-Item (Join-Path $root 'bin/mivol_engine.dll') $out
}
$bench=Join-Path $PSScriptRoot 'FaderBench.cs'
& $compiler /nologo /codepage:65001 /optimize+ /platform:x64 /warnaserror+ /r:System.Web.Extensions.dll /main:MiVol.FaderBench /target:exe "/out:$exe" $sources.FullName $bench
if ($LASTEXITCODE) {throw 'Build failed'}
$manifest=[ordered]@{
    revision=$Revision; start=[DateTime]::UtcNow.ToString('o')
    windows=[Environment]::OSVersion.Version.ToString()
    cpu=(Get-CimInstance Win32_Processor | Select-Object -First 1).Name.Trim()
    logical_processors=[Environment]::ProcessorCount
    compiler=(Get-Item $compiler).VersionInfo.FileVersion
    clock=[Diagnostics.Stopwatch]::Frequency; warmup=$Warmup; phase_seconds=$PhaseSeconds
    benchmark_sha256=(Get-FileHash $bench).Hash
    source_files=@($sources | ForEach-Object {[ordered]@{name=$_.Name; sha256=(Get-FileHash $_.FullName).Hash}})
}
$manifest | ConvertTo-Json -Depth 4 | Set-Content -Encoding UTF8 (Join-Path $out 'manifest.json')
$startup=Join-Path $out 'launch.csv'
'index,first_action_ticks' | Set-Content $startup -Encoding Ascii
foreach($i in 1..20) {
    $begin=[Diagnostics.Stopwatch]::GetTimestamp()
    $end=& $exe --first
    if($LASTEXITCODE -or !$end) {throw 'Launch failed'}
    "$i,$([long]$end-$begin)" | Add-Content $startup -Encoding Ascii
}
foreach($rep in 1..3) {
    foreach ($index in 0..2) {
        $n=@(1,8,32)[($index+$rep-1)%3]
        $prefix=Join-Path $out "r$rep-s$n"
        $now=[DateTime]::UtcNow.ToString('o')
        "$now BEGIN r$rep-s$n" | Tee-Object -Append -FilePath (Join-Path $out 'progress.log')
        & $exe $n $Warmup $PhaseSeconds $prefix
        if ($LASTEXITCODE) {throw "Benchmark failed on r$rep-s$n"}
    }
}
"$([DateTime]::UtcNow.ToString('o')) DONE" | Tee-Object -Append -FilePath (Join-Path $out 'progress.log')
