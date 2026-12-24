using Gnab.Settings;

namespace Gnab.UI;

/// <summary>One label + hotkey box row. SettingsForm themes its child controls along with the rest.</summary>
public sealed class HotkeyField : Panel
{
    private readonly TextBox _textBox = new() { ReadOnly = true, Location = new Point(158, 5), Width = 210, Text = "(none)" };
    private HotkeyCombo _combo = new();
    private bool _capturing;

    /// <summary>
    /// Raised with true while this field is waiting for a new key combination, and false once it's done —
    /// the owning dialog uses this to pause global hotkey registration just for that moment, so pressing
    /// e.g. Ctrl+Shift+F to record a combo doesn't also trigger a live capture.
    /// </summary>
    public event Action<bool>? CapturingChanged;

    public HotkeyCombo Combo
    {
        get => _combo;
        set
        {
            _combo = value;
            _textBox.Text = _combo.ToString();
        }
    }

    public HotkeyField(string labelText)
    {
        Size = new Size(760, 40);

        var label = new Label
        {
            Text = labelText,
            Location = new Point(0, 8),
            Size = new Size(150, 24),
            TextAlign = ContentAlignment.MiddleLeft
        };
        var captureButton = new RoundedButton("Capture", new Size(100, 34)) { Location = new Point(386, 2) };
        var clearButton = new RoundedButton("Clear", new Size(80, 34));
        clearButton.Location = new Point(captureButton.Right + 8, 2);

        _textBox.KeyDown += TextBoxOnKeyDown;
        _textBox.Leave += (_, _) => SetCapturing(false);
        captureButton.Click += (_, _) =>
        {
            _textBox.Focus();
            SetCapturing(true);
        };
        clearButton.Click += (_, _) => Combo = new HotkeyCombo();

        Controls.AddRange([label, _textBox, captureButton, clearButton]);
    }

    private void SetCapturing(bool capturing)
    {
        if (_capturing == capturing) return;
        _capturing = capturing;
        _textBox.Text = capturing ? "Press keys..." : _combo.ToString();
        CapturingChanged?.Invoke(capturing);
    }

    private void TextBoxOnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Tab) return;

        e.SuppressKeyPress = true;
        e.Handled = true;

        if (e.KeyCode is Keys.ControlKey or Keys.ShiftKey or Keys.Menu or Keys.LWin or Keys.RWin) return;

        if (e.KeyCode == Keys.Escape)
        {
            Combo = new HotkeyCombo();
            SetCapturing(false);
            return;
        }

        var modifiers = HotkeyModifiers.None;
        if (e.Control) modifiers |= HotkeyModifiers.Control;
        if (e.Alt) modifiers |= HotkeyModifiers.Alt;
        if (e.Shift) modifiers |= HotkeyModifiers.Shift;

        if (modifiers == HotkeyModifiers.None)
        {
            MessageBox.Show(FindForm(), "Hotkeys must include at least one modifier (Ctrl, Alt, or Shift).",
                "Modifier required", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        Combo = new HotkeyCombo(modifiers, e.KeyCode);
        SetCapturing(false);
    }
}
