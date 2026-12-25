# CLI companion reference

The running Keyko instance hosts a named pipe (`Keyko.Cli`). Any invocation of `Keyko.exe` whose first argument is one of the verbs below skips the single-instance guard, connects to the pipe for up to 3 seconds, prints the response and exits with 0 (or 1 when Keyko is not running). `Keyko.exe help` prints locally without needing a running instance.

| Command | What it does |
| --- | --- |
| `Keyko.exe help` | Prints the verb list. |
| `Keyko.exe version` | `Keyko 1.5.0`. |
| `Keyko.exe status` | One line: `live` or `paused` · profile · N armed · M shortcuts · version. **armed** counts enabled shortcuts that have a hotkey or a schedule. |
| `Keyko.exe list [filter]` | Every shortcut as `Name — Hotkey`, or `disabled`; filter matches name or category. |
| `Keyko.exe run <name>` | Runs the shortcut by name (or id) as a manual launch: toasts, counters and stats update. |
| `Keyko.exe pause` / `resume` / `toggle` | Set or flip the global pause flag. |
| `Keyko.exe profile [name]` / `profiles` | With a name: switch to that profile. Without one (or with `profiles`): list profiles, active marked with `*`. |
| `Keyko.exe profiles` | List profiles; active profile is prefixed with `* `. |
| `Keyko.exe stats [name]` | Without a name: total launches and the top shortcut. With a name: launch count and last-used time. |
| `Keyko.exe enable <name>` / `disable <name>` | Toggle `Enabled` and immediately reapply hotkeys/expansion/scheduler. |
| `Keyko.exe search <query>` | Match name, description, category, target or hotkey; prints `Name — Hotkey` lines. |
| `Keyko.exe add <name> \| <type> \| <target> [\| <hotkey>] [\| <abbrev>]` | Add a shortcut. `<type>` is an `ActionType` name (`Application`, `Folder`, `Url`, `Command`, `Snippet`, `KeySequence`, `System`, `Webhook`, `Script`, `Expansion`). For `System`, `<target>` is a `SystemActionKind` name. `Expansion` requires `<abbrev>` as the fifth field, e.g. `add "Sign-off" \| Expansion \| Best, {user} \| Ctrl+Alt+S \| ;sig`. |
| `Keyko.exe remove <name>` / `delete <name>` | Remove the shortcut from the active profile and reapply. |
| `Keyko.exe export <path>` | Write the active shortcut list as pretty JSON to `path` (creates directories). |
| `Keyko.exe reload` | Re-read `config.json` from disk, replace settings and reapply everything (theme, exclusions, shortcuts, hotkeys, expansion, scheduler, system hotkeys, tray). |
| `Keyko.exe open` / `show` | Bring Keyko's main window to the front. |
| `Keyko.exe exit` / `quit` | Exit the app cleanly (hidden tray icon first, then close). |

Examples:

```bash
Keyko.exe add "Meeting notes | Snippet | ## {date} — {title}{Enter} | Ctrl+Alt+H"
Keyko.exe add "Cozy terminal | System | OpenTerminal | Ctrl+Alt+T"
Keyko.exe add "Sign-off | Expansion | Best, {user} | Ctrl+Alt+S | ;sig"
Keyko.exe run Google
Keyko.exe stats Google
Keyko.exe export C:\backup\keyko-shortcuts.json
Keyko.exe profile Gaming
Keyko.exe toggle
```

Notes:

- Multi-line responses (`list`, `search`, `profiles`, `help`) are printed one item per line.
- In cmd.exe, wrap the whole argument in double quotes as shown; the `|` separators are ordinary characters inside the quoted argument.
- `add` output includes the new shortcut's id: `added: Name (id)`.
- The pipe protocol is line-based: client sends one line, server writes one response and closes the connection. The server loop keeps running.
- Because output comes from a Windows GUI-subsystem executable, Keyko attaches to the parent console when started from a terminal, and also works when stdout is redirected.
