param([string]$Version = '0.9.0-preview.1')
$ErrorActionPreference = 'Stop'
if($Version -notmatch '^\d+\.\d+\.\d+(-[a-z]+\.\d+)?$'){ throw 'Invalid version' }
Push-Location $PSScriptRoot
try {
    & .\build.ps1 -Test
    $exe = Get-Item -LiteralPath 'bin\MiVol.exe'
    if($exe.VersionInfo.FileVersion -ne (($Version -split '-')[0]+'.0')){throw 'Version mismatch'}
    if($exe.VersionInfo.ProductVersion -ne $Version){throw 'Prerelease label mismatch'}
    $name = "MiVol-$Version-win-x64"
    $dir = New-Item -ItemType Directory -Force -Path "dist\$name"
    $zip = Join-Path $dir.Parent.FullName "$name.zip"
    Copy-Item -LiteralPath $exe.FullName, 'bin\MiVolEngine.exe', 'LICENSE', 'THIRD_PARTY.txt', 'docs\QUICKSTART.md' -Destination $dir.FullName -Force
    $launcher = Join-Path $dir.FullName 'Prova MIDI.cmd'
    [IO.File]::WriteAllText($launcher, '@start "" "%~dp0MiVol.exe" --monitor' + [Environment]::NewLine, [Text.Encoding]::ASCII)
    $readme = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'docs\LEGGIMI.txt'))
    [IO.File]::WriteAllText((Join-Path $dir.FullName 'LEGGIMI.txt'),$readme.Replace('MiVol  |  Windows',"MiVol $Version  |  Windows"),[Text.Encoding]::UTF8)
    $files = 'MiVol.exe','MiVolEngine.exe','LICENSE','THIRD_PARTY.txt','QUICKSTART.md','Prova MIDI.cmd','LEGGIMI.txt' | ForEach-Object {Join-Path $dir.FullName $_}
    Compress-Archive -LiteralPath $files -DestinationPath $zip -Force
    $hash=(Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash.ToLowerInvariant()
    [IO.File]::WriteAllText("$zip.sha256", "$hash  $name.zip"+[Environment]::NewLine, [Text.Encoding]::ASCII)
    Get-Item -LiteralPath $zip,"$zip.sha256" | Select-Object Name,Length
} finally {
    Pop-Location
}
