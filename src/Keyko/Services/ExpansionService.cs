using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using Keyko.Interop;
using Keyko.Models;

namespace Keyko.Services;

/// <summary>
/// Text expansion: a low-level keyboard hook watches typed characters and
/// replaces abbreviations with their replacement text as you type.
/// Respects pause mode, app exclusions and per-shortcut app scoping.
///
/// Characters are translated with ToUnicodeEx against the foreground window's
/// keyboard layout and the live modifier state, so shifted punctuation such as
/// ':' '@' '?' '!' or curly quotes is captured exactly as typed.
/// </summary>
public sealed class ExpansionService : IDisposable
{
    private readonly object _gate = new();
    private readonly Dictionary<string, ShortcutAction> _expansions = new(StringComparer.Ordinal);
    private readonly StringBuilder _buffer = new();
    private IntPtr _hook;
    private Native.LowLevelKeyboardProc? _proc;
    private Thread? _pump;
    private uint _pumpThreadId;
    private bool _enabled = true;
    private bool _disposed;

    public void Start()
    {
        if (!OperatingSystem.IsWindows() || _pump is not null) return;

        // Install the hook on its own message-pumping thread so callbacks never block the UI
        // (a low-level hook is delivered to the thread that installed it).
        using var ready = new ManualResetEventSlim(false);
        _pump = new Thread(() =>
        {
            _pumpThreadId = Native.GetCurrentThreadId();
            _proc = HookProc;
            _hook = Native.SetWindowsHookExW(Native.WH_KEYBOARD_LL, _proc, Native.GetModuleHandleW(null), 0);
            ready.Set();
            if (_hook == IntPtr.Zero) return;
            while (Native.GetMessageW(out var msg, IntPtr.Zero, 0, 0))
                Native.DispatchMessageW(ref msg);
        })
        { IsBackground = true, Name = "Keyko.ExpansionHook" };
        _pump.Start();
        ready.Wait(TimeSpan.FromSeconds(2));
    }

    /// <summary>Refresh the abbreviation set from the current shortcut list.</summary>
    public void SetExpansions(IEnumerable<ShortcutAction> actions)
    {
        lock (_gate)
        {
            _expansions.Clear();
            foreach (var a in actions)
            {
                if (!a.Enabled || a.Type != ActionType.Expansion) continue;
                var abbrev = a.Abbreviation?.Trim();
                if (string.IsNullOrEmpty(abbrev)) continue;
                _expansions[abbrev] = a;
            }
        }
    }

    public void SetEnabled(bool value) => _enabled = value;

    private static bool Down(int vk) => (Native.GetAsyncKeyState(vk) & 0x8000) != 0;

    /// <summary>Translates a virtual key + scan code into the character the user actually typed.</summary>
    private static char Translate(uint vk, uint scanCode)
    {
        var state = new byte[256];
        if (Down(0x10)) state[0x10] = 0x80;                       // Shift
        if ((Native.GetAsyncKeyState(0x14) & 1) != 0) state[0x14] = 0x01; // Caps Lock toggled
        if (Down(0x5B)) state[0x5B] = 0x80;                       // Left Win
        if (Down(0x5C)) state[0x5C] = 0x80;                       // Right Win

        // Use the keyboard layout of the foreground window's thread (per-app layouts work).
        var hwnd = Native.GetForegroundWindow();
        var threadId = hwnd != IntPtr.Zero ? GetWindowThreadProcessId(hwnd, out _) : 0u;
        var layout = GetKeyboardLayout(threadId);

        var sb = new StringBuilder(8);
        // wFlags = 0x4: do not alter the keyboard state (safe for dead keys).
        var n = ToUnicodeEx(vk, scanCode, state, sb, sb.Capacity, 0x4, layout);
        if (n <= 0 || sb.Length == 0) return '\0';
        return sb[0];
    }

    private IntPtr HookProc(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode < 0)
            return Native.CallNextHookEx(_hook, nCode, wParam, lParam);

        var msg = wParam.ToInt64();
        if (msg is not (Native.WM_KEYDOWN_ or Native.WM_SYSKEYDOWN_))
            return Native.CallNextHookEx(_hook, nCode, wParam, lParam);

        var kbd = Marshal.PtrToStructure<Native.KBDLLHOOKSTRUCT>(lParam);
        var vk = kbd.vkCode;

        // Never re-process our own synthesized backspaces / replacement text (LLKHF_INJECTED = 0x10).
        if ((kbd.flags & 0x10) != 0)
            return Native.CallNextHookEx(_hook, nCode, wParam, lParam);

        // never interfere when paused or excluded
        if (KeykoState.Paused || KeykoState.IsExcluded(ForegroundMonitor.CurrentExe))
        {
            _buffer.Clear();
            return Native.CallNextHookEx(_hook, nCode, wParam, lParam);
        }

        if (vk is >= 0xA0 and <= 0xA5 || vk is 0x5B or 0x5C) // lone modifiers
            return Native.CallNextHookEx(_hook, nCode, wParam, lParam);

        if (vk == 0x08) // backspace erases from the buffer
        {
            if (_buffer.Length > 0) _buffer.Length--;
            return Native.CallNextHookEx(_hook, nCode, wParam, lParam);
        }

        // Shortcut combos are not typing: reset the word and let them through.
        if (Down(0x11) || Down(0x12)) // Ctrl (incl. AltGr) / Alt
        {
            _buffer.Clear();
            return Native.CallNextHookEx(_hook, nCode, wParam, lParam);
        }

        var ch = Translate(vk, kbd.scanCode);
        if (ch == '\0') // Enter, Tab, arrows, F-keys, dead keys, IME composition…
        {
            _buffer.Clear();
            return Native.CallNextHookEx(_hook, nCode, wParam, lParam);
        }
        if (ch == '\r' || ch == '\n' || ch == '\t')
        {
            _buffer.Clear();
            return Native.CallNextHookEx(_hook, nCode, wParam, lParam);
        }

        _buffer.Append(ch);
        if (_buffer.Length > 64) _buffer.Remove(0, _buffer.Length - 64);

        // find the longest matching abbreviation at the buffer tail
        ShortcutAction? match = null;
        int matchLen = 0;
        lock (_gate)
        {
            foreach (var (abbrev, action) in _expansions)
            {
                if (abbrev.Length <= matchLen) continue;
                if (_buffer.Length < abbrev.Length) continue;
                if (string.CompareOrdinal(_buffer.ToString(_buffer.Length - abbrev.Length, abbrev.Length), abbrev) == 0)
                {
                    match = action;
                    matchLen = abbrev.Length;
                }
            }
        }
        if (match is null)
            return Native.CallNextHookEx(_hook, nCode, wParam, lParam);

        // word boundary: the char before the abbreviation must be whitespace (or buffer start)
        if (_buffer.Length > matchLen && !char.IsWhiteSpace(_buffer[_buffer.Length - matchLen - 1]))
            return Native.CallNextHookEx(_hook, nCode, wParam, lParam);

        // per-shortcut app scoping ("only in" / "never in")
        if (!KeykoDispatch.AllowsOnForeground(match))
        {
            _buffer.Clear();
            return Native.CallNextHookEx(_hook, nCode, wParam, lParam);
        }

        // consume the abbreviation keystrokes and inject the replacement
        _buffer.Clear();
        if (matchLen > 1)
        {
            // one backspace press per remaining abbreviation character, as down/up pairs
            var backs2 = new Native.INPUT[(matchLen - 1) * 2];
            for (int i = 0; i < matchLen - 1; i++)
            {
                backs2[i * 2].type = Native.INPUT_KEYBOARD;
                backs2[i * 2].U.ki.wVk = 0x08;
                backs2[i * 2 + 1].type = Native.INPUT_KEYBOARD;
                backs2[i * 2 + 1].U.ki.wVk = 0x08;
                backs2[i * 2 + 1].U.ki.dwFlags = Native.KEYEVENTF_KEYUP;
            }
            Native.SendInput((uint)backs2.Length, backs2, Marshal.SizeOf<Native.INPUT>());
        }

        // wait a beat, then type the replacement
        Thread.Sleep(30);
        var settings = AppServices.Config?.Settings;
        var text = TemplateExpander.Expand(match.Target, settings);
        var shiftEnter = settings?.ExpansionShiftEnterNewline == true;
        var batch = new List<Native.INPUT>(text.Length * 2 + 8);
        void Flush()
        {
            if (batch.Count == 0) return;
            Native.SendInput((uint)batch.Count, batch.ToArray(), Marshal.SizeOf<Native.INPUT>());
            batch.Clear();
        }
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            // Unicode SendInput drops control characters in most edit controls, so line breaks
            // and tabs are sent as real Enter / Tab keystrokes (CRLF counts as one line break).
            if (c == '\r' || c == '\n')
            {
                if (c == '\r' && i + 1 < text.Length && text[i + 1] == '\n') i++;
                Flush();
                if (shiftEnter)
                {
                    // Chat apps send on Enter: hold Shift so the line break is inserted instead.
                    AddRaw(batch, 0x10, 0x2A, false); // Shift down
                    AddKey(batch, 0x0D, 0x1C);       // Enter down + up
                    AddRaw(batch, 0x10, 0x2A, true);  // Shift up
                }
                else
                {
                    AddKey(batch, 0x0D, 0x1C); // Enter
                }
                Flush();
                Thread.Sleep(8);           // let apps create the new paragraph before the next line
                continue;
            }
            if (c == '\t')
            {
                Flush();
                AddKey(batch, 0x09, 0x0F); // Tab
                Flush();
                Thread.Sleep(4);
                continue;
            }
            if (char.IsSurrogatePair(text, i))
            {
                batch.Add(Uni(text[i], false));
                batch.Add(Uni(text[i + 1], false));
                batch.Add(Uni(text[i + 1], true));
                batch.Add(Uni(text[i], true));
                i++;
            }
            else
            {
                batch.Add(Uni(text[i], false));
                batch.Add(Uni(text[i], true));
            }
            if (batch.Count >= 40) Flush();
        }
        Flush();

        return new IntPtr(1); // swallow the final keystroke
    }

    private static void AddKey(List<Native.INPUT> batch, ushort vk, ushort scan)
    {
        AddRaw(batch, vk, scan, false);
        AddRaw(batch, vk, scan, true);
    }

    private static void AddRaw(List<Native.INPUT> batch, ushort vk, ushort scan, bool up)
    {
        var inp = new Native.INPUT { type = Native.INPUT_KEYBOARD };
        inp.U.ki.wVk = vk;
        inp.U.ki.wScan = scan;
        if (up) inp.U.ki.dwFlags = Native.KEYEVENTF_KEYUP;
        batch.Add(inp);
    }

    private static Native.INPUT Uni(char c, bool up)
    {
        var i = new Native.INPUT { type = Native.INPUT_KEYBOARD };
        i.U.ki.wScan = (ushort)c;
        i.U.ki.dwFlags = Native.KEYEVENTF_UNICODE | (up ? Native.KEYEVENTF_KEYUP : 0);
        return i;
    }

    [DllImport("user32.dll")]
    private static extern IntPtr GetKeyboardLayout(uint idThread);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int ToUnicodeEx(uint wVirtKey, uint wScanCode, byte[] lpKeyState,
        [Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pwszBuff, int cchBuff, uint wFlags, IntPtr dwhkl);

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        try
        {
            if (_hook != IntPtr.Zero) Native.UnhookWindowsHookEx(_hook);
            if (_pumpThreadId != 0)
                Native.PostThreadMessageW(_pumpThreadId, Native.WM_QUIT, IntPtr.Zero, IntPtr.Zero);
        }
        catch { /* shutting down */ }
    }
}
