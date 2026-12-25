# Using Keyko

### Tray menu

The tray icon is the app's always-there surface. Left-click opens the main window; right-click shows a menu that rebuilds itself whenever configuration is saved:

- **Open Keyko** — show, restore and focus the main window
- **Quick search…** — toggle the launcher overlay
- **Pause hotkeys** / **Resume hotkeys** — flip the global pause flag (the label follows the current state)
- **Top shortcuts** — up to eight enabled shortcuts with a hotkey, favourites first then by launch count; clicking one runs it immediately
- **Insights**, **Settings** — jump straight to those pages
- **Restart as administrator** — shown only when Keyko is not elevated
- **Exit** — hides the tray icon and shuts down cleanly

### Shortcuts page

The landing page lists every shortcut in the active profile.

| Element | What it does |
| --- | --- |
| Title badge (`N shown`) | Number of rows currently passing search and category filters. |
| Search box | Matches name, description, category, hotkey, abbreviation and target. `Ctrl+F` focuses it. |
| Import / Export icons | Import a shortcuts JSON file (array, or an object with a `Shortcuts` array) or export the current shortcuts. |
| New Shortcut | Opens the editor for a new shortcut; preselects the active category chip. `Ctrl+N` works from any page. |
| Conflict banner | Appears when Windows refused a hotkey; names the combos. Dismissable; details stay in the doctor on Insights. |
| Category chips | All / each category with counts. Click to filter. |
| Favorites chip | Toggles favourites-only view. |
| Sort chip | Cycles `Manual order → A → Z → Most used → Recently used`. Favourites always float to the top. |
| Pause chip | Same pause flag as the tray and the Insights button. |
| Star button on a row | Marks the shortcut as a favourite (saved immediately). |
| Row actions (on hover) | Run now (▶), Edit (pencil), Duplicate, Delete. Double-clicking a row also edits it. |

Deleting a row shows a toast with **Undo**; the shortcut returns at its original position. Duplicating copies every setting except the hotkey (cleared to avoid an instant conflict) and resets usage counters.

### Keyboard shortcuts inside Keyko

| Keys | Action |
| --- | --- |
| `Ctrl+N` | New shortcut |
| `Ctrl+F` | Go to Shortcuts and focus the search box |
| `Ctrl+E` | Export shortcuts (while the Shortcuts page is open) |
| `Ctrl+P` | Pause / resume all hotkeys |
| `Ctrl+1` / `Ctrl+2` / `Ctrl+3` / `Ctrl+4` | Shortcuts / Insights / Settings / About |
| `Ctrl`,+ | Settings |
| `Esc` (editor, while not recording) | Close the editor without saving |
| `Esc` (hotkey recorder) | Clear the recorded combo |
| `↑ ↓ Enter Esc` (launcher overlay) | Navigate, run the selected result, close |

### Shortcut editor

The editor opens as a modal acrylic dialog. **Test run** executes the current draft without saving; **Save shortcut** writes it into the active profile and re-arms hotkeys immediately.

| Field | Notes |
| --- | --- |
| Type chooser | Application · Folder · Website · Command · Text snippet · Key sequence · Webhook · Script · Text expansion · System action. The form below changes with the chosen type. |
| Name, Description, Category | Name is required. Category defaults to `General`; chips are built from the categories in use. |
| Target (`Arguments`, `Working directory` for Application) | The program/folder/URL/command/macro/webhook URL/text replacement. Application and Command can use placeholders in all three fields. |
| Abbreviation (Text expansion) | The text you type to trigger the replacement, e.g. `;sig` or `@addr`. |
| HTTP method / Request body (Webhook) | GET, POST, PUT, PATCH, DELETE or HEAD; body is ignored for GET/HEAD. JSON content type is used when the body starts with `{` or `[`. |
| Script | PowerShell script body; runs hidden with a 30 s timeout. |
| Trigger recorder | Click the box and press the combo. Supports Ctrl, Alt, Shift, Win, F-keys, numpad, media keys. `Esc` clears. A live warning appears if the combo collides with another enabled shortcut. |
| Enabled / Toast on launch / Repeat while held | `Enabled` disarms the shortcut without deleting it. `Toast on launch` controls the success toast. `Repeat while held` omits `MOD_NOREPEAT`, so holding the keys keeps firing (ideal for volume or next track). |
| Schedule | `No schedule`, `Every N minutes` (default 30) or `Daily at time` (`HH:mm`, default `09:00`). Scheduled shortcuts need no hotkey and fire only while Keyko is not paused. |
| Only in these apps / Never in these apps | Semicolon-separated process names without `.exe`, e.g. `code; obsidian`. Checked against the foreground app when the shortcut fires. |
| Template hint | Reminder of the supported placeholders. |

> **Tip:** An empty **Only in these apps** means everywhere. **Never in these apps** always wins over **Only in**.

### Insights page

| Card | Contents |
| --- | --- |
| Activity | Launches today, this week (last seven days) and all time; most-used shortcut; busiest category; a 14-day bar chart (grey = quiet day, pink = active, lavender = today). Hover a bar for the exact day and count. |
| Usage | Every shortcut that has a hotkey, sorted by launch count, with a gradient bar. |
| Hotkey doctor | One row per shortcut: **armed** / **live** or **paused** (green), **failed** (red — combo taken by another app), **disarmed** (toggle off), **no hotkey** (warning unless scheduled), or **scheduled**. Each row explains itself in the note column. |
| Clipboard ring | The last 12 text clipboard entries captured in the background. **Copy** re-copies an entry; **Paste** loads it to the clipboard so a single `Ctrl+V` in any app pastes it. **Clear** empties the ring. |

Header buttons: **Pause / resume**, **Export usage CSV** (writes `%USERPROFILE%\Documents\keyko-usage-YYYYMMDD-HHmm.csv` with shortcut rows and daily rows) and **Reset stats** (zeroes launch counts, last-used times and the daily activity map for the active profile).

### Settings page

| Setting | What it does |
| --- | --- |
| Theme style | Seven pastel themes plus Classic: Vanity Desk, Ribbon Scrapbook, Cherry Ribbon, Pillowfort, Strawberry Milk Café, Wildflower Press and Bubblegum Chrome. Tap a tile to re-skin every open window live. See [Themes](Themes). |
| Classic theme | Dark or Light — shown only while **Classic** is selected. The sun/moon button in the title bar toggles it too. |
| Accent override | One of ten gradients: Blossom, Sakura, Frost, Sunset, Cappuccino, Rose, Peach, Lavender, Mint, Sky. Overrides the active theme's signature accent, applied live across every open window. |
| Glass tint | 0.30–0.95 acrylic opacity (Classic theme only). Lower = more transparent, more desktop blur shows through. |
| Launch at Windows startup | Writes the HKCU `Run` value (or a highest-privilege scheduled task named `Keyko` when admin mode is on). Starts with `--minimized`. |
| Run with administrator rights | Writes `RunAsAdmin` and relaunches elevated via UAC. If the prompt is cancelled the setting reverts. |
| Start minimized to the tray | When launched with `--minimized`, hides the window after the first layout. |
| Show toasts / Play a chime | Global toast visibility and a soft Windows "Asterisk" sound on successful launches (low "Exclamation" beep on failures). |
| Follow the Windows dark/light setting | Polls the registry every 5 s and applies the matching theme (Classic theme only). |
| Start paused | Applies pause as soon as the next launch starts; hotkeys stay registered but silent until you resume. |
| System hotkeys | Reserved combos for **Search overlay** (default `Ctrl+Alt+Space`), **Pause / resume Keyko** and **Cycle profile**. Recorded with the reacher box; `Esc` clears. |
| Profiles | Create a named profile and switch to it. Each profile keeps its own shortcut list. |
| App exclusions | Semicolon-separated process names where Keyko sleeps completely (hotkeys, expansion and scheduled shortcut hotkeys are ignored while that app is foreground). |
| Data | Open config folder, Export full backup, Restore backup, and the config path. |

### About page

Shows the mascot, version, build stack, a feature summary and the hotkey disclaimer.

### Profiles

A profile is a named list of shortcuts (`ProfileSet`). `Settings.Shortcuts` always mirrors the active profile's list.

- **Switch** — stash the current list into the current profile, make the target active, reload rows, re-register hotkeys, refresh expansion and schedule.
- **Cycle** — assign a hotkey to **Cycle profile** (Settings → System hotkeys) or run `Keyko.exe profile <name>` / pick from the tray.
- Creating a profile never copies shortcuts; build it by adding or importing shortcuts while it is active.
- Profiles live in the same `config.json` and are included in the full backup automatically.

### Text expansion

<a id="text-expansion"></a>
Choose the **Text expansion** type, type an abbreviation (`;sig`) and its replacement (`Best, {user} ♡`). While Keyko runs, a low-level keyboard hook watches every keystroke:

- Type the abbreviation; when the buffer ends with an enabled expansion, it waits for the character before the abbreviation to be whitespace (or start of buffer), then deletes the abbreviation with backspaces and types the replacement as Unicode.
- `Backspace` removes the last buffered character; non-printable keys reset the buffer. Up to 64 characters are buffered.
- Expansion respects global pause, global exclusions and the shortcut's own **Only in / Never in** app lists.
- Abbreviations are case-sensitive.
- Placeholders in the replacement are expanded at the moment the expansion fires.
- **No hotkey is needed** — the abbreviation itself is the trigger; leave the Optional hotkey box empty and save. A hotkey only adds a manual Run-now trigger.
- Any characters the active keyboard layout can type work, including shifted punctuation such as `:exh`, `@mail` or `?help`; Caps Lock is respected and Ctrl/Alt/Win shortcut combos reset the word buffer.
- Newlines in the replacement are typed as real **Enter** key presses (so multi-line templates, `\r\n` or `\n`, create proper paragraphs) and tabs as **Tab** keys. This applies to text expansion and to a manual run of an expansion shortcut.
- **Shift+Enter for new lines**: apps like Discord, Slack, Teams and WhatsApp insert a line break on Shift+Enter and send the message on plain Enter. Turn on **Settings → Text expansion → “Use Shift+Enter for new lines”** and every newline in an expansion (typed or via Run now) is sent as Shift+Enter instead. Leave it off for editors and documents.
- Editing, deleting, enabling or disabling an expansion takes effect immediately — no restart needed.
