using System.Windows;
using System.Windows.Media;

namespace GameModePortal;

public sealed record ThemeOption(string Key, string DisplayName);

internal static class ThemeManager
{
    public static readonly IReadOnlyList<ThemeOption> Themes = new[]
    {
        new ThemeOption("Obsidian", "曜石深黑"),
        new ThemeOption("Daylight", "晨光浅白"),
        new ThemeOption("Nord",     "极光深蓝"),
        new ThemeOption("Cyber",    "赛博霓虹"),
        new ThemeOption("Paper",    "暖沙护眼")
    };

    private sealed record Palette(
        bool IsDarkChrome,
        string WindowBg,
        string CardBg,
        string CardBgSubtle,
        string CardBorder,
        string InputBg,
        string ControlBg,
        string ControlBgHover,
        string ControlBorder,
        string PopupBg,
        string ItemBg,
        string ItemBgHover,
        string ItemSelectedBg,
        string ItemSelectedBorder,
        string ScrollThumb,
        string ScrollThumbHover,
        string TrackBg,
        string ToggleTrackOff,
        string ToggleKnobOff,
        string TextPrimary,
        string TextSecondary,
        string TextMuted,
        string PrimaryBtnFg,
        string AccentBlue,
        string AccentGreen,
        string AccentAmber,
        string AccentRed,
        string DangerBg,
        string DangerBgHover,
        string DangerFg,
        string BadgeGameBg,
        string BadgeNormBg,
        string BtnRestoreBg,
        string RightRunBg,
        string RightRunFg,
        string RightOffBg,
        string VramHighBg,
        string VramHighFg,
        string VramLowBg,
        string VramLowFg,
        string CaptionHex,
        string BorderHex);

    private static readonly Dictionary<string, Palette> Palettes = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Obsidian"] = new(
            IsDarkChrome: true,
            WindowBg: "#FF11141B",
            CardBg: "#FF191D27",
            CardBgSubtle: "#FF151821",
            CardBorder: "#1FFFFFFF",
            InputBg: "#FF12151E",
            ControlBg: "#FF232836",
            ControlBgHover: "#FF2D3446",
            ControlBorder: "#2EFFFFFF",
            PopupBg: "#FF1E2330",
            ItemBg: "#0DFFFFFF",
            ItemBgHover: "#1CFFFFFF",
            ItemSelectedBg: "#294F8CFF",
            ItemSelectedBorder: "#804F8CFF",
            ScrollThumb: "#33FFFFFF",
            ScrollThumbHover: "#66FFFFFF",
            TrackBg: "#1FFFFFFF",
            ToggleTrackOff: "#FF32394B",
            ToggleKnobOff: "#FFD9E0EC",
            TextPrimary: "#FFF1F4F9",
            TextSecondary: "#FF98A3B8",
            TextMuted: "#FF6D778B",
            PrimaryBtnFg: "#FF0B1912",
            AccentBlue: "#FF4F8CFF",
            AccentGreen: "#FF28C07C",
            AccentAmber: "#FFF0B44C",
            AccentRed: "#FFE55B5B",
            DangerBg: "#2EE55B5B",
            DangerBgHover: "#52E55B5B",
            DangerFg: "#FFFF9494",
            BadgeGameBg: "#3028C07C",
            BadgeNormBg: "#20FFFFFF",
            BtnRestoreBg: "#FF343C50",
            RightRunBg: "#284F8CFF",
            RightRunFg: "#FF88B4FF",
            RightOffBg: "#18FFFFFF",
            VramHighBg: "#36F0B44C",
            VramHighFg: "#FFF5C469",
            VramLowBg: "#284F8CFF",
            VramLowFg: "#FF88B4FF",
            CaptionHex: "#11141B",
            BorderHex: "#2A3142"),

        ["Daylight"] = new(
            IsDarkChrome: false,
            WindowBg: "#FFF3F5F9",
            CardBg: "#FFFFFFFF",
            CardBgSubtle: "#FFFAFBFD",
            CardBorder: "#180F172A",
            InputBg: "#FFF4F6FA",
            ControlBg: "#FFEBEFF6",
            ControlBgHover: "#FFE0E6F0",
            ControlBorder: "#240F172A",
            PopupBg: "#FFFFFFFF",
            ItemBg: "#FFF7F9FC",
            ItemBgHover: "#FFEEF2F8",
            ItemSelectedBg: "#222563EB",
            ItemSelectedBorder: "#882563EB",
            ScrollThumb: "#300F172A",
            ScrollThumbHover: "#580F172A",
            TrackBg: "#160F172A",
            ToggleTrackOff: "#FFCBD5E1",
            ToggleKnobOff: "#FFFFFFFF",
            TextPrimary: "#FF111827",
            TextSecondary: "#FF4B5563",
            TextMuted: "#FF7C8596",
            PrimaryBtnFg: "#FFFFFFFF",
            AccentBlue: "#FF2563EB",
            AccentGreen: "#FF109E62",
            AccentAmber: "#FFD97706",
            AccentRed: "#FFDC2626",
            DangerBg: "#1ADC2626",
            DangerBgHover: "#33DC2626",
            DangerFg: "#FFDC2626",
            BadgeGameBg: "#20109E62",
            BadgeNormBg: "#120F172A",
            BtnRestoreBg: "#FFE2E8F0",
            RightRunBg: "#1C2563EB",
            RightRunFg: "#FF1D4ED8",
            RightOffBg: "#100F172A",
            VramHighBg: "#22D97706",
            VramHighFg: "#FFB45309",
            VramLowBg: "#1C2563EB",
            VramLowFg: "#FF1D4ED8",
            CaptionHex: "#F3F5F9",
            BorderHex: "#CBD5E1"),

        ["Nord"] = new(
            IsDarkChrome: true,
            WindowBg: "#FF1B212C",
            CardBg: "#FF242C3B",
            CardBgSubtle: "#FF1F2633",
            CardBorder: "#24D8DEE9",
            InputBg: "#FF1C222E",
            ControlBg: "#FF2E384A",
            ControlBgHover: "#FF39465C",
            ControlBorder: "#30D8DEE9",
            PopupBg: "#FF283142",
            ItemBg: "#12D8DEE9",
            ItemBgHover: "#22D8DEE9",
            ItemSelectedBg: "#3388C0D0",
            ItemSelectedBorder: "#8888C0D0",
            ScrollThumb: "#38D8DEE9",
            ScrollThumbHover: "#68D8DEE9",
            TrackBg: "#20D8DEE9",
            ToggleTrackOff: "#FF3B475C",
            ToggleKnobOff: "#FFECEFF4",
            TextPrimary: "#FFECEFF4",
            TextSecondary: "#FFAAB6C9",
            TextMuted: "#FF7D8AA1",
            PrimaryBtnFg: "#FF13221A",
            AccentBlue: "#FF7CC4DD",
            AccentGreen: "#FF76C893",
            AccentAmber: "#FFEBCB8B",
            AccentRed: "#FFBF616A",
            DangerBg: "#30BF616A",
            DangerBgHover: "#55BF616A",
            DangerFg: "#FFEB9BA3",
            BadgeGameBg: "#3076C893",
            BadgeNormBg: "#1CD8DEE9",
            BtnRestoreBg: "#FF3B475C",
            RightRunBg: "#2A7CC4DD",
            RightRunFg: "#FF9AD8ED",
            RightOffBg: "#18D8DEE9",
            VramHighBg: "#33EBCB8B",
            VramHighFg: "#FFF2DA9D",
            VramLowBg: "#2A7CC4DD",
            VramLowFg: "#FF9AD8ED",
            CaptionHex: "#1B212C",
            BorderHex: "#3B475C"),

        ["Cyber"] = new(
            IsDarkChrome: true,
            WindowBg: "#FF0E0B18",
            CardBg: "#FF171326",
            CardBgSubtle: "#FF120F1F",
            CardBorder: "#26C084FC",
            InputBg: "#FF0F0C1A",
            ControlBg: "#FF231D38",
            ControlBgHover: "#FF30274D",
            ControlBorder: "#38C084FC",
            PopupBg: "#FF1D1730",
            ItemBg: "#12C084FC",
            ItemBgHover: "#24C084FC",
            ItemSelectedBg: "#36A855F7",
            ItemSelectedBorder: "#99C084FC",
            ScrollThumb: "#40C084FC",
            ScrollThumbHover: "#78C084FC",
            TrackBg: "#20FFFFFF",
            ToggleTrackOff: "#FF2E2647",
            ToggleKnobOff: "#FFE9D5FF",
            TextPrimary: "#FFF5F0FF",
            TextSecondary: "#FFB3A5CE",
            TextMuted: "#FF7B6C99",
            PrimaryBtnFg: "#FF081A19",
            AccentBlue: "#FFA86BFF",
            AccentGreen: "#FF22E5C3",
            AccentAmber: "#FFFFB84D",
            AccentRed: "#FFFF5C8A",
            DangerBg: "#30FF5C8A",
            DangerBgHover: "#55FF5C8A",
            DangerFg: "#FFFF94B2",
            BadgeGameBg: "#3022E5C3",
            BadgeNormBg: "#20C084FC",
            BtnRestoreBg: "#FF2F264A",
            RightRunBg: "#2EA86BFF",
            RightRunFg: "#FFD0B0FF",
            RightOffBg: "#18FFFFFF",
            VramHighBg: "#33FFB84D",
            VramHighFg: "#FFFFCA7A",
            VramLowBg: "#2EA86BFF",
            VramLowFg: "#FFD0B0FF",
            CaptionHex: "#0E0B18",
            BorderHex: "#3E2D6B"),

        ["Paper"] = new(
            IsDarkChrome: false,
            WindowBg: "#FFF4EFE4",
            CardBg: "#FFFFFCF5",
            CardBgSubtle: "#FFFAF6EC",
            CardBorder: "#1E5C4B37",
            InputBg: "#FFF3EDE0",
            ControlBg: "#FFEBE3D3",
            ControlBgHover: "#FFE1D6C2",
            ControlBorder: "#2A5C4B37",
            PopupBg: "#FFFFFCF5",
            ItemBg: "#FFF8F3E8",
            ItemBgHover: "#FFEFE8D8",
            ItemSelectedBg: "#242A8F6B",
            ItemSelectedBorder: "#882A8F6B",
            ScrollThumb: "#345C4B37",
            ScrollThumbHover: "#605C4B37",
            TrackBg: "#1A5C4B37",
            ToggleTrackOff: "#FFD0C5B2",
            ToggleKnobOff: "#FFFFFCF5",
            TextPrimary: "#FF2B241D",
            TextSecondary: "#FF635648",
            TextMuted: "#FF8C7E6E",
            PrimaryBtnFg: "#FFFFFFFF",
            AccentBlue: "#FF3B7A9E",
            AccentGreen: "#FF2A8F6B",
            AccentAmber: "#FFC97A22",
            AccentRed: "#FFC84B4B",
            DangerBg: "#1EC84B4B",
            DangerBgHover: "#38C84B4B",
            DangerFg: "#FFB83B3B",
            BadgeGameBg: "#242A8F6B",
            BadgeNormBg: "#145C4B37",
            BtnRestoreBg: "#FFE4DBC9",
            RightRunBg: "#223B7A9E",
            RightRunFg: "#FF2A6282",
            RightOffBg: "#125C4B37",
            VramHighBg: "#24C97A22",
            VramHighFg: "#FFA35F14",
            VramLowBg: "#223B7A9E",
            VramLowFg: "#FF2A6282",
            CaptionHex: "#F4EFE4",
            BorderHex: "#D1C5B0")
    };

    public static string NormalizeKey(string? key) =>
        !string.IsNullOrWhiteSpace(key) && Palettes.ContainsKey(key) ? key : "Obsidian";

    public static void Apply(string? themeKey, Window? window = null)
    {
        var key = NormalizeKey(themeKey);
        var p = Palettes[key];
        var res = Application.Current.Resources;

        SetBrush(res, "WindowBg", p.WindowBg);
        SetBrush(res, "CardBg", p.CardBg);
        SetBrush(res, "CardBgSubtle", p.CardBgSubtle);
        SetBrush(res, "CardBorder", p.CardBorder);
        SetBrush(res, "InputBg", p.InputBg);
        SetBrush(res, "ControlBg", p.ControlBg);
        SetBrush(res, "ControlBgHover", p.ControlBgHover);
        SetBrush(res, "ControlBorder", p.ControlBorder);
        SetBrush(res, "PopupBg", p.PopupBg);
        SetBrush(res, "ItemBg", p.ItemBg);
        SetBrush(res, "ItemBgHover", p.ItemBgHover);
        SetBrush(res, "ItemSelectedBg", p.ItemSelectedBg);
        SetBrush(res, "ItemSelectedBorder", p.ItemSelectedBorder);
        SetBrush(res, "ScrollThumb", p.ScrollThumb);
        SetBrush(res, "ScrollThumbHover", p.ScrollThumbHover);
        SetBrush(res, "TrackBg", p.TrackBg);
        SetBrush(res, "ToggleTrackOff", p.ToggleTrackOff);
        SetBrush(res, "ToggleKnobOff", p.ToggleKnobOff);
        SetBrush(res, "TextPrimary", p.TextPrimary);
        SetBrush(res, "TextSecondary", p.TextSecondary);
        SetBrush(res, "TextMuted", p.TextMuted);
        SetBrush(res, "PrimaryBtnFg", p.PrimaryBtnFg);
        SetBrush(res, "AccentBlue", p.AccentBlue);
        SetBrush(res, "AccentGreen", p.AccentGreen);
        SetBrush(res, "AccentAmber", p.AccentAmber);
        SetBrush(res, "AccentRed", p.AccentRed);
        SetBrush(res, "DangerBg", p.DangerBg);
        SetBrush(res, "DangerBgHover", p.DangerBgHover);
        SetBrush(res, "DangerFg", p.DangerFg);
        SetBrush(res, "BadgeGameBg", p.BadgeGameBg);
        SetBrush(res, "BadgeNormBg", p.BadgeNormBg);
        SetBrush(res, "BtnRestoreBg", p.BtnRestoreBg);
        SetBrush(res, "RightRunBg", p.RightRunBg);
        SetBrush(res, "RightRunFg", p.RightRunFg);
        SetBrush(res, "RightOffBg", p.RightOffBg);
        SetBrush(res, "VramHighBg", p.VramHighBg);
        SetBrush(res, "VramHighFg", p.VramHighFg);
        SetBrush(res, "VramLowBg", p.VramLowBg);
        SetBrush(res, "VramLowFg", p.VramLowFg);

        if (window != null)
        {
            NativeWindowHelper.ApplyWin11ThemeChrome(
                window,
                p.IsDarkChrome,
                HexToColorRef(p.CaptionHex),
                HexToColorRef(p.BorderHex));
        }
    }

    public static Brush GetBrush(string key) =>
        Application.Current.Resources[key] as Brush ?? Brushes.White;

    private static void SetBrush(ResourceDictionary res, string key, string hex)
    {
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        brush.Freeze();
        res[key] = brush;
    }

    private static int HexToColorRef(string hex)
    {
        var c = (Color)ColorConverter.ConvertFromString(hex);
        return c.R | (c.G << 8) | (c.B << 16);
    }
}
