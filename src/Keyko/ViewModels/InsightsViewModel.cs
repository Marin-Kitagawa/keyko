using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text;
using Avalonia.Media;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Keyko.Models;
using Keyko.Services;

namespace Keyko.ViewModels;

/// <summary>
/// Insights page: daily activity, usage bars, the hotkey doctor (armed/failed/conflicts)
/// and the clipboard ring, with CSV export.
/// </summary>
public partial class InsightsViewModel : ViewModelBase
{
    private readonly MainViewModel _main;
    private readonly ConfigService _config;

    public InsightsViewModel(MainViewModel main, ConfigService config)
    {
        _main = main;
        _config = config;
        ClipboardRing.Added += _ => OnRingChanged();
        Refresh();
    }

    public partial class UsageRow : ObservableObject
    {
        public string Name { get; init; } = "";
        public string Hotkey { get; init; } = "";
        public int Runs { get; init; }
        public double BarWidth { get; init; }
        public IBrush BarBrush { get; init; } = Brushes.Transparent;
    }

    public partial class DoctorRow : ObservableObject
    {
        public string Name { get; init; } = "";
        public string Hotkey { get; init; } = "";
        public string State { get; init; } = "";
        public string Note { get; init; } = "";
        public IBrush StateBrush { get; init; } = Brushes.Transparent;
    }

    public partial class RingRow : ObservableObject
    {
        public string Text { get; init; } = "";
        public string Preview { get; init; } = "";
    }

    public partial class ActivityRow : ObservableObject
    {
        public string Day { get; init; } = "";
        public string Count { get; init; } = "";
        public double BarHeight { get; init; }
        public IBrush BarBrush { get; init; } = Brushes.Transparent;
        public string Tooltip { get; init; } = "";
    }

    [ObservableProperty] private ObservableCollection<UsageRow> _usage = new();
    [ObservableProperty] private ObservableCollection<DoctorRow> _doctor = new();
    [ObservableProperty] private ObservableCollection<RingRow> _ring = new();
    [ObservableProperty] private ObservableCollection<ActivityRow> _activity = new();
    [ObservableProperty] private int _totalLaunches;
    [ObservableProperty] private int _armedCount;
    [ObservableProperty] private string _pausedText = "";
    [ObservableProperty] private int _todayCount;
    [ObservableProperty] private int _weekCount;
    [ObservableProperty] private int _activeDays;
    [ObservableProperty] private string _topShortcut = "—";
    [ObservableProperty] private string _topCategory = "—";

    public IBrush StateArmed => UiTheme.Brush("Success");
    public IBrush StateFailed => UiTheme.Brush("Danger");
    public IBrush AccentBrush => UiTheme.Brush("Accent1");
    public IBrush MutedBarBrush => UiTheme.Brush("CardBorder");

    public void Refresh()
    {
        var items = _main.Items.Where(i => i.HasHotkey).OrderByDescending(i => i.Model.RunCount).ToList();
        var max = Math.Max(1, items.Max(i => i.Model.RunCount));

        Usage.Clear();
        foreach (var i in items)
        {
            Usage.Add(new UsageRow
            {
                Name = i.Name,
                Hotkey = i.HotkeyDisplay,
                Runs = i.Model.RunCount,
                BarWidth = 40 + 260.0 * i.Model.RunCount / max,
                BarBrush = new LinearGradientBrush
                {
                    StartPoint = new Avalonia.RelativePoint(0, 0, Avalonia.RelativeUnit.Relative),
                    EndPoint = new Avalonia.RelativePoint(1, 0, Avalonia.RelativeUnit.Relative),
                    GradientStops =
                    {
                        new GradientStop(Color.Parse(_config.Settings.Accent1), 0),
                        new GradientStop(Color.Parse(_config.Settings.Accent2), 1),
                    },
                },
            });
        }

        // ---- activity: last 14 days ----
        var daily = _config.Settings.DailyLaunches;
        var today = DateTime.Today;
        var days = Enumerable.Range(0, 14).Select(offset => today.AddDays(-13 + offset)).ToList();
        var counts = days.Select(d => daily.TryGetValue(d.ToString("yyyy-MM-dd"), out var n) ? n : 0).ToList();
        var maxDay = Math.Max(1, counts.Max());
        Activity.Clear();
        for (int i = 0; i < days.Count; i++)
        {
            var d = days[i];
            var c = counts[i];
            Activity.Add(new ActivityRow
            {
                Day = d.ToString("ddd")[..2],
                Count = c > 0 ? c.ToString() : "",
                BarHeight = c == 0 ? 3 : 8 + 62.0 * c / maxDay,
                BarBrush = c == 0 ? UiTheme.Brush("CardBorder") : UiTheme.Brush(i == days.Count - 1 ? "Accent2" : "Accent1"),
                Tooltip = $"{d:yyyy-MM-dd}: {c} launch" + (c == 1 ? "" : "es"),
            });
        }

        TodayCount = counts[^1];
        WeekCount = counts.Skip(counts.Count - 7).Sum();
        ActiveDays = daily.Count(kv => kv.Value > 0);

        var used = _main.Items.Where(i => i.Model.RunCount > 0).OrderByDescending(i => i.Model.RunCount).ToList();
        TopShortcut = used.FirstOrDefault()?.Name ?? "—";
        var topCat = _main.Items.GroupBy(i => string.IsNullOrWhiteSpace(i.Category) ? "General" : i.Category)
            .Select(g => (Name: g.Key, Runs: g.Sum(i => i.Model.RunCount)))
            .OrderByDescending(x => x.Runs).FirstOrDefault();
        TopCategory = topCat.Runs > 0 ? $"{topCat.Name} · {topCat.Runs}" : "—";

        // doctor: armed = registered, failed = conflict list, disabled = skipped
        Doctor.Clear();
        var failedNames = new HashSet<string>(
            (_main.ConflictShortcuts ?? Enumerable.Empty<ShortcutAction>())
                .Select(f => f.Id), StringComparer.OrdinalIgnoreCase);
        foreach (var i in _main.Items)
        {
            string state, note, glyph;
            IBrush brush;
            if (failedNames.Contains(i.Model.Id))
            {
                state = "failed"; note = "combo taken by another app"; brush = UiTheme.Brush("Danger");
            }
            else if (!i.IsEnabled)
            {
                state = "disarmed"; note = "toggle is off"; brush = UiTheme.Brush("TextTertiary");
            }
            else if (!i.HasHotkey && i.Model.Schedule == ScheduleMode.None)
            {
                state = "no hotkey"; note = "record a combo to arm it"; brush = UiTheme.Brush("Warning");
            }
            else
            {
                state = "armed";
                note = KeykoState.Paused ? "paused" : i.Model.Schedule != ScheduleMode.None ? "live · scheduled" : "live";
                brush = UiTheme.Brush("Success");
            }
            glyph = i.TileFluentGlyph;
            Doctor.Add(new DoctorRow
            {
                Name = i.Name,
                Hotkey = i.HasHotkey ? i.HotkeyDisplay : i.Model.Schedule != ScheduleMode.None ? "scheduled" : "—",
                State = state,
                Note = note,
                StateBrush = brush,
            });
        }

        Ring.Clear();
        foreach (var t in ClipboardRing.Items)
            Ring.Add(new RingRow
            {
                Text = t,
                Preview = t.Length > 90 ? t[..90] + "…" : t,
            });

        TotalLaunches = _main.Items.Sum(i => i.Model.RunCount);
        ArmedCount = _main.Items.Count(i => i.IsEnabled && (i.HasHotkey || i.Model.Schedule != ScheduleMode.None));
        PausedText = KeykoState.Paused ? "Keyko is paused — no hotkeys fire" : "";
    }

    private void OnRingChanged() => Dispatcher.UIThread.Post(Refresh);

    [RelayCommand]
    private void PasteRingItem(string? text)
    {
        if (string.IsNullOrEmpty(text)) return;
        ClipboardText.SetText(text);
        ToastService.Show("Ready to paste", "Press Ctrl+V in the target app.", "\uE77F", settings: _config.Settings);
    }

    [RelayCommand]
    private void CopyRingItem(string? text)
    {
        if (string.IsNullOrEmpty(text)) return;
        ClipboardText.SetText(text);
        ToastService.Show("Copied to clipboard", text.Length > 60 ? text[..60] + "…" : text, "\uE8C8", settings: _config.Settings);
    }

    [RelayCommand]
    private void ClearRing()
    {
        ClipboardRing.Clear();
        Refresh();
    }

    [RelayCommand]
    private void TogglePause()
    {
        KeykoState.TogglePause();
        Refresh();
    }

    [RelayCommand]
    private void ResetStats()
    {
        _main.ResetStatsCommand.Execute(null);
        Refresh();
    }

    [RelayCommand]
    private void ExportCsv()
    {
        try
        {
            var sb = new StringBuilder("name,hotkey,runs,last_used,category,type\n");
            foreach (var i in _main.Items)
                sb.Append('"').Append(i.Name.Replace("\"", "\"\"")).Append("\",")
                  .Append('"').Append(i.HotkeyDisplay.Replace("\"", "\"\"")).Append("\",")
                  .Append(i.Model.RunCount).Append(',')
                  .Append(i.Model.LastUsedAt?.ToString("yyyy-MM-dd HH:mm") ?? "").Append(',')
                  .Append('"').Append(i.Category.Replace("\"", "\"\"")).Append("\",")
                  .Append(i.Model.Type).Append('\n');
            sb.Append("\nday,launches\n");
            foreach (var kv in _config.Settings.DailyLaunches.OrderBy(k => k.Key, StringComparer.Ordinal))
                sb.Append(kv.Key).Append(',').Append(kv.Value).Append('\n');
            var dir = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            var path = Path.Combine(dir, $"keyko-usage-{DateTime.Now:yyyyMMdd-HHmm}.csv");
            File.WriteAllText(path, sb.ToString());
            ToastService.Show("Usage exported", path, "\uE896", settings: _config.Settings);
        }
        catch (Exception ex)
        {
            ToastService.Show("Export failed", ex.Message, "\uE783", settings: null);
        }
    }
}
