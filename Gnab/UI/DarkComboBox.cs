namespace Gnab.UI;

/// <summary>
/// A ComboBox that can be themed for dark mode. BackColor/ForeColor only theme the closed control: the
/// dropdown list is always drawn white by Windows unless owner-drawn, and the arrow button is native
/// chrome painted in fixed system colors with no theming hook at all. So the items are owner-drawn, and
/// WM_PAINT is intercepted to paint a small dark rectangle + arrow glyph over the arrow button right
/// after the native paint completes, leaving everything else (popup behavior, keyboard nav,
/// positioning) untouched.
/// </summary>
public sealed class DarkComboBox : ComboBox
{
    private const int WmPaint = 0x000F;

    private ThemePalette _palette = ThemePalette.Light;

    public void ApplyTheme(ThemePalette palette)
    {
        _palette = palette;
        BackColor = palette.InputFill;
        ForeColor = palette.TextPrimary;
        DrawMode = palette.IsDark ? DrawMode.OwnerDrawFixed : DrawMode.Normal;

        // OwnerDrawFixed uses a single ItemHeight for every dropdown row; the default is tuned for the
        // default font and clips taller text, so track the control's actual font height.
        if (palette.IsDark) ItemHeight = Font.Height + 2;
        Invalidate();
    }

    protected override void OnDrawItem(DrawItemEventArgs e)
    {
        if (e.Index < 0) return;

        var isSelected = e.State.HasFlag(DrawItemState.Selected);
        using var brush = new SolidBrush(isSelected ? _palette.BorderStrong : _palette.InputFill);
        e.Graphics.FillRectangle(brush, e.Bounds);
        TextRenderer.DrawText(e.Graphics, GetItemText(Items[e.Index]), Font, e.Bounds, _palette.TextPrimary,
            TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPrefix);
    }

    protected override void WndProc(ref Message m)
    {
        base.WndProc(ref m);
        if (m.Msg == WmPaint && _palette.IsDark) PaintArrowButton();
    }

    private void PaintArrowButton()
    {
        var buttonWidth = SystemInformation.VerticalScrollBarWidth;
        if (buttonWidth <= 0 || buttonWidth >= Width) return;

        var rect = new Rectangle(Width - buttonWidth, 0, buttonWidth, Height);

        using var g = Graphics.FromHwnd(Handle);
        using var backBrush = new SolidBrush(_palette.InputFill);
        g.FillRectangle(backBrush, rect);

        var cx = rect.X + rect.Width / 2;
        var cy = rect.Y + rect.Height / 2;
        Point[] triangle =
        [
            new Point(cx - 4, cy - 2),
            new Point(cx + 4, cy - 2),
            new Point(cx, cy + 3)
        ];
        using var arrowBrush = new SolidBrush(BrandColors.Accent);
        g.FillPolygon(arrowBrush, triangle);
    }
}
