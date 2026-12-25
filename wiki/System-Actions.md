# System actions

<a id="system-actions"></a>
The 71 built-in actions drive Windows directly through Win32 calls, synthesized keys and shell URIs — nothing extra to install. Choose one in the editor's **System action** picker, or set `Target` to its kind name in a config or CLI `System` shortcut.

| Action | `Target` value | What it does |
| --- | --- | --- |
| **Media & volume** |  |  |
| Mute / unmute volume | `VolumeMute` | Mute / unmute volume |
| Volume up | `VolumeUp` | Volume up |
| Volume down | `VolumeDown` | Volume down |
| Play / pause media | `MediaPlayPause` | Play / pause media |
| Next media track | `MediaNextTrack` | Next media track |
| Previous media track | `MediaPreviousTrack` | Previous media track |
| Stop media | `MediaStop` | Stop media |
| **Panels & shells** |  |  |
| Open clipboard history | `ClipboardHistory` | Sends Win+V |
| Open quick settings | `QuickSettings` | Sends Win+A |
| Open notification center | `NotificationCenter` | Sends Win+N |
| Open widgets board | `Widgets` | Sends Win+W |
| Open search panel | `SearchPanel` | Sends Win+S |
| Open Task View | `TaskView` | Sends Win+Tab |
| Open cast panel | `CastPanel` | Sends Win+K |
| Open project panel | `ProjectPanel` | Sends Win+P |
| Open Start menu | `StartMenu` | Taps the Win key |
| Open Game Bar | `GameBar` | Sends Win+G |
| **Display & screen** |  |  |
| Turn monitor off | `MonitorOff` | Turn monitor off |
| Snipping overlay | `ScreenshotTool` | Snipping overlay via Win+Shift+S |
| Screenshot full screen | `ScreenshotFull` | Full-screen capture via Win+PrtScn (saves to Pictures\Screenshots) |
| Open emoji panel | `EmojiPanel` | Sends Win+. |
| **Power & session** |  |  |
| Lock the PC | `Lock` | Lock the PC |
| Put the PC to sleep | `Sleep` | Put the PC to sleep |
| Hibernate the PC | `Hibernate` | Hibernate the PC |
| Restart the PC | `Restart` | Restart the PC |
| Shut the PC down | `ShutDown` | Shut the PC down |
| **Windows & apps** |  |  |
| Open Task Manager | `TaskManager` | Open Task Manager |
| Show desktop | `ShowDesktop` | Sends Win+D |
| Minimize all windows | `MinimizeAll` | Sends Win+M |
| Open the Run dialog | `RunDialog` | Sends Win+R |
| Open File Explorer | `ExplorerHome` | Sends Win+E |
| Open Windows Settings | `SettingsApp` | Sends Win+I |
| Close the active window | `CloseWindow` | Posts WM_CLOSE to the foreground window |
| Switch between apps | `SwitchApps` | Sends Alt+Tab to cycle open windows |
| **Shell places & terminals** |  |  |
| Open Downloads folder | `OpenDownloads` | Open Downloads folder |
| Open Documents folder | `OpenDocuments` | Open Documents folder |
| Open Pictures folder | `OpenPictures` | Open Pictures folder |
| Open Desktop folder | `OpenDesktopFolder` | Open Desktop folder |
| Open Recycle Bin | `RecycleBin` | Open Recycle Bin |
| Empty the Recycle Bin | `EmptyRecycleBin` | Empties the Recycle Bin without confirmation, progress UI or sound |
| Open a terminal window | `OpenTerminal` | Opens Windows Terminal if installed, otherwise PowerShell |
| Open the Startup folder | `OpenStartupApps` | Opens the user's Startup folder |
| Open Recent files | `OpenRecent` | Opens the Recent files folder |
| Open the Temp folder | `OpenTempFolder` | Opens the current user's Temp folder |
| Open Control Panel | `OpenControlPanel` | Launches control.exe |
| **Clipboard & input** |  |  |
| Clear the clipboard | `ClearClipboard` | Empties the Windows clipboard through the Win32 clipboard API |
| Paste as plain text | `PasteAsPlainText` | Sends Win+Ctrl+V (Windows 11 clipboard paste as plain text) |
| Mute / unmute microphone | `MicMute` | Sends Win+Alt+K (Windows 11 microphone mute) |
| Type today's date | `InsertDate` | Types the current date (yyyy-MM-dd) at the cursor |
| Type the current time | `InsertTime` | Types the current time (HH:mm) at the cursor |
| **Window management** |  |  |
| Snap window left | `SnapLeft` | Moves and resizes the foreground window to the left work-area half |
| Snap window right | `SnapRight` | Moves and resizes the foreground window to the right work-area half |
| Maximize / restore window | `SnapMaximize` | Maximizes or restores the foreground window |
| Toggle always on top | `AlwaysOnTop` | Toggles WS_EX_TOPMOST on the foreground window |
| Window transparency up | `TransparencyUp` | Raises the foreground window's layered alpha by 32 (min 120) |
| Window transparency down | `TransparencyDown` | Lowers the foreground window's layered alpha by 32 (min 120) |
| Next virtual desktop | `VirtualDesktopNext` | Sends Ctrl+Win+Right |
| Previous virtual desktop | `VirtualDesktopPrevious` | Sends Ctrl+Win+Left |
| Move window to left desktop | `MoveWindowLeft` | Sends Win+Shift+Left |
| Move window to right desktop | `MoveWindowRight` | Sends Win+Shift+Right |
| **Tools** |  |  |
| Color picker (copy hex) | `ColorPicker` | Fullscreen overlay; click anywhere to copy the pixel colour as #RRGGBB |
| Copy text from screen (OCR) | `OcrRegion` | Drag a rectangle; Windows OCR copies the recognised text to the clipboard |
| Cycle case of selection | `CaseCycle` | Copies the selection, cycles UPPER → lower → Title case, and pastes it back |
| Pause / resume Keyko | `PauseKeyko` | Toggles the global pause flag |
| **Settings pages** |  |  |
| Open Sound settings | `OpenSoundSettings` | Opens ms-settings:sound |
| Open Bluetooth settings | `OpenBluetoothSettings` | Opens ms-settings:bluetooth |
| Open Display settings | `OpenDisplaySettings` | Opens ms-settings:display |
| Open Network settings | `OpenNetworkSettings` | Opens ms-settings:network |
| Open Windows Update | `OpenWindowsUpdate` | Opens ms-settings:windowsupdate |
| Open Taskbar settings | `OpenTaskbarSettings` | Opens ms-settings:taskbar |
| Open Default apps | `OpenDefaultApps` | Opens ms-settings:defaultapps |

- **Panels, media, window management and clipboard** use `SendInput` / `keybd_event` (the Win-key combos are synthesized after your physical modifiers are released).
- **Power and display** call `LockWorkStation`, `SetSuspendState`, `shutdown`, `SendMessageW(WM_SYSCOMMAND, SC_MONITORPOWER)` and the shell.
- **Shell places** open `shell:* URIs or +ms-settings:* pages through the default shell; +OpenTerminal` prefers Windows Terminal and falls back to PowerShell.
- **Colour picker, OCR and case cycle** show the overlays or drive the clipboard directly (see `Services/Overlays.cs` and `ActionRunner.CycleSelectionCase`).
- Shell-owned combos that Windows itself intercepts (`Win+T`, `Win+G`, `Win+L`…) cannot be claimed by any launcher; Keyko detects refused registrations and names them instead of failing silently.
