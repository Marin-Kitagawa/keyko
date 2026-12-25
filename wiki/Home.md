# Welcome to the Keyko wiki ♡

<img src="screenshots/logo.png" width="104" align="right" alt="Keyko mascot — a pink bird holding a heart-shaped key">

**Keyko is a cozy, pastel, global hotkey launcher for Windows.** Press a key combination anywhere and make something happen: launch an app, open a folder, paste a snippet, send a key sequence, fire a webhook, run a PowerShell script, mute your mic, lock your PC…

It is a modern spiritual successor to the classic *Clavier+* utility, rebuilt from scratch on Avalonia 11 and .NET 10 with acrylic glass, Parisienne / Pristina / Ruthie / Tangerine typography and a hand-lettered pastel look.

![Keyko main window](screenshots/main.png)

## Start here

| If you want to… | Read |
| --- | --- |
| Install Keyko and create your first shortcut | [Getting started](Getting-Started) |
| Learn every page, button and keyboard shortcut in the app | [Using Keyko](Using-Keyko) |
| Switch between the seven pastel themes (or Classic) | [Themes](Themes) |
| Understand the ten shortcut types and key-sequence macros | [Shortcut types](Shortcut-Types) |
| Use `{date}`, `{clipboard}`, `{env:NAME}` and friends | [Shortcut types § Placeholders](Shortcut-Types#placeholders-templates) |
| Pick one of the 71 built-in Windows actions | [System actions](System-Actions) |
| Drive Keyko from a terminal or a script | [CLI reference](CLI-Reference) |
| Use the calculator / URL / command launcher overlay | [Launcher overlay](Launcher-Overlay) |
| Schedule shortcuts, scope them per app, pause, or switch profiles | [Automation](Automation) |
| Edit `config.json` by hand | [Configuration reference](Configuration-Reference) |
| Understand threads, services and the action pipeline | [Architecture](Architecture) |
| Build, publish or cut a release | [Development](Development) |
| Fix a hotkey that does not fire | [Troubleshooting](Troubleshooting) · [FAQ](FAQ) |

## What's new in 1.5

- **Seven pastel themes plus Classic** — Vanity Desk, Ribbon Scrapbook, Cherry Ribbon, Pillowfort, Strawberry Milk Café, Wildflower Press and Bubblegum Chrome, switched live from *Settings → Appearance*; see [Themes](Themes)

- **Webhook and Script actions actually run** — HTTP requests with method, body and placeholder expansion; hidden PowerShell scripts with stderr and a 30 s timeout reported as toasts
- **Templates everywhere** — `{date}`, `{clipboard}`, `{env:NAME}` and friends expand at fire time in snippets, targets, arguments, commands, webhooks, scripts and expansions
- **Launcher overlay upgrades** — evaluate math (`12*3`), open bare domains (`github.com`), run hidden commands with a leading `>` and fall back to a web search; results render with icons and subtitles
- **18 new built-in system actions** (71 total) — terminal, empty Recycle Bin, full-screen screenshot, date/time typing, close window, switch apps, settings pages, shell folders
- **Favorites, sorting and a pause switch** on the Shortcuts page, plus window accelerators `Ctrl+N`, `Ctrl+F`, `Ctrl+E`, `Ctrl+P`, `Ctrl+1…4`
- **Insights activity chart** — 14-day launch bars, today/week/all-time counters, top shortcut and busiest category, plus CSV with daily rows and a reset button
- **Full backup & restore** in Settings (shortcuts, profiles, theme and every setting) alongside the shortcuts-only export/import
- **Text expansion that behaves** — the abbreviation is the trigger (no hotkey needed), punctuation like `:exh` and `@mail` works, multi-line replacements type real line breaks (plain Enter, or **Shift+Enter** via *Settings → Text expansion* for chat apps that send on Enter), edits refresh the hook immediately, plus per-app scoping and `{placeholders}`
- **Scheduler fixes** — scheduled runs now update the real shortcut's counters and persist `LastFiredAt`
- **Hold-to-repeat hotkeys**, **start paused**, a **dynamic tray menu** (pause, quick search, top shortcuts, insights, settings) and a fuller CLI companion
- **New fonts** — Parisienne (headings), Pristina (body), Ruthie (meta), Tangerine (keycaps/code), paired with the seven pastel themes chosen from the design gallery ([design-mockups-v3.html](https://github.com/Marin-Kitagawa/keyko/blob/main/design-mockups-v3.html)) and detailed in [Themes](Themes)


## Why Keyko

Clavier+ proved that a launcher living entirely in the tray is one of the best quality-of-life tools Windows never shipped. Keyko keeps that idea and brings it into the present:

- **Cozy pastel UI** — seven pastel themes (each with its own opaque backdrop, palette, surfaces and keycaps) plus Classic with acrylic desktop blur and warm plum darkness; Parisienne script headings, Pristina body text, Ruthie whisper accents, Tangerine keycaps and ten pastel accent swatches
- **71 built-in system actions** — media, volume, power, panels, window snapping, screen tools, shell places, settings pages, clipboard, mic mute… no external tools needed
- **Key sequences** — Clavier+-style macro syntax (`{Ctrl+C}`, `{Win+R}`, `{Delay 250}`) backed by layout-independent Unicode input
- **Placeholders that think** — `{date}`, `{time}`, `{clipboard}`, `{env:NAME}`, `{app}`, `{title}`, `{profile}` and `{url:clipboard}` expand at fire time in any text, script, command or webhook
- **Real feedback** — non-focus-stealing toasts, an armed-hotkeys counter, per-shortcut usage stats, a 14-day activity chart and a conflict banner that names the combo another app already owns
- **Yours alone** — per-user config, no account, no cloud, atomic JSON saves, single-instance guard; optional admin mode lets hotkeys reach elevated windows too
- **Automation-friendly** — schedules, profiles, text expansion, a search overlay, a CLI companion driven over a named pipe, and JSON export/import/backup


## At a glance

![Keyko architecture at a glance](diagrams/architecture.png)

- **One JSON file** — shortcuts, profiles, theme, settings and usage stats live in `%APPDATA%\Keyko\config.json`.
- **No accounts, no cloud, no telemetry** — webhooks and scripts contact only what you configure.
- **71 system actions**, **10 shortcut types**, **7 themes + Classic**, **text expansion**, **schedules**, **profiles**, **CLI**, **launcher overlay**.
- **The sources of this wiki** are kept in the repository under `wiki/`; the long-form document is `README.adoc`.
