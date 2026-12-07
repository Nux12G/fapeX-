# Contributing

Thanks for helping FapeX PLUS.

## Before you open a PR

1. Search existing issues.
2. Keep changes small and focused.
3. Explain **what changes**, **why**, and **how to roll back**.
4. Test on Windows 10 or 11 and state the build number.
5. Do not commit `FapeXData/`, logs, personal paths, certificates or API tokens.

## Optimization rules

New tweaks must:

- read and back up the original value before writing;
- have a working revert path;
- avoid disabling Defender, Windows Update, Secure Boot, TPM or anti-cheat;
- show a `Consequence` when the change can affect features, heat or stability;
- avoid claiming FPS gains without reproducible measurements.

Experimental tweaks belong behind expert mode and an extra confirmation.

## Code style

- .NET Framework 4.8, C# 5 syntax only (the build uses the in-box `csc.exe`).
- No string interpolation, `?.`, tuples, `nameof`, or `using var`.
- Keep runtime XAML loadable; do not add code-behind event handlers to runtime XAML.
- Prefer existing services and the backup engine over direct registry writes.

## Build

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\build.ps1 -TestMode -NoPublish
```

## Signing

Do not commit certificates or private keys. The SignPath workflow uses repository secrets; see [docs/SignPath接入指南.md](docs/SignPath接入指南.md).
