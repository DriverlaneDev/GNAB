using Gnab.Settings;
using Gnab.Startup;

namespace Gnab.UI;

public sealed class SettingsForm : GnabForm
{
    private sealed record Option<T>(T Value, string Label)
    {
        public override string ToString() => Label;
    }

    // Marker types so StyleControls can tell these apart from ordinary panels and labels.
    private sealed class Divider : Panel;
    private sealed class MutedLabel : Label;

    public AppSettings Result { get; }

    // Custom tab strip instead of a native TabControl — the native control always drew a themed
    // border/background around its content area that ignored BackColor and couldn't be fully
    // suppressed in dark mode, even with owner-draw and SetWindowTheme tricks.
    private readonly Panel _tabStrip = new() { Dock = DockStyle.Top, Height = 46 };
    private readonly Panel _tabContent = new() { Location = new Point(0, 46), Size = new Size(810, 250) };
    private readonly List<(RoundedButton Button, Panel Page)> _tabs = new();
    private int _selectedTabIndex;
    private ThemePalette _currentPalette = ThemePalette.Light;

    private readonly DarkComboBox _cmbDefaultAction = NewComboBox<DefaultAction>(360,
        new(DefaultAction.Save, "Save to file"),
        new(DefaultAction.Copy, "Copy to clipboard"),
        new(DefaultAction.SaveAndCopy, "Save + copy to clipboard"),
        new(DefaultAction.Edit, "Copy + open editor to paste"),
        new(DefaultAction.Markup, "Open markup editor"),
        new(DefaultAction.Ask, "Ask each time"));

    private readonly DarkComboBox _cmbTheme = NewComboBox<AppTheme>(200,
        new(AppTheme.Light, "Light"),
        new(AppTheme.Dark, "Dark"),
        new(AppTheme.System, "Match Windows"));

    private readonly AccentCheckBox _chkStartWithWindows = new() { Text = "Start GNAB with Windows", AutoSize = true };
    private readonly AccentCheckBox _chkShowNotifications = new() { Text = "Show a notification after each capture", AutoSize = true };

    private readonly RadioButton _rbPrompt = new() { Text = "Ask where to save each time", AutoSize = true };
    private readonly RadioButton _rbAutoSave = new() { Text = "Auto-save to a folder", AutoSize = true };
    private readonly TextBox _txtFolder = new() { ReadOnly = true, Width = 600 };
    private readonly RoundedButton _btnBrowseFolder = new("Browse...", new Size(100, 34));

    private readonly DarkComboBox _cmbFormat = NewComboBox<ImageFormatOption>(170,
        new(ImageFormatOption.Png, ".png"),
        new(ImageFormatOption.Jpeg, ".jpg"),
        new(ImageFormatOption.Bmp, ".bmp"),
        new(ImageFormatOption.Gif, ".gif"),
        new(ImageFormatOption.Tiff, ".tif"));

    private readonly NumericUpDown _numJpegQuality = new() { Minimum = 1, Maximum = 100, Width = 80 };
    private readonly Label _lblJpegQuality = NewLabel("JPEG quality:");

    private readonly DarkComboBox _cmbEditor = NewComboBox<EditorChoice>(210,
        new(EditorChoice.None, "None"),
        new(EditorChoice.Paint, "Paint"),
        new(EditorChoice.Photos, "Photos"),
        new(EditorChoice.Custom, "Custom"));

    private readonly TextBox _txtCustomEditor = new() { ReadOnly = true, Width = 626 };
    private readonly RoundedButton _btnBrowseEditor = new("Browse...", new Size(100, 34));

    private readonly HotkeyField _fullScreenHotkey = new("Full screen:");
    private readonly HotkeyField _regionHotkey = new("Region:");
    private readonly HotkeyField _activeWindowHotkey = new("Active window:");

    private readonly RoundedButton _btnOk = new("OK", new Size(120, 40));
    private readonly RoundedButton _btnCancel = new("Cancel", new Size(120, 40)) { DialogResult = DialogResult.Cancel };
    private readonly Label _lblVersion = new MutedLabel { Text = $"v{AppInfo.Version}", AutoSize = true };

    /// <summary>
    /// Raised with true while a HotkeyField is actively waiting for a new key combination, so the tray
    /// context can pause global hotkey registration just for that moment instead of the whole dialog's
    /// lifetime — otherwise capture would never trigger while Settings is open.
    /// </summary>
    public event Action<bool>? HotkeyCapturingChanged;

    public SettingsForm(AppSettings current) : base("GNAB - Settings", ThemeManager.SettingsBodyFont, popup: false)
    {
        Result = current.Clone();
        ClientSize = new Size(810, 350);

        AddTab("General",
            At(26, 26, NewLabel("Default action after capture:")),
            At(26, 54, _cmbDefaultAction),
            At(26, 102, NewDivider()),
            At(26, 118, _chkStartWithWindows),
            At(26, 152, _chkShowNotifications),
            At(26, 194, NewDivider()),
            At(26, 212, NewLabel("Appearance:")),
            At(150, 208, _cmbTheme));

        AddTab("Saving",
            At(26, 24, _rbPrompt),
            At(26, 58, _rbAutoSave),
            At(50, 92, _txtFolder),
            At(662, 90, _btnBrowseFolder),
            At(26, 138, NewDivider()),
            At(26, 158, NewLabel("Save format:")),
            At(150, 154, _cmbFormat),
            At(26, 200, _lblJpegQuality),
            At(150, 197, _numJpegQuality));

        AddTab("Editor",
            At(26, 28, NewLabel("Open capture in:")),
            At(180, 24, _cmbEditor),
            At(26, 72, _txtCustomEditor),
            At(662, 70, _btnBrowseEditor));

        AddTab("Hotkeys",
            At(26, 26, _fullScreenHotkey),
            At(26, 74, _regionHotkey),
            At(26, 122, _activeWindowHotkey),
            At(26, 186, new MutedLabel { Text = "Click a hotkey box, then press the key combination you want.", AutoSize = true }));

        var x = 26;
        foreach (var (button, _) in _tabs)
        {
            button.Location = new Point(x, 6);
            x += button.Width + 3;
        }

        Controls.Add(_tabContent);
        Controls.Add(_tabStrip);
        SelectTab(0);

        _btnCancel.Location = new Point(ClientSize.Width - 26 - _btnCancel.Width, 306);
        _btnOk.Location = new Point(_btnCancel.Location.X - 10 - _btnOk.Width, 306);
        // Bottom-left of the footer, vertically centered against the OK/Cancel row.
        _lblVersion.Location = new Point(26, 306 + (_btnOk.Height - _lblVersion.Height) / 2);
        Controls.AddRange([_btnOk, _btnCancel, _lblVersion]);
        AcceptButton = _btnOk;
        CancelButton = _btnCancel;

        LoadFromSettings(current);
        ApplyTheme(ThemeManager.Current);

        foreach (var field in new[] { _fullScreenHotkey, _regionHotkey, _activeWindowHotkey })
        {
            field.CapturingChanged += capturing => HotkeyCapturingChanged?.Invoke(capturing);
        }

        _rbAutoSave.CheckedChanged += (_, _) => UpdateEnabledStates();
        _cmbFormat.SelectedIndexChanged += (_, _) => UpdateEnabledStates();
        _cmbEditor.SelectedIndexChanged += (_, _) => UpdateEnabledStates();
        _cmbTheme.SelectedIndexChanged += (_, _) => ApplyTheme(ThemeManager.Resolve(Selected<AppTheme>(_cmbTheme)));
        _btnBrowseFolder.Click += (_, _) => BrowseFolder();
        _btnBrowseEditor.Click += (_, _) => BrowseEditor();
        _btnOk.Click += (_, _) => OnOk();
    }

    private static DarkComboBox NewComboBox<T>(int width, params Option<T>[] options)
    {
        var comboBox = new DarkComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = width };
        comboBox.Items.AddRange(options);
        return comboBox;
    }

    private static T Selected<T>(ComboBox comboBox) => ((Option<T>)comboBox.SelectedItem!).Value;

    private static void Select<T>(ComboBox comboBox, T value) =>
        comboBox.SelectedItem = comboBox.Items.Cast<Option<T>>().First(o => Equals(o.Value, value));

    private static Label NewLabel(string text) => new() { Text = text, AutoSize = true };

    private static Divider NewDivider() => new() { Size = new Size(758, 1) };

    private static Control At(int x, int y, Control control)
    {
        control.Location = new Point(x, y);
        return control;
    }

    private void AddTab(string label, params Control[] controls)
    {
        var index = _tabs.Count;
        var button = new RoundedButton(label, new Size(95, 40)) { RoundTopOnly = true };
        button.Click += (_, _) => SelectTab(index);

        var page = new Panel { Size = _tabContent.Size, Visible = false };
        page.Controls.AddRange(controls);

        _tabs.Add((button, page));
        _tabStrip.Controls.Add(button);
        _tabContent.Controls.Add(page);
    }

    private void SelectTab(int index)
    {
        _selectedTabIndex = index;
        for (var i = 0; i < _tabs.Count; i++)
        {
            _tabs[i].Page.Visible = i == index;
        }

        // Use the form's own actively-previewed palette, not the global ThemeManager.Current — the
        // Appearance dropdown previews a theme by calling ApplyTheme directly without touching that
        // global, so using it here would revert tab-button colors to the pre-preview theme the moment
        // any tab is clicked after switching Appearance.
        RestyleTabButtons(_currentPalette);
    }

    private void RestyleTabButtons(ThemePalette palette)
    {
        for (var i = 0; i < _tabs.Count; i++)
        {
            ThemeManager.StyleTabButton(_tabs[i].Button, palette, isSelected: i == _selectedTabIndex);
        }
    }

    private void LoadFromSettings(AppSettings settings)
    {
        _chkStartWithWindows.Checked = StartupManager.IsEnabled();
        _chkShowNotifications.Checked = settings.ShowNotifications;
        Select(_cmbDefaultAction, settings.DefaultAction);
        Select(_cmbTheme, settings.Theme);

        _rbPrompt.Checked = settings.SaveMode == SaveMode.Prompt;
        _rbAutoSave.Checked = settings.SaveMode == SaveMode.AutoSave;
        _txtFolder.Text = settings.AutoSaveFolder;

        Select(_cmbFormat, settings.Format);
        _numJpegQuality.Value = settings.JpegQuality;

        Select(_cmbEditor, settings.Editor);
        _txtCustomEditor.Text = settings.CustomEditorPath;

        _fullScreenHotkey.Combo = settings.FullScreenHotkey;
        _regionHotkey.Combo = settings.RegionHotkey;
        _activeWindowHotkey.Combo = settings.ActiveWindowHotkey;

        UpdateEnabledStates();
    }

    private void ApplyTheme(ThemePalette palette)
    {
        _currentPalette = palette;
        BackColor = palette.Surface;
        _tabStrip.BackColor = palette.Canvas;
        _tabContent.BackColor = palette.Canvas;
        RestyleTabButtons(palette);

        foreach (var (_, page) in _tabs)
        {
            page.BackColor = palette.Surface;
            StyleControls(page.Controls, palette);
        }

        StyleControls(new Control[] { _btnOk, _btnCancel, _lblVersion }, palette);
    }

    private void StyleControls(System.Collections.IEnumerable controls, ThemePalette palette)
    {
        foreach (Control control in controls)
        {
            switch (control)
            {
                case RoundedButton button:
                    ThemeManager.StyleButton(button, palette, emphasized: button == _btnOk, ThemeManager.SettingsEmphasisFont);
                    break;
                case DarkComboBox comboBox:
                    comboBox.ApplyTheme(palette);
                    break;
                case AccentCheckBox checkBox:
                    checkBox.ApplyTheme(palette);
                    break;
                case TextBox textBox:
                    ThemeManager.StyleTextBox(textBox, palette);
                    break;
                case NumericUpDown number:
                    number.BackColor = palette.InputFill;
                    number.ForeColor = palette.TextPrimary;
                    break;
                case MutedLabel:
                    control.ForeColor = palette.TextSecondary;
                    break;
                case Divider:
                    control.BackColor = palette.Border;
                    break;
                case HotkeyField:
                    control.BackColor = palette.Surface;
                    StyleControls(control.Controls, palette);
                    break;
                default:
                    control.ForeColor = palette.TextPrimary;
                    break;
            }
        }
    }

    private void UpdateEnabledStates()
    {
        _txtFolder.Enabled = _btnBrowseFolder.Enabled = _rbAutoSave.Checked;
        _numJpegQuality.Enabled = _lblJpegQuality.Enabled = Selected<ImageFormatOption>(_cmbFormat) == ImageFormatOption.Jpeg;
        _txtCustomEditor.Enabled = _btnBrowseEditor.Enabled = Selected<EditorChoice>(_cmbEditor) == EditorChoice.Custom;
    }

    private void BrowseFolder()
    {
        using var dialog = new FolderBrowserDialog { SelectedPath = _txtFolder.Text };
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            _txtFolder.Text = dialog.SelectedPath;
        }
    }

    private void BrowseEditor()
    {
        using var dialog = new OpenFileDialog
        {
            Filter = "Executable Files (*.exe)|*.exe|All Files (*.*)|*.*",
            Title = "Choose the editor to open captures in"
        };
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            _txtCustomEditor.Text = dialog.FileName;
        }
    }

    private void ShowMessage(string title, string message, MessageBoxIcon icon = MessageBoxIcon.Warning) =>
        MessageBox.Show(this, message, title, MessageBoxButtons.OK, icon);

    private void OnOk()
    {
        Result.DefaultAction = Selected<DefaultAction>(_cmbDefaultAction);
        Result.ShowNotifications = _chkShowNotifications.Checked;
        Result.Theme = Selected<AppTheme>(_cmbTheme);
        Result.SaveMode = _rbAutoSave.Checked ? SaveMode.AutoSave : SaveMode.Prompt;
        Result.AutoSaveFolder = _txtFolder.Text;
        Result.Format = Selected<ImageFormatOption>(_cmbFormat);
        Result.JpegQuality = (int)_numJpegQuality.Value;
        Result.Editor = Selected<EditorChoice>(_cmbEditor);
        Result.CustomEditorPath = _txtCustomEditor.Text;
        Result.FullScreenHotkey = _fullScreenHotkey.Combo;
        Result.RegionHotkey = _regionHotkey.Combo;
        Result.ActiveWindowHotkey = _activeWindowHotkey.Combo;

        // The form stays open on these, and Result only counts once DialogResult is OK.
        var assigned = new[] { Result.FullScreenHotkey, Result.RegionHotkey, Result.ActiveWindowHotkey }
            .Where(c => c.IsAssigned).ToList();
        if (assigned.Count != assigned.Distinct().Count())
        {
            ShowMessage("Duplicate hotkey", "Each capture mode needs a different hotkey.");
            return;
        }

        if (Result.SaveMode == SaveMode.AutoSave && string.IsNullOrWhiteSpace(Result.AutoSaveFolder))
        {
            ShowMessage("Missing folder", "Choose a folder to auto-save screenshots to.");
            return;
        }

        if (Result is { DefaultAction: DefaultAction.Edit, Editor: EditorChoice.None })
        {
            ShowMessage("No editor configured",
                "Default action is set to \"Copy + open editor to paste\" but no editor is chosen on the Editor tab. " +
                "Screenshots will still be copied to the clipboard, but no editor will open until you pick one.",
                MessageBoxIcon.Information);
        }

        try
        {
            StartupManager.SetEnabled(_chkStartWithWindows.Checked);
        }
        catch (Exception ex)
        {
            ShowMessage("Startup setting", $"Could not update the Windows startup setting:\n{ex.Message}");
        }

        DialogResult = DialogResult.OK;
        Close();
    }
}
