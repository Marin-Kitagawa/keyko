using System;
using System.Text.RegularExpressions;

namespace Keyko.Services;

/// <summary>
/// Expands {placeholders} inside shortcut targets, snippets, scripts, webhook bodies and
/// command arguments at fire time.
///
///   {clipboard} or {selection}   current clipboard text
///   {date} / {date:yyyy-MM-dd}   current date (optional .NET format)
///   {time} / {time:HH:mm}        current time (optional format)
///   {datetime}                   yyyy-MM-dd HH:mm
///   {env:NAME}                   environment variable ("" when unset)
///   {app} {title}                foreground process name / window title
///   {profile} {user} {home} {temp}
///   {url:clipboard} {upper:clipboard} {lower:clipboard} {trim:clipboard} {oneline:clipboard}
/// Unknown placeholders are left untouched so literal braces (JSON, regex, ...) survive.
/// </summary>
public static class TemplateExpander
{
    private static readonly Regex Token = new(@"\{([a-zA-Z][a-zA-Z0-9]*)(?::([^{}]*))?\}", RegexOptions.Compiled);

    public static bool Contains(string? text) => !string.IsNullOrEmpty(text) && text.IndexOf('{') >= 0 && Token.IsMatch(text);

    public static string Expand(string? text, Models.AppSettings? settings = null)
    {
        if (string.IsNullOrEmpty(text) || text.IndexOf('{') < 0) return text ?? "";
        if (!Token.IsMatch(text)) return text;
        return Token.Replace(text, m =>
        {
            var name = m.Groups[1].Value.ToLowerInvariant();
            var arg = m.Groups[2].Success ? m.Groups[2].Value : null;
            try
            {
                return name switch
                {
                    "clipboard" or "selection" => Transform(ClipboardText.GetText() ?? "", arg),
                    "date" => DateTime.Now.ToString(string.IsNullOrWhiteSpace(arg) ? "yyyy-MM-dd" : arg!),
                    "time" => DateTime.Now.ToString(string.IsNullOrWhiteSpace(arg) ? "HH:mm" : arg!),
                    "datetime" => DateTime.Now.ToString(string.IsNullOrWhiteSpace(arg) ? "yyyy-MM-dd HH:mm" : arg!),
                    "env" => string.IsNullOrEmpty(arg) ? "" : Environment.GetEnvironmentVariable(arg!) ?? "",
                    "app" => ForegroundMonitor.CurrentExe,
                    "title" => ForegroundMonitor.CurrentTitle,
                    "profile" => settings?.ActiveProfile ?? "",
                    "user" => Environment.UserName,
                    "home" => Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                    "temp" => System.IO.Path.GetTempPath().TrimEnd('\\', '/'),
                    _ => m.Value,
                };
            }
            catch
            {
                return m.Value;
            }
        });
    }

    private static string Transform(string text, string? arg)
    {
        if (string.IsNullOrWhiteSpace(arg)) return text;
        return arg.Trim().ToLowerInvariant() switch
        {
            "url" => Uri.EscapeDataString(text),
            "upper" => text.ToUpperInvariant(),
            "lower" => text.ToLowerInvariant(),
            "trim" => text.Trim(),
            "oneline" => text.Replace("\r", " ").Replace("\n", " ").Replace("\t", " "),
            _ => text,
        };
    }
}
