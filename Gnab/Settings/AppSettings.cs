namespace Gnab.Settings;

public class AppSettings
{
    public DefaultAction DefaultAction { get; set; } = DefaultAction.Ask;
    public bool ShowNotifications { get; set; } = true;
    public AppTheme Theme { get; set; } = AppTheme.System;

    public SaveMode SaveMode { get; set; } = SaveMode.Prompt;

    public string AutoSaveFolder { get; set; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "Screenshots");

    public ImageFormatOption Format { get; set; } = ImageFormatOption.Png;
    public int JpegQuality { get; set; } = 90;

    public EditorChoice Editor { get; set; } = EditorChoice.None;
    public string CustomEditorPath { get; set; } = "";

    public HotkeyCombo FullScreenHotkey { get; set; } = new(HotkeyModifiers.Control | HotkeyModifiers.Shift, Keys.F);
    public HotkeyCombo RegionHotkey { get; set; } = new(HotkeyModifiers.Control | HotkeyModifiers.Shift, Keys.R);
    public HotkeyCombo ActiveWindowHotkey { get; set; } = new(HotkeyModifiers.Control | HotkeyModifiers.Shift, Keys.W);

    // A shallow copy is enough: every property is a value or immutable.
    public AppSettings Clone() => (AppSettings)MemberwiseClone();

    /// <summary>
    /// Replaces anything the app can't work with by its default, one value at a time. The file can be
    /// hand-edited or damaged, and a null hotkey or unknown option would otherwise crash GNAB at startup
    /// or stop Settings from opening to fix it.
    /// </summary>
    public void RepairInvalidValues()
    {
        var defaults = new AppSettings();
        if (!Enum.IsDefined(DefaultAction)) DefaultAction = defaults.DefaultAction;
        if (!Enum.IsDefined(Theme)) Theme = defaults.Theme;
        if (!Enum.IsDefined(SaveMode)) SaveMode = defaults.SaveMode;
        if (!Enum.IsDefined(Format)) Format = defaults.Format;
        if (!Enum.IsDefined(Editor)) Editor = defaults.Editor;
        if (!Path.IsPathFullyQualified(AutoSaveFolder ?? "")) AutoSaveFolder = defaults.AutoSaveFolder;
        JpegQuality = Math.Clamp(JpegQuality, 1, 100);
        CustomEditorPath ??= defaults.CustomEditorPath;
        FullScreenHotkey ??= defaults.FullScreenHotkey;
        RegionHotkey ??= defaults.RegionHotkey;
        ActiveWindowHotkey ??= defaults.ActiveWindowHotkey;
    }
}
