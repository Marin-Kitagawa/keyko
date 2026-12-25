using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;
using Keyko.Models;
using Keyko.Selftest;
using Keyko.Services;
using Keyko.ViewModels;
using Keyko.Views;

namespace Keyko;

public partial class App : Application
{
    public static bool IsSelftest { get; private set; }
    public static string[] CliArgs { get; private set; } = Array.Empty<string>();
    public static MainViewModel? Vm { get; private set; }
    private TrayIcon? _tray;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        CliArgs = (ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.Args ?? Array.Empty<string>();
        IsSelftest = CliArgs.Contains("--selftest");

        AppServices.Init();

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            // avoid duplicate DataContext from XAML
            Vm = new MainViewModel(AppServices.Config);

            desktop.MainWindow = new MainWindow { DataContext = Vm };
            AppServices.MainWindow = (MainWindow)desktop.MainWindow;

            if (!IsSelftest)
            {
                // app-level state that must exist before the first hotkey fires
                KeykoState.SetExclusions(AppServices.Config.Settings.GlobalAppExclusions);
                if (AppServices.Config.Settings.StartPaused) KeykoState.SetPaused(true);
                ClipboardRing.Start();

                // registration happens on the hotkey thread; the count comes back via Armed
                AppServices.Hotkeys.Armed += armed =>
                {
                    if (AppServices.Config.Settings.StartPaused && armed > 0 && KeykoState.Paused) return;
                    ToastService.Show(
                        armed > 0 ? $"♡ {armed} hotkey" + (armed == 1 ? "" : "s") + " armed" : "No hotkeys armed",
                        armed > 0
                            ? "They work system-wide — even from the tray."
                            : "Check the conflict banner in Keyko for combos other apps already own.",
                        glyph: armed > 0 ? "\uE73E" : "\uE783",
                        settings: null);
                    if (AppServices.Config.Settings.SoundOnLaunch && armed > 0)
                        try { Services.Chime.Play(); } catch { }
                };

                // foreground tracking (per-app scoping, exclusions, insights)
                ForegroundMonitor.Start();

                // system hotkeys: search overlay, pause, profile cycling
                AppServices.Hotkeys.SystemHotkey += id => HandleSystemHotkey(id);
                AppServices.Hotkeys.SystemHotkeyFailed += (id, hk) => ToastService.Show(
                    "Combo already taken", $"{hk} couldn't be armed for {id}.", "\uE783", settings: null);
                ApplySystemHotkeys();

                Vm.RegisterHotkeys();

                // scheduled shortcuts
                SchedulerService.Start(a => _ = Vm.ExecuteAsync(a, manual: false));
                SchedulerService.SetScheduled(AppServices.Config.Settings.Shortcuts);

                // text expansion hook
                AppServices.Expansion.SetExpansions(AppServices.Config.Settings.Shortcuts);
                AppServices.Expansion.Start();

                // CLI companion pipe
                CliService.StartServer(HandleCli);

                // follow-system theme poller
                StartThemeFollow();

                // keep the tray menu in sync (top shortcuts, pause label, profiles)
                AppServices.Config.Saved += RefreshTrayMenu;

                if (AppServices.Config.Settings.LaunchOnStartup)
                    AutostartService.Apply(true, AppServices.Config.Settings.RunAsAdmin);

                if (AppServices.Config.Settings.RunAsAdmin && !Elevation.IsElevated())
                {
                    ToastService.Show("Running without admin rights",
                        "Hotkeys won't reach elevated windows until Keyko is restarted as admin.",
                        "\uE72E",
                        settings: null,
                        action: ("Restart as admin", () =>
                        {
                            if (Elevation.TryRelaunch(asAdmin: true)) ExitApp();
                        }));
                }
            }

            SetupTrayIcon();

            if (AppServices.Config.Settings.LaunchOnStartup != AutostartService.IsEnabled())
            {
                AppServices.Config.Settings.LaunchOnStartup = AutostartService.IsEnabled();
            }

            if (IsSelftest)
            {
                SelftestRunner.Begin(AppServices.MainWindow!);
            }
        }

        base.OnFrameworkInitializationCompleted();
    }

    private void SetupTrayIcon()
    {
        try
        {
            WindowIcon icon;
            using (var s = AssetLoader.Open(new Uri("avares://Keyko/Assets/tray.png")))
                icon = new WindowIcon(new Bitmap(s));

            _tray = new TrayIcon
            {
                Icon = icon,
                ToolTipText = "Keyko — your cozy hotkey friend",
                IsVisible = true,
            };
            _tray.Clicked += (_, _) => ShowMainWindow();
            _tray.Menu = BuildTrayMenu();
            var icons = new TrayIcons { _tray };
            TrayIcon.SetIcons(this, icons);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("Keyko: tray icon failed. " + ex.Message);
        }
    }

    /// <summary>Rebuilds the tray menu so top shortcuts, pause state and profile stay current.</summary>
    public static void RefreshTrayMenu()
    {
        if (Application.Current is not App app || app._tray is null) return;
        if (App.IsSelftest) return;
        try { app._tray.Menu = app.BuildTrayMenu(); } catch { /* tray may be shutting down */ }
    }

    private NativeMenu BuildTrayMenu()
    {
        var menu = new NativeMenu();

        var show = new NativeMenuItem("Open Keyko");
        show.Click += (_, _) => ShowMainWindow();
        menu.Add(show);

        var search = new NativeMenuItem("Quick search…");
        search.Click += (_, _) => OpenQuickSearch();
        menu.Add(search);

        var pause = new NativeMenuItem(KeykoState.Paused ? "Resume hotkeys" : "Pause hotkeys");
        pause.Click += (_, _) =>
        {
            KeykoState.TogglePause();
            ToastService.Show(
                KeykoState.Paused ? "Keyko paused" : "Keyko resumed",
                KeykoState.Paused ? "No hotkeys fire until you resume." : "All hotkeys are live again.",
                KeykoState.Paused ? "\uE769" : "\uE73E",
                settings: null);
            RefreshTrayMenu();
        };
        menu.Add(pause);

        menu.Add(new NativeMenuItemSeparator());

        var top = Vm?.Items
            .Where(i => i.IsEnabled && i.HasHotkey)
            .OrderByDescending(i => i.Model.Favorite)
            .ThenByDescending(i => i.Model.RunCount)
            .Take(8)
            .ToList() ?? new System.Collections.Generic.List<ShortcutItemViewModel>();
        foreach (var item in top)
        {
            var captured = item.Model;
            var mi = new NativeMenuItem($"{item.Name}  ({item.HotkeyDisplay})");
            mi.Click += (_, _) => _ = Vm?.ExecuteAsync(captured, manual: false);
            menu.Add(mi);
        }

        if (top.Count > 0) menu.Add(new NativeMenuItemSeparator());

        var insights = new NativeMenuItem("Insights");
        insights.Click += (_, _) =>
        {
            ShowMainWindow();
            Vm?.SetPage(NavPage.Insights);
        };
        menu.Add(insights);

        var settings = new NativeMenuItem("Settings");
        settings.Click += (_, _) =>
        {
            ShowMainWindow();
            Vm?.SetPage(NavPage.Settings);
        };
        menu.Add(settings);

        if (!Elevation.IsElevated())
        {
            var admin = new NativeMenuItem("Restart as administrator");
            admin.Click += (_, _) =>
            {
                if (Elevation.TryRelaunch(asAdmin: true)) ExitApp();
            };
            menu.Add(admin);
        }

        menu.Add(new NativeMenuItemSeparator());
        var exit = new NativeMenuItem("Exit");
        exit.Click += (_, _) => ExitApp();
        menu.Add(exit);
        return menu;
    }

    public static void ShowMainWindow()
    {
        try
        {
            var w = AppServices.MainWindow;
            if (w is null) return;
            w.BringToFrontFromTray();
        }
        catch { /* tray clicks during shutdown must never crash the app */ }
    }

    public static void OpenQuickSearch()
    {
        var main = AppServices.MainWindow;
        if (main is null) return;
        if (App._searchOverlay is { IsVisible: true }) { App._searchOverlay.Close(); return; }
        App._searchOverlay = new SearchOverlayWindow(main);
        App._searchOverlay.Show();
    }

    public static void ExitApp()
    {
        // drop the tray icon first so no late click/taskbar message can re-enter the closing window
        try
        {
            if (Application.Current is App { _tray: { } tray }) tray.IsVisible = false;
        }
        catch { }
        if (AppServices.MainWindow is { } w)
            w.CloseForReal();
        else if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime d)
            d.Shutdown();
    }
}

public partial class App
{
    // ---- system hotkeys (search overlay / pause / profile cycle) ----
    private static SearchOverlayWindow? _searchOverlay;

    public static void HandleSystemHotkey(string id)
    {
        switch (id)
        {
            case "search":
                OpenQuickSearch();
                break;
            case "pause":
                KeykoState.TogglePause();
                ToastService.Show(
                    KeykoState.Paused ? "Keyko paused" : "Keyko resumed",
                    KeykoState.Paused ? "No hotkeys fire until you resume." : "All hotkeys are live again.",
                    KeykoState.Paused ? "\uE769" : "\uE73E",
                    settings: null);
                break;
            case "profile":
                Vm?.CycleProfile();
                break;
        }
    }

    private static void ApplySystemHotkeys()
    {
        var s = AppServices.Config.Settings;
        AppServices.Hotkeys.ApplySystem(new (string, string)[]
        {
            ("search", s.SearchHotkey ?? ""),
            ("pause", s.PauseHotkey ?? ""),
            ("profile", s.ProfileCycleHotkey ?? ""),
        });
    }

    public static void ReapplySystemHotkeys() => ApplySystemHotkeys();

    private static DispatcherTimer? _themeTimer;
    private static int _lastAppsUseLight = -1;

    private void StartThemeFollow()
    {
        if (_themeTimer is not null) return;
        _themeTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
        _themeTimer.Tick += (_, _) =>
        {
            var cfg = AppServices.Config;
            if (!cfg.Settings.FollowSystemTheme || IsSelftest || !UiTheme.IsClassic) return;
            try
            {
                using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(
                    @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
                var light = Convert.ToInt32(key?.GetValue("AppsUseLightTheme", 1));
                if (light == _lastAppsUseLight) return;
                _lastAppsUseLight = light;
                var theme = light == 1 ? "Light" : "Dark";
                if (!string.Equals(cfg.Settings.Theme, theme, StringComparison.OrdinalIgnoreCase))
                {
                    cfg.Settings.Theme = theme;
                    cfg.Save();
                    UiTheme.Apply(Application.Current!, cfg.Settings);
                    AppServices.MainWindow?.ShowPage(Vm?.CurrentPage ?? NavPage.Shortcuts);
                }
            }
            catch { }
        };
        _themeTimer.Start();
    }

    // ---- CLI companion ----
    private static string[] SplitCliParts(string arg) =>
        arg.Split('|', StringSplitOptions.TrimEntries);

    public string HandleCli(string command)
    {
        // the pipe server runs on its own thread; all model/UI work belongs to the dispatcher
        if (!Dispatcher.UIThread.CheckAccess())
            return Dispatcher.UIThread.Invoke(() => HandleCli(command));

        var parts = command.Trim().Split(' ', 2, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length == 0) return "empty command";
        var verb = parts[0].ToLowerInvariant();
        var arg = parts.Length > 1 ? parts[1].Trim() : "";
        var cfg = AppServices.Config;
        var vm = Vm;

        switch (verb)
        {
            case "version":
                return "Keyko " + (typeof(App).Assembly.GetName().Version?.ToString(3) ?? "?");
            case "help":
                return CliService.HelpText;
            case "pause":
                KeykoState.SetPaused(true);
                return "paused";
            case "resume":
                KeykoState.SetPaused(false);
                return "resumed";
            case "toggle":
                KeykoState.SetPaused(!KeykoState.Paused);
                return KeykoState.Paused ? "paused" : "resumed";
            case "status":
            {
                var armed = vm?.Items.Count(i => i.IsEnabled && (i.HasHotkey || i.Model.Schedule != ScheduleMode.None)) ?? 0;
                return (KeykoState.Paused ? "paused" : "live")
                     + $" · profile {cfg.Settings.ActiveProfile} · {armed} armed · {vm?.Items.Count ?? 0} shortcuts"
                     + " · Keyko " + (typeof(App).Assembly.GetName().Version?.ToString(3) ?? "?");
            }
            case "list":
            {
                IEnumerable<ShortcutItemViewModel> items = vm?.Items ?? Enumerable.Empty<ShortcutItemViewModel>();
                if (arg.Length > 0)
                    items = items.Where(i => i.Name.Contains(arg, StringComparison.OrdinalIgnoreCase)
                                          || i.Category.Contains(arg, StringComparison.OrdinalIgnoreCase));
                var lines = items.Select(i => i.Name + " — " + (i.IsEnabled ? i.HotkeyDisplay : "disabled")).ToArray();
                return lines.Length == 0 ? "(no shortcuts)" : string.Join("\n", lines);
            }
            case "run":
            {
                if (arg.Length == 0) return "usage: run <name>";
                var item = vm?.FindByName(arg);
                if (item is null) return "no shortcut named: " + arg;
                _ = vm!.ExecuteAsync(item.Model, manual: true);
                return "launched: " + item.Name;
            }
            case "profile":
            case "profiles":
            {
                if (verb == "profiles" || arg.Length == 0)
                    return string.Join("\n", cfg.Settings.Profiles.Select(p =>
                        (string.Equals(p.Name, cfg.Settings.ActiveProfile, StringComparison.OrdinalIgnoreCase) ? "* " : "  ") + p.Name));
                return vm?.SwitchProfileByName(arg) is true ? "profile: " + arg : "profile not found: " + arg;
            }
            case "enable":
            case "disable":
            {
                var item = vm?.FindByName(arg);
                if (item is null) return "no shortcut named: " + arg;
                vm!.SetEnabled(item, verb == "enable");
                return (item.IsEnabled ? "enabled: " : "disabled: ") + item.Name;
            }
            case "stats":
            {
                if (vm is null) return "not ready";
                if (arg.Length > 0)
                {
                    var item = vm.FindByName(arg);
                    if (item is null) return "no shortcut named: " + arg;
                    return $"{item.Name}: {item.Model.RunCount} launches · last used "
                         + (item.Model.LastUsedAt?.ToString("yyyy-MM-dd HH:mm") ?? "never");
                }
                var total = vm.Items.Sum(i => i.Model.RunCount);
                var top = vm.Items.OrderByDescending(i => i.Model.RunCount).FirstOrDefault();
                return $"{total} launches · top: {top?.Name ?? "—"} ({top?.Model.RunCount ?? 0})";
            }
            case "search":
            {
                if (vm is null) return "not ready";
                if (arg.Length == 0) return "usage: search <query>";
                var lines = vm.Items
                    .Where(i => i.Name.Contains(arg, StringComparison.OrdinalIgnoreCase)
                                || i.Description.Contains(arg, StringComparison.OrdinalIgnoreCase)
                                || i.Category.Contains(arg, StringComparison.OrdinalIgnoreCase)
                                || i.Model.Target.Contains(arg, StringComparison.OrdinalIgnoreCase)
                                || i.HotkeyDisplay.Contains(arg, StringComparison.OrdinalIgnoreCase))
                    .Select(i => i.Name + " — " + i.HotkeyDisplay)
                    .ToArray();
                return lines.Length == 0 ? "(no matches)" : string.Join("\n", lines);
            }
            case "add":
            {
                if (vm is null) return "not ready";
                var p = SplitCliParts(arg);
                if (p.Length < 3) return "usage: add <name> | <type> | <target> [| <hotkey>] [| <abbrev>]";
                if (!Enum.TryParse<ActionType>(p[1], true, out var type))
                    return "unknown type: " + p[1] + " (use Application, Folder, Url, Command, Snippet, KeySequence, System, Webhook, Script, Expansion)";
                var target = p[2];
                var abbrev = p.Length > 4 ? p[4] : null;
                if (type == ActionType.System)
                {
                    if (!Enum.TryParse<SystemActionKind>(target, true, out var kind))
                        return "unknown system action: " + target;
                    target = kind.ToString();
                }
                if (type == ActionType.Expansion && string.IsNullOrWhiteSpace(abbrev))
                    return "Expansion needs an abbreviation in the 5th field";
                if (string.IsNullOrWhiteSpace(p[0]) || string.IsNullOrWhiteSpace(target))
                    return "name and target are required";
                var created = vm.AddShortcut(p[0], type, target, p.Length > 3 ? p[3] : null, abbrev);
                return $"added: {created.Name} ({created.Id})";
            }
            case "remove":
            case "delete":
            {
                if (vm is null) return "not ready";
                var item = vm.FindByName(arg);
                if (item is null) return "no shortcut named: " + arg;
                cfg.Settings.Shortcuts.Remove(item.Model);
                vm.Items.Remove(item);
                vm.SaveAndReapply();
                return "removed: " + item.Name;
            }
            case "export":
            {
                if (vm is null) return "not ready";
                if (arg.Length == 0) return "usage: export <path>";
                try
                {
                    var path = Path.GetFullPath(arg.Trim('"'));
                    var dir = Path.GetDirectoryName(path);
                    if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                    File.WriteAllText(path, JsonSerializer.Serialize(cfg.Settings.Shortcuts,
                        new JsonSerializerOptions { WriteIndented = true }));
                    return $"exported {cfg.Settings.Shortcuts.Count} shortcuts to {path}";
                }
                catch (Exception ex)
                {
                    return "export failed: " + ex.Message;
                }
            }
            case "reload":
            {
                cfg.Load();
                vm?.ApplyLoadedConfig();
                return "reloaded config";
            }
            case "open":
            case "show":
                ShowMainWindow();
                return "opened";
            case "exit":
            case "quit":
                ExitApp();
                return "bye";
            default:
                return "unknown command: " + verb;
        }
    }
}
