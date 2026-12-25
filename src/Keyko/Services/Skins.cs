using System;
using System.Collections.Generic;
using System.Linq;

namespace Keyko.Services;

/// <summary>
/// One selectable UI theme ("skin"). Every skin keeps the four Keyko fonts and
/// changes palette, surfaces, keycap look and accent defaults. "classic" is not a
/// SkinDefinition: it is the original Dark/Light + accent engine in UiTheme.
/// </summary>
public sealed record SkinDefinition(
    string Id, string Name, string Tagline,
    string Base1, string Base2, string Base3,
    string TintColor, double MaterialOpacity, double DefaultTint,
    string TextPrimary, string TextSecondary, string TextTertiary,
    string CardBg, string CardBgHover, string CardBgStrong,
    string InputBg, string InputBgHover,
    string CardBorder, string CardBorderHover, string Divider,
    string ChipBg, string ChipBgHover, string KbdBg, string KbdBorder, string KbdText,
    string NavActiveBg, string BtnGhostHover, string BtnHover,
    string ScrollThumb, string ScrollThumbHover,
    string Accent1, string Accent2, string AccentForeground,
    string Danger, string Warning, string Success,
    string DangerBg, string WarningBg, string BannerBorder, string TileDim,
    string SidebarAccent,
    string PreviewA, string PreviewB, string PreviewInk);

public static class Skins
{
    public const string ClassicId = "classic";

    public static readonly SkinDefinition[] All =
    {
        new("vanity", "Vanity Desk", "powder-soft boudoir",
            "#FFF8F2", "#FDF1EE", "#FBE7EF", "#FFF6F1", 0.72, 0.84,
            "#44263D", "#704A62", "#7A5268",
            "#F2FFFDFB", "#FFFFFFFF", "#FAFFFAF7", "#F2FFFFFF", "#FFFFFFFF",
            "#FFEED6DE", "#FFE3A9BF", "#FFEEDBE2",
            "#FFFBE9EF", "#FFF6DCE6", "#FFFFF6F8", "#FFF1D3DC", "#FF6B2E4E",
            "#FFE9B9CC", "#1FD9578A", "#FFFFFFFF", "#FFE3C2CE", "#FFD6A8BA",
            "#FFD15E90", "#FFB8447A", "#FFFFF6FA",
            "#FFD1436B", "#FFB57B2E", "#FF2F8A63", "#24D1436B", "#24E0A44A", "#66D9A441", "#66000000",
            "#FFB8447A", "#FFFFF8F2", "#FFD15E90", "#44263D"),

        new("scrapbook", "Ribbon Scrapbook", "sticker & washi-tape planner",
            "#FFF9EE", "#FDF3E0", "#F7E4C4", "#F8EFDD", 0.74, 0.88,
            "#45333F", "#6E5663", "#7A6470",
            "#F2FFFDF7", "#FFFFFFFF", "#FBFFFBF2", "#F2FFFDF7", "#FFFFFFFF",
            "#FFEAD8BD", "#FFD9B97E", "#FFE7D6BC",
            "#FFFFF0CE", "#FFFFE6AE", "#FFFFF3D6", "#FFD8B776", "#FF5A4430",
            "#FFFFE9A8", "#1FC8456A", "#FFFFF7E2", "#FFDCC8A6", "#FFCDB488",
            "#FFD9587E", "#FFC8456A", "#FFFFF7F0",
            "#FFC0395A", "#FF9A6A22", "#FF3B7F5C", "#26C0395A", "#269A6A22", "#66B87A2E", "#66000000",
            "#FFC8456A", "#FFFFF9EE", "#FFFF8FA3", "#4B3A47"),

        new("cherry", "Cherry Ribbon", "coquette ballet ledger",
            "#FCEFF0", "#F9E3E6", "#F4D6DC", "#F9E8EA", 0.74, 0.88,
            "#3A1B28", "#6F4152", "#7B4A5C",
            "#F2FFF9F7", "#FFFFFFFF", "#FBFFF6F4", "#F2FFF8F6", "#FFFFFFFF",
            "#FFEFD3D9", "#FFD9A3B1", "#FFEBCBD2",
            "#FFF9E1E6", "#FFF3D3DA", "#FFF8E1E7", "#FFEBC4CE", "#FF4E2033",
            "#FFF2C3CE", "#1FA33359", "#FFFFEDEF", "#FFDDBAC2", "#FFCE9DA9",
            "#FFA33359", "#FF7E2F49", "#FFFFF3F5",
            "#FFB8324F", "#FF9A6A22", "#FF2F7F5F", "#26B8324F", "#269A6A22", "#66B87A2E", "#66000000",
            "#FFE7A6BC", "#FFFCEFF0", "#FF7E2F49", "#FFFCEFF0"),

        new("pillowfort", "Pillowfort", "pastel cloud nursery",
            "#E4F1FF", "#EFEAFF", "#FFE7F3", "#EAF1FF", 0.72, 0.86,
            "#383463", "#524E82", "#5F5B8C",
            "#F2FFFFFF", "#FFFFFFFF", "#FCFFFFFF", "#F7FFFFFF", "#FFFFFFFF",
            "#FFE9E6FB", "#FFC9BEF2", "#FFE7E3F8",
            "#FFF3EFFF", "#FFEAE4FF", "#FFEEF4FF", "#FFD6E2FF", "#FF3D3A72",
            "#FFFFD1E3", "#1F8A7FE0", "#FFFFFFFF", "#FFCBC4EE", "#FFB5ACE8",
            "#FFFF9CC4", "#FFB9A7FF", "#FF35265C",
            "#FFD1436B", "#FFB07A2E", "#FF2F8A63", "#26D1436B", "#26E0A44A", "#66D9A441", "#262A2550",
            "#FFC2477C", "#FFE4F1FF", "#FFFF9CC4", "#383463"),

        new("cafe", "Strawberry Milk Café", "warm bento, plush & cozy",
            "#FFF3EC", "#FFEADF", "#FFE0D2", "#FFF0E7", 0.74, 0.88,
            "#4F302C", "#6F4E47", "#7A5850",
            "#F7FFFDFB", "#FFFFFFFF", "#FBFFFBF7", "#F7FFFDFB", "#FFFFFFFF",
            "#FFF7E1D8", "#FFEAB8A8", "#FFF3DFD6",
            "#FFFFF0E8", "#FFFFE4D8", "#FFFFF1E3", "#FFF1D2B8", "#FF5C3B36",
            "#FFFFD9E3", "#1FC8406A", "#FFFFF3EC", "#FFE5C7BA", "#FFD8B0A0",
            "#FFC8406A", "#FFA83258", "#FFFFF9F5",
            "#FFB8324F", "#FF9A6A22", "#FF2F7F5F", "#26B8324F", "#269A6A22", "#66B87A2E", "#262A2550",
            "#FFC8406A", "#FFFFF3EC", "#FFE8607E", "#4F302C"),

        new("wildflower", "Wildflower Press", "cottagecore herbarium",
            "#FAF4E5", "#F8F0DC", "#F3E9D0", "#FAF2E1", 0.76, 0.90,
            "#383327", "#5C5443", "#655D4C",
            "#F2FFFDF6", "#FFFFFFFF", "#FCFFFDF6", "#F2FFFDF6", "#FFFFFFFF",
            "#FFE2D8C2", "#FFB7CCAB", "#FFE7DCC6",
            "#FFF4ECD9", "#FFEFE2C6", "#FFF6E7C8", "#FFDCC391", "#FF4A3413",
            "#FFF1DDB6", "#1456704F", "#FFFFFDF6", "#FFCFC2A6", "#FFBFB08E",
            "#FF5F7C56", "#FF4A6444", "#FFFFFDF6",
            "#FFA9443F", "#FF8F6420", "#FF3B7F5C", "#26A9443F", "#268F6420", "#669A6A22", "#262A2550",
            "#FF5A7A52", "#FFFAF4E5", "#FF6F8A62", "#383327"),

        new("bubblegum", "Bubblegum Chrome", "Y2K holo candy pop",
            "#F0E6FF", "#FBE7F6", "#E4F7FF", "#F3EAFF", 0.72, 0.84,
            "#3B2A6B", "#55468A", "#5D4E91",
            "#F7FFFFFF", "#FFFFFFFF", "#FCFFFFFF", "#F7FFFFFF", "#FFFFFFFF",
            "#FFE6DCFB", "#FFC7A9F0", "#FFE6DDFA",
            "#FFF3EDFF", "#FFEBE2FF", "#FFF1EAFF", "#FFE0D2FA", "#FF4A2C9C",
            "#FFFFD1EC", "#1F8C4DC2", "#FFFFFFFF", "#FFCFBFEF", "#FFBCA8EA",
            "#FFFF9FD3", "#FFC7B5FF", "#FF2F1D5C",
            "#FFD1436B", "#FFB07A2E", "#FF2F8A63", "#26D1436B", "#26E0A44A", "#66D9A441", "#262A2550",
            "#FF8C4DC2", "#FFF0E6FF", "#FFFF9FD3", "#3B2A6B"),
    };

    public static SkinDefinition? Find(string? id)
    {
        if (string.IsNullOrWhiteSpace(id)) return null;
        foreach (var s in All)
            if (string.Equals(s.Id, id, StringComparison.OrdinalIgnoreCase)) return s;
        return null;
    }

    public static bool IsClassic(string? id) =>
        string.IsNullOrWhiteSpace(id) || string.Equals(id, ClassicId, StringComparison.OrdinalIgnoreCase);
}
