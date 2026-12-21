param([switch]$Test, [switch]$Desktop, [switch]$AudioTest)
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
    if (!(Test-Path -LiteralPath $compiler)) { throw 'Windows x64 with .NET Framework 4.8 required' }
    New-Item -ItemType Directory -Force -Path bin | Out-Null
    if ($Test -or $Desktop -or $AudioTest) {
        & cargo test --locked --manifest-path engine/Cargo.toml
        if ($LASTEXITCODE) { throw 'Engine tests failed' }
    }
    & cargo rustc --locked --release --lib --manifest-path engine/Cargo.toml --target-dir engine/target -- -C target-feature=+crt-static
    if ($LASTEXITCODE) { throw 'Engine build failed' }
    Copy-Item -LiteralPath 'engine/target/release/mivol_engine.dll' -Destination bin -Force
    $flags = @('/nologo','/codepage:65001','/optimize+','/platform:x64','/warnaserror+','/r:System.Web.Extensions.dll','/win32icon:src\MiVol.ico')
    foreach ($profile in Get-ChildItem -LiteralPath profiles -Filter '*.mivol.json' -File | Sort-Object Name) {
        $flags += "/resource:$($profile.FullName),Controllers.$($profile.Name)"
    }
    & $compiler @flags /target:winexe /out:bin\MiVol.exe src\*.cs
    if ($LASTEXITCODE -ne 0) { throw 'Compile failed' }
    if ($Test -or $Desktop -or $AudioTest) {
        & $compiler @flags /target:exe /main:MiVol.Desk /out:bin\MiVol.SessionTests.exe src\*.cs tests\*.cs
        if ($LASTEXITCODE -ne 0) { throw 'Test compile failed' }
        $options = @()
        if ($Desktop) { $options += '--desktop' }
        if ($AudioTest) { $options += '--audio' }
        & .\bin\MiVol.SessionTests.exe @options
        if ($LASTEXITCODE -ne 0) { throw 'Tests failed' }
    }
    Get-Item -LiteralPath bin\MiVol.exe | Select-Object Name, Length
} finally {
    Pop-Location
}
