# Shortcut types and placeholders

| Type (`Type` value) | What it does |
| --- | --- |
| Application (`0`) | `Process.Start` with shell execute; `Target` is the program path, `Arguments` and `WorkingDirectory` are passed through. All three expand placeholders. |
| Folder (`1`) | Opens the folder in File Explorer. |
| Website (`2`) | Opens the URL in the default browser. |
| Command (`3`) | Runs `cmd.exe /c <expanded target>` hidden (`CreateNoWindow`). Placeholders expand first. |
| Text snippet (`4`) | Expands placeholders, writes the text to the clipboard, reads it back to verify (retrying once), waits for your physical modifiers to be released, then sends `Ctrl+V` — so it types anywhere: terminals, games, editors, password prompts (where paste is allowed). |
| Key sequence (`5`) | Sends a macro with `SendInput`: literal text (layout-independent Unicode), special keys in braces, held modifiers and delays. See the token table below. No placeholder expansion — braces are syntax here. |
| System action (`6`) | `Target` is a `SystemActionKind` name (for example `VolumeMute`). Runs directly through Win32 / shell APIs; see [System actions](System-Actions). |
| Webhook (`7`) | `Target` is an `http://` or `https://` URL. `HttpMethod` selects GET, POST, PUT, PATCH, DELETE or HEAD; `Body` is sent for non-GET/HEAD methods. Body starting with `{` or `[` is sent as `application/json`, otherwise `text/plain; charset=utf-8`. 12 s timeout; non-2xx responses become an error toast. Both URL and body expand placeholders. |
| Script (`8`) | Runs a Windows PowerShell script hidden: `powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -WindowStyle Hidden -Command -` with the script on stdin. 30 s timeout; a non-zero exit code shows the first stderr line as the toast; timeout kills the process tree. The script expands placeholders first. |
| Text expansion (`9`) | Abbreviation + replacement typed in any app as you type. See [Text expansion](Using-Keyko#text-expansion). |

### Key sequence syntax

Key sequence shortcuts accept a small Clavier+-style macro language:

```text
Hello world{Enter}                      literal text, then the Enter key
{Ctrl+C}                                hold Ctrl, tap C, release Ctrl
{Ctrl+Shift+Esc}                        any number of modifiers plus a final key
{Win+R}                                 Win, Ctrl, Alt, Shift are recognised aliases
{Shift down}...{Shift up}               hold a key across several tokens
{Delay 250}                             wait 250 ms (capped at 10000 ms)
{{                                      a literal opening brace
```

| Token family | Accepted names |
| --- | --- |
| Modifiers | `Ctrl` / `Control`, `Alt`, `Shift`, `Win` / `Windows` |
| Editing & navigation | `Enter` / `Return`, `Tab`, `Esc` / `Escape`, `Space`, `Backspace` / `Back`, `Delete` / `Del`, `Insert` / `Ins`, `Home`, `End`, `PageUp` / `PgUp`, `PageDown` / `PgDn`, `Up`, `Down`, `Left`, `Right` |
| Function & system | `F1` … `F24`, `PrintScreen` / `PrtSc`, `CapsLock`, `NumLock`, `ScrollLock`, `Apps` / `Menu` |
| Media & volume | `VolumeUp`, `VolumeDown`, `VolumeMute`, `PlayPause` / `Play`, `Next`, `Prev` / `Previous` |
| Numpad | `Add`, `Subtract`, `Multiply`, `Divide` |

Notes:

- Plain characters are typed with `VkKeyScanW` when modifiers are held, or as Unicode when not. Unicode surrogate pairs (emoji) are handled.
- Unknown tokens in braces are skipped silently instead of typing garbage.
- Each token sequence flushes its `SendInput` batch before a delay; held modifiers are released when the macro ends.
- A hotkey's physical modifiers are waited out (up to 1.6 s) before any sequence or paste begins, so combos never bleed into the synthesized input.


Text fields expand placeholders at fire time. Expansion applies to Application (target, arguments, working directory), Folder, Website, Command, Text snippet, Webhook (URL and body), Script and Text expansion. Key sequence and System action values are never expanded.

| Placeholder | Value |
| --- | --- |
| {clipboard} or {selection} | Current clipboard text (empty string if none). |
| {date} | Today as `yyyy-MM-dd`. |
| {date:FORMAT} | Today formatted with a .NET format string, e.g. `{date:dddd}` or `{date:yyyy-MM-dd HH:mm}`. |
| {time} | Current time as `HH:mm`. |
| {time:FORMAT} | Current time with a .NET format string, e.g. `{time:HH:mm:ss}`. |
| {datetime} | `yyyy-MM-dd HH:mm` (or `{datetime:FORMAT}`). |
| {env:NAME} | Environment variable `NAME`, or empty string when unset. |
| {app} | Foreground process name without extension, lower-case (from the foreground poller). |
| {title} | Foreground window title. |
| {profile} | Active profile name. |
| {user} | Windows user name. |
| {home} | User profile folder. |
| {temp} | Temp folder path (no trailing slash). |
| {url:clipboard}, {url:selection} | Clipboard text percent-encoded with `Uri.EscapeDataString` — perfect for search URLs. |
| {upper:clipboard}, {lower:clipboard} | Clipboard text transformed. |
| {trim:clipboard}, {oneline:clipboard} | Clipboard text trimmed / newlines and tabs replaced by spaces. |

Examples:

```text
https://www.google.com/search?q={url:clipboard}          search the web for what you copied
## {date} — {title}{Enter}                               dated heading in a notes app
Hello {upper:user}! Today is {date:dddd}.                 snippet with dynamic text
{"text": "Deploy finished at {time} on {date}"}          JSON webhook body (quotes stay intact)
{user}                                                   a single placeholder, no prefix
```

Notes:

- Unknown placeholder names are left untouched, so literal JSON, regex and code braces survive. The regex only matches `{name}` or `{name:arg}` where `name` starts with a letter and `arg` contains no braces.
- `{clipboard}` reads the clipboard synchronously through Win32; in a Snippet the expanded text is then written back to the clipboard before pasting.
- In Script shortcuts the script is expanded before being piped to PowerShell — use PowerShell variables with `$` instead of braces, or escape literal braces as you normally would inside strings.
