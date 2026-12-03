using System.Drawing.Drawing2D;

namespace TreeSort.WinForms.Controls;

/// <summary>Botón redondeado dibujado a mano (primario con degradado o secundario).</summary>
internal sealed class PillButton : Control
{
    private bool _hover, _down;

    public bool Primary { get; set; }

    public PillButton()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                 ControlStyles.Selectable | ControlStyles.StandardClick, true);
        Cursor = Cursors.Hand;
        Font = Theme.BodyBold;
        Height = 40;
        TabStop = true;
    }

    protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }
    protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); Invalidate(); }
    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; _down = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { _down = true; Focus(); Invalidate(); base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { _down = false; Invalidate(); base.OnMouseUp(e); }

    protected override bool IsInputKey(Keys keyData) => keyData == Keys.Enter || keyData == Keys.Space || base.IsInputKey(keyData);

    protected override void OnKeyUp(KeyEventArgs e)
    {
        base.OnKeyUp(e);
        if (Enabled && (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter)) OnClick(EventArgs.Empty);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Theme.Quality(g);
        g.Clear(Parent?.BackColor ?? Theme.Bg);

        var rect = new RectangleF(0.5f, 0.5f, Width - 2, Height - 2);
        using var path = Theme.Round(rect, 10);

        Color textColor;
        if (!Enabled)
        {
            using var b = new SolidBrush(Theme.Surface2);
            g.FillPath(b, path);
            textColor = Color.FromArgb(95, 106, 132);
        }
        else if (Primary)
        {
            Color c1 = _down ? Theme.Blend(Theme.Accent, Color.Black, .25f) : _hover ? Theme.Blend(Theme.Accent, Color.White, .12f) : Theme.Accent;
            Color c2 = _down ? Theme.Blend(Theme.Accent2, Color.Black, .25f) : _hover ? Theme.Blend(Theme.Accent2, Color.White, .12f) : Theme.Accent2;
            using var b = new LinearGradientBrush(ClientRectangle, c1, c2, LinearGradientMode.Horizontal);
            g.FillPath(b, path);
            textColor = Color.White;
        }
        else
        {
            Color fill = _down ? Theme.Blend(Theme.Surface2, Color.Black, .2f) : _hover ? Theme.Blend(Theme.Surface2, Color.White, .08f) : Theme.Surface2;
            using var b = new SolidBrush(fill);
            g.FillPath(b, path);
            using var pen = new Pen(_hover ? Theme.Accent : Theme.Border, 1f);
            g.DrawPath(pen, path);
            textColor = Theme.Text;
        }

        if (Focused && Enabled)
        {
            using var pen = new Pen(Theme.WithAlpha(Color.White, 90), 1f) { DashStyle = DashStyle.Dot };
            using var inner = Theme.Round(new RectangleF(3.5f, 3.5f, Width - 8, Height - 8), 8);
            g.DrawPath(pen, inner);
        }

        using var sf = new StringFormat
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center,
            Trimming = StringTrimming.EllipsisCharacter,
            FormatFlags = StringFormatFlags.NoWrap
        };
        using var tb = new SolidBrush(textColor);
        g.DrawString(Text, Font, tb, new RectangleF(6, 0, Width - 12, Height), sf);
    }
}
