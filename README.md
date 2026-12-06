<p align="center">
  <img src="assets/icon-256.png" width="96" alt="CapsAccents icon">
</p>

<h1 align="center">CapsAccents</h1>

<p align="center">
  <b>Caps Lock + é → É</b> on Windows AZERTY keyboards, just like on a Mac.<br>
  <a href="https://github.com/BinaryRulez/CapsAccents/actions/workflows/build.yml"><img src="https://github.com/BinaryRulez/CapsAccents/actions/workflows/build.yml/badge.svg" alt="Build"></a>
  <a href="https://github.com/BinaryRulez/CapsAccents/releases/latest"><img src="https://img.shields.io/github/v/release/BinaryRulez/CapsAccents" alt="Latest release"></a>
  <a href="LICENSE"><img src="https://img.shields.io/github/license/BinaryRulez/CapsAccents" alt="MIT license"></a>
</p>

> 🇫🇷 *Avec Verr. Maj, les touches é è ç à ù tapent É È Ç À Ù, comme sur Mac. Interface en français et en anglais.*

On a French AZERTY keyboard, Windows treats Caps Lock as a Shift lock for the number row: with Caps Lock on,
**é** types **2** and there is no way to type **É**. CapsAccents fixes that. It is a tiny tray app
(~70 KB, no dependencies, no admin rights) that only steps in when Caps Lock is on.

## Install

**One command** (PowerShell, no admin rights) – also the way to update:

```powershell
irm https://raw.githubusercontent.com/BinaryRulez/CapsAccents/main/install.ps1 | iex
```

**Or** download `CapsAccents.exe` from the [latest release](https://github.com/BinaryRulez/CapsAccents/releases/latest)
and double-click it. It installs itself for the current user, starts with Windows and appears in
*Settings › Apps › Installed apps*. You can delete the downloaded file afterwards.

> The exe is not code-signed, so a browser download may trigger SmartScreen
> (*More info › Run anyway*). The PowerShell command does not.

## What it does

With **Caps Lock on**:

| Key | Windows alone | With CapsAccents |
|---|---|---|
| `é` `è` `ç` `à` `ù` | `2` `7` `9` `0` `%` | **`É` `È` `Ç` `À` `Ù`** |
| `&` `"` `'` `(` `-` `_` `)` `=` | `1` `3` `4` `5` `6` `8` `°` `+` | unchanged ¹ |
| Shift + number row | `&` `é` `"` … | `1` `2` `3` … ¹ |
| `^` / `¨` then a letter | `Ê` `Â` `Î` `Ô` `Û` `Ë` `Ï` `Ü` | same (already worked) |
| Letters, Ctrl / Alt / Win shortcuts, AltGr | | not touched |

¹ *Mac-style number row*, on by default. Turn it off in the menu to keep digits on `&` `"` `'` `(`…
and only change `é è ç à ù`.

The logic is layout-aware (it asks Windows what each key types), so it also behaves sensibly with Belgian
AZERTY and leaves other layouts alone.

## Tray menu

Right-click the **É** icon near the clock (on Windows 11, drag it out of the `^` overflow to keep it visible):

| Item | |
|---|---|
| **Active** / **Suspended** | current state (the icon turns translucent when suspended) |
| **Suspend** / **Resume** | temporarily restore the standard Windows behaviour |
| **Caps Lock leaves & " ' ( unchanged (Mac style)** | the option above |
| **Language** | Automatic (Windows language), English, Français |
| **Check for updates…** | downloads and installs the latest release (SHA-256 verified) |
| **CapsAccents x.y.z on GitHub** | this page |
| **Quit** | stops CapsAccents **and removes it from startup**; launch it from the Start menu to bring it back |

## Uninstall

*Settings › Apps › Installed apps › CapsAccents › Uninstall*, or:

```powershell
& "$env:LOCALAPPDATA\Programs\CapsAccents\CapsAccents.exe" --uninstall
```

This removes the app, its startup entry, Start menu shortcut, settings and files.

## Good to know

- **Privacy** – CapsAccents uses a low-level keyboard hook, but only looks at the number row and `ù` while
  Caps Lock is on, and never stores or sends anything. It makes no network request except when you click
  *Check for updates*. Because hooking the keyboard and starting with Windows is also what malware does,
  some antivirus or corporate security tools may be wary of it; the source is all here.
- **Elevated windows** – Windows does not let a normal app type into windows run as administrator:
  there, Caps Lock keeps its standard behaviour.
- **Requirements** – Windows 10 (1903 or later) or Windows 11, with the built-in .NET Framework 4.8.
- **Diagnostics** – install, update and uninstall steps are logged to `%TEMP%\CapsAccents.log`
  (never keystrokes).

## Command line

| | |
|---|---|
| `CapsAccents.exe` | install / update (downloaded copy) or start (installed copy) |
| `CapsAccents.exe --install [--quiet]` | force install / update, no dialogs with `--quiet` |
| `CapsAccents.exe --uninstall [--quiet]` | uninstall |
| `CapsAccents.exe --self-test report.txt` | run the built-in checks (used by the CI) |

## Development

```
src/CapsAccents/
├── Program.cs                  entry point, command line
├── AppInfo.cs                  names, paths, registry keys
├── Core/
│   ├── CapsLockTransformer.cs  what a key should type with Caps Lock on (pure, testable)
│   ├── KeyboardHook.cs         low-level hook + SendInput
│   ├── Settings.cs             HKCU\Software\BinaryRulez\CapsAccents
│   ├── SingleInstance.cs       one instance per session, exit/show signals
│   ├── SelfTest.cs             --self-test (runs on the real French layout in CI)
│   └── Log.cs
├── UI/                         tray icon, menu, dialogs
├── Setup/                      install / uninstall, updates, cleanup of the old PowerShell version
├── Localization/Strings.cs     English and French texts
└── Native/                     Win32 declarations, Start menu shortcut
```

Build (Windows, .NET SDK 8+ – nothing else needed):

```powershell
dotnet build src/CapsAccents/CapsAccents.csproj -c Release
```

The exe targets .NET Framework 4.8, which ships with Windows, so the output is a single small file.
`tools/generate-icon.py` regenerates `assets/CapsAccents.ico`.

### Continuous integration and releases

[`.github/workflows/build.yml`](.github/workflows/build.yml) runs on every push and pull request on a
Windows runner: build (warnings are errors), `--self-test` against the real French AZERTY layout, and a full
install → reinstall → uninstall cycle.

**To publish a release:** bump `<Version>` in `src/CapsAccents/CapsAccents.csproj`, add a section to
[CHANGELOG.md](CHANGELOG.md) and push to `main`. When the build passes and the tag `v<version>` does not
exist yet, the workflow creates the tag and the GitHub release with `CapsAccents.exe`, `install.ps1` and
`SHA256SUMS.txt`, using the changelog section as release notes.

## License

[MIT](LICENSE) © 2026 BinaryRulez
