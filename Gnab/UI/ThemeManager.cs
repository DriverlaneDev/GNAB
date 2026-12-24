using Gnab.Settings;

namespace Gnab.UI;

public static class ThemeManager
{
    public static ThemePalette Current { get; private set; } = ThemePalette.Light;

    // "Segoe UI Variable" ships with Windows 10 1809+/11 and reads rounder and friendlier than
    // classic Segoe UI; Semibold is used for buttons/tab labels for a slightly heavier, chunkier look.
    public static Font BodyFont { get; } = ResolveFont("Segoe UI Variable Text", 9.5f, FontStyle.Regular);
    public static Font EmphasisFont { get; } = ResolveFont("Segoe UI Variable Text Semibold", 9.5f, FontStyle.Regular);

    // Larger variants used only by the Settings dialog, which is deliberately scaled up to match the
    // roomier proportions of the design mockup. Kept separate so the Ask prompt and Markup toolbar —
    // whose fixed layouts are tuned for the smaller size — are unaffected.
    public static Font SettingsBodyFont { get; } = ResolveFont("Segoe UI Variable Text", 12f, FontStyle.Regular);
    public static Font SettingsEmphasisFont { get; } = ResolveFont("Segoe UI Variable Text Semibold", 12f, FontStyle.Regular);

    private static Font ResolveFont(string familyName, float size, FontStyle style)
    {
        try
        {
            using var collection = new System.Drawing.Text.InstalledFontCollection();
            if (collection.Families.Any(f => f.Name == familyName))
            {
                return new Font(familyName, size, style);
            }
        }
        catch
        {
            // fall through to the safe default below
        }

        return new Font("Segoe UI", size, style);
    }

    public static void Refresh(AppTheme theme) => Current = Resolve(theme);

    public static ThemePalette Resolve(AppTheme theme) =>
        theme == AppTheme.Dark || (theme == AppTheme.System && IsSystemDarkMode()) ? ThemePalette.Dark : ThemePalette.Light;

    private static bool IsSystemDarkMode()
    {
        try
        {
            using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return key?.GetValue("AppsUseLightTheme") is int value && value == 0;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Styles one button in a custom tab strip (see SettingsForm) — the selected tab uses Surface to
    /// read as "attached" to the content pane below it, unselected tabs blend into the strip's Canvas
    /// background. This replaced a native TabControl, which always drew a themed border/background
    /// around the content area that ignored BackColor and couldn't be fully suppressed.
    /// </summary>
    public static void StyleTabButton(RoundedButton button, ThemePalette palette, bool isSelected) =>
        Paint(button, isSelected ? palette.Surface : palette.Canvas,
            isSelected ? palette.TextPrimary : palette.TextSecondary, palette.Canvas, borderThickness: 0, SettingsEmphasisFont);

    /// <summary>
    /// Applies theme colors to a button. Backgrounds always stay neutral (no accent fills) — an
    /// emphasized button (e.g. a dialog's default action) only gets a slightly bolder border, matching
    /// how native Windows highlights a default button rather than filling it with color.
    /// </summary>
    /// <param name="font">Defaults to the standard emphasis font; Settings passes its larger one.</param>
    public static void StyleButton(RoundedButton button, ThemePalette palette, bool emphasized = false, Font? font = null) =>
        Paint(button, palette.InputFill, palette.TextPrimary, emphasized ? palette.BorderStrong : palette.Border,
            borderThickness: 1, font ?? EmphasisFont);

    /// <summary>
    /// A red-tinted "discard" treatment for a Cancel/dismiss button so it stands out from the neutral
    /// actions. Red is the conventional discard signal and reads clearly without competing with the
    /// green brand. The palette has no red, so the (mode-specific) values are defined here.
    /// </summary>
    public static void StyleDangerButton(RoundedButton button, ThemePalette palette)
    {
        var fill = palette.IsDark ? Color.FromArgb(0x3A, 0x22, 0x24) : Color.FromArgb(0xFC, 0xEB, 0xEB);
        var text = palette.IsDark ? Color.FromArgb(0xF0, 0x99, 0x95) : Color.FromArgb(0xA3, 0x2D, 0x2D);
        var border = palette.IsDark ? Color.FromArgb(0x8A, 0x3A, 0x3A) : Color.FromArgb(0xD8, 0x6B, 0x6B);

        Paint(button, fill, text, border, borderThickness: 1, EmphasisFont);
    }

    private static void Paint(RoundedButton button, Color fill, Color text, Color border, int borderThickness, Font font)
    {
        button.BackColor = fill;
        button.ForeColor = text;
        button.BorderColor = border;
        button.BorderThickness = borderThickness;
        button.FlatAppearance.BorderSize = borderThickness;
        button.Font = font;
        button.Invalidate();
    }

    public static void StyleTextBox(TextBox textBox, ThemePalette palette)
    {
        textBox.BackColor = palette.InputFill;
        textBox.ForeColor = palette.TextPrimary;
        textBox.BorderStyle = BorderStyle.FixedSingle;
    }
}
