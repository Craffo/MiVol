# Contributing to MiVol

To contribute a controller layout, follow the [profile checklist](profiles/README.md). Export through **F3 → Library**. Personal backups from Settings contain private data.

Start with a small, reproducible issue. English and Italian are welcome. State the expected behavior and whether you tested actual hardware, simulated MIDI or a silent audio session.

Build on Windows x64 with .NET Framework 4.8. Run `./build.ps1 -Test` in PowerShell. The optional `./build.ps1 -Desktop -AudioTest` needs an interactive desktop and a working output. It tests volume changes on its own silent session. Close the running mixer or build in a separate checkout.

Keep controller-specific code isolated from general MIDI mappings. Include a regression test for changes to profiles, audio, timing or shortcuts. Avoid adding work to the MIDI callback. Never commit local profiles, channel recovery files, personal application lists, logs or credentials.

For potential security issues, avoid posting sensitive data in a public issue. Use the repository's private vulnerability reporting feature if available.
