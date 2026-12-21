# Run against two clean exports, each already measured by Run.ps1.
param(
    [Parameter(Mandatory=$true)][string]$Reference,
    [Parameter(Mandatory=$true)][string]$Candidate,
    [Parameter(Mandatory=$true)][string]$OutputPath,
    [switch]$Quick
)
$ErrorActionPreference='Stop'
$root=(New-Item -ItemType Directory -Path $OutputPath).FullName
$compiler=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$bench=Join-Path $PSScriptRoot 'JournalBench.cs'
$duration=600
$warm=60
if($Quick){$warm=1; $duration=1}
$manifest=[ordered]@{
    start=[DateTime]::UtcNow.ToString('o')
    benchmark_sha256=(Get-FileHash $bench).Hash
    warmup=$warm; seconds=$duration
}
foreach($name in 'base','candidate') {
    $path=if($name -eq 'base'){$Reference}else{$Candidate}
    $description=Get-Content -Raw -LiteralPath (Join-Path $path 'manifest.json') | ConvertFrom-Json
    $manifest[$name]=$description.revision
    $src=Join-Path (Split-Path (Resolve-Path -LiteralPath $path).Path -Parent) 'src'
    $sources=Get-ChildItem -File -LiteralPath $src -Filter '*.cs' | Sort-Object Name
    if($sources.Count -ne $description.source_files.Count){throw 'Source list changed'}
    for($i=0;$i -lt $sources.Count;$i++){
        if((Get-FileHash -LiteralPath $sources[$i].FullName).Hash -ne $description.source_files[$i].sha256) {
            throw 'Source digest mismatch'
        }
    }
    $define=if($name -eq 'base'){'/define:JOURNAL_V1'}else{'/define:JOURNAL_V2'}
    $exe=Join-Path $root "$name.exe"
    & $compiler /nologo /codepage:65001 /optimize+ /platform:x64 /warnaserror+ /r:System.Web.Extensions.dll $define /main:MiVol.JournalBench /target:exe "/out:$exe" $sources.FullName $bench
    if($LASTEXITCODE){throw 'Journal build failed'}
}
$manifest | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $root 'manifest.json') -Encoding UTF8
$log=Join-Path $root 'progress.log'
foreach($rep in 1..3) {
    $order=if($rep -eq 2){'candidate','base'}else{'base','candidate'}
    foreach($name in $order) {
        "$([DateTime]::UtcNow.ToString('o')) BEGIN r$rep-$name" | Tee-Object -Append -FilePath $log
        & (Join-Path $root "$name.exe") (Join-Path $root "r$rep-$name") $warm $duration
        if($LASTEXITCODE){throw 'Journal benchmark failed'}
    }
}
"$([DateTime]::UtcNow.ToString('o')) DONE" | Tee-Object -Append -FilePath $log
