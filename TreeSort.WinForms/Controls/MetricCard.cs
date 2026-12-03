namespace TreeSort.WinForms.Controls;

/// <summary>Tarjeta con un título pequeño, un valor grande y una nota.</summary>
internal sealed class MetricCard : Control
{
    private string _value = "—";
    private string _hint = "";
    private Color _accent = Theme.Accent;
    private Color _valueColor = Theme.Text;

    public string Title { get; set; } = "";

    public MetricCard()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Height = 88;
    }

    public Color Accent { get => _accent; set { _accent = value; Invalidate(); } }

    public void Set(string value, string hint = "", Color? valueColor = null)
    {
        _value = value;
        _hint = hint;
        _valueColor = valueColor ?? Theme.Text;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Theme.Quality(g);
        g.Clear(Parent?.BackColor ?? Theme.Bg);

        var rect = new RectangleF(0.5f, 0.5f, Width - 2, Height - 2);
        using (var path = Theme.Round(rect, 12))
        using (var fill = new SolidBrush(Theme.Surface))
        using (var pen = new Pen(Theme.Border))
        {
            g.FillPath(fill, path);
            g.DrawPath(pen, path);
        }

        // franja de color a la izquierda
        using (var bar = new SolidBrush(_accent))
        using (var p = Theme.Round(new RectangleF(10, 16, 3.5f, Height - 32), 2))
            g.FillPath(bar, p);

        float x = 22;
        using (var tb = new SolidBrush(Theme.Muted))
            g.DrawString(Title.ToUpperInvariant(), Theme.Caption, tb, x, 11);

        // valor: se achica la letra si no cabe
        float size = 19f;
        Font? f = null;
        float maxW = Width - x - 8;
        while (true)
        {
            f?.Dispose();
            f = new Font("Segoe UI Semibold", size);
            if (g.MeasureString(_value, f).Width <= maxW || size <= 10f) break;
            size -= 1f;
        }
        using (var vb = new SolidBrush(_valueColor))
            g.DrawString(_value, f, vb, x - 1, 28);
        f.Dispose();

        using var hb = new SolidBrush(Theme.Muted);
        using var sf = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
        g.DrawString(_hint, Theme.Small, hb, new RectangleF(x, Height - 26, Width - x - 8, 18), sf);
    }
}
