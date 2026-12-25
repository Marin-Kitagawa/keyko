# FAQ

### Is Keyko a cloud app?
No. Everything is local: one JSON file, an in-memory clipboard ring, no telemetry, no accounts. Webhooks and scripts only contact what you configure.

### Does it need administrator rights?
No. Normal mode works for unelevated apps. Admin mode is optional and only needed so hotkeys reach elevated windows.

### Why does Keyko hide instead of closing?
It is a tray-resident launcher; closing the window should not stop your hotkeys. Use **Exit** to really quit.

### Are Linux/macOS builds supported?
They are experimental builds: the UI, config, snippets and theming build and launch, but global hotkeys, text expansion, tray autostart, the colour picker and OCR are Windows-only. CI builds them for convenience.

### What is `{clipboard}` in a Snippet?
It is replaced by the clipboard text at the moment the shortcut fires. The previous clipboard is overwritten by the expanded snippet, then pasted.

### Can I use the same shortcut in different apps?
Use **Only in these apps** / **Never in these apps** on the shortcut. For different kinds of work entirely, create profiles in Settings and cycle them.

### How do I move Keyko to a new PC?
Settings → **Export full backup**, copy the JSON, then **Restore backup** on the new machine. Re-record system hotkeys if they conflict with other apps there.

### Where are the logs?
There is no log file; errors surface as toasts. Fatal startup messages go to stderr (run from a terminal to see them).
