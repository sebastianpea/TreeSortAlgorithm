using TreeSort.Core;
using TreeSort.WinForms.Data;

namespace TreeSort.WinForms.Controls;

/// <summary>
/// Dibuja el árbol binario: la posición horizontal de cada nodo es su lugar en el orden final
/// (por eso, leído de izquierda a derecha, el árbol ya está ordenado) y la vertical es su profundidad.
/// </summary>
internal sealed class TreePanel : Control
{
    public VisualState? State { get; set; }
    public string? Placeholder { get; set; }

    public TreePanel()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        MinimumSize = new Size(200, 120);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Theme.Quality(g);
        g.Clear(Parent?.BackColor ?? Theme.Bg);

        var frame = new RectangleF(0.5f, 0.5f, Width - 2, Height - 2);
        using (var path = Theme.Round(frame, 14))
        using (var fill = new SolidBrush(Theme.Surface))
        using (var pen = new Pen(Theme.Border))
        {
            g.FillPath(fill, path);
            g.DrawPath(pen, path);
        }

        var s = State;
        if (s?.Root is null)
        {
            using var b = new SolidBrush(Theme.Muted);
            using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            g.DrawString(Placeholder ?? "El árbol aparecerá aquí al insertar los datos.", Theme.Body, b, new RectangleF(0, 0, Width, Height), sf);
            DrawTitle(g, s?.TreeTitle ?? "ÁRBOL");
            return;
        }

        var items = TreeLayout.Compute(s.Root, out int maxDepth);
        int n = items.Count;

        const float padX = 22, padTop = 36, padBottom = 14;
        float areaW = Width - padX * 2, areaH = Height - padTop - padBottom;
        float xStep = areaW / n;
        float yStep = maxDepth > 0 ? Math.Min(58f, (areaH - 10f) / maxDepth) : 0;
        float r = Math.Clamp(Math.Min(xStep * 0.5f, Math.Max(2f, yStep * 0.42f)), 2.5f, 17f);

        var pos = new Dictionary<INodeView, PointF>(n);
        foreach (var it in items)
            pos[it.Node] = new PointF(padX + (it.Column + 0.5f) * xStep, padTop + r + it.Depth * yStep);

        // aristas
        using (var edge = new Pen(Color.FromArgb(86, 102, 142), n > 120 ? 1f : 1.6f))
        {
            foreach (var it in items)
            {
                var p = pos[it.Node];
                if (it.Node.LeftView is { } l) g.DrawLine(edge, p, pos[l]);
                if (it.Node.RightView is { } rr) g.DrawLine(edge, p, pos[rr]);
            }
        }

        // nodos
        bool labels = r >= 8.5f;
        using var fNormal = new SolidBrush(Theme.Surface2);
        using var fPath = new SolidBrush(Theme.Amber);
        using var fNew = new SolidBrush(Theme.Green);
        using var fDone = new SolidBrush(Color.FromArgb(34, 150, 108));
        using var fCur = new SolidBrush(Theme.Teal);
        using var ring = new Pen(Theme.Accent, 1.5f);
        using var ringThin = new Pen(Theme.WithAlpha(Theme.Accent, 130), 1f);
        using var tLight = new SolidBrush(Theme.Text);
        using var tDark = new SolidBrush(Color.FromArgb(14, 20, 32));
        using var sfNode = new StringFormat
        {
            Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center,
            Trimming = StringTrimming.Character, FormatFlags = StringFormatFlags.NoWrap
        };
        float fs = Math.Clamp(r * 0.62f, 6f, 9f);
        using var nodeFont = new Font("Segoe UI Semibold", fs);

        foreach (var it in items)
        {
            var p = pos[it.Node];
            bool isNew = ReferenceEquals(it.Node, s.NewNode);
            bool isCur = ReferenceEquals(it.Node, s.CurrentOut);
            bool inPath = s.Path.Contains(it.Node);
            bool done = s.Done.Contains(it.Node);

            Brush fill = isCur ? fCur : isNew ? fNew : inPath ? fPath : done ? fDone : fNormal;
            bool darkText = isCur || isNew || inPath;

            var box = new RectangleF(p.X - r, p.Y - r, 2 * r, 2 * r);
            g.FillEllipse(fill, box);
            g.DrawEllipse(darkText || done ? Pens.Transparent : (n > 120 ? ringThin : ring), box);

            if (labels)
                g.DrawString(it.Node.Label, nodeFont, darkText ? tDark : tLight, box, sfNode);
        }

        DrawTitle(g, s.TreeTitle + $"  ·  {n} nodo(s)  ·  altura {maxDepth + 1}");
        DrawLegend(g);
    }

    private void DrawTitle(Graphics g, string text)
    {
        using var b = new SolidBrush(Theme.Muted);
        g.DrawString(text, Theme.Caption, b, 18, 12);
    }

    private void DrawLegend(Graphics g)
    {
        var items = new (Color c, string t)[]
        {
            (Theme.Amber, "comparando"), (Theme.Green, "nodo nuevo"), (Color.FromArgb(34, 150, 108), "ya en la salida"), (Theme.Teal, "saliendo ahora")
        };
        float x = Width - 14;
        // se dibuja de derecha a izquierda para alinear a la derecha
        for (int i = items.Length - 1; i >= 0; i--)
        {
            var sz = g.MeasureString(items[i].t, Theme.Small);
            x -= sz.Width;
            using (var tb = new SolidBrush(Theme.Muted)) g.DrawString(items[i].t, Theme.Small, tb, x, 10);
            x -= 12;
            using (var cb = new SolidBrush(items[i].c)) g.FillEllipse(cb, x, 15, 8, 8);
            x -= 12;
        }
    }
}
