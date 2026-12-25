# Keyko wiki sources

This folder holds the Markdown sources for the project wiki
(<https://github.com/Marin-Kitagawa/keyko/wiki>). Pages are maintained here
directly (they are no longer generated from the slim README) and mirror the
detailed manual moved out of the README:

| File | Wiki page |
| --- | --- |
| `Home.md` | Landing page with quick links |
| `Getting-Started.md` | Install, first run, build from source, self-test |
| `Using-Keyko.md` | Tray, Shortcuts, editor, Insights, Settings, profiles, text expansion |
| `Themes.md` | The seven pastel themes + Classic: chooser, gallery, accent override, config |
| `Shortcut-Types.md` | Ten action types, key-sequence syntax, placeholders |
| `System-Actions.md` | All 71 built-in actions with their `Target` names |
| `Launcher-Overlay.md` | Calculator, URL, `> command`, fuzzy search and web fallback |
| `CLI-Reference.md` | Every CLI verb with examples |
| `Automation.md` | Schedules, app scoping, pause, profiles, backups |
| `Configuration-Reference.md` | Every setting, every shortcut field, JSON sample |
| `Architecture.md` | Diagrams, threads, services, pipelines, extension points |
| `Development.md` | Build, publish, release workflows, tooling |
| `Troubleshooting.md`, `FAQ.md`, `Credits.md` | Help and attribution |
| `_Sidebar.md`, `_Footer.md` | Wiki chrome (not standalone pages) |
| `diagrams/` | Eight Diagram Design exports (no D2): architecture, hotkey flow, hotkey sequence, shortcut states, config model, launcher flow, system actions, release pipeline |
| `screenshots/` | App screenshots, theme gallery (`themes/`) and design mockup preview |

The folder also holds `README.md` (this note) and `publish-wiki.ps1`, which are
not copied to the wiki.

## Publishing

The wiki repository now exists. From the repository root run:

```powershell
pwsh -File wiki\publish-wiki.ps1
```

The script clones `keyko.wiki.git`, mirrors this folder into it (skipping this
`README.md` and `publish-wiki.ps1`), commits and pushes. It uses your normal git
credentials; if the push is rejected, run `gh auth setup-git` once and try again.
Re-run it after editing any page here.
