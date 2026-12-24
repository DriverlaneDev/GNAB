namespace Gnab.UI;

/// <summary>Setup shared by every GNAB dialog: DPI scaling, brand title bar and popup behaviour.</summary>
public abstract class GnabForm : Form
{
    /// <param name="popup">True for windows that appear over other apps right after a capture.</param>
    protected GnabForm(string title, Font font, bool popup, bool resizable = false)
    {
        AutoScaleDimensions = new SizeF(96f, 96f);
        AutoScaleMode = AutoScaleMode.Dpi;
        Font = font;
        Text = title;
        FormBorderStyle = resizable ? FormBorderStyle.Sizable : FormBorderStyle.FixedDialog;
        MaximizeBox = resizable;
        MinimizeBox = false;
        ShowInTaskbar = !popup;
        TopMost = popup;
        KeyPreview = popup;
        StartPosition = FormStartPosition.CenterScreen;
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        BrandColors.ApplyBrandTitleBar(this);
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        if (TopMost) ForegroundHelper.ForceForeground(this);
    }
}
