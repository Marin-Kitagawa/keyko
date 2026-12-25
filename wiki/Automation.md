# Automation: schedules, scoping, pause, profiles, backups

| Schedule | Behaviour |
| --- | --- |
| No schedule (`0`) | Only a hotkey or manual run fires it. |
| Every N minutes (`1`) | Fires when `LastFiredAt` is null or at least N minutes (minimum 1) have passed. The scheduler ticks every 20 s, so firing is accurate to that window. |
| Daily at time (`2`) | Fires once per day when local time is at or past `HH:mm` and the last run was on an earlier date. If the PC was asleep at the target time, it fires on the first tick after waking. |

Scheduled shortcuts need no hotkey (assigning one is optional). A paused Keyko fires nothing. The scheduler works on the live shortcut objects, so `LastFiredAt`, `RunCount`, `LastUsedAt`, the daily activity log and toasts/counts stay in sync and are saved to `config.json`.


### Per-app scoping

- **Only in these apps** — fires only when the foreground process name matches one of the semicolon-separated names.
- **Never in these apps** — never fires when the foreground process matches.
- Names are compared case-insensitively, without `.exe` (a trailing `.exe` in your list is stripped too).
- Foreground app tracking refreshes every 600 ms on a background timer via `GetForegroundWindow` → process image name and window title.

### Global exclusions and pause

**Settings → App exclusions** lists process names where Keyko sleeps. While one of them is foreground, hotkey shortcuts are ignored and text expansion is off (schedules are time-based, so they are only silenced by pause).
The **Paused** flag (`KeykoState.Paused`) silences hotkeys, expansion and the scheduler at once. Flip it with `Ctrl+P`, the Pause chip on Shortcuts, the Insights button, the tray item, the `PauseKeyko` system action, a dedicated system hotkey, or `Keyko.exe pause|resume|toggle`. **Start paused** in Settings applies pause at the next launch.

### Scoping rules in code

`KeykoDispatch.AllowsOnForeground(action)`:

1. If the foreground exe is in the global exclusion list → false.
1. If `OnlyInApps` is set and the exe is not in it → false.
1. If `NotInApps` contains the exe → false.
1. Otherwise → true.


| Where | Format |
| --- | --- |
| What it moves | Shortcuts page → Export / Import |
| JSON array of `ShortcutAction` (import also accepts an object containing a `Shortcuts` array) | Shortcuts only. IDs are regenerated on import; imported shortcuts are appended to the active profile. |
| Settings → Export full backup | `{"Format":"keyko-backup","Version":1,"SavedAt":…,"Settings":{…}}` |
| The whole `AppSettings` object: every profile, shortcut, theme, accent, setting, exclusion and usage log. Copy it to another machine and choose **Restore backup** there. | CLI `export <path>` |
| JSON array of shortcuts | Writes the active profile's shortcut list to the given path (directories are created). |

Restoring a backup replaces the whole settings object, saves it, reapplies theme, exclusions, hotkeys, expansion, scheduler, system hotkeys and tray menu, and re-enables pause if the backup had **Start paused**.
