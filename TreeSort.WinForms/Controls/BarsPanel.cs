using TreeSort.WinForms.Data;

namespace TreeSort.WinForms.Controls;

/// <summary>
/// Gráfica de barras de dos renglones: arriba la ENTRADA (cada barra se ilumina al insertarse en el árbol)
/// y abajo la SALIDA (se va llenando con el recorrido InOrden, ya ordenada).
/// </summary>
internal sealed class BarsPanel : Control
{
    public VisualState? State { get; set; }
    public string? Placeholder { get; set; }

    public BarsPanel()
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
        if (s is null || s.N == 0)
        {
            DrawCentered(g, Placeholder ?? "Genera o carga datos para ver las barras.");
            return;
        }

        const float padX = 18, padTop = 12, gap = 10, labelH = 18;
        float areaW = Width - padX * 2;
        float rowH = (Height - padTop * 2 - gap) / 2f;
        var topRow = new RectangleF(padX, padTop, areaW, rowH);
        var botRow = new RectangleF(padX, padTop + rowH + gap, areaW, rowH);

        DrawRowTitle(g, "ENTRADA", topRow.X, topRow.Y);
        DrawRowTitle(g, "SALIDA · InOrden (ordenada)", botRow.X, botRow.Y);

        float barAreaTop = labelH + 2;
        float maxH = rowH - barAreaTop - 2;
        float slot = areaW / s.N;
        float barW = slot >= 6 ? slot * 0.8f : Math.Max(1f, slot - 0.5f);
        float inset = (slot - barW) / 2f;
        bool showLabels = slot >= 30;
        const float cap = 4f;

        using var bNormal = new SolidBrush(Color.FromArgb(60, 74, 106));
        using var cNormal = new SolidBrush(Color.FromArgb(120, 136, 172));
        using var bDone = new SolidBrush(Color.FromArgb(46, 98, 190));
        using var cDone = new SolidBrush(Theme.Accent);
        using var bCur = new SolidBrush(Theme.Amber);
        using var cCur = new SolidBrush(Color.White);
        using var bOut = new SolidBrush(Color.FromArgb(34, 150, 108));
        using var cOut = new SolidBrush(Theme.Green);
        using var bTeal = new SolidBrush(Theme.Teal);
        using var ghost = new Pen(Theme.WithAlpha(Theme.Border, 160)) { DashStyle = System.Drawing.Drawing2D.DashStyle.Dot };
        using var labelBrush = new SolidBrush(Theme.WithAlpha(Color.White, 215));
        using var sfLabel = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Far, FormatFlags = StringFormatFlags.NoWrap };

        int traversingSrc = (s.Phase == VizPhase.Traversing && s.OutputFilled > 0) ? s.OutputSource[s.OutputFilled - 1] : -1;

        // ---------------- renglón de entrada
        float baseTop = topRow.Bottom - 2;
        for (int i = 0; i < s.N; i++)
        {
            float h = (float)(0.12 + 0.88 * s.Norm[i]) * maxH;
            float x = topRow.X + i * slot + inset;
            var r = new RectangleF(x, baseTop - h, barW, h);

            Brush body, top;
            if (i == s.InsertCursor && s.Phase == VizPhase.Inserting) { body = bCur; top = cCur; }
            else if (i == traversingSrc) { body = bTeal; top = cCur; }
            else if (s.Phase is VizPhase.Traversing or VizPhase.Done || i < s.InsertedCount) { body = bDone; top = cDone; }
            else { body = bNormal; top = cNormal; }

            g.FillRectangle(body, r);
            g.FillRectangle(top, r.X, r.Y, r.Width, Math.Min(cap, h));
            if (showLabels && h > 16) g.DrawString(s.Labels[i], Theme.Small, labelBrush, new RectangleF(x - inset, r.Y + cap + 1, slot, h), sfLabel);
        }

        // ---------------- renglón de salida
        float baseBot = botRow.Bottom - 2;
        for (int p = 0; p < s.N; p++)
        {
            float x = botRow.X + p * slot + inset;
            if (p < s.OutputFilled)
            {
                int src = s.OutputSource[p];
                float h = (float)(0.12 + 0.88 * s.Norm[src]) * maxH;
                var r = new RectangleF(x, baseBot - h, barW, h);
                bool current = s.Phase == VizPhase.Traversing && p == s.OutputFilled - 1;
                g.FillRectangle(current ? bTeal : bOut, r);
                g.FillRectangle(current ? cCur : cOut, r.X, r.Y, r.Width, Math.Min(cap, h));
                if (showLabels && h > 16) g.DrawString(s.Labels[src], Theme.Small, labelBrush, new RectangleF(x - inset, r.Y + cap + 1, slot, h), sfLabel);
            }
            else if (barW >= 3)
            {
                g.DrawRectangle(ghost, x, baseBot - 6, barW, 5);   // hueco que se llenará
            }
        }

        // línea base de cada renglón
        using var baseline = new Pen(Theme.WithAlpha(Theme.Border, 200));
        g.DrawLine(baseline, topRow.X, baseTop + 1, topRow.Right, baseTop + 1);
        g.DrawLine(baseline, botRow.X, baseBot + 1, botRow.Right, baseBot + 1);
    }

    private static void DrawRowTitle(Graphics g, string text, float x, float y)
    {
        using var b = new SolidBrush(Theme.Muted);
        g.DrawString(text, Theme.Caption, b, x, y);
    }

    private void DrawCentered(Graphics g, string text)
    {
        using var b = new SolidBrush(Theme.Muted);
        using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        g.DrawString(text, Theme.Body, b, new RectangleF(0, 0, Width, Height), sf);
    }
}
