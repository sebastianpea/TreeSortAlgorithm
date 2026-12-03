using System.Drawing.Drawing2D;

namespace TreeSort.WinForms;

/// <summary>Paleta y tipografía de la interfaz (tema oscuro).</summary>
internal static class Theme
{
    public static readonly Color Bg = Color.FromArgb(12, 16, 26);
    public static readonly Color Surface = Color.FromArgb(20, 26, 41);
    public static readonly Color Surface2 = Color.FromArgb(29, 37, 58);
    public static readonly Color Border = Color.FromArgb(44, 55, 84);
    public static readonly Color Text = Color.FromArgb(232, 236, 246);
    public static readonly Color Muted = Color.FromArgb(135, 148, 176);

    public static readonly Color Accent = Color.FromArgb(79, 140, 255);
    public static readonly Color Accent2 = Color.FromArgb(132, 94, 255);
    public static readonly Color Amber = Color.FromArgb(255, 183, 77);
    public static readonly Color Green = Color.FromArgb(61, 220, 151);
    public static readonly Color Red = Color.FromArgb(255, 92, 112);
    public static readonly Color Teal = Color.FromArgb(45, 212, 223);

    public static readonly Font Body = new("Segoe UI", 9.5f);
    public static readonly Font BodyBold = new("Segoe UI Semibold", 9.5f);
    public static readonly Font Small = new("Segoe UI", 8f);
    public static readonly Font Caption = new("Segoe UI Semibold", 7.75f);
    public static readonly Font Title = new("Segoe UI Semibold", 20f);
    public static readonly Font Mono = new("Consolas", 10f);

    public static GraphicsPath Round(RectangleF r, float radius)
    {
        float d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
        var p = new GraphicsPath();
        if (d <= 0.5f) { p.AddRectangle(r); return p; }
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    public static Color WithAlpha(Color c, int alpha) => Color.FromArgb(alpha, c);

    public static Color Blend(Color a, Color b, float t) => Color.FromArgb(
        (int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));

    public static void Quality(Graphics g)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
    }
}
