using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Platform.Storage;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Keyko.Models;
using Keyko.Services;
using Keyko.Views;

namespace Keyko.ViewModels;

public enum NavPage { Shortcuts, Insights, Settings, About }

public partial class MainViewModel : ViewModelBase
{
    private readonly ConfigService _config;
    private InsightsViewModel? _insightsVm;

    private HotkeyService Hotkeys => AppServices.Hotkeys;

    public MainViewModel(ConfigService config)
    {
        _config = config;

        foreach (var m in config.Settings.Shortcuts)
            AddItem(new ShortcutItemViewModel(m));

        Hotkeys.HotkeyPressed += OnHotkeyPressed;
        Hotkeys.Conflicts += OnConflicts;
        KeykoState.PauseChanged += OnPauseChanged;
        _isPaused = KeykoState.Paused;

        RebuildCategories();
        ApplyFilter();
        UpdateStats();
    }

    public ConfigService Config => _config;

    // ---- runtime state ----
    [ObservableProperty] private bool _isPaused;

    public string PauseLabel => IsPaused ? "Resume" : "Pause";
    public string PauseGlyph => IsPaused ? "\uE768" : "\uE769";

    private void OnPauseChanged(bool paused)
    {
        Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            IsPaused = paused;
            OnPropertyChanged(nameof(PauseLabel));
            OnPropertyChanged(nameof(PauseGlyph));
        });
    }

    [RelayCommand]
    private void TogglePause()
    {
        KeykoState.TogglePause();
        ToastService.Show(
            KeykoState.Paused ? "Keyko paused" : "Keyko resumed",
            KeykoState.Paused ? "No hotkeys fire until you resume." : "All hotkeys are live again.",
            KeykoState.Paused ? "\uE769" : "\uE73E",
            settings: _config.Settings);
    }

    // ---- profiles ----
    public IReadOnlyList<ProfileSet> Profiles => _config.Settings.Profiles;

    public string ActiveProfileName => _config.Settings.ActiveProfile;

    public void SwitchProfileTo(ProfileSet target)
    {
        if (string.Equals(target.Name, _config.Settings.ActiveProfile, StringComparison.OrdinalIgnoreCase)) return;

        // stash current set
        var current = _config.Settings.Profiles.FirstOrDefault(
            p => p.Name == _config.Settings.ActiveProfile);
        if (current is null)
        {
            current = new ProfileSet { Name = _config.Settings.ActiveProfile };
            _config.Settings.Profiles.Add(current);
        }
        current.Shortcuts = _config.Settings.Shortcuts;

        var incoming = target.Shortcuts;
        _config.Settings.Profiles.Remove(target);
        _config.Settings.Profiles.Insert(0, new ProfileSet { Name = target.Name, Shortcuts = incoming });
        _config.Settings.ActiveProfile = target.Name;
        _config.Settings.Shortcuts = incoming;
        _config.Save();

        ReloadItems();
        RegisterHotkeys();
        RefreshAutomation();
        OnPropertyChanged(nameof(ActiveProfileName));
        ToastService.Show("Profile: " + target.Name, $"{incoming.Count} shortcuts armed", "\uE8EC", settings: null);
    }

    public bool SwitchProfileByName(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return false;
        var target = Profiles.FirstOrDefault(p => string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase));
        if (target is null) return false;
        SwitchProfileTo(target);
        return true;
    }

    public void CycleProfile()
    {
        if (Profiles.Count < 2) return;
        var idx = Profiles.ToList().FindIndex(p => p.Name == ActiveProfileName);
        SwitchProfileTo(Profiles[(idx + 1) % Profiles.Count]);
    }

    /// <summary>Rebuilds Items from config after a profile switch or import.</summary>
    public void ReloadItems()
    {
        Items.Clear();
        FilteredItems.Clear();
        foreach (var m in _config.Settings.Shortcuts)
            AddItem(new ShortcutItemViewModel(m));
        RebuildCategories();
        ApplyFilter();
        UpdateStats();
    }

    /// <summary>Pushes the current shortcut list into the expansion hook and the scheduler.</summary>
    public void RefreshAutomation()
    {
        AppServices.Expansion.SetExpansions(_config.Settings.Shortcuts);
        SchedulerService.SetScheduled(_config.Settings.Shortcuts);
    }

    /// <summary>Re-applies every runtime service after the config was replaced (import / CLI reload).</summary>
    public void ApplyLoadedConfig()
    {
        UiTheme.Apply(Application.Current!, _config.Settings);
        KeykoState.SetExclusions(_config.Settings.GlobalAppExclusions);
        ReloadItems();
        RegisterHotkeys();
        RefreshAutomation();
        App.ReapplySystemHotkeys();
        App.RefreshTrayMenu();
        OnPropertyChanged(nameof(Profiles));
        OnPropertyChanged(nameof(ActiveProfileName));
    }

    public SettingsViewModel SettingsVM => new(_config, this);

    public InsightsViewModel InsightsVM => _insightsVm ??= new(this, _config);

    public ObservableCollection<ShortcutItemViewModel> Items { get; } = new();

    public ObservableCollection<ShortcutItemViewModel> FilteredItems { get; } = new();

    public ObservableCollection<CategoryChipViewModel> Categories { get; } = new();

    // ---- page nav ----
    public event Action<NavPage>? PageChanged;

    [ObservableProperty]
    private NavPage _currentPage = NavPage.Shortcuts;

    public bool IsOnShortcuts => CurrentPage == NavPage.Shortcuts;
    public bool IsOnSettings => CurrentPage == NavPage.Settings;
    public bool IsOnInsights => CurrentPage == NavPage.Insights;
    public bool IsOnAbout => CurrentPage == NavPage.About;
    public bool HasVisibleItems => FilteredItems.Count > 0;

    partial void OnCurrentPageChanged(NavPage value)
    {
        OnPropertyChanged(nameof(IsOnShortcuts));
        OnPropertyChanged(nameof(IsOnSettings));
        OnPropertyChanged(nameof(IsOnInsights));
        OnPropertyChanged(nameof(IsOnAbout));
    }

    [RelayCommand]
    private void ShowShortcuts() => SetPage(NavPage.Shortcuts);

    [RelayCommand]
    private void ShowSettings() => SetPage(NavPage.Settings);

    [RelayCommand]
    private void ShowInsights() => SetPage(NavPage.Insights);

    [RelayCommand]
    private void ShowAbout() => SetPage(NavPage.About);

    public void SetPage(NavPage p)
    {
        if (CurrentPage == p) return;
        CurrentPage = p;
        PageChanged?.Invoke(p);
    }

    // ---- search / filter / sort ----
    [ObservableProperty]
    private string _searchText = "";

    [ObservableProperty]
    private CategoryChipViewModel? _selectedCategory;

    [ObservableProperty]
    private bool _favoritesOnly;

    partial void OnSearchTextChanged(string value) => ApplyFilter();

    partial void OnSelectedCategoryChanged(CategoryChipViewModel? value) => ApplyFilter();

    partial void OnFavoritesOnlyChanged(bool value) => ApplyFilter();

    // sort: 0 manual · 1 name · 2 most used · 3 recently used
    [ObservableProperty]
    private int _sortIndex;

    public string SortLabel => SortIndex switch
    {
        1 => "A → Z",
        2 => "Most used",
        3 => "Recently used",
        _ => "Manual order",
    };

    partial void OnSortIndexChanged(int value)
    {
        OnPropertyChanged(nameof(SortLabel));
        ApplyFilter();
    }

    [RelayCommand]
    private void CycleSort()
    {
        SortIndex = (SortIndex + 1) % 4;
    }

    [RelayCommand]
    private void ToggleFavoritesOnly() => FavoritesOnly = !FavoritesOnly;

    [RelayCommand]
    private void ToggleFavorite(ShortcutItemViewModel? item)
    {
        if (item is null) return;
        item.Model.Favorite = !item.Model.Favorite;
        item.Refresh();
        _config.Save();
        ApplyFilter();
    }

    // ---- stats ----
    [ObservableProperty] private int _totalCount;
    [ObservableProperty] private int _activeCount;
    [ObservableProperty] private int _totalRuns;
    [ObservableProperty] private bool _hasConflicts;
    [ObservableProperty] private string _conflictText = "";

    public string ActiveProfileDisplay => "♡ " + ActiveProfileName;

    public void UpdateStats()
    {
        TotalCount = Items.Count;
        ActiveCount = Items.Count(i => i.IsEnabled && i.HasHotkey);
        TotalRuns = Items.Sum(i => i.Model.RunCount);
        OnPropertyChanged(nameof(ActiveProfileDisplay));
        OnPropertyChanged(nameof(HasVisibleItems));
    }

    private IEnumerable<ShortcutItemViewModel> OrderedItems()
    {
        IEnumerable<ShortcutItemViewModel> ordered = SortIndex switch
        {
            1 => Items.OrderBy(i => i.Name, StringComparer.OrdinalIgnoreCase),
            2 => Items.OrderByDescending(i => i.Model.RunCount).ThenBy(i => i.Name, StringComparer.OrdinalIgnoreCase),
            3 => Items.OrderByDescending(i => i.Model.LastUsedAt ?? DateTime.MinValue).ThenBy(i => i.Name, StringComparer.OrdinalIgnoreCase),
            _ => Items,
        };
        // favorites always float to the top; OrderByDescending is stable
        return ordered.OrderByDescending(i => i.Model.Favorite);
    }

    private void ApplyFilter()
    {
        var q = SearchText.Trim();
        FilteredItems.Clear();
        foreach (var item in OrderedItems())
        {
            if (FavoritesOnly && !item.Model.Favorite) continue;
            if (SelectedCategory is { } cat && !cat.IsAll && !string.Equals(item.Category, cat.Name, StringComparison.OrdinalIgnoreCase))
                continue;
            if (q.Length > 0 &&
                !(item.Name.Contains(q, StringComparison.OrdinalIgnoreCase)
                  || item.Description.Contains(q, StringComparison.OrdinalIgnoreCase)
                  || item.Category.Contains(q, StringComparison.OrdinalIgnoreCase)
                  || item.HotkeyDisplay.Contains(q, StringComparison.OrdinalIgnoreCase)
                  || (item.Model.Abbreviation ?? "").Contains(q, StringComparison.OrdinalIgnoreCase)
                  || item.Model.Target.Contains(q, StringComparison.OrdinalIgnoreCase)))
                continue;
            FilteredItems.Add(item);
        }
        OnPropertyChanged(nameof(HasVisibleItems));
    }

    private void RebuildCategories()
    {
        var selected = SelectedCategory?.Name;
        Categories.Clear();
        Categories.Add(new CategoryChipViewModel("All", Items.Count, selected is null || selected == "All"));
        foreach (var g in Items.GroupBy(i => string.IsNullOrWhiteSpace(i.Category) ? "General" : i.Category)
                     .OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase))
            Categories.Add(new CategoryChipViewModel(g.Key, g.Count(), selected == g.Key));
    }

    [RelayCommand]
    private void SelectCategory(CategoryChipViewModel? chip)
    {
        if (chip is null) return;
        SelectedCategory = chip;
        foreach (var c in Categories) c.IsSelected = c == chip;
    }

    // ---- items ----
    private void AddItem(ShortcutItemViewModel item)
    {
        item.Toggled += OnItemToggled;
        Items.Add(item);
    }

    private void OnItemToggled(ShortcutItemViewModel item)
    {
        _config.Save();
        Hotkeys.Apply(_config.Settings.Shortcuts);
        RefreshAutomation();
        UpdateStats();
    }

    private void OnHotkeyPressed(ShortcutAction action)
    {
        _ = ExecuteAsync(action, manual: false);
    }

    private void OnConflicts(IReadOnlyList<ShortcutAction> failed)
    {
        var names = string.Join(", ", failed.Select(f => f.Gesture?.Display ?? f.Name));
        ConflictText = names.Length == 0 ? "" : $"Hotkey(s) {names} couldn't be registered — already used by another app.";
        HasConflicts = ConflictText.Length > 0;
        ConflictShortcuts = failed.ToList();
    }

    public IReadOnlyList<ShortcutAction>? ConflictShortcuts { get; private set; }

    public void ClearConflictBanner()
    {
        HasConflicts = false;
        ConflictText = "";
    }

    [RelayCommand]
    private void ClearConflict() => ClearConflictBanner();

    public async Task ExecuteAsync(ShortcutAction action, bool manual)
    {
        var item = Items.FirstOrDefault(i => i.Model.Id == action.Id);
        var host = AppServices.MainWindow;
        if (host is null) return;

        var (ok, error) = await ActionRunner.RunAsync(action, host);
        if (ok)
        {
            action.RunCount++;
            action.LastUsedAt = DateTime.Now;
            RecordDailyLaunch();
            item?.Refresh();
            UpdateStats();
            _config.Save();
            if (_config.Settings.SoundOnLaunch) Chime.Play();
            if (action.ShowToast)
                ToastService.Show(action.Name,
                    manual ? "Launched manually" : (action.Gesture?.Display ?? "Scheduled"),
                    glyph: "\uE768",
                    settings: _config.Settings);
        }
        else
        {
            if (_config.Settings.SoundOnLaunch) Chime.PlayError();
            ToastService.Show("Couldn't launch " + action.Name, error, glyph: "\uE783", settings: null);
        }
    }

    private void RecordDailyLaunch()
    {
        var key = DateTime.Now.ToString("yyyy-MM-dd");
        var daily = _config.Settings.DailyLaunches;
        daily[key] = daily.TryGetValue(key, out var n) ? n + 1 : 1;
        if (daily.Count > 120)
        {
            var cutoff = DateTime.Now.AddDays(-120).ToString("yyyy-MM-dd");
            foreach (var old in daily.Keys.Where(k => string.CompareOrdinal(k, cutoff) < 0).ToList())
                daily.Remove(old);
        }
    }

    [RelayCommand]
    private Task RunNow(ShortcutItemViewModel? item) => item is null ? Task.CompletedTask : ExecuteAsync(item.Model, manual: true);

    // ---- editor flow ----
    [RelayCommand]
    public async Task NewShortcutAsync()
    {
        var model = new ShortcutAction
        {
            Category = SelectedCategory is { IsAll: false } ? SelectedCategory.Name : "General",
        };
        await OpenEditorAsync(model, isNew: true);
    }

    [RelayCommand]
    public async Task EditAsync(ShortcutItemViewModel? item)
    {
        if (item is null) return;

        // clone into a scratch model so Cancel is lossless
        var scratch = JsonSerializer.Deserialize<ShortcutAction>(JsonSerializer.Serialize(item.Model))!;
        scratch.Id = item.Model.Id;
        await OpenEditorAsync(scratch, isNew: false, original: item.Model, item: item);
    }

    private async Task OpenEditorAsync(ShortcutAction model, bool isNew,
        ShortcutAction? original = null, ShortcutItemViewModel? item = null)
    {
        var dlg = new ShortcutEditorWindow(new ShortcutEditorViewModel(
            model, _config.Settings.Shortcuts.Where(x => x.Id != model.Id)));
        dlg.IsNew = isNew;
        await dlg.ShowDialog(AppServices.MainWindow!);
        if (!dlg.Saved) return;

        var oldTarget = original?.Target;
        var oldType = original?.Type;

        if (isNew)
        {
            _config.Settings.Shortcuts.Add(model);
            AddItem(new ShortcutItemViewModel(model));
        }
        else if (original is not null && item is not null)
        {
            dlg.ViewModel.BuildModel(original);
            if (oldType == Models.ActionType.Application && oldTarget != original.Target)
                IconCacheService.Invalidate(original.Id, _config.IconsDir);
            item.Refresh();
        }

        _config.Save();
        Hotkeys.Apply(_config.Settings.Shortcuts);
        RefreshAutomation();
        RebuildCategories();
        ApplyFilter();
        UpdateStats();
    }

    [RelayCommand]
    private void Delete(ShortcutItemViewModel? item)
    {
        if (item is null) return;
        var index = Items.IndexOf(item);
        Items.Remove(item);
        _config.Settings.Shortcuts.Remove(item.Model);
        Hotkeys.Apply(_config.Settings.Shortcuts);
        RefreshAutomation();
        RebuildCategories();
        ApplyFilter();
        UpdateStats();
        _config.Save();

        ToastService.Show("Shortcut deleted", item.Name, glyph: "\uE74D",
            settings: _config.Settings,
            action: ("Undo", () =>
            {
                _config.Settings.Shortcuts.Insert(Math.Min(index, _config.Settings.Shortcuts.Count), item.Model);
                var vm = new ShortcutItemViewModel(item.Model);
                Items.Insert(Math.Min(index, Items.Count), vm);
                Hotkeys.Apply(_config.Settings.Shortcuts);
                RefreshAutomation();
                RebuildCategories();
                ApplyFilter();
                UpdateStats();
                _config.Save();
            }));
    }

    [RelayCommand]
    private async Task DuplicateAsync(ShortcutItemViewModel? item)
    {
        if (item is null) return;
        var clone = JsonSerializer.Deserialize<ShortcutAction>(JsonSerializer.Serialize(item.Model))!;
        clone.Id = Guid.NewGuid().ToString("N");
        clone.Name = item.Model.Name + " (copy)";
        clone.Hotkey = null; // avoid instant conflict
        clone.RunCount = 0;
        clone.LastUsedAt = null;
        _config.Settings.Shortcuts.Add(clone);
        AddItem(new ShortcutItemViewModel(clone));
        RefreshAutomation();
        RebuildCategories();
        ApplyFilter();
        UpdateStats();
        _config.Save();
        await Task.CompletedTask;
    }

    // ---- import / export ----
    private static readonly FilePickerFileType JsonType = new("JSON profile")
    {
        Patterns = new[] { "*.json" },
        MimeTypes = new[] { "application/json" },
    };

    [RelayCommand]
    public async Task ImportAsync()
    {
        var win = AppServices.MainWindow;
        if (win?.StorageProvider is null) return;
        var files = await win.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Import Keyko profile",
            AllowMultiple = false,
            FileTypeFilter = new[] { JsonType },
        });
        if (files.Count == 0) return;

        try
        {
            await using var fs = await files[0].OpenReadAsync();
            using var reader = new StreamReader(fs);
            var json = await reader.ReadToEndAsync();
            using var doc = JsonDocument.Parse(json);
            JsonElement arr;
            if (doc.RootElement.ValueKind == JsonValueKind.Array)
                arr = doc.RootElement.Clone();
            else if (doc.RootElement.TryGetProperty("Shortcuts", out var s) && s.ValueKind == JsonValueKind.Array)
                arr = s.Clone();
            else throw new InvalidDataException("No shortcuts found in file.");

            var imported = JsonSerializer.Deserialize<ShortcutAction[]>(arr.GetRawText()) ?? Array.Empty<ShortcutAction>();
            int n = 0;
            foreach (var m in imported)
            {
                m.Id = Guid.NewGuid().ToString("N");
                _config.Settings.Shortcuts.Add(m);
                AddItem(new ShortcutItemViewModel(m));
                n++;
            }
            _config.Save();
            Hotkeys.Apply(_config.Settings.Shortcuts);
            RefreshAutomation();
            RebuildCategories();
            ApplyFilter();
            UpdateStats();
            ToastService.Show($"Imported {n} shortcut" + (n == 1 ? "" : "s"), null, "\uE896", settings: null);
        }
        catch (Exception ex)
        {
            ToastService.Show("Import failed", ex.Message, "\uE783", settings: null);
        }
    }

    [RelayCommand]
    public async Task ExportAsync()
    {
        var win = AppServices.MainWindow;
        if (win?.StorageProvider is null) return;
        var file = await win.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Export Keyko profile",
            SuggestedFileName = "keyko-profile",
            DefaultExtension = "json",
            FileTypeChoices = new[] { JsonType },
        });
        if (file is null) return;

        try
        {
            await using var fs = await file.OpenWriteAsync();
            await JsonSerializer.SerializeAsync(fs, _config.Settings.Shortcuts,
                new JsonSerializerOptions { WriteIndented = true });
            ToastService.Show("Profile exported", file.Name, "\uE898", settings: null);
        }
        catch (Exception ex)
        {
            ToastService.Show("Export failed", ex.Message, "\uE783", settings: null);
        }
    }

    /// <summary>Full backup: every shortcut, profile, theme choice, accent and setting in one JSON file.</summary>
    [RelayCommand]
    public async Task ExportBackupAsync()
    {
        var win = AppServices.MainWindow;
        if (win?.StorageProvider is null) return;
        var file = await win.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Export full Keyko backup",
            SuggestedFileName = $"keyko-backup-{DateTime.Now:yyyyMMdd}",
            DefaultExtension = "json",
            FileTypeChoices = new[] { JsonType },
        });
        if (file is null) return;

        try
        {
            // make sure the active profile holds the live shortcut list before writing
            StashActiveProfile();
            await using var fs = await file.OpenWriteAsync();
            await JsonSerializer.SerializeAsync(fs, new BackupFile
            {
                Format = "keyko-backup",
                Version = 1,
                SavedAt = DateTime.Now,
                Settings = _config.Settings,
            }, new JsonSerializerOptions { WriteIndented = true });
            ToastService.Show("Backup exported", file.Name, "\uE898", settings: null);
        }
        catch (Exception ex)
        {
            ToastService.Show("Backup failed", ex.Message, "\uE783", settings: null);
        }
    }

    [RelayCommand]
    public async Task ImportBackupAsync()
    {
        var win = AppServices.MainWindow;
        if (win?.StorageProvider is null) return;
        var files = await win.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Restore Keyko backup",
            AllowMultiple = false,
            FileTypeFilter = new[] { JsonType },
        });
        if (files.Count == 0) return;

        try
        {
            await using var fs = await files[0].OpenReadAsync();
            using var reader = new StreamReader(fs);
            var json = await reader.ReadToEndAsync();
            var backup = JsonSerializer.Deserialize<BackupFile>(json);
            if (backup?.Settings is null || backup.Format != "keyko-backup")
                throw new InvalidDataException("Not a Keyko backup file.");

            _config.ReplaceSettings(backup.Settings);
            ApplyLoadedConfig();
            if (_config.Settings.StartPaused) KeykoState.SetPaused(true);
            ToastService.Show("Backup restored",
                $"{_config.Settings.Shortcuts.Count} shortcuts · profile “{_config.Settings.ActiveProfile}”",
                "\uE896", settings: null);
        }
        catch (Exception ex)
        {
            ToastService.Show("Restore failed", ex.Message, "\uE783", settings: null);
        }
    }

    private sealed class BackupFile
    {
        public string Format { get; set; } = "keyko-backup";
        public int Version { get; set; } = 1;
        public DateTime SavedAt { get; set; }
        public AppSettings? Settings { get; set; }
    }

    private void StashActiveProfile()
    {
        var current = _config.Settings.Profiles.FirstOrDefault(p => p.Name == _config.Settings.ActiveProfile);
        if (current is null)
        {
            _config.Settings.Profiles.Insert(0, new ProfileSet { Name = _config.Settings.ActiveProfile, Shortcuts = _config.Settings.Shortcuts });
        }
        else
        {
            current.Shortcuts = _config.Settings.Shortcuts;
        }
    }

    /// <summary>Zeroes usage counters and the daily activity log (undoable only by not saving).</summary>
    [RelayCommand]
    private void ResetStats()
    {
        foreach (var i in Items)
        {
            i.Model.RunCount = 0;
            i.Model.LastUsedAt = null;
            i.Refresh();
        }
        _config.Settings.DailyLaunches.Clear();
        _config.Save();
        UpdateStats();
        InsightsVM.Refresh();
        ToastService.Show("Usage stats reset", "Launch counts and activity are back to zero.", "\uE896", settings: _config.Settings);
    }

    public void RegisterHotkeys() => Hotkeys.Apply(_config.Settings.Shortcuts);

    // ---- automation hooks for the CLI companion ----
    public ShortcutItemViewModel? FindByName(string name)
    {
        var item = Items.FirstOrDefault(i => string.Equals(i.Name, name, StringComparison.OrdinalIgnoreCase));
        if (item is not null) return item;
        var id = Items.FirstOrDefault(i => string.Equals(i.Model.Id, name, StringComparison.OrdinalIgnoreCase));
        return id;
    }

    public bool SetEnabled(ShortcutItemViewModel item, bool enabled)
    {
        if (item.Model.Enabled == enabled) return true;
        item.Model.Enabled = enabled;
        item.Refresh();
        SaveAndReapply();
        return true;
    }

    public ShortcutAction AddShortcut(string name, ActionType type, string target, string? hotkey = null,
        string? abbreviation = null, string? description = null, string? category = null)
    {
        var model = new ShortcutAction
        {
            Name = name,
            Type = type,
            Target = target,
            Hotkey = string.IsNullOrWhiteSpace(hotkey) ? null : hotkey.Trim(),
            Abbreviation = string.IsNullOrWhiteSpace(abbreviation) ? null : abbreviation,
            Description = string.IsNullOrWhiteSpace(description) ? null : description,
            Category = string.IsNullOrWhiteSpace(category) ? "General" : category,
        };
        _config.Settings.Shortcuts.Add(model);
        AddItem(new ShortcutItemViewModel(model));
        SaveAndReapply();
        return model;
    }

    public void SaveAndReapply()
    {
        _config.Save();
        Hotkeys.Apply(_config.Settings.Shortcuts);
        RefreshAutomation();
        RebuildCategories();
        ApplyFilter();
        UpdateStats();
    }
}
