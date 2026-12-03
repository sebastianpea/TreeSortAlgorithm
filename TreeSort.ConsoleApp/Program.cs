using TreeSort.ConsoleApp;
using TreeSort.Core;

Ui.Init();

// ---------------------------------------------------------------- argumentos
//   --demo                 demostración de tipos
//   --bench                benchmark estándar (100, 1 000, 10 000, 50 000)
//   --quick                benchmark rápido (100, 1 000, 5 000)
//   --sizes 100,1000       tamaños personalizados
//   --type int|double|char|string
//   --repeat N             repeticiones por medición (default 3)
//   --csv ruta.csv         exporta los resultados
//   --force                no omitir BST con datos ordenados y n > 50 000 (tarda mucho)
var opts = new Options(args);

if (opts.Demo) { Demo.Run(); return; }
if (opts.Bench || opts.Quick || opts.Sizes is not null)
{
    RunBenchmark(opts.Sizes ?? (opts.Quick ? Benchmark.QuickSizes : Benchmark.StandardSizes), opts);
    return;
}

// ---------------------------------------------------------------- menú interactivo
while (true)
{
    Console.Clear();
    Ui.Banner("TREE SORT · Análisis y benchmarking", "Estructura de Datos · Ing. en Informática · TecNM Campus Monclova");
    Console.WriteLine();
    Console.WriteLine("  1) Demo: ordenar int, double, char y string (ascendente y descendente)");
    Console.WriteLine("  2) Benchmark estándar   (n = 100, 1 000, 10 000, 50 000)");
    Console.WriteLine("  3) Benchmark rápido     (n = 100, 1 000, 5 000)");
    Console.WriteLine("  4) Benchmark personalizado (tú eliges los tamaños y el tipo)");
    Console.WriteLine("  0) Salir");
    Console.Write("\n  Opción: ");

    string? op = Console.ReadLine()?.Trim();
    Console.WriteLine();
    switch (op)
    {
        case "1": Demo.Run(); break;
        case "2": RunBenchmark(Benchmark.StandardSizes, opts); break;
        case "3": RunBenchmark(Benchmark.QuickSizes, opts); break;
        case "4":
            Console.Write("  Tamaños separados por coma (ej. 100,1000,20000): ");
            var sizes = Options.ParseSizes(Console.ReadLine() ?? "");
            Console.Write("  Tipo (int, double, char, string) [int]: ");
            string t = (Console.ReadLine() ?? "").Trim().ToLowerInvariant();
            RunBenchmark(sizes.Length > 0 ? sizes : Benchmark.QuickSizes, opts with { Type = t == "" ? "int" : t });
            break;
        case "0": case null: return;
        default: continue;
    }
    Console.Write("\n  Presiona Enter para volver al menú...");
    Console.ReadLine();
}

// ---------------------------------------------------------------- ejecución
static void RunBenchmark(int[] sizes, Options o)
{
    switch (o.Type)
    {
        case "double": Finish("double", Benchmark.Run("double", DataGenerator.Decimales, sizes, o.Repeat, o.Force), o); break;
        case "char":   Finish("char",   Benchmark.Run("char",   DataGenerator.Letras,    sizes, o.Repeat, o.Force), o); break;
        case "string": Finish("string", Benchmark.Run("string", (n, s, r) => DataGenerator.Palabras(n, s, r, ordinal: true), sizes, o.Repeat, o.Force), o); break;
        default:       Finish("int",    Benchmark.Run("int",    DataGenerator.Enteros,   sizes, o.Repeat, o.Force), o); break;
    }
}

static void Finish(string type, List<BenchRow> rows, Options o)
{
    if (o.CsvPath is not null) Benchmark.ExportCsv(o.CsvPath, type, rows);
}

internal sealed record Options
{
    public bool Demo { get; init; }
    public bool Bench { get; init; }
    public bool Quick { get; init; }
    public bool Force { get; init; }
    public int Repeat { get; init; } = 3;
    public int[]? Sizes { get; init; }
    public string Type { get; init; } = "int";
    public string? CsvPath { get; init; }

    public Options() { }

    public Options(string[] args)
    {
        for (int i = 0; i < args.Length; i++)
        {
            switch (args[i].ToLowerInvariant())
            {
                case "--demo": Demo = true; break;
                case "--bench": Bench = true; break;
                case "--quick": Quick = true; break;
                case "--force": Force = true; break;
                case "--repeat" when i + 1 < args.Length && int.TryParse(args[i + 1], out int r): Repeat = Math.Max(1, r); i++; break;
                case "--sizes" when i + 1 < args.Length: Sizes = ParseSizes(args[++i]); break;
                case "--type" when i + 1 < args.Length: Type = args[++i].ToLowerInvariant(); break;
                case "--csv" when i + 1 < args.Length: CsvPath = args[++i]; break;
            }
        }
    }

    public static int[] ParseSizes(string text) =>
        text.Split(new[] { ',', ' ', ';' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(s => int.TryParse(s.Replace("_", ""), out int n) ? n : 0)
            .Where(n => n > 0).ToArray();
}
