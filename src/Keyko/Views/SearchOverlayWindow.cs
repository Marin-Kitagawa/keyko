using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Keyko.Models;
using Keyko.Services;
using Keyko.ViewModels;

namespace Keyko.Views;

/// <summary>
/// The launcher overlay: fuzzy-search shortcuts, system actions and installed apps from one
/// glass panel. Also evaluates arithmetic, opens URLs, runs "&gt; commands" and falls back to
/// a web search. Enter runs the top hit, arrows navigate, Esc closes.
/// </summary>
public sealed class SearchOverlayWindow : Window
{
    private readonly MainViewModel _main;
    private readonly TextBox _search = new()
    {
        FontSize = 22,
        Watermark = "Search shortcuts, apps, actions — or type 12*3, a URL, > command…",
        BorderThickness = new Thickness(0),
        Background = Brushes.Transparent,
    };
    private readonly ListBox _results = new()
    {
        Background = Brushes.Transparent,
        BorderThickness = new Thickness(0),
    };
    private readonly TextBlock _hint = new()
    {
        FontSize = 12.5,
        Opacity = 0.75,
        TextWrapping = TextWrapping.Wrap,
        Text = "Enter run · ↑↓ choose · Esc close · try  12*3  ·  github.com  ·  > ipconfig",
    };

    private List<SearchResult> _items = new();
    private readonly List<string> _apps = new();
    private static readonly Regex UrlLike = new(@"^(https?://)?[\w-]+(\.[\w-]+)+(:\d+)?([/?#]\S*)?$", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private sealed record SearchResult(string Glyph, string Name, string Sub, Action Run, ShortcutItemViewModel? Item, int Score = 0);

    public SearchOverlayWindow(MainWindow owner)
    {
        _main = (MainViewModel)owner.DataContext!;
        UiTheme.TagWindow(this);
        SystemDecorations = SystemDecorations.None;
        ShowActivated = true;
        ShowInTaskbar = false;
        Topmost = true;
        TransparencyLevelHint = UiTheme.IsClassic ? [WindowTransparencyLevel.AcrylicBlur] : [WindowTransparencyLevel.None];
        Background = Brushes.Transparent;
        Width = 680;
        Height = 520;
        WindowStartupLocation = WindowStartupLocation.Manual;
        Title = "Keyko Search";

        var glyphFont = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets");
        var accent = (IBrush?)Application.Current?.Resources["Accent1"] ?? Brushes.HotPink;

        _results.ItemTemplate = new FuncDataTemplate<SearchResult>((r, _) =>
        {
            if (r is null) return new Panel();
            var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("30,*,Auto"), Margin = new Thickness(2, 5) };
            grid.Children.Add(new TextBlock
            {
                Text = r.Glyph,
                FontFamily = glyphFont,
                FontSize = 16,
                Foreground = accent,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center,
            });
            var name = new TextBlock
            {
                Text = r.Name,
                FontSize = 16,
                TextTrimming = TextTrimming.CharacterEllipsis,
                VerticalAlignment = VerticalAlignment.Center,
            };
            Grid.SetColumn(name, 1);
            grid.Children.Add(name);
            var sub = new TextBlock
            {
                Text = r.Sub,
                FontSize = 12.5,
                Opacity = 0.7,
                Margin = new Thickness(12, 0, 4, 0),
                VerticalAlignment = VerticalAlignment.Center,
            };
            Grid.SetColumn(sub, 2);
            grid.Children.Add(sub);
            return grid;
        }, true);

        var stack = new StackPanel { Margin = new Thickness(16, 12, 16, 12) };
        stack.Children.Add(_search);
        stack.Children.Add(new Border
        {
            Height = 1,
            Margin = new Thickness(0, 8, 0, 6),
            Background = (IBrush?)Application.Current?.Resources["Divider"] ?? Brushes.Gray,
        });
        _results.MaxHeight = 360;
        stack.Children.Add(_results);
        stack.Children.Add(_hint);

        Content = new Border
        {
            CornerRadius = new CornerRadius(18),
            Background = (IBrush?)Application.Current?.Resources["CardBgStrong"] ?? Brushes.Black,
            BorderBrush = (IBrush?)Application.Current?.Resources["CardBorder"] ?? Brushes.Gray,
            BorderThickness = new Thickness(1),
            BoxShadow = BoxShadows.Parse("0 24 70 -18 #99000000"),
            ClipToBounds = true,
            Child = stack,
        };

        Position = CenterOn(owner);

        _search.TextChanged += (_, _) => Refill();
        _search.KeyDown += (_, e) =>
        {
            switch (e.Key)
            {
                case Key.Escape:
                    Close();
                    e.Handled = true;
                    break;
                case Key.Enter:
                    if (_items.Count > 0) Run(_items[Math.Clamp(_results.SelectedIndex, 0, _items.Count - 1)]);
                    e.Handled = true;
                    break;
                case Key.Down:
                    Move(1);
                    e.Handled = true;
                    break;
                case Key.Up:
                    Move(-1);
                    e.Handled = true;
                    break;
            }
        };
        _results.DoubleTapped += (_, _) => { if (_results.SelectedItem is SearchResult r) Run(r); };
        _results.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter && _results.SelectedItem is SearchResult r) { Run(r); e.Handled = true; }
            else if (e.Key == Key.Escape) { Close(); e.Handled = true; }
        };
        Opened += (_, _) =>
        {
            Refill();
            _search.Focus();
            Activate();
        };
        KeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape) { Close(); e.Handled = true; }
            else if (e.Key == Key.Down) { Move(1); e.Handled = true; }
            else if (e.Key == Key.Up) { Move(-1); e.Handled = true; }
        };

        ScanApps();
    }

    private void Move(int delta)
    {
        if (_items.Count == 0) return;
        var cur = _results.SelectedIndex < 0 ? 0 : _results.SelectedIndex;
        _results.SelectedIndex = Math.Clamp(cur + delta, 0, _items.Count - 1);
        _results.ScrollIntoView(_results.SelectedIndex);
    }

    private PixelPoint CenterOn(Window owner)
    {
        var ox = owner.Position;
        var scale = owner.RenderScaling;
        var x = ox.X + (int)((owner.Bounds.Width - Width) * scale / 2);
        var y = ox.Y + (int)(120 * scale);
        return new PixelPoint(x, y);
    }

    private void Run(SearchResult r)
    {
        Close();
        try { r.Run(); }
        catch (Exception ex) { ToastService.Show("Couldn't run that", ex.Message, "\uE783", settings: null); }
    }

    private void Refill()
    {
        var q = _search.Text?.Trim() ?? "";
        var results = new List<SearchResult>();

        // ---- "> command" mode: run a hidden shell command ----
        if (q.StartsWith('>'))
        {
            var cmd = q[1..].Trim();
            if (cmd.Length > 0)
            {
                results.Add(new SearchResult("\uE756", cmd, "Run command (hidden cmd /c)", () =>
                {
                    Process.Start(new ProcessStartInfo("cmd.exe")
                    {
                        Arguments = "/c " + cmd,
                        UseShellExecute = false,
                        CreateNoWindow = true,
                    });
                }, null, 10_000));
                _hint.Text = "Enter runs the command hidden via cmd /c · Esc closes";
            }
            else
            {
                _hint.Text = "Type a command after > — e.g.  > ipconfig  or  > shutdown /a";
            }
            Finish(results, q);
            return;
        }

        if (q.Length > 0)
        {
            // ---- calculator ----
            if (ExpressionEvaluator.TryEvaluate(q, out _, out var formatted))
            {
                results.Add(new SearchResult("\uE8EF", $"{q} = {formatted}", "Enter copies the result", () =>
                {
                    ClipboardText.SetText(formatted);
                    ToastService.Show("Copied result", formatted, "\uE8C8", settings: AppServices.Config.Settings);
                }, null, 5_000));
            }

            // ---- URL ----
            if (UrlLike.IsMatch(q))
            {
                var url = q.StartsWith("http", StringComparison.OrdinalIgnoreCase) ? q : "https://" + q;
                results.Add(new SearchResult("\uE774", "Open " + q, "Open in the default browser", () =>
                {
                    Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
                }, null, 4_000));
            }
        }

        // ---- shortcuts ----
        foreach (var item in _main.Items)
        {
            if (!item.IsEnabled) continue;
            var score = q.Length == 0 ? 0 : Score(q, item.Name, item.Description, item.Category, item.HotkeyDisplay, item.Model.Abbreviation, item.Model.Target);
            if (q.Length > 0 && score <= 0) continue;
            var boosted = score + (item.Model.Favorite ? 25 : 0) + Math.Min(20, item.Model.RunCount);
            results.Add(new SearchResult(item.TileFluentGlyph, item.Name,
                (item.HasHotkey ? item.HotkeyDisplay : "no hotkey") + " · " + item.Category,
                () => _ = _main.ExecuteAsync(item.Model, manual: true), item, boosted));
        }

        // ---- system actions ----
        if (q.Length > 0)
        {
            foreach (var a in SystemActionInfo.All)
            {
                var score = Score(q, a.Name);
                if (score <= 0) continue;
                results.Add(new SearchResult(a.Glyph, a.Name, "System action",
                    () => _ = _main.ExecuteAsync(new ShortcutAction
                    {
                        Name = a.Name,
                        Type = ActionType.System,
                        Target = a.Kind.ToString(),
                        Category = "System",
                        Description = "Run from the launcher",
                    }, manual: true), null, score - 5));
            }
        }

        // ---- installed apps (Start Menu shortcuts) ----
        if (q.Length > 0)
        {
            foreach (var app in _apps)
            {
                var appName = Path.GetFileNameWithoutExtension(app);
                var score = Score(q, appName);
                if (score <= 0) continue;
                var captured = app;
                results.Add(new SearchResult("\uE71D", appName, "App",
                    () => Process.Start(new ProcessStartInfo(captured) { UseShellExecute = true }), null, score - 8));
            }
        }

        // ---- web search fallback ----
        if (q.Length > 0 && !q.StartsWith('>'))
        {
            var query = q;
            var webScore = results.Count == 0 ? 1 : -1;
            results.Add(new SearchResult("\uE774", $"Search the web for “{q}”", "Google · opens in your browser", () =>
            {
                Process.Start(new ProcessStartInfo("https://www.google.com/search?q=" + Uri.EscapeDataString(query)) { UseShellExecute = true });
            }, null, webScore));
        }

        if (q.Length == 0 && results.Count == 0)
            results.Add(new SearchResult("\uE721", "Start typing…", "shortcuts, apps, actions — or a calculation", () => { }, null, 0));

        if (q.Length > 0 && !q.StartsWith('>'))
            _hint.Text = "Enter run · ↑↓ choose · Esc close · try  12*3  ·  github.com  ·  > ipconfig";
        Finish(results, q);
    }

    private void Finish(List<SearchResult> results, string q)
    {
        var ordered = results.OrderByDescending(r => r.Score).ThenBy(r => r.Name, StringComparer.OrdinalIgnoreCase).Take(14).ToList();
        _items = ordered;
        _results.ItemsSource = _items;
        if (_items.Count > 0) _results.SelectedIndex = 0;
    }

    /// <summary>Higher is better; 0 means no match. Word-start and prefix hits beat loose subsequences.</summary>
    private static int Score(string query, params string?[] fields)
    {
        var best = 0;
        for (int i = 0; i < fields.Length; i++)
        {
            var weight = i == 0 ? 1.0 : i == 1 ? 0.85 : 0.45;
            var s = ScoreOne(query, fields[i] ?? "");
            if (s > 0) best = Math.Max(best, (int)(s * weight) + (i == 0 ? 10 : 0));
        }
        return best;
    }

    private static int ScoreOne(string query, string text)
    {
        if (text.Length == 0) return 0;
        var q = query.ToLowerInvariant();
        var t = text.ToLowerInvariant();
        if (t == q) return 140;
        var idx = t.IndexOf(q, StringComparison.Ordinal);
        if (idx == 0) return 120;
        if (idx > 0) return (t[idx - 1] == ' ' ? 100 : 80) - Math.Min(20, idx);

        // word-start subsequence: every char of q starts a word in t ("nsc" → "New Shortcut")
        var words = t.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (q.Length >= 2 && words.Length > 1 && q.All(c => words.Any(w => w.Length > 0 && w[0] == c)))
            return 60;

        // loose subsequence match in order
        int ti = 0, matched = 0, consecutive = 0, streaks = 0;
        foreach (var c in q)
        {
            var found = t.IndexOf(c, ti);
            if (found < 0) return 0;
            if (found == ti) { consecutive++; streaks = Math.Max(streaks, consecutive); }
            else consecutive = 0;
            matched++;
            ti = found + 1;
        }
        return matched == q.Length ? 20 + Math.Min(15, streaks * 3) : 0;
    }

    private void ScanApps()
    {
        try
        {
            var dirs = new[]
            {
                Environment.GetFolderPath(Environment.SpecialFolder.StartMenu),
                Environment.GetFolderPath(Environment.SpecialFolder.CommonStartMenu),
            };
            foreach (var dir in dirs.Where(d => d.Length > 0))
                foreach (var f in Directory.EnumerateFiles(dir, "*.lnk", SearchOption.AllDirectories))
                    _apps.Add(f);
            _apps.Sort(StringComparer.OrdinalIgnoreCase);
        }
        catch { /* start menu scan is best-effort */ }
    }
}
