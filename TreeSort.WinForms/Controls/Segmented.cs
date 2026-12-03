namespace TreeSort.WinForms.Controls;

/// <summary>Selector segmentado (como una pestaña de opciones): un solo elemento activo.</summary>
internal sealed class Segmented : Control
{
    private string[] _items = Array.Empty<string>();
    private int _selected;
    private int _hot = -1;

    public event EventHandler? SelectedIndexChanged;

    public Segmented()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Cursor = Cursors.Hand;
        Font = Theme.BodyBold;
        Height = 38;
    }

    public string[] Items
    {
        get => _items;
        set { _items = value; Invalidate(); }
    }

    public int SelectedIndex
    {
        get => _selected;
        set
        {
            if (value == _selected) return;
            _selected = value;
            Invalidate();
            SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private int HitTest(Point p)
    {
        if (_items.Length == 0) return -1;
        int i = (int)(p.X / ((double)Width / _items.Length));
        return Math.Clamp(i, 0, _items.Length - 1);
    }

    protected override void OnMouseMove(MouseEventArgs e) { _hot = HitTest(e.Location); Invalidate(); base.OnMouseMove(e); }
    protected override void OnMouseLeave(EventArgs e) { _hot = -1; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { if (Enabled) SelectedIndex = HitTest(e.Location); base.OnMouseDown(e); }
    protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Theme.Quality(g);
        g.Clear(Parent?.BackColor ?? Theme.Bg);
        if (_items.Length == 0) return;

        var outer = new RectangleF(0.5f, 0.5f, Width - 2, Height - 2);
        using (var path = Theme.Round(outer, 10))
        using (var fill = new SolidBrush(Theme.Bg))
        using (var pen = new Pen(Theme.Border))
        {
            g.FillPath(fill, path);
            g.DrawPath(pen, path);
        }

        float w = (Width - 8f) / _items.Length;
        using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap };
        for (int i = 0; i < _items.Length; i++)
        {
            var r = new RectangleF(4 + i * w, 4, w, Height - 9);
            bool sel = i == _selected;
            if (sel)
            {
                using var p = Theme.Round(r, 7);
                using var b = new SolidBrush(Enabled ? Theme.Accent : Theme.Border);
                g.FillPath(b, p);
            }
            else if (i == _hot && Enabled)
            {
                using var p = Theme.Round(r, 7);
                using var b = new SolidBrush(Theme.Surface2);
                g.FillPath(b, p);
            }
            using var tb = new SolidBrush(sel ? Color.White : (Enabled ? Theme.Muted : Color.FromArgb(90, 100, 125)));
            g.DrawString(_items[i], Font, tb, r, sf);
        }
    }
}
