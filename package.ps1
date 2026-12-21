param([string]$Version = '0.6.0-beta.3')
$ErrorActionPreference = 'Stop'
if($Version -notmatch '^\d+\.\d+\.\d+(-[a-z]+\.\d+)?$'){ throw 'Invalid version' }
Push-Location $PSScriptRoot
try {
    & .\build.ps1 -Test
    $exe = Get-Item -LiteralPath 'bin\MiVol.exe'
    if($exe.VersionInfo.FileVersion -ne (($Version -split '-')[0]+'.0')){throw 'Version mismatch'}
    $name = "MiVol-$Version-win-x64"
    $dir = New-Item -ItemType Directory -Force -Path "dist\$name"
    $zip = Join-Path $dir.Parent.FullName "$name.zip"
    Copy-Item -LiteralPath $exe.FullName, 'LICENSE', 'docs\QUICKSTART.md' -Destination $dir.FullName -Force
    $launcher = Join-Path $dir.FullName 'Prova MIDI.cmd'
    [IO.File]::WriteAllText($launcher, '@start "" "%~dp0MiVol.exe" --monitor' + [Environment]::NewLine, [Text.Encoding]::ASCII)
    Copy-Item -LiteralPath 'docs\LEGGIMI.txt' -Destination $dir.FullName -Force
    $files = 'MiVol.exe','LICENSE','QUICKSTART.md','Prova MIDI.cmd','LEGGIMI.txt' | ForEach-Object {Join-Path $dir.FullName $_}
    Compress-Archive -LiteralPath $files -DestinationPath $zip -Force
    $hash=(Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash.ToLowerInvariant()
    [IO.File]::WriteAllText("$zip.sha256", "$hash  $name.zip"+[Environment]::NewLine, [Text.Encoding]::ASCII)
    Get-Item -LiteralPath $zip,"$zip.sha256" | Select-Object Name,Length
} finally {
    Pop-Location
}
