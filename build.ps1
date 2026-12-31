param([switch]$Test, [switch]$Desktop, [switch]$AudioTest, [switch]$EngineTest, [switch]$StudioProfile)
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
    if (!(Test-Path -LiteralPath $compiler)) { throw 'Windows x64 with .NET Framework 4.8 required' }
    New-Item -ItemType Directory -Force -Path bin | Out-Null
    if ($Test -or $Desktop -or $AudioTest -or $EngineTest) {
        & cargo test --locked --manifest-path engine/Cargo.toml
        if ($LASTEXITCODE) { throw 'Engine tests failed' }
    }
    $target = if ($env:CARGO_TARGET_DIR) { $env:CARGO_TARGET_DIR } else { 'engine/target' }
    $release = Join-Path $target 'release'
    $rust = @('rustc','--locked','--release','--manifest-path','engine/Cargo.toml','--target-dir',$target)
    # Optional local preview uses its own settings, without changing production defaults.
    $features = @()
    if ($StudioProfile) { $features = @('--features','studio-profile') }
    & cargo @rust @features --bin MiVolEngine -- -C target-feature=+crt-static
    if ($LASTEXITCODE) { throw 'Engine build failed' }
    Copy-Item -LiteralPath (Join-Path $release 'MiVolEngine.exe') -Destination bin -Force
    if ($Test -or $Desktop -or $AudioTest -or $EngineTest) {
        & cargo @rust --lib -- -C target-feature=+crt-static
        if ($LASTEXITCODE) { throw 'Reference library build failed' }
        Copy-Item -LiteralPath (Join-Path $release 'mivol_engine.dll') -Destination bin -Force
    }
    if ($Test -or $EngineTest) {
        & cargo @rust --features lab --bin MiVolEngine -- -C target-feature=+crt-static
        if ($LASTEXITCODE) { throw 'Engine lab build failed' }
        Copy-Item -LiteralPath (Join-Path $release 'MiVolEngine.exe') -Destination bin/LabEngine.exe -Force
    }
    $flags = @('/nologo','/codepage:65001','/optimize+','/platform:x64','/warnaserror+','/r:System.Web.Extensions.dll','/win32icon:src\MiVol.ico')
    foreach ($profile in Get-ChildItem -LiteralPath profiles -Filter '*.mivol.json' -File | Sort-Object Name) {
        $flags += "/resource:$($profile.FullName),Controllers.$($profile.Name)"
    }
    if ($StudioProfile) { $flags += "/define:STUDIO_PROFILE" }
    & $compiler @flags /define:EDITOR /target:winexe /out:bin\MiVol.exe src\*.cs
    if ($LASTEXITCODE -ne 0) { throw 'Compile failed' }
    if ($Test -or $Desktop -or $AudioTest -or $EngineTest) {
        & $compiler @flags /target:exe /main:MiVol.Desk /out:bin\MiVol.SessionTests.exe src\*.cs tests\*.cs
        if ($LASTEXITCODE -ne 0) { throw 'Test compile failed' }
        $options = @()
        if ($EngineTest) { $options += '--engine-test' }
        elseif ($Test) { $options += '--pipe-test' }
        if ($Desktop) { $options += '--desktop' }
        if ($AudioTest) { $options += '--audio' }
        & .\bin\MiVol.SessionTests.exe @options
        if ($LASTEXITCODE -ne 0) { throw 'Tests failed' }
    }
    Get-Item -LiteralPath bin\MiVol.exe | Select-Object Name, Length
} finally {
    Pop-Location
}
