# Technical architecture

### How it is put together

![Keyko at a glance — architecture diagram](diagrams/architecture.png)

Four layers:

| Layer | Responsibility |
| --- | --- |
| Avalonia shell (`Views/`) | MainWindow with a `TransitioningContentControl` swapping pages; the editor dialog; the launcher overlay; toast windows; overlays for colour picker and OCR. Compiled bindings (`x:DataType`) everywhere. |
| ViewModels (`ViewModels/`) | `MainViewModel` owns the shortcut collection, filtering, sorting, favourites, profiles, editing, import/export/backup, launcher command helpers and usage recording. `SettingsViewModel`, `InsightsViewModel`, `ShortcutEditorViewModel`, `ShortcutItemViewModel`, chip view models. |
| Core services (`Services/`) | Hotkeys, action execution, templates, text expansion, scheduling, foreground awareness, clipboard ring, config, CLI, theming, toasts, overlays. |
| Interop (`Interop/`) | All P/Invoke: `user32`, `gdi32`, `shell32`, `powrprof`, `kernel32`. `KeykoDispatch` implements the foreground scoping rules. |

### Threads and lifetimes

| Thread | Started by | Work |
| --- | --- | --- |
| UI thread (Avalonia dispatcher) | Avalonia | Windows, ViewModels, `ExecuteAsync`, toasts, config saves, action result handling. |
| Hotkey pump thread | `HotkeyService` constructor | Calls `RegisterHotKey` for all shortcuts and the three system hotkeys, runs `GetMessageW`, receives `WM_HOTKEY`, posts to the UI thread. |
| Keyboard hook thread | `ExpansionService.Start()` | Installs `WH_KEYBOARD_LL` and pumps messages; expands abbreviations in the hook callback. |
| Foreground poller | `ForegroundMonitor.Start()` | `System.Threading.Timer` every 600 ms: reads foreground window, process image name and title. |
| Clipboard poller | `ClipboardRing.Start()` | Timer every 800 ms: compares `GetClipboardSequenceNumber`, captures new text. |
| Scheduler timer | `SchedulerService.Start()` | Timer first at 5 s then every 20 s; evaluates due schedules and dispatches through the same manual path. |
| CLI pipe server | `CliService.StartServer()` | Loops `NamedPipeServerStream` (`Keyko.Cli`); `HandleCli` marshals onto the UI thread. |
| Theme poller | `StartThemeFollow()` | `DispatcherTimer` every 5 s reading `AppsUseLightTheme` when **Follow system theme** is on. |

### Services

| Service | Role |
| --- | --- |
| `HotkeyService` | Thread-level `RegisterHotKey` on a dedicated pump thread. `Apply(actions)` marshals the list via `WM_APP_APPLY`; registers only enabled actions with a non-empty gesture; raises `Armed(count)`, `Conflicts(failed list)` and `HotkeyPressed(action)`. System hotkeys (`search`, `pause`, `profile`) use ids at 9000+ through `ApplySystem`. Checks pause and `KeykoDispatch.AllowsOnForeground` before raising `HotkeyPressed`. |
| `ActionRunner` | Static `RunAsync(action, clipboardHost)`. Expands templates (except KeySequence/System), dispatches by `action.Type`, sends webhooks, runs PowerShell, returns `(ok, error)`. Never throws to callers. |
| `KeySequenceEngine` | Parses and sends key macros with `SendInput`; also batches Unicode text. Flushes every 40 inputs; waits out modifiers in the caller. |
| `TemplateExpander` | Compiled regex placeholder replacement (clipboard, dates, env, foreground, profile, user paths and transforms). Unknown placeholders survive. |
| `ExpressionEvaluator` | Recursive-descent arithmetic parser for the launcher: no reflection, no code execution, length ≤ 200, rejects non-math input. |
| `ExpansionService` | Low-level keyboard hook text expansion; buffer, longest-suffix match, word-boundary check, per-app scoping and pause handling. |
| `SchedulerService` | Interval/daily due checks against real shortcut references; pauses respected. |
| `ForegroundMonitor` | 600 ms foreground poller; event `ForegroundChanged(exe, title)`. |
| `ClipboardRing` | 12-entry in-memory text ring (newest first); raises `Added(text)`; not persisted. |
| `ConfigService` | Paths, load/seed/migrate, atomic save (`Saved` event), `ReplaceSettings`. |
| `CliService` | Named pipe protocol, verb detection, console attach for GUI-subsystem output. |
| `KeykoState` | Global pause flag (`PauseChanged` event) and the exclusion list. |
| `UiTheme` / `GlassService` | Mutates brush resources in place for live theming; pushes acrylic tint to every open window via `Changed`. |
| `ToastService` | Non-focus-stealing toast windows at the bottom-right work area; they stack upward, fade in and out, and can carry an optional action button (Undo). |
| `Overlays` | `ColorPickerWindow` (fullscreen overlay, click copies hex) and `OcrWindow` (drag region, Windows.Media.Ocr on the region bitmap, result to clipboard). |
| `AutostartService`, `Elevation` | Registry Run key / schtasks task; UAC relaunch via `Process.Start` with `runas`. |
| `Chime` | `MessageBeep` Asterisk / Exclamation with `Console.Beep` fallbacks. |
| `IconCacheService` | Reserved exe icon extraction into `Icons\` (cache directory created by ConfigService). |

### Hotkey pipeline

.The decision flow
![Hotkey flow — flowchart](diagrams/hotkey-flow.png)

.Hotkey sequence across threads
![Hotkey sequence diagram](diagrams/hotkey-sequence.png)

Step by step (hotkey launch):

1. `RegisterHotKey(NULL, id, modifiers, vk)` is called on the pump thread; `MOD_NOREPEAT` is added unless `AllowRepeat` is true. `Win` maps to `MOD_WIN`, Ctrl/Alt/Shift map to `MOD_CONTROL/MOD_ALT/MOD_SHIFT`.
1. On `WM_HOTKEY` the pump looks up the action and checks `!KeykoState.Paused` and `KeykoDispatch.AllowsOnForeground(action)`. If allowed it calls `Dispatcher.UIThread.Post(HotkeyPressed)`.
1. `MainViewModel.OnHotkeyPressed` starts `ExecuteAsync(action, manual:false)` on the UI thread.
1. `ExecuteAsync` calls `ActionRunner.RunAsync(action, mainWindow)`, then on success increments `RunCount`, sets `LastUsedAt`, appends `DailyLaunches[today]`, refreshes the row, saves config, optionally plays a chime and shows a toast (respecting `ShowToast` and the global toggle). Failures toast the error and play the error chime.
1. Wait: `Keyko.exe run` and the tray/launcher/editor test use the same runner. Editor **Test run** calls `ActionRunner.RunAsync` directly on a scratch `ShortcutAction` so counters are untouched.

![Shortcut states — state machine](diagrams/shortcut-states.png)

### ActionRunner routing

| Input | Handling |
| --- | --- |
| `Application`, `Folder`, `Url`, `Command` | Templates expanded; `Process.Start` (shell execute for app/folder/url, `cmd /c` hidden for command). |
| `Snippet` | Templates expanded → clipboard write with read-back verification (one retry) → wait for physical modifier release → `Ctrl+V`. |
| `KeySequence` | Wait for modifier release → `KeySequenceEngine.Send(raw target)` (no template expansion). |
| `System` | Wait-free worker via `Task.Run(DoSystemAction)`: `SendInput` media/panel combos, shell URIs (`ms-settings:` / `shell:`), Win32 window calls, overlays, clipboard API, or typing date/time. Failures are caught by the outer try. |
| `Webhook` | Templates expanded (URL + body); method validation; `HttpClient` shared with 12 s timeout and `Keyko/1.5` user agent; body JSON or plain text; non-2xx → error. |
| `Script` | Templates expanded; hidden PowerShell via stdin with 30 s timeout; stderr first line surfaces on failure. |
| `Expansion` | Manual run types the expanded replacement at the cursor (wait for modifier release first). |

![How the 71 system actions reach Windows](diagrams/system-actions.png)

### Using the runner safely

- `WaitForModifierRelease` polls `GetAsyncKeyState` for Ctrl/Alt/Shift/Win up to 1.6 s and sleeps 50 ms after release, so synthesized input never inherits a still-held hotkey modifier.
- Clipboard writes retry once after 120 ms when read-back differs (clipboard managers can race).
- Overlays (`ColorPickerWindow`, `OcrWindow`) are created on the UI thread via `Dispatcher.UIThread.InvokeAsync`, topmost and focus-free; the OCR window hides immediately and runs OCR asynchronously.
- Webhook and script calls are truly async (`await`), so slow network or script runs do not block the UI thread; snippets/keys/system actions run their blocking waits on `Task.Run`.

### Launcher query pipeline

```text
query ──▶ starts with ">" ? ──yes──▶ add "Run command" row (cmd /c, hidden)
           │ no
           ▼
      TryEvaluate(query) ──ok──▶ add "query = result" row (Enter copies)
           │
           ▼
      URL-like? ──yes──▶ add "Open …" row (browser)
           │
           ▼
      Score shortcuts (enabled) · system actions · Start-menu apps
           │
           ▼
      Always add "Search the web for “query”" (score −1 when others matched, +1 when empty)
           │
           ▼
      Sort by score desc, take 14, template rows (icon, name, sublabel)
```

Start Menu scanning happens once when the overlay opens. Scores combine field weights (name 1.0, second field 0.85, others 0.45), exact/prefix/substring/subsequence matches, favourites (`25) and run count (max +20). The overlay uses +FuncDataTemplate` row rendering; Up/Down move selection, Enter/double-click runs, Esc closes.

![How the launcher answers a query](diagrams/launcher-flow.png)

### Config model and persistence

![config.json model — ER diagram](diagrams/config-model.png)

- `ConfigService` is constructed once in `AppServices.Init()` and loaded before any UI exists. The shell is composed statically: `AppServices.Config`, `AppServices.Hotkeys`, `AppServices.Expansion`, `AppServices.MainWindow`.
- Saving is synchronous and atomic (`.tmp` then move); the `Saved` event triggers tray menu refresh. Frequent saves are cheap because the file is small.
- Profiles: on switch `MainViewModel` stashes the live list into the current `ProfileSet`, moves the target to index 0, sets `ActiveProfile`, replaces `Settings.Shortcuts` with the target list, saves, reloads items, re-arms hotkeys and refreshes automation.
- Migration: empty `Profiles` plus non-empty `Shortcuts` → create `Default`.
- Export: shortcuts-only arrays; backup: wrapper object with the full `AppSettings`.

### Theme, glass and typography

- `UiTheme.Init(app)` snapshots every `SolidColorBrush` in `Application.Resources` plus the accent and base gradients; `UiTheme.Apply(app, settings)` mutates colours in place, so every `StaticResource` reference updates live without recreating windows. It also sets Fluent accent resources and `RequestedThemeVariant`.
- **Skins (themes).** `Services/Skins.cs` defines the seven pastel looks (`SkinDefinition` records: backdrop, acrylic tint, text, surfaces, chips, keycaps, status colours, accent defaults, preview colours). `UiTheme.Apply` either runs the Classic engine (`theme` + accent) or applies a skin's palette over the saved accent gradient, computes `AccentForeground` (dark on light pastel accents, white otherwise) and tags every window with a `skin-<id>` class (`TagWindow`). `Themes/Glass.axaml` uses those classes for per-theme shapes: porcelain keycaps on Vanity, dark cherry sidebar + wine chips on Cherry, pill keycaps on Pillowfort, moss active nav on Wildflower, embossed keycaps on Bubblegum, and so on. **Backdrop:** for pastel skins `MainWindow.UpdateThemeChrome` hides the `ExperimentalAcrylicBorder` and shows `BaseWallpaper` filled with the skin's `BaseGradient` (opaque `Base1`→`Base3`), because light tints over the desktop acrylic composite to gray; Classic keeps the acrylic material and its glass-tint slider. `TagWindow` tags every open window (`skin-<id>`) whenever the theme is applied. Selecting a skin resets `Accent1/2` to the skin's defaults (instantly via `GlassOpacity`-free path); the accent swatches still override the gradient afterwards. `SettingsViewModel.Skins` feeds the picker tiles.
- `Accents` holds ten pairs: Blossom, Sakura, Frost, Sunset, Cappuccino, Rose, Peach, Lavender, Mint, Sky.
- `GlassService.ApplyTo(material, settings)` pushes tint colour, tint opacity (clamped 0.30–0.95), material opacity and background source into each window's `ExperimentalAcrylicMaterial` (used by Classic; pastel skins show the opaque gradient backdrop instead).
- `FollowSystemTheme` polls `HKCU\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize\AppsUseLightTheme` (Classic only; skins are single-look light palettes).

| Role | Face | Where |
| --- | --- | --- |
| Brand, page titles, section headings, sidebar navigation, dialog titles | **Parisienne** (`Assets/Fonts/Parisienne-Regular.ttf`, bundled, SIL OFL) | Wordmark, `TextBlock.h1` / `h2`, nav labels, editor title, About title, page headers |
| Body, names, buttons, labels, toggles | **Pristina** (Windows system font; not redistributed; stack falls back to Inter, then Segoe UI) | `Window` default font, row names, buttons, chips, toasts, titles |
| Meta and whisper text | **Ruthie** (`Assets/Fonts/Ruthie-Regular.ttf`, bundled, SIL OFL) | `TextBlock.ter`, shortcut descriptions, helper lines, toast subtitles |
| Keycaps and code/script fields | **Tangerine** (`Assets/Fonts/Tangerine-Regular.ttf` and `Tangerine-Bold.ttf`, bundled, SIL OFL) | `Border.kbd`, `.kbd`, script editor, keycap hints; set large (16–17 px) because Tangerine runs small |

Design rules live in link:DESIGN.md[DESIGN.md]; product principles in link:PRODUCT.md[PRODUCT.md]; font license notes in `src/Keyko/Assets/Fonts/FONT-LICENSES.md`. Segoe Fluent Icons / MDL2 Assets render all interface glyphs (no emoji as icons).

### Extension points

| To add… | Do this |
| --- | --- |
| A system action | Add the enum member at the end of `SystemActionKind`; add a `(Kind, Name, Glyph)` entry in `SystemActionInfo.All`; handle it in `ActionRunner.DoSystemAction`. Update the `71` count assertion in `Selftest/LogicChecks.cs` and the README table. |
| An action type | Append to `ActionType` (keep old numbers stable); handle it in `ActionRunner.RunAsync` and `ShortcutEditorViewModel.BuildModel`/initialisation; add editor fields; add a `TargetSummary` branch and glyph; add the enum number to the config docs. |
| A placeholder | Add a case in `TemplateExpander.Expand` (keep regex safety); document it; optionally add a logic check. |
| A CLI verb | Add to `CliService.Verbs` (if needed) and to the switch in `App.HandleCli`; return a single string (newlines allowed); document it. |
| A theme accent | Append to `UiTheme.Accents`; settings picks it up automatically. |
| A system hotkey | Add a setting, record it in Settings, pass it in `App.ApplySystemHotkeys`, handle the id in `App.HandleSystemHotkey`. |
| A test check | Add assertions to `Selftest/LogicChecks.Run()`; they run during `--selftest` and print PASS/FAIL plus a summary. |
