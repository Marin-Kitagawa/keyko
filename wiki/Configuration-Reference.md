# Configuration reference

### File location and saving

- Default path: `%APPDATA%\Keyko\config.json` (usually `C:\Users\<you>\AppData\Roaming\Keyko\config.json`). Icons cache lives in `Icons\` beside it.
- Override the directory with the `KEYKO_CONFIG_DIR` environment variable.
- Saves are atomic: JSON is written to `config.json.tmp` then moved over `config.json`.
- On first load (or unreadable config) defaults are seeded and saved. If `Profiles` is empty while `Shortcuts` is not, a `Default` profile is created from the existing list (migration).
- The file is re-read on every start; a live edit can be applied with `Keyko.exe reload`.
- System.Text.Json writes enums as numbers and escapes a few characters (for example + in hotkeys becomes `\u002B`); both forms load fine. Nulls are omitted on save.

### Top-level settings (`AppSettings`)

| Property | Default | Meaning |
| --- | --- | --- |
| `Skin` | `"vanity"` | Active theme: `vanity`, `scrapbook`, `cherry`, `pillowfort`, `cafe`, `wildflower`, `bubblegum` or `classic` (the original dark/light engine). Configs without a `Skin` key adopt Vanity Desk. See [Themes](Themes). |
| `Theme` | `"Dark"` | `"Dark"` or `"Light"` — used by the **Classic** skin only. |
| `FollowSystemTheme` | `false` | Follow the Windows apps dark/light registry value (Classic only). |
| `Accent1`, `Accent2` | skin / `#D15E90`, `#B8447A` | Gradient endpoints (hex) for the accent used on primary buttons, active navigation, toggles and indicators. A skin starts from its own pair; changing them overrides that skin's gradient. Classic defaults to Blossom. |
| `GlassTintOpacity` | `0.84` / `0.72` | 0.30–0.95 acrylic tint opacity — used by **Classic** only. Pastel themes draw their own opaque gradient backdrop. |
| `LaunchOnStartup` | `false` | Mirrors whether autostart is configured (Run key or scheduled task). |
| `RunAsAdmin` | `false` | Prefer an elevated instance; used with autostart to create the highest-privilege scheduled task. |
| `StartMinimized` | `true` | Honour `--minimized` on launch (hides after first layout). |
| `ShowToasts` | `true` | Global toast switch. Toasts with an action (Undo) still appear. |
| `SoundOnLaunch` | `false` | Play Windows Asterisk/Exclamation chime on success/failure. |
| `StartPaused` | `false` | Start with pause enabled; hotkeys register but stay silent. |
| `ExpansionShiftEnterNewline` | `false` | Text expansion: send newlines as Shift+Enter instead of Enter (for chat apps such as Discord, Slack, Teams, WhatsApp where Enter sends). |
| `SearchHotkey` | `"Ctrl+Alt+Space"` | System hotkey for the launcher overlay; empty/null disables. |
| `PauseHotkey` | `null` | Optional system hotkey for pause/resume. |
| `ProfileCycleHotkey` | `null` | Optional system hotkey cycling profiles. |
| `ActiveProfile` | `"Default"` | Name of the profile currently loaded into `Shortcuts`. |
| `Profiles` | new list | `ProfileSet[]` — each has `Name` and `Shortcuts`. |
| `GlobalAppExclusions` | new list | Process names (no `.exe`) in which Keyko sleeps. |
| `DailyLaunches` | new map | yyyy-MM-dd → launch count for the last ~120 days (pruned on launch). |
| `Shortcuts` | seeded | Live shortcut list of the active profile (a mirror of that profile's list). |

### Shortcut fields (`ShortcutAction`)

| Property | Default | Meaning |
| --- | --- | --- |
| `Id` | new GUID | 32-hex identifier; used to refresh rows, icons and CLI lookups. |
| `Name` | `""` | Display name (required in the editor). |
| `Description` | `null` | Optional second line. |
| `Category` | `"General"` | Free-form category, drives chips and pastel colours. |
| `Type` | `0` | `ActionType` (see enum below). |
| `Target` | `""` | Path, URL, command, text, macro, system action kind, webhook URL or replacement text. |
| `Arguments`, `WorkingDirectory` | `null` | Application only. |
| `Hotkey` | `null` | Gesture string such as `"Ctrl+Alt+E"`. Null means no hotkey (manual, scheduled or expansion only). |
| `Enabled` | `true` | Disarms without deleting. |
| `ShowToast` | `true` | Show a toast on successful launch. |
| `Favorite` | `false` | Pins to the top of the list, tray menu and launcher ranking. |
| `AllowRepeat` | `false` | When true the hotkey omits `MOD_NOREPEAT` and fires repeatedly while held. |
| `Emoji` | `null` | Legacy optional emoji field (reserved; UI uses Fluent glyphs). |
| `Abbreviation` | `null` | Trigger text for `Expansion` shortcuts. |
| `HttpMethod` | `"POST"` | Webhook method. |
| `Body` | `null` | Webhook request body. |
| `Schedule` | `0` | `ScheduleMode`: `0 None`, `1 Interval`, `2 Daily`. |
| `ScheduleIntervalMinutes` | `30` | Interval in minutes (min 1). |
| `ScheduleDailyTime` | `"09:00"` | Daily time (`HH:mm`). |
| `OnlyInApps`, `NotInApps` | `null` | Semicolon-separated foreground process whitelist/blacklist. |
| `RunCount` | `0` | Successful launches (manual, hotkey, scheduled, CLI, tray and launcher; the editor's Test run is not counted). |
| `LastUsedAt`, `LastFiredAt` | `null` | Last successful run / last scheduler trigger (scheduler uses `LastFiredAt`). |
| `CreatedAt` | now | Creation timestamp. |

### Enumerations

| Enum | Values (JSON number = order) |
| --- | --- |
| `ActionType` | 0 Application · 1 Folder · 2 Url · 3 Command · 4 Snippet · 5 KeySequence · 6 System · 7 Webhook · 8 Script · 9 Expansion |
| `ScheduleMode` | 0 None · 1 Interval · 2 Daily |
| `SystemActionKind` | Stored as a **name** in `ShortcutAction.Target` (for example `"InsertDate"`). The 71 names are listed in [System actions](System-Actions) and defined in `Models/Models.cs`. |

### Sample config.json

A complete, valid example (abridged in practice — omitted null fields are fine):

```json
{
  "Skin": "vanity",
  "Theme": "Dark",
  "FollowSystemTheme": false,
  "Accent1": "#F472B6",
  "Accent2": "#A78BFA",
  "GlassTintOpacity": 0.72,
  "LaunchOnStartup": true,
  "RunAsAdmin": false,
  "StartMinimized": true,
  "ShowToasts": true,
  "SoundOnLaunch": false,
  "StartPaused": false,
  "ExpansionShiftEnterNewline": false,
  "SearchHotkey": "Ctrl+Alt+Space",
  "PauseHotkey": "Ctrl+Alt+Pause",
  "ProfileCycleHotkey": "Ctrl+Alt+Shift+P",
  "ActiveProfile": "Work",
  "Profiles": [
    {
      "Name": "Work",
      "Shortcuts": [
        {
          "Id": "9f2c4d1e7a6b4f0e8d3c2b1a0f9e8d7c",
          "Name": "Meeting notes",
          "Description": "Dated markdown heading in the clipboard",
          "Category": "Text",
          "Type": 4,
          "Target": "## {date} — {title}\n",
          "Hotkey": "Ctrl+Alt+M",
          "Enabled": true,
          "ShowToast": true,
          "Favorite": true,
          "AllowRepeat": false,
          "RunCount": 12,
          "LastUsedAt": "2026-12-25T09:41:07.12+05:30",
          "CreatedAt": "2026-12-20T18:02:11.00+05:30",
          "HttpMethod": "POST",
          "Schedule": 0,
          "ScheduleIntervalMinutes": 30,
          "ScheduleDailyTime": "09:00",
          "OnlyInApps": "code; obsidian; notepad",
          "NotInApps": "cs2; valorant"
        },
        {
          "Id": "3b7e1a9c5d2f4e6a8b0c1d2e3f4a5b6c",
          "Name": "Build finished webhook",
          "Category": "Dev",
          "Type": 7,
          "Target": "https://hooks.example.com/notify",
          "Hotkey": "Ctrl+Alt+B",
          "Enabled": true,
          "ShowToast": true,
          "HttpMethod": "POST",
          "Body": "{\"text\": \"Build done on {date} at {time}\"}",
          "Schedule": 0,
          "ScheduleIntervalMinutes": 30,
          "ScheduleDailyTime": "09:00"
        }
      ]
    },
    {
      "Name": "Gaming",
      "Shortcuts": []
    }
  ],
  "GlobalAppExclusions": [
    "cs2",
    "valorant"
  ],
  "DailyLaunches": {
    "2026-12-24": 37,
    "2026-12-25": 12
  },
  "Shortcuts": [
    {
      "Id": "9f2c4d1e7a6b4f0e8d3c2b1a0f9e8d7c",
      "Name": "Meeting notes",
      "Description": "Dated markdown heading in the clipboard",
      "Category": "Text",
      "Type": 4,
      "Target": "## {date} — {title}\n",
      "Hotkey": "Ctrl+Alt+M",
      "Enabled": true,
      "ShowToast": true,
      "Favorite": true,
      "AllowRepeat": false,
      "RunCount": 12,
      "LastUsedAt": "2026-12-25T09:41:07.12+05:30",
      "CreatedAt": "2026-12-20T18:02:11.00+05:30",
      "HttpMethod": "POST",
      "Schedule": 0,
      "ScheduleIntervalMinutes": 30,
      "ScheduleDailyTime": "09:00",
      "OnlyInApps": "code; obsidian; notepad",
      "NotInApps": "cs2; valorant"
    },
    {
      "Id": "3b7e1a9c5d2f4e6a8b0c1d2e3f4a5b6c",
      "Name": "Build finished webhook",
      "Category": "Dev",
      "Type": 7,
      "Target": "https://hooks.example.com/notify",
      "Hotkey": "Ctrl+Alt+B",
      "Enabled": true,
      "ShowToast": true,
      "HttpMethod": "POST",
      "Body": "{\"text\": \"Build done on {date} at {time}\"}",
      "Schedule": 0,
      "ScheduleIntervalMinutes": 30,
      "ScheduleDailyTime": "09:00"
    }
  ]
}
```

Note how the active profile's shortcuts appear twice: once inside its `ProfileSet` and once as the live `Shortcuts` list. Both point to the same logical shortcuts; `ActiveProfile` says which profile owns the live list.

### Hand-editing tips

- Keep a copy before editing; Keyko rewrites the file on the next save. Use `Keyko.exe reload` to pick up changes without restarting.
- Use numeric `Type` / `Schedule` values, or switch the app to the type you want and edit text fields only.
- Hotkey grammar: modifiers `Ctrl`, `Alt`, `Shift`, `Win` separated by `,`, then exactly one key — a letter, a digit, `F1`–`F24`, `NumPad0`–`NumPad9`, or a named key such as `Space`, `Tab`, `Esc`, arrows, `Delete`, `Insert`, `Home`, `End`, `PageUp`, `PageDown`, `PrintScreen`, `Pause`, `Scroll`, media keys or numpad operations. The recorder always produces a valid string.
- Semicolon-separate app lists; do not include `.exe`.
- `DailyLaunches` is informational (Insights); safe to trim old dates manually.
