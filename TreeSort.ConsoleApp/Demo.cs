using TreeSort.Core;

namespace TreeSort.ConsoleApp;

/// <summary>Demostración rápida: el mismo algoritmo ordena int, double, char y string en ambos sentidos.</summary>
internal static class Demo
{
    public static void Run()
    {
        Ui.Banner("DEMO DE TIPOS · Tree Sort genérico", "Un solo TreeSorter<T>: cambia T y el comparador, el algoritmo es el mismo.");

        Show("int (enteros)", new List<int> { 42, 17, 63, 8, 25, 51, 90, 30 });
        Show("double (decimales)", new List<double> { 3.14, -2.5, 0.75, 10.0, 2.718, -0.1, 3.14 });
        Show("char (letras)", new List<char> { 'b', 'A', 'z', 'a', 'B', 'm' });
        Show("string (palabras)", new List<string> { "zorro", "casa", "abeja", "barco", "luna", "casa" }, ordinal: true);

        StabilityDemo();
        Console.WriteLine();
    }

    private static void Show<T>(string title, List<T> data, bool ordinal = false)
    {
        Ui.Section(title);
        Console.WriteLine("  Entrada     : " + string.Join("  ", data));

        foreach (bool desc in new[] { false, true })
        {
            var r = TreeSorter<T>.Sort(data, Comparers.For<T>(ordinal), desc);
            string dir = desc ? "Descendente ↓" : "Ascendente  ↑";
            Console.Write($"  {dir} : ");
            Ui.Write(string.Join("  ", r.Values()), ConsoleColor.Green);
            Console.WriteLine($"    [{r.Stats.Comparaciones} comparaciones, {r.Stats.Movimientos} movimientos, altura {r.Stats.Altura}]");
        }
    }

    /// <summary>Estudiantes con la misma calificación: con "iguales a la derecha" conservan su orden de llegada.</summary>
    private static void StabilityDemo()
    {
        Ui.Section("Estabilidad (estudiantes ordenados por calificación)");
        var alumnos = new List<Estudiante>
        {
            new("Ana", 9.0), new("Luis", 7.5), new("Sofía", 9.0), new("Diego", 7.5), new("Marta", 9.0)
        };
        Console.WriteLine("  Entrada            : " + string.Join(" | ", alumnos));

        foreach (var ties in new[] { TiePlacement.Right, TiePlacement.Left })
        {
            var r = TreeSorter<Estudiante>.Sort(alumnos, null, false, TreeKind.BstSimple, ties);
            string etiqueta = ties == TiePlacement.Right ? "Iguales a la DERECHA " : "Iguales a la IZQUIERDA";
            Console.Write($"  {etiqueta}: ");
            Ui.Write(string.Join(" | ", r.Values()), r.Stable ? ConsoleColor.Green : ConsoleColor.Red);
            Ui.Line(r.Stable ? "   → ESTABLE ✓" : "   → NO estable ✗", r.Stable ? ConsoleColor.Green : ConsoleColor.Red);
        }
    }
}
