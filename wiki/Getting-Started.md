# Getting started

### Requirements

| Need | Why |
| --- | --- |
| Windows 10 (build 19041+) or Windows 11, x64 | Keyko targets `net10.0-windows10.0.19041.0`; the hotkey engine, tray icon, OCR, colour picker and Windows OCR APIs are Windows-specific. |
| A prebuilt release, or the .NET SDK 10 | Release builds are self-contained single files — no runtime install. Building from source needs the .NET 10 SDK. |
| PowerShell 5.1+ (optional) | Only for **Script** shortcuts and the PowerShell fallback of **Open a terminal window**; it ships with Windows. |
| Windows Terminal (optional) | `Open a terminal window` prefers `wt.exe` when installed and falls back to PowerShell otherwise. |

### Run a prebuilt build

1. Download `Keyko-<version>-win-x64.zip` from the [Releases page](https://github.com/Marin-Kitagawa/keyko/releases), unzip it anywhere, and run `Keyko.exe`.
2. Keyko opens its main window and puts a tray icon in the notification area. On first run it seeds seven demo shortcuts and arms five of them (`Ctrl+Alt+E`, `Ctrl+Alt+N`, `Ctrl+Alt+G`, `Ctrl+Alt+A`, `Ctrl+Alt+M`).
3. Closing the window hides Keyko to the tray — it keeps listening. Quit through **Exit** in the tray menu or `Keyko.exe exit`.
4. Open **Settings** to choose your theme, accent, glass tint and whether Keyko starts with Windows.
5. Press `Ctrl+Alt+Space` (or pick **Quick search…** in the tray menu) to try the launcher overlay.

> **Important:** Windows owns some key combinations itself (for example `Win+L`, `Win+G`, `Win+T` and `Win+Tab`). Those never reach a launcher. Keyko detects refused registrations, shows a conflict banner on the Shortcuts page and lists the offenders in the hotkey doctor on **Insights**.

### Build from source

```bash
git clone https://github.com/Marin-Kitagawa/keyko.git
cd keyko
dotnet build src/Keyko -c Release
dotnet run --project src/Keyko -c Release
```

A self-contained, compressed single-file executable:

```bash
dotnet publish src/Keyko -c Release -r win-x64 --self-contained true \
  -p:PublishSingleFile=true \
  -p:IncludeNativeLibrariesForSelfExtract=true \
  -p:EnableCompressionInSingleFile=true \
  -o dist
```

### NixOS / Nix (flake)

The repository is also a Nix flake with a source-built package for `x86_64-linux` and `aarch64-linux`, an overlay and a NixOS module:

```bash
nix run github:Marin-Kitagawa/keyko              # try it without installing
nix profile install github:Marin-Kitagawa/keyko   # install into your profile
```

On NixOS, add the flake input and enable the module:

```nix
{
  inputs.keyko.url = "github:Marin-Kitagawa/keyko";
  # in your nixosSystem modules:
  #   keyko.nixosModules.default
  #   { programs.keyko.enable = true; }
}
```

`programs.keyko.autostart = true` adds an XDG autostart entry; `programs.keyko.package` overrides the package. The Linux/NixOS build is experimental (UI, themes, config and text expansion work, global hotkeys and tray are Windows-only for now) and Pristina falls back to a system font. Full details, overlay/Home Manager snippets and how to refresh `nix/nuget-deps.json` are in `nix/README.md` in the repository.

If you downloaded the standalone Linux tarball instead, run `./Keyko-nixos` (not `./Keyko` directly): the plain tarball binary is an FHS .NET bundle and fails on NixOS with "Couldn't find a valid ICU package installed on the system". `Keyko-nixos` puts a cached nixpkgs ICU/X11/GL/OpenSSL library set on `LD_LIBRARY_PATH` (NixOS also needs an FHS ELF interpreter for prebuilt binaries, e.g. `programs.nix-ld.enable = true`, or just use the flake package).

### Repository tour

```text
Keyko/
├── README.adoc                  this document
├── wiki/                        Markdown sources for the GitHub wiki (+ publish-wiki.ps1)
├── DESIGN.md / PRODUCT.md       visual rules and product principles
├── CHANGELOG.md, releases/      release notes per version
├── design-mockups-v3.html       8 UI design directions (open in a browser)
├── docs/diagrams/               8 Diagram Design sources (.html), png/ exports and build_diagrams.py
├── src/Keyko/
│   ├── App.axaml(.cs)           application lifetime, tray, theme poller, CLI handler
│   ├── Program.cs               entry point, single-instance guard, CLI client, selftest env
│   ├── AppServices.cs           static composition root (Config, Hotkeys, Expansion)
│   ├── Assets/                  logo, icons, fonts (see FONT-LICENSES.md)
│   ├── Interop/                 Native.cs (P/Invoke), KeykoDispatch.cs (scope checks)
│   ├── Models/                  ShortcutAction, AppSettings, SystemActionKind, HotkeyGesture
│   ├── Services/
│   │   ├── ActionRunner.cs      runs every action type
│   │   ├── HotkeyService.cs     RegisterHotKey pump thread + system hotkeys
│   │   ├── KeySequenceEngine.cs macro parser and SendInput sender
│   │   ├── TemplateExpander.cs  {placeholder} expansion
│   │   ├── ExpressionEvaluator.cs  calculator for the launcher
│   │   ├── ExpansionService.cs  low-level keyboard hook for text expansion
│   │   ├── SchedulerService.cs  interval / daily timer
│   │   ├── ForegroundMonitor.cs foreground exe + window title poller
│   │   ├── ClipboardRing.cs     last 12 clipboard texts
│   │   ├── ConfigService.cs     load / migrate / atomic save
│   │   ├── CliService.cs        named-pipe client and server
│   │   ├── Overlays.cs          colour picker + OCR region overlay
│   │   ├── Theme.cs             UiTheme + GlassService
│   │   ├── ToastService.cs      non-focus-stealing toast windows
│   │   └── Chime.cs, Elevation.cs, AutostartService.cs, IconCacheService.cs, ClipboardText.cs, KeykoState.cs
│   ├── ViewModels/              Main, Settings, Insights, ShortcutEditor, ShortcutItem, chips
│   ├── Views/                   MainWindow, pages, editor dialog, launcher overlay
│   ├── Themes/Glass.axaml       shared styles (typography roles, cards, chips, keycaps)
│   └── Selftest/                SelftestRunner.cs + LogicChecks.cs
├── tools/                       IconGen, FontSampler, FontProbe, HotkeyProbe, capture scripts
├── flake.nix, nix/             NixOS flake, package.nix, module.nix, nuget-deps.json, desktop entry
└── .github/workflows/           release-windows / release-linux / release-macos / nix
```

### Self-test

```bash
Keyko.exe --selftest main.png editor.png settings.png about.png insights.png
Keyko.exe --selftest --keep-open
```

`--selftest` never activates a real window, never registers hotkeys and never touches your real profile: it points `KEYKO_CONFIG_DIR` at `%TEMP%\Keyko.Selftest`, prints font diagnostics and the result of 27 pure-logic checks (calculator, templates, hotkeys, system-action catalogue, CLI verbs), then renders the five screens listed above (paths are optional and positional in that order: main, editor, settings, about, insights).
