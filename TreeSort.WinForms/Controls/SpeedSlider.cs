namespace TreeSort.WinForms.Controls;

/// <summary>Control deslizante simple (1 a 10) con el estilo de la aplicación.</summary>
internal sealed class SpeedSlider : Control
{
    private int _value = 5;
    private bool _drag;

    public int Minimum { get; set; } = 1;
    public int Maximum { get; set; } = 10;
    public event EventHandler? ValueChanged;

    public SpeedSlider()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Height = 28;
        Cursor = Cursors.Hand;
    }

    public int Value
    {
        get => _value;
        set
        {
            int v = Math.Clamp(value, Minimum, Maximum);
            if (v == _value) return;
            _value = v;
            Invalidate();
            ValueChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private void SetFromX(int x)
    {
        float t = Math.Clamp((x - 10f) / Math.Max(1, Width - 20f), 0f, 1f);
        Value = Minimum + (int)Math.Round(t * (Maximum - Minimum));
    }

    protected override void OnMouseDown(MouseEventArgs e) { _drag = true; SetFromX(e.X); base.OnMouseDown(e); }
    protected override void OnMouseMove(MouseEventArgs e) { if (_drag) SetFromX(e.X); base.OnMouseMove(e); }
    protected override void OnMouseUp(MouseEventArgs e) { _drag = false; base.OnMouseUp(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Theme.Quality(g);
        g.Clear(Parent?.BackColor ?? Theme.Bg);

        float t = (_value - Minimum) / (float)(Maximum - Minimum);
        float x0 = 10, x1 = Width - 10, cy = Height / 2f;
        float xv = x0 + (x1 - x0) * t;

        using (var track = new Pen(Theme.Border, 5f) { StartCap = System.Drawing.Drawing2D.LineCap.Round, EndCap = System.Drawing.Drawing2D.LineCap.Round })
            g.DrawLine(track, x0, cy, x1, cy);
        using (var fill = new Pen(Theme.Accent, 5f) { StartCap = System.Drawing.Drawing2D.LineCap.Round, EndCap = System.Drawing.Drawing2D.LineCap.Round })
            g.DrawLine(fill, x0, cy, xv, cy);
        using (var glow = new SolidBrush(Theme.WithAlpha(Theme.Accent, 60)))
            g.FillEllipse(glow, xv - 11, cy - 11, 22, 22);
        using (var thumb = new SolidBrush(Color.White))
            g.FillEllipse(thumb, xv - 7, cy - 7, 14, 14);
    }
}
