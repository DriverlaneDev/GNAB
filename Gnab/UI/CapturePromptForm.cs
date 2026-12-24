using Gnab.Capture;

namespace Gnab.UI;

public sealed class CapturePromptForm : GnabForm
{
    public CaptureAction ChosenAction { get; private set; } = CaptureAction.Cancel;

    public CapturePromptForm() : base("GNAB", ThemeManager.BodyFont, popup: true)
    {
        ClientSize = new Size(400, 235);

        var palette = ThemeManager.Current;
        BackColor = palette.Surface;
        Controls.Add(new Label
        {
            Text = "Screenshot captured. What would you like to do?",
            Size = new Size(360, 30),
            Location = new Point(20, 20),
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = palette.TextPrimary
        });

        // Grouped by column: save actions (col 1), copy actions (col 2), editors (col 3). The bottom
        // row holds the two "don't keep this one" actions — Retry (re-run the capture) and Cancel —
        // right-aligned and set apart from the actions above.
        var save = AddButton("Save", CaptureAction.Save, new Point(20, 72));
        AddButton("Copy", CaptureAction.Copy, new Point(145, 72));
        AddButton("Edit", CaptureAction.Edit, new Point(270, 72));
        AddButton("Save + Copy", CaptureAction.SaveAndCopy, new Point(20, 120));
        AddButton("Copy Text", CaptureAction.CopyText, new Point(145, 120));
        AddButton("Markup", CaptureAction.Markup, new Point(270, 120));
        AddButton("Retry", CaptureAction.Retry, new Point(145, 178));
        var cancel = AddButton("Cancel", CaptureAction.Cancel, new Point(270, 178));

        ThemeManager.StyleButton(save, palette, emphasized: true);
        ThemeManager.StyleDangerButton(cancel, palette);
        AcceptButton = save;
        CancelButton = cancel;
    }

    private RoundedButton AddButton(string text, CaptureAction action, Point location)
    {
        // Fixed size, not AutoSize. AutoSize controls that aren't in a layout container re-measure
        // inconsistently during the DPI-scaling pass a PerMonitorV2 window gets while it's shown,
        // which made these buttons land at the wrong width most of the time. A fixed size scales
        // deterministically under AutoScaleMode.Dpi, so every button is always identical. The width
        // comfortably fits the longest label ("Save + Copy") at the emphasis font at any scaling.
        var button = new RoundedButton(text) { Location = location, Size = new Size(110, 40) };
        ThemeManager.StyleButton(button, ThemeManager.Current);
        button.Click += (_, _) =>
        {
            ChosenAction = action;
            DialogResult = DialogResult.OK;
            Close();
        };
        Controls.Add(button);
        return button;
    }
}
