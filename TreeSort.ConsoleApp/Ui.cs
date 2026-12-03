using System.Text;

namespace TreeSort.ConsoleApp;

/// <summary>Utilidades para imprimir con color y tablas alineadas.</summary>
internal static class Ui
{
    public static void Init()
    {
        Console.OutputEncoding = Encoding.UTF8;
        Console.Title = "Tree Sort · Benchmark";
    }

    public static void Write(string text, ConsoleColor color)
    {
        var old = Console.ForegroundColor;
        Console.ForegroundColor = color;
        Console.Write(text);
        Console.ForegroundColor = old;
    }

    public static void Line(string text, ConsoleColor color = ConsoleColor.Gray)
    {
        Write(text, color);
        Console.WriteLine();
    }

    public static void Banner(string title, string subtitle = "")
    {
        string bar = new('═', 100);
        Line("╔" + bar + "╗", ConsoleColor.DarkCyan);
        Line("║ " + title.PadRight(99) + "║", ConsoleColor.Cyan);
        if (subtitle.Length > 0) Line("║ " + subtitle.PadRight(99) + "║", ConsoleColor.DarkGray);
        Line("╚" + bar + "╝", ConsoleColor.DarkCyan);
    }

    public static void Section(string title)
    {
        Console.WriteLine();
        Line("▌ " + title, ConsoleColor.Yellow);
    }

    public static string Num(long v) => v.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
    public static string Ms(double v) => v.ToString("N3", System.Globalization.CultureInfo.InvariantCulture);
}
