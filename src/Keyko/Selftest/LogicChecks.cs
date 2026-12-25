using System;
using System.Linq;
using Keyko.Models;
using Keyko.Services;

namespace Keyko.Selftest;

/// <summary>Pure-logic assertions printed during `--selftest` (no input synthesis, no network).</summary>
public static class LogicChecks
{
    public static int Run()
    {
        int failed = 0, passed = 0;
        void Check(string name, bool ok)
        {
            if (ok) passed++; else failed++;
            Console.WriteLine($"CHECK {(ok ? "PASS" : "FAIL")} {name}");
        }
        bool Eval(string expr, string expected)
        {
            var ok = ExpressionEvaluator.TryEvaluate(expr, out _, out var f);
            return ok && f == expected;
        }

        // ---- calculator ----
        Check("eval precedence 2+3*4", Eval("2+3*4", "14"));
        Check("eval parens (2+3)*4", Eval("(2+3)*4", "20"));
        Check("eval power right-assoc 2^3^2", Eval("2^3^2", "512"));
        Check("eval unary -3+5", Eval("-3+5", "2"));
        Check("eval sqrt(16)+1", Eval("sqrt(16)+1", "5"));
        Check("eval modulo 10%3", Eval("10%3", "1"));
        Check("eval decimals 0.1+0.2", Eval("0.1+0.2", "0.3"));
        Check("eval rejects division by zero", !ExpressionEvaluator.TryEvaluate("1/0", out _, out _));
        Check("eval rejects plain words", !ExpressionEvaluator.TryEvaluate("7 zip", out _, out _));
        Check("eval rejects bare number", !ExpressionEvaluator.TryEvaluate("42", out _, out _));
        Check("eval rejects garbage", !ExpressionEvaluator.TryEvaluate("2+*3", out _, out _));

        // ---- template placeholders ----
        Environment.SetEnvironmentVariable("KEYKO_CHECK_VAR", "cozy");
        Check("template env", TemplateExpander.Expand("{env:KEYKO_CHECK_VAR}!") == "cozy!");
        Check("template unknown kept", TemplateExpander.Expand("{nope}") == "{nope}");
        Check("template json untouched", TemplateExpander.Expand("{\"text\":\"{date:yyyy}\"}") == "{\"text\":\"" + DateTime.Now.ToString("yyyy") + "\"}");
        Check("template date default", TemplateExpander.Expand("{date}") == DateTime.Now.ToString("yyyy-MM-dd"));
        Check("template date format", TemplateExpander.Expand("{date:yyyy}") == DateTime.Now.ToString("yyyy"));
        Check("template missing env empty", TemplateExpander.Expand("[{env:KEYKO_NOT_SET_XYZ}]") == "[]");
        Environment.SetEnvironmentVariable("KEYKO_CHECK_VAR", null);

        // ---- hotkeys ----
        Check("hotkey parse/serialize", HotkeyGesture.TryParse("Ctrl+Alt+K", out var g) && g.ToString() == "Ctrl+Alt+K" && g.Display == "Ctrl + Alt + K");
        Check("hotkey win+shift", HotkeyGesture.TryParse("Win+Shift+S", out var g2) && (g2.ToWin32Modifiers() & 0x4000) != 0 && (g2.ToWin32Modifiers(noRepeat: false) & 0x4000) == 0);
        Check("hotkey rejects empty", !HotkeyGesture.TryParse("", out _));
        Check("hotkey rejects modifier-only", !HotkeyGesture.TryParse("Ctrl+Alt", out _));

        // ---- system actions ----
        Check("71 system actions", SystemActionInfo.All.Length == 71);
        Check("system actions unique", SystemActionInfo.All.Select(a => a.Kind).Distinct().Count() == SystemActionInfo.All.Length);
        Check("system actions named", SystemActionInfo.All.All(a => !string.IsNullOrWhiteSpace(a.Name) && !string.IsNullOrWhiteSpace(a.Glyph)));
        Check("system enum matches catalogue", Enum.GetValues<SystemActionKind>().All(k => SystemActionInfo.All.Any(a => a.Kind == k)));

        // ---- CLI verbs ----
        Check("cli verbs recognised", CliService.IsCliCommand(new[] { "run", "Google" }) && CliService.IsCliCommand(new[] { "status" }) && CliService.IsCliCommand(new[] { "add", "x" }));
        Check("cli non-verbs ignored", !CliService.IsCliCommand(new[] { "--minimized" }) && !CliService.IsCliCommand(new[] { "hello" }));

        Console.WriteLine($"CHECK summary: {passed} passed, {failed} failed");
        return failed;
    }
}
