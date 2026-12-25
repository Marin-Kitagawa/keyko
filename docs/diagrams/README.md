# Keyko diagrams

Eight editorial diagrams, all drawn with the **Diagram Design** skill using the
**`keyko`** profile (project marker: `.diagram-design` → `profile: keyko`). The profile
lives in `~/.diagram-design/profiles/keyko.md` (backup: `keyko-profile.md`) and maps the
skill's semantic roles to Keyko's palette: ivory-blush paper `#fbf6f0`, plum ink `#3c2a35`,
mulberry muted text `#6e5364`, pastel-rose accent `#a63c6e` and dusk-blue links `#3f6fa8`.
Typography stays the skill's editorial ramp (Instrument Serif · Geist · Geist Mono) for
small-size legibility.

No other diagram tool or DSL is used — the old D2 sources were removed.

| Source (open in a browser) | Export | Type | What it shows |
| --- | --- | --- | --- |
| `architecture.html` | `png/architecture.png` | Architecture | Four layers: Avalonia shell, ViewModels, core services, Win32 / config / external systems |
| `hotkey-flow.html` | `png/hotkey-flow.png` | Flowchart | From `WM_HOTKEY` through scope checks, resolution and `ActionRunner` to feedback |
| `hotkey-sequence.html` | `png/hotkey-sequence.png` | Sequence | The same moment as four lifelines: you, Win32, hotkey pump thread, UI thread |
| `shortcut-states.html` | `png/shortcut-states.png` | State machine | Armed, Running, Paused, Disabled, Conflict |
| `config-model.html` | `png/config-model.png` | ER / data model | `config.json` (`AppSettings` → `ProfileSet` → `ShortcutAction`) |
| `launcher-flow.html` | `png/launcher-flow.png` | Flowchart | Launcher query modes: `> command`, math / URL, ranked results, web fallback |
| `system-actions.html` | `png/system-actions.png` | Architecture | How the 71 system actions split across SendInput (34), Win32/shell32 (16), shell URIs & launches (20) and Keyko state (1) |
| `release-pipeline.html` | `png/release-pipeline.png` | Process | Tag `v*` → Windows / Linux / macOS builds → release job → published release |

## Regenerating

```bash
python docs/diagrams/build_diagrams.py          # rewrites the eight .html sources in place
python ~/.agents/skills/diagram-design/scripts/self_check.py <files...>
python ~/.agents/skills/diagram-design/scripts/verify_geometry.py <files...>
```

Each HTML file is self-contained (inline SVG + small CSS) and loads its editorial fonts
from the approved Google Fonts stylesheet; with no network it falls back to system
serif/sans/mono. `png/` holds 2× raster exports of the SVG for README and wiki embedding;
re-export by screenshotting the `<svg>` element at `deviceScaleFactor: 2` after editing
(the bundled helper expects its own Playwright install).

Style rules: at most nine nodes and twelve arrows per diagram, one or two accent (rose)
elements, orthogonal connectors with rounded elbows, labels on opaque paper masks, and
body copy in the semantic tokens above.

If the `.diagram-design` marker points at a profile that does not exist yet on another
machine, copy `keyko-profile.md` to `~/.diagram-design/profiles/keyko.md`.
