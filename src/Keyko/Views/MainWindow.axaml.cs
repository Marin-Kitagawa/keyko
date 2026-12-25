using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Keyko.Services;
using Keyko.ViewModels;
using Keyko.Views.Pages;

namespace Keyko.Views;

public partial class MainWindow : Window
{
    private bool _allowClose;
    private MainViewModel? _vm;

    public MainWindow()
    {
        InitializeComponent();

        if (App.IsSelftest)
            ShowActivated = false;

        _vm = DataContext as MainViewModel;
        DataContextChanged += (_, _) => { _vm = DataContext as MainViewModel; WireVm(); };

        Loaded += OnLoaded;
        Closing += OnClosing;
        PropertyChanged += OnSelfPropertyChanged;

        DragZone.PointerPressed += OnDragZonePressed;
        ThemeToggle.Click += (_, _) => ToggleTheme();
        OpenSettings.Click += (_, _) => _vm?.SetPage(NavPage.Settings);
        AddHandler(KeyDownEvent, OnWindowKeyDown, RoutingStrategies.Tunnel);
        UiTheme.TagWindow(this);
        UiTheme.ThemeApplied += UpdateThemeChrome;
        UpdateThemeChrome();
    }

    /// <summary>
    /// Classic keeps the acrylic glass material and the sun/moon toggle. Pastel themes draw an
    /// opaque, theme-coloured backdrop instead: acrylic over the desktop washes pastel tints to gray.
    /// </summary>
    private void UpdateThemeChrome()
    {
        try
        {
            bool classic = UiTheme.IsClassic;
            ThemeToggle.IsVisible = classic;
            var glyph = this.FindControl<TextBlock>("ThemeToggleGlyph");
            if (glyph is not null) glyph.Text = UiTheme.IsDark ? "\uE706" : "\uE708";
            Acrylic.IsVisible = classic;
            BaseWallpaper.IsVisible = !classic || App.IsSelftest;
        }
        catch { /* window may be closing */ }
    }

    /// <summary>Keyboard-first accelerators: Ctrl+N new, Ctrl+F search, Ctrl+1..4 pages, Ctrl+P pause, Ctrl+E export.</summary>
    private void OnWindowKeyDown(object? sender, KeyEventArgs e)
    {
        if (_vm is null) return;
        if (!e.KeyModifiers.HasFlag(KeyModifiers.Control)) return;
        if (e.KeyModifiers.HasFlag(KeyModifiers.Alt)) return;

        switch (e.Key)
        {
            case Key.N:
                e.Handled = true;
                _ = _vm.NewShortcutAsync();
                break;
            case Key.F:
                e.Handled = true;
                if (_vm.CurrentPage != NavPage.Shortcuts) _vm.SetPage(NavPage.Shortcuts);
                Dispatcher.UIThread.Post(() =>
                {
                    var box = this.GetVisualDescendants().OfType<TextBox>().FirstOrDefault(t => t.Name == "SearchBox");
                    box?.Focus();
                    box?.SelectAll();
                }, DispatcherPriority.Background);
                break;
            case Key.E when _vm.CurrentPage == NavPage.Shortcuts && e.KeyModifiers == KeyModifiers.Control:
                e.Handled = true;
                _ = _vm.ExportAsync();
                break;
            case Key.P:
                e.Handled = true;
                _vm.TogglePauseCommand.Execute(null);
                break;
            case Key.D1 or Key.D2 or Key.D3 or Key.D4:
                e.Handled = true;
                _vm.SetPage(e.Key switch
                {
                    Key.D1 => NavPage.Shortcuts,
                    Key.D2 => NavPage.Insights,
                    Key.D3 => NavPage.Settings,
                    _ => NavPage.About,
                });
                break;
            case Key.OemComma:
                e.Handled = true;
                _vm.SetPage(NavPage.Settings);
                break;
        }
    }

    private void WireVm()
    {
        if (_vm is not null)
        {
            _vm.PageChanged -= ShowPage;
            _vm.PageChanged += ShowPage;
        }
    }

    private void OnLoaded(object? sender, RoutedEventArgs e)
    {
        GlassService.ApplyTo(Acrylic.Material!, AppServices.Config.Settings);
        GlassService.Changed += OnGlassChanged;

        if (this.FindControl<Control>("AdminBadge") is { } badge)
            badge.IsVisible = Elevation.IsElevated();

        if (!App.IsSelftest)
        {
            ShowPage(_vm?.CurrentPage ?? NavPage.Shortcuts);
            if (AppServices.Config.Settings.StartMinimized && App.CliArgs.Contains("--minimized"))
                Hide();
        }
        else
        {
            BaseWallpaper.IsVisible = true;
            WindowStartupLocation = WindowStartupLocation.Manual;
            Position = new PixelPoint(60, 60);
            ShowPage(_vm?.CurrentPage ?? NavPage.Shortcuts);

            // font diagnostics (selftest only)
            foreach (var (name, family) in new[]
            {
                ("Parisienne-embedded", new FontFamily("avares://Keyko/Assets/Fonts/Parisienne-Regular.ttf#Parisienne")),
                ("Ruthie-embedded", new FontFamily("avares://Keyko/Assets/Fonts/Ruthie-Regular.ttf#Ruthie")),
                ("Tangerine-embedded", new FontFamily("avares://Keyko/Assets/Fonts/Tangerine-Regular.ttf#Tangerine")),
                ("TangerineBold-embedded", new FontFamily("avares://Keyko/Assets/Fonts/Tangerine-Bold.ttf#Tangerine")),
                ("Pristina-system", new FontFamily("Pristina")),
            })
            {
                try
                {
                    var ok = FontManager.Current.TryGetGlyphTypeface(new Typeface(family), out var gt);
                    Console.WriteLine($"DIAG font {name}: glyph={(ok ? gt!.FamilyName : "FAIL")}");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"DIAG font {name}: EX {ex.Message}");
                }
            }
        }
    }

    private void OnGlassChanged()
    {
        try { GlassService.ApplyTo(Acrylic.Material!, AppServices.Config.Settings); }
        catch { /* window may be closing */ }
    }

    protected override void OnClosed(EventArgs e)
    {
        GlassService.Changed -= OnGlassChanged;
        UiTheme.ThemeApplied -= UpdateThemeChrome;
        base.OnClosed(e);
    }

    private void OnSelfPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == WindowStateProperty)
        {
            RootGrid.Margin = WindowState == WindowState.Maximized ? new Thickness(8) : default;
        }
    }

    public void ShowPage(NavPage page)
    {
        var vm = _vm ?? DataContext as MainViewModel;
        if (vm is null) return;
        Pages.Content = page switch
        {
            NavPage.Settings => new SettingsPage { DataContext = vm.SettingsVM },
            NavPage.Insights => NewInsightsPage(vm),
            NavPage.About => new AboutPage(),
            _ => new ShortcutsPage { DataContext = vm },
        };
        var glyph = this.FindControl<TextBlock>("ThemeToggleGlyph");
        if (glyph is not null)
            glyph.Text = UiTheme.IsDark ? "\uE706" : "\uE708"; // sun when dark, moon when light
    }

    private static InsightsPage NewInsightsPage(MainViewModel vm)
    {
        var insights = vm.InsightsVM;
        insights.Refresh();
        return new InsightsPage { DataContext = insights };
    }

    private void ToggleTheme()
    {
        if (!UiTheme.IsClassic) return; // pastel themes are single-look; Classic owns dark/light
        var cfg = AppServices.Config;
        cfg.Settings.Theme = UiTheme.IsDark ? "Light" : "Dark";
        UiTheme.Apply(Application.Current!, cfg.Settings);
        cfg.Save();
        UpdateThemeChrome();
        ShowPage(_vm?.CurrentPage ?? NavPage.Shortcuts);
    }

    private void OnDragZonePressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            if (e.ClickCount == 2)
            {
                WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
            }
            else
            {
                try { BeginMoveDrag(e); } catch { }
            }
        }
    }

    private void OnClosing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        if (_allowClose) return;
        e.Cancel = true;
        Hide();
    }

    public void CloseForReal()
    {
        _allowClose = true;
        Close();
    }

    public void BringToFrontFromTray()
    {
        if (_allowClose) return;
        Show();
        if (WindowState == WindowState.Minimized)
            WindowState = WindowState.Normal;
        Activate();
    }
}
