# Profile v1 compatibility corpus

These files contain synthetic data only. The runner reads the fixtures, saves a copy to a unique temporary file, checks the copy, then deletes that temporary file. It does not open a MIDI port, query a real session, send a hotkey or change a profile.

| File | Expected behavior |
| --- | --- |
| `minimal.json` | All 66 controls are unassigned. Optional v1 settings take their defaults. |
| `studio.json` | Two 33-slot layers, synthetic apps, groups, fader, mute and shortcut targets, UTF-8 labels, reverse/step overrides, three rules, two LED sequences. |
| `events.tsv` | 360 inputs in wire order. Each layer has both Standard and MC controls. Columns give the normalized address, zero-based slot, intended target, normalized value, press state, signed encoder delta and eligible hold assignment. A dash means not applicable. A mapped shortcut is not proof of OS delivery. |
| `led.tsv` | 16 expected frames, including frame boundaries and a non-looping sequence. Each row has 26 three-byte MIDI messages (eight rings, sixteen keys, two layer lamps). Elapsed time and next delay use milliseconds. A delay of -1 indicates no further timer. |

Run `./build.ps1 -Test` from the repository root. Additional assertions in `tests/CompatibilityTests.cs` exercise foreground, running and launch precedence, idle and rest timers, hold eligibility, assignment, pickup and overlay bounds at 100%, 150% and 200% DPI. No screen rendering is claimed.

To compare with the historical implementation, use a temporary copy of the exact source tag and the same runner. The following PowerShell commands leave the working tree unchanged.

```powershell
$ErrorActionPreference = 'Stop'
$root = $PWD.Path
$work = New-Item -ItemType Directory -Path (Join-Path ([IO.Path]::GetTempPath()) ([guid]::NewGuid().ToString()))
git archive --format=zip --output="$work/release.zip" v0.6.1-beta.4 src
if ($LASTEXITCODE) { throw 'Archive failed' }
Expand-Archive -LiteralPath "$work/release.zip" -DestinationPath $work
$compiler = Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
Push-Location $work
try {
    & $compiler /nologo /codepage:65001 /optimize+ /platform:x64 /warnaserror+ /r:System.Web.Extensions.dll /main:MiVol.ReplayV1 /target:exe /out:ReplayV1.exe src\*.cs "$root/tests/CompatibilityTests.cs"
    if ($LASTEXITCODE) { throw 'Replay build failed' }
    .\ReplayV1.exe "$root/tests/fixtures/v1"
    if ($LASTEXITCODE) { throw 'Replay failed' }
} finally { Pop-Location }
```

Use the same corpus as a behavioral reference for future adapters. Record intentional changes individually instead of regenerating the expected outputs from the code under test.
