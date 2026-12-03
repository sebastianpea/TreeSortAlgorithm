using System.Diagnostics;
using System.Globalization;
using System.Text;
using TreeSort.Core;

namespace TreeSort.ConsoleApp;

internal sealed record BenchRow(
    int N, Scenario Scenario, TreeKind Kind, double Ms, long Ticks,
    long Comparaciones, long Movimientos, long Rotaciones, int Altura,
    double Teorico, double RefMs, bool Ok, bool Estable);

/// <summary>
/// Benchmark de Tree Sort: distintos tamaños × escenarios × tipo de árbol.
/// Array.Sort se usa SOLO como referencia (validar que el resultado es correcto y comparar tiempos).
/// </summary>
internal static class Benchmark
{
    public static readonly int[] StandardSizes = { 100, 1_000, 10_000, 50_000 };
    public static readonly int[] QuickSizes = { 100, 1_000, 5_000 };

    private static readonly Scenario[] Scenarios =
        { Scenario.Aleatorio, Scenario.Ascendente, Scenario.Descendente, Scenario.MejorCaso };

    public static List<BenchRow> Run<T>(string typeName, Func<int, Scenario, Random, List<T>> generate,
                                        int[] sizes, int repeat, bool force, bool ordinal = true)
    {
        var cmp = Comparers.For<T>(ordinal);
        var rows = new List<BenchRow>();

        Ui.Banner($"BENCHMARK · Tree Sort · tipo {typeName}",
                  $"Tamaños: {string.Join(", ", sizes.Select(s => Ui.Num(s)))} · repeticiones: {repeat} (se reporta el mejor tiempo) · semilla fija 42");

        // Calentamiento del JIT: así el primer tamaño no paga la compilación.
        var warm = generate(2_000, Scenario.Aleatorio, new Random(1));
        foreach (var kind in new[] { TreeKind.BstSimple, TreeKind.Avl })
            for (int i = 0; i < 3; i++) TreeSorter<T>.Sort(warm, cmp, false, kind);

        PrintHeader();

        foreach (int n in sizes)
        {
            foreach (var sc in Scenarios)
            {
                var data = generate(n, sc, new Random(42 + n));

                // Referencia (solo validación): Array.Sort de una copia.
                var reference = data.ToArray();
                var sw = Stopwatch.StartNew();
                Array.Sort(reference, cmp);
                sw.Stop();
                double refMs = sw.Elapsed.TotalMilliseconds;

                foreach (var kind in new[] { TreeKind.BstSimple, TreeKind.Avl })
                {
                    bool ordered = sc is Scenario.Ascendente or Scenario.Descendente;
                    if (kind == TreeKind.BstSimple && ordered && n > 50_000 && !force)
                    {
                        Ui.Line($"{Ui.Num(n),9}  {sc,-12} {"BST",-5}  omitido: O(n²) con n={Ui.Num(n)} tardaría minutos (usa --force)", ConsoleColor.DarkGray);
                        continue;
                    }

                    SortResult<T>? best = null;
                    for (int r = 0; r < repeat; r++)
                    {
                        GC.Collect();
                        GC.WaitForPendingFinalizers();
                        var res = TreeSorter<T>.Sort(data, cmp, false, kind);
                        if (best is null || res.Stats.Ticks < best.Stats.Ticks) best = res;
                    }
                    var b = best!;

                    bool ok = b.Correct && SameAs(b.Items, reference, cmp);
                    double teorico = TheoryFor(n, kind, sc);
                    var row = new BenchRow(n, sc, kind, b.Stats.Ms, b.Stats.Ticks, b.Stats.Comparaciones,
                                           b.Stats.Movimientos, b.Stats.Rotaciones, b.Stats.Altura,
                                           teorico, refMs, ok, b.Stable);
                    rows.Add(row);
                    PrintRow(row);
                }
            }
            Console.WriteLine();
        }

        PrintGrowth(rows);
        return rows;
    }

    // ------------------------------------------------------------ teoría

    /// <summary>Comparaciones esperadas según la teoría: n(n−1)/2 (BST con datos ordenados) o n·log₂n.</summary>
    private static double TheoryFor(int n, TreeKind kind, Scenario sc)
    {
        bool quadratic = kind == TreeKind.BstSimple && sc is Scenario.Ascendente or Scenario.Descendente;
        return quadratic ? (double)n * (n - 1) / 2.0 : (n > 1 ? n * Math.Log2(n) : 0);
    }

    private static bool SameAs<T>(List<(T Value, int Index)> items, T[] reference, Comparison<T> cmp)
    {
        if (items.Count != reference.Length) return false;
        for (int i = 0; i < reference.Length; i++)
            if (cmp(items[i].Value, reference[i]) != 0) return false;
        return true;
    }

    // ------------------------------------------------------------ impresión

    private static void PrintHeader()
    {
        string h = $"{"n",9}  {"Escenario",-12} {"Árbol",-5} {"Tiempo ms",11} {"Ticks",12} {"Comparaciones",15} " +
                   $"{"Movimientos",12} {"Rot.",8} {"Alt.",6} {"Teoría",15} {"Real/Teo",8} {"Array.Sort",11}  OK  Estable";
        Ui.Line(h, ConsoleColor.Cyan);
        Ui.Line(new string('─', h.Length + 2), ConsoleColor.DarkGray);
    }

    private static void PrintRow(BenchRow r)
    {
        string kind = r.Kind == TreeKind.Avl ? "AVL" : "BST";
        double ratio = r.Teorico > 0 ? r.Comparaciones / r.Teorico : 0;
        string line = $"{Ui.Num(r.N),9}  {r.Scenario,-12} {kind,-5} {Ui.Ms(r.Ms),11} {Ui.Num(r.Ticks),12} {Ui.Num(r.Comparaciones),15} " +
                      $"{Ui.Num(r.Movimientos),12} {Ui.Num(r.Rotaciones),8} {r.Altura,6} {Ui.Num((long)r.Teorico),15} {ratio,8:0.00} {Ui.Ms(r.RefMs),11}  ";
        Ui.Write(line, r.Kind == TreeKind.Avl ? ConsoleColor.Green : ConsoleColor.Gray);
        Ui.Write(r.Ok ? " ✓ " : " ✗ ", r.Ok ? ConsoleColor.Green : ConsoleColor.Red);
        Ui.Write("  " + (r.Estable ? "Sí" : "No"), r.Estable ? ConsoleColor.Green : ConsoleColor.Red);
        Console.WriteLine();
    }

    /// <summary>
    /// Exponente empírico: si c(n) ≈ n^k, entonces k = ln(c₂/c₁) / ln(n₂/n₁).
    /// k ≈ 1.1–1.3 indica n log n; k ≈ 2 indica n².
    /// </summary>
    private static void PrintGrowth(List<BenchRow> rows)
    {
        Ui.Section("Correlación teoría ↔ práctica: crecimiento empírico de las comparaciones");
        Console.WriteLine("  (si c(n) ≈ n^k:  k ≈ 1.1–1.3 → O(n log n)   ·   k ≈ 2 → O(n²))");
        Ui.Line($"  {"Árbol",-5} {"Escenario",-12} {"n inicial → final",-22} {"exponente k",12}  Interpretación", ConsoleColor.Cyan);

        foreach (var kind in new[] { TreeKind.BstSimple, TreeKind.Avl })
            foreach (var sc in Scenarios)
            {
                var g = rows.Where(r => r.Kind == kind && r.Scenario == sc).OrderBy(r => r.N).ToList();
                if (g.Count < 2) continue;
                var a = g[0]; var z = g[^1];
                // Se salta n muy pequeños: el ruido de redondeo domina.
                if (g.Count > 2) a = g[1];
                double k = Math.Log((double)z.Comparaciones / a.Comparaciones) / Math.Log((double)z.N / a.N);
                string meaning = k > 1.7 ? "cuadrático  O(n²)" : "casi lineal  O(n log n)";
                Ui.Write($"  {(kind == TreeKind.Avl ? "AVL" : "BST"),-5} {sc,-12} {Ui.Num(a.N) + " → " + Ui.Num(z.N),-22} {k,12:0.00}  ",
                         ConsoleColor.Gray);
                Ui.Line(meaning, k > 1.7 ? ConsoleColor.Red : ConsoleColor.Green);
            }
        Console.WriteLine();
    }

    // ------------------------------------------------------------ exportar

    public static void ExportCsv(string path, string typeName, IEnumerable<BenchRow> rows)
    {
        var sb = new StringBuilder();
        sb.AppendLine("tipo,n,escenario,arbol,ms,ticks,comparaciones,movimientos,rotaciones,altura,teoria,array_sort_ms,ok,estable");
        foreach (var r in rows)
            sb.AppendLine(string.Join(",", typeName, r.N, r.Scenario, r.Kind,
                r.Ms.ToString("F4", CultureInfo.InvariantCulture), r.Ticks, r.Comparaciones, r.Movimientos,
                r.Rotaciones, r.Altura, ((long)r.Teorico).ToString(CultureInfo.InvariantCulture),
                r.RefMs.ToString("F4", CultureInfo.InvariantCulture), r.Ok, r.Estable));
        File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
        Ui.Line($"CSV guardado en: {Path.GetFullPath(path)}", ConsoleColor.DarkGray);
    }
}
