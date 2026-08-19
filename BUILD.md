# Building Titan Frontier v0.1

The build helpers are editor-only and do not modify gameplay.

## In Unity

Use one of these menu commands:

- `Titan Frontier -> Build -> Validate Release Project`
- `Titan Frontier -> Build -> Build Current Platform`
- `Titan Frontier -> Build -> Build macOS`
- `Titan Frontier -> Build -> Build Windows x64`
- `Titan Frontier -> Build -> Build Linux x64`

Build output is written to `Builds/`, which is ignored by Git.

A platform build module must be installed in Unity Hub for the target platform.

## Package a GitHub Release

After creating a build:

macOS/Linux:

```bash
./Tools/package-release.sh v0.1.0
```

Windows PowerShell:

```powershell
./Tools/package-release.ps1 v0.1.0
```

Upload the resulting zip from `Releases/` to the GitHub Release page.
