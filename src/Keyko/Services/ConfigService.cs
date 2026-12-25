using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using Keyko.Models;

namespace Keyko.Services;

/// <summary>
/// Loads/saves the JSON profile under %APPDATA%\Keyko (or KEYKO_CONFIG_DIR override).
/// </summary>
public sealed partial class ConfigService
{
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    public string Dir { get; }
    public string FilePath { get; }
    public string IconsDir { get; }
    public AppSettings Settings { get; private set; } = new();

    public event Action? Saved;

    public ConfigService()
    {
        var root = Environment.GetEnvironmentVariable("KEYKO_CONFIG_DIR");
        if (string.IsNullOrWhiteSpace(root))
            root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Keyko");

        Dir = root;
        IconsDir = Path.Combine(Dir, "Icons");
        FilePath = Path.Combine(Dir, "config.json");
        Directory.CreateDirectory(Dir);
        Directory.CreateDirectory(IconsDir);
    }

    public void Load()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                var json = File.ReadAllText(FilePath);
                Settings = JsonSerializer.Deserialize<AppSettings>(json, JsonOpts) ?? new AppSettings();
                // Configs written before 1.5 have no "Skin": adopt Vanity Desk with its signature accent + tint.
                if (!json.Contains("\"Skin\"", StringComparison.Ordinal))
                {
                    var skin = Skins.Find(Settings.Skin);
                    if (skin is not null)
                    {
                        Settings.Accent1 = skin.Accent1;
                        Settings.Accent2 = skin.Accent2;
                        Settings.GlassTintOpacity = skin.DefaultTint;
                        Save();
                    }
                }
                return;
            }
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Keyko: failed to read config, using defaults. {ex.Message}");
        }

        Settings = SeedDefaults();
        Save();
    }

    /// <summary>Swaps the whole settings object (backup restore / reload) and persists it.</summary>
    public void ReplaceSettings(AppSettings settings)
    {
        Settings = settings;
        Save();
    }

    public void Save()
    {
        try
        {
            var tmp = FilePath + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(Settings, JsonOpts));
            File.Move(tmp, FilePath, overwrite: true);
            Saved?.Invoke();
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Keyko: failed to write config. {ex.Message}");
        }
    }

    private static AppSettings SeedDefaults()
    {
        var settings = new AppSettings();
        var skin = Skins.Find(settings.Skin);
        if (skin is not null)
        {
            settings.Accent1 = skin.Accent1;
            settings.Accent2 = skin.Accent2;
            settings.GlassTintOpacity = skin.DefaultTint;
        }
        settings.Shortcuts = new()
        {
            new ShortcutAction
            {
                Name = "File Explorer",
                Description = "Open your user folder",
                Category = "System",
                Type = ActionType.Folder,
                Target = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                Hotkey = "Ctrl+Alt+E",
            },
            new ShortcutAction
            {
                Name = "Command Prompt",
                Description = "Classic terminal",
                Category = "Tools",
                Type = ActionType.Application,
                Target = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "cmd.exe"),
                Hotkey = "Ctrl+Alt+N",
            },
            new ShortcutAction
            {
                Name = "Google",
                Description = "Search the web",
                Category = "Web",
                Type = ActionType.Url,
                Target = "https://www.google.com",
                Hotkey = "Ctrl+Alt+G",
            },
            new ShortcutAction
            {
                Name = "Focus address bar",
                Description = "Selects the URL in the active browser",
                Category = "Web",
                Type = ActionType.KeySequence,
                Target = "{Ctrl+L}",
                Hotkey = "Ctrl+Alt+A",
            },
            new ShortcutAction
            {
                Name = "Mute volume",
                Description = "Toggle system mute",
                Category = "Media",
                Type = ActionType.System,
                Target = SystemActionKind.VolumeMute.ToString(),
                Hotkey = "Ctrl+Alt+M",
            },
            new ShortcutAction
            {
                Name = "Date stamp",
                Description = "Pastes today's date — placeholders like {date} work in every text action",
                Category = "Text",
                Type = ActionType.Snippet,
                Target = "{date} — ",
            },
            new ShortcutAction
            {
                Name = "Sign-off expansion",
                Description = "Type ;sig anywhere to expand your sign-off",
                Category = "Text",
                Type = ActionType.Expansion,
                Abbreviation = ";sig",
                Target = "Best,\n{user}",
            },
        };
        return settings;
    }
}

public partial class ConfigService
{
    /// <summary>One-time migration: adopt existing shortcuts into the Default profile.</summary>
    public void Migrate()
    {
        if (Settings.Profiles.Count == 0 && Settings.Shortcuts.Count > 0)
        {
            Settings.Profiles.Add(new ProfileSet { Name = "Default", Shortcuts = Settings.Shortcuts });
            Save();
        }
    }
}
