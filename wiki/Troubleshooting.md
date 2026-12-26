# Troubleshooting

| Symptom | Likely cause | Fix |
| --- | --- | --- |
| A shortcut does nothing | Combo failed to register (conflict banner / Insights doctor), or Keyko is paused, or the foreground app is excluded / out of scope | Check the conflict banner; look at **Insights → Hotkey doctor**; resume with `Ctrl+P` or `Keyko.exe resume`; empty **App exclusions** / **Only in** / **Never in** as appropriate. |
| "Hotkey(s) … couldn't be registered" | Another app owns the combo, or Windows reserves it (`Win+L`, `Win+G`, `Win+T`…) | Pick a different combo in the editor; the conflict warning updates as you record. |
| Hotkeys work in normal apps but not in Task Manager / an elevated app | Keyko runs unelevated | Enable **Run with administrator rights** in Settings (UAC prompts once) or restart via the tray → **Restart as administrator**. |
| Snippet copies but does not paste | The target app blocks synthetic `Ctrl+V`, or you have Secure Desktop / UAC prompt focused | Paste manually with `Ctrl+V` (the clipboard already holds the text), or use a Key sequence (`{Ctrl+V}`). |
| "Another app is holding the clipboard" | A clipboard manager keeps overwriting the clipboard | Retry, pause/disable the clipboard manager, or whitelist Keyko. |
| Text expansion never triggers | Expansion shortcut disabled, abbreviation empty, not at a word boundary, typed inside an excluded app, or Keyko paused | Check the row toggle, abbreviation spelling (case-sensitive), foreground app exclusions, and pause state. |
| Webhook toast says "returned 404/500" | Remote endpoint rejected the request | Verify URL, method and body (placeholders expand at fire time); try **Test run** in the editor. |
| Script toast shows a PowerShell error | Script wrote to stderr and exited non-zero | Run the same script interactively via `powershell -NoProfile -Command -`; remember the 30 s timeout. |
| Scheduled shortcut did not run | Keyko paused, schedule disabled, or the timer had not ticked yet | Resume; verify the schedule chip and the 20 s tick; check the shortcut's `LastFiredAt`. |
| Launcher hotkey does nothing | Search hotkey combo is taken or disabled | Re-record it in **Settings → System hotkeys**; open the overlay from the tray's **Quick search…**. |
| CLI says "Keyko isn't reachable" | App not running, or a second instance was started without a verb | Start Keyko first; verbs are recognised only as the first argument; run `Keyko.exe help` to see them. |
| Keyko window won't close | Closing hides to tray by design | Quit from the tray menu → **Exit** or `Keyko.exe exit`. |
| Fonts look like Segoe UI | Pristina is missing (non-Windows platforms or stripped Windows font set) | Install/restore Pristina on Windows; on other systems Keyko falls back to Inter / Segoe UI by design. |
| Config change ignored | File edited while the app was running | Run `Keyko.exe reload`, or restart Keyko. Keep a backup; malformed JSON falls back to defaults. |
| App starts on logon unelevated despite admin mode | `schtasks` failed, so the Run key was used as fallback | Re-save **Launch at Windows startup** while elevated, or run Keyko as admin and enable it again. |
| Linux tarball crashes on NixOS: "Couldn't find a valid ICU package installed on the system" | The standalone Linux release tarball is an FHS .NET bundle; NixOS keeps ICU/libstdc++/X11 in `/nix/store` and has no global `/usr/lib` | Use the flake package (`nix run github:Marin-Kitagawa/keyko`) or run `./Keyko-nixos` from the Linux tarball (adds a cached nixpkgs ICU/libstdc++/X11/GL library set on `LD_LIBRARY_PATH`; needs the FHS interpreter from `programs.nix-ld.enable` for any tarball binary). See `nix/README.md`. |
