using System.Drawing.Drawing2D;
using Gnab.Capture;

namespace Gnab.UI;

public sealed class MarkupForm : GnabForm
{
    public enum MarkupOutcome
    {
        Copy,
        Save,
        Discard
    }

    private enum Tool
    {
        None,
        Crop,
        Pen,
        Pencil
    }

    private const int PenWidth = 6;
    private const int PencilWidth = 2;

    private static readonly Pen CropSelectionPen = new(Color.DeepSkyBlue, 2);

    public MarkupOutcome Outcome { get; private set; } = MarkupOutcome.Discard;
    public Bitmap? EditedImage { get; private set; }

    private Bitmap _canvas;
    private readonly Stack<Bitmap> _undoStack = new();
    private Tool _activeTool = Tool.None;
    private readonly Pen _drawPen = new(Color.Red) { StartCap = LineCap.Round, EndCap = LineCap.Round };
    private readonly float _scale;

    private bool _dragging;
    private Point _lastImagePoint;
    private Rectangle _cropSelection;

    private readonly CanvasPanel _canvasPanel = new() { Dock = DockStyle.Fill, BackColor = SystemColors.ControlDarkDark };
    private readonly Dictionary<Tool, RoundedButton> _toolButtons = new();

    public MarkupForm(Bitmap capture) : base("GNAB - Markup", ThemeManager.BodyFont, popup: true, resizable: true)
    {
        _canvas = (Bitmap)capture.Clone();

        var workArea = Screen.PrimaryScreen!.WorkingArea;
        var maxCanvasWidth = (int)(workArea.Width * 0.85);
        var maxCanvasHeight = (int)(workArea.Height * 0.85) - 60;
        _scale = Math.Min(1f, Math.Min((float)maxCanvasWidth / _canvas.Width, (float)maxCanvasHeight / _canvas.Height));

        var canvasWidth = Math.Max(1, (int)(_canvas.Width * _scale));
        var canvasHeight = Math.Max(1, (int)(_canvas.Height * _scale));
        ClientSize = new Size(Math.Max(780, canvasWidth), canvasHeight + 56);

        var palette = ThemeManager.Current;
        BackColor = palette.Surface;
        var toolbar = new Panel { Dock = DockStyle.Top, Height = 46, BackColor = palette.Surface };
        Controls.Add(toolbar);

        RoundedButton AddToolbarButton(string text, int x, Action onClick)
        {
            var button = new RoundedButton(text) { Location = new Point(x, 8), Size = new Size(70, 30) };
            button.Click += (_, _) => onClick();
            toolbar.Controls.Add(button);
            return button;
        }

        _toolButtons[Tool.Crop] = AddToolbarButton("Crop", 10, () => SetTool(Tool.Crop));
        _toolButtons[Tool.Pen] = AddToolbarButton("Pen", 90, () => SetTool(Tool.Pen));
        _toolButtons[Tool.Pencil] = AddToolbarButton("Pencil", 170, () => SetTool(Tool.Pencil));

        var colorSwatch = new Panel
        {
            Location = new Point(250, 8),
            Size = new Size(36, 30),
            BackColor = _drawPen.Color,
            BorderStyle = BorderStyle.FixedSingle,
            Cursor = Cursors.Hand
        };
        colorSwatch.Click += (_, _) => PickColor(colorSwatch);
        new ToolTip().SetToolTip(colorSwatch, "Click to change color");
        toolbar.Controls.Add(colorSwatch);

        ThemeManager.StyleButton(AddToolbarButton("Undo", 296, Undo), palette);

        // toolbar.Width now reflects its real Dock=Top width (already parented to the Form), so these
        // Locations and Anchors are computed against the correct size, not a provisional one.
        var right = toolbar.Width - 15;
        RoundedButton NewFinishButton(string text, MarkupOutcome outcome)
        {
            var button = new RoundedButton(text, new Size(80, 30));
            right -= button.Width;
            button.Location = new Point(right, 8);
            right -= 10;
            button.Click += (_, _) => Finish(outcome);
            return button;
        }

        var discard = NewFinishButton("Discard", MarkupOutcome.Discard);
        var copy = NewFinishButton("Copy", MarkupOutcome.Copy);
        var save = NewFinishButton("Save", MarkupOutcome.Save);
        foreach (var button in new[] { save, copy, discard })
        {
            toolbar.Controls.Add(button);
            button.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            ThemeManager.StyleButton(button, palette, emphasized: button == save);
        }

        _canvasPanel.Paint += CanvasOnPaint;
        _canvasPanel.MouseDown += CanvasOnMouseDown;
        _canvasPanel.MouseMove += CanvasOnMouseMove;
        _canvasPanel.MouseUp += CanvasOnMouseUp;
        Controls.Add(_canvasPanel);
        _canvasPanel.BringToFront();

        UpdateToolButtons();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Control && e.KeyCode == Keys.Z)
        {
            Undo();
        }
        else if (e.KeyCode == Keys.Escape)
        {
            Finish(MarkupOutcome.Discard);
        }
    }

    private void SetTool(Tool tool)
    {
        _activeTool = _activeTool == tool ? Tool.None : tool;
        UpdateToolButtons();
    }

    private void UpdateToolButtons()
    {
        foreach (var (tool, button) in _toolButtons)
        {
            ThemeManager.StyleButton(button, ThemeManager.Current, emphasized: tool == _activeTool);
        }
    }

    private void PickColor(Panel swatch)
    {
        using var dialog = new ColorDialog { Color = _drawPen.Color };
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            swatch.BackColor = _drawPen.Color = dialog.Color;
        }
    }

    private void PushUndoSnapshot() => _undoStack.Push((Bitmap)_canvas.Clone());

    private void Undo()
    {
        if (_undoStack.Count > 0) ReplaceCanvas(_undoStack.Pop());
    }

    private void ReplaceCanvas(Bitmap canvas)
    {
        _canvas.Dispose();
        _canvas = canvas;
        _canvasPanel.Invalidate();
    }

    private void Finish(MarkupOutcome outcome)
    {
        Outcome = outcome;
        EditedImage = outcome == MarkupOutcome.Discard ? null : (Bitmap)_canvas.Clone();
        DialogResult = DialogResult.OK;
        Close();
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        base.OnFormClosed(e);
        foreach (var snapshot in _undoStack)
        {
            snapshot.Dispose();
        }

        _undoStack.Clear();
        _canvas.Dispose();
        _drawPen.Dispose();
    }

    private Rectangle CanvasBounds()
    {
        var width = (int)(_canvas.Width * _scale);
        var height = (int)(_canvas.Height * _scale);
        return new Rectangle(
            Math.Max(0, (_canvasPanel.Width - width) / 2), Math.Max(0, (_canvasPanel.Height - height) / 2), width, height);
    }

    private Point ToImagePoint(Point screenPoint)
    {
        var bounds = CanvasBounds();
        return new Point(
            Math.Clamp((int)((screenPoint.X - bounds.X) / _scale), 0, _canvas.Width - 1),
            Math.Clamp((int)((screenPoint.Y - bounds.Y) / _scale), 0, _canvas.Height - 1));
    }

    private void CanvasOnPaint(object? sender, PaintEventArgs e)
    {
        var bounds = CanvasBounds();
        e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
        e.Graphics.DrawImage(_canvas, bounds);

        if (_activeTool == Tool.Crop && _cropSelection is { Width: > 0, Height: > 0 })
        {
            e.Graphics.DrawRectangle(CropSelectionPen,
                bounds.X + (int)(_cropSelection.X * _scale), bounds.Y + (int)(_cropSelection.Y * _scale),
                (int)(_cropSelection.Width * _scale), (int)(_cropSelection.Height * _scale));
        }
    }

    private void CanvasOnMouseDown(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left || _activeTool == Tool.None) return;

        _dragging = true;
        _lastImagePoint = ToImagePoint(e.Location);

        if (_activeTool == Tool.Crop)
        {
            _cropSelection = new Rectangle(_lastImagePoint, Size.Empty);
        }
        else
        {
            PushUndoSnapshot();
            DrawStroke(_lastImagePoint, _lastImagePoint);
        }

        _canvasPanel.Invalidate();
    }

    private void CanvasOnMouseMove(object? sender, MouseEventArgs e)
    {
        if (!_dragging) return;

        var imagePoint = ToImagePoint(e.Location);
        if (_activeTool == Tool.Crop)
        {
            _cropSelection = RegionSelectForm.RectangleBetween(_lastImagePoint, imagePoint);
        }
        else if (imagePoint != _lastImagePoint)
        {
            DrawStroke(_lastImagePoint, imagePoint);
            _lastImagePoint = imagePoint;
        }

        _canvasPanel.Invalidate();
    }

    private void CanvasOnMouseUp(object? sender, MouseEventArgs e)
    {
        if (!_dragging) return;
        _dragging = false;

        if (_activeTool == Tool.Crop && _cropSelection is { Width: > 2, Height: > 2 })
        {
            PushUndoSnapshot();
            ReplaceCanvas(_canvas.Clone(_cropSelection, _canvas.PixelFormat));
        }

        _cropSelection = Rectangle.Empty;
        _canvasPanel.Invalidate();
    }

    private void DrawStroke(Point from, Point to)
    {
        var width = _activeTool == Tool.Pen ? PenWidth : PencilWidth;
        using var g = Graphics.FromImage(_canvas);
        g.SmoothingMode = SmoothingMode.AntiAlias;

        if (from == to)
        {
            // A zero-length line draws nothing, so a single click needs its own dot.
            using var brush = new SolidBrush(_drawPen.Color);
            g.FillEllipse(brush, from.X - width / 2f, from.Y - width / 2f, width, width);
            return;
        }

        _drawPen.Width = width;
        g.DrawLine(_drawPen, from, to);
    }

    private sealed class CanvasPanel : Panel
    {
        public CanvasPanel() => DoubleBuffered = true;
    }
}
