using System.Globalization;
using System.Text;
using TreeSort.Core;

namespace TreeSort.WinForms.Data;

internal enum DataKind { Enteros, Decimales, Letras, Palabras, Estudiantes }

/// <summary>
/// Guarda el conjunto de datos actual de un tipo y sabe ordenarlo y animarlo.
/// Es la única parte de la ventana que conoce T; el resto trabaja con texto y números.
/// </summary>
internal abstract class DataSession
{
    public abstract DataKind Kind { get; }
    public abstract int Count { get; }
    public abstract void Generate(int n, Scenario scenario, Random rnd);
    public abstract void LoadCsv(string path);
    public abstract List<RowItem> OriginalRows();
    public abstract SortOutcome Sort(bool desc, TreeKind kind, TiePlacement ties);
    public abstract IAnimator CreateAnimator(bool desc, TreeKind kind, TiePlacement ties);
    public abstract void ExportLastCsv(string path);

    public static DataSession Create(DataKind kind) => kind switch
    {
        DataKind.Enteros => new DataSession<int>(kind, DataGenerator.Enteros, p => CsvLoader.LoadValues<int>(p),
                                v => (double)v, v => v.ToString(CultureInfo.InvariantCulture), "Valor"),
        DataKind.Decimales => new DataSession<double>(kind, DataGenerator.Decimales, p => CsvLoader.LoadValues<double>(p),
                                v => v, v => v.ToString("0.##", CultureInfo.InvariantCulture), "Valor"),
        DataKind.Letras => new DataSession<char>(kind, DataGenerator.Letras, p => CsvLoader.LoadValues<char>(p),
                                v => v, v => v.ToString(), "Valor"),
        DataKind.Palabras => new DataSession<string>(kind, (n, s, r) => DataGenerator.Palabras(n, s, r), p => CsvLoader.LoadValues<string>(p),
                                StringKey, v => v, "Valor"),
        _ => new DataSession<Estudiante>(kind, DataGenerator.Estudiantes, CsvLoader.LoadStudents,
                                v => v.Calificacion, v => v.ToString(), "Nombre,Calificacion",
                                v => v.Nombre + "," + v.Calificacion.ToString(CultureInfo.InvariantCulture)),
    };

    /// <summary>Clave numérica monótona para dibujar la barra de una palabra (sin acentos, minúsculas).</summary>
    private static double StringKey(string s)
    {
        var sb = new StringBuilder();
        foreach (char c in s.Normalize(NormalizationForm.FormD))
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) sb.Append(char.ToLowerInvariant(c));
        string f = sb.ToString();
        double key = 0, w = 1.0 / 128;
        for (int i = 0; i < 5; i++, w /= 128)
            key += Math.Min(i < f.Length ? f[i] : 0, 127) * w;
        return key;
    }
}

internal sealed class DataSession<T> : DataSession
{
    private readonly Func<int, Scenario, Random, List<T>> _generate;
    private readonly Func<string, List<T>> _load;
    private readonly Func<T, double> _key;
    private readonly Func<T, string> _fmt;
    private readonly Func<T, string> _csv;
    private readonly string _csvHeader;
    private readonly Comparison<T> _cmp = Comparers.For<T>();   // palabras: orden de la cultura (Á junto a la A)
    private static bool _warmed;

    private List<T> _data = new();
    private List<T>? _lastSorted;

    public override DataKind Kind { get; }
    public override int Count => _data.Count;

    public DataSession(DataKind kind, Func<int, Scenario, Random, List<T>> generate, Func<string, List<T>> load,
                       Func<T, double> key, Func<T, string> fmt, string csvHeader, Func<T, string>? csv = null)
    {
        Kind = kind; _generate = generate; _load = load; _key = key; _fmt = fmt;
        _csvHeader = csvHeader; _csv = csv ?? fmt;
    }

    public override void Generate(int n, Scenario scenario, Random rnd)
    {
        _data = _generate(n, scenario, rnd);
        _lastSorted = null;
    }

    public override void LoadCsv(string path)
    {
        var loaded = _load(path);
        if (loaded.Count == 0) throw new FormatException("El archivo no contiene datos.");
        _data = loaded;
        _lastSorted = null;
    }

    public override List<RowItem> OriginalRows() =>
        _data.Select((v, i) => new RowItem { Text = _fmt(v), OrigIndex = i }).ToList();

    public override SortOutcome Sort(bool desc, TreeKind kind, TiePlacement ties)
    {
        Warmup();
        var r = TreeSorter<T>.Sort(_data, _cmp, desc, kind, ties);
        _lastSorted = r.Values();

        // Filas con grupos de iguales y marca de estabilidad rota.
        var rows = new List<RowItem>(r.Items.Count);
        int group = -1;
        var groupOf = new int[r.Items.Count];
        for (int i = 0; i < r.Items.Count; i++)
        {
            var row = new RowItem { Text = _fmt(r.Items[i].Value), OrigIndex = r.Items[i].Index };
            groupOf[i] = -1;
            if (i > 0 && _cmp(r.Items[i - 1].Value, r.Items[i].Value) == 0)
            {
                if (groupOf[i - 1] == -1) { group++; groupOf[i - 1] = group; rows[i - 1].Group = group; }
                groupOf[i] = groupOf[i - 1];
                row.Group = groupOf[i];
                if (r.Items[i - 1].Index > r.Items[i].Index) row.Broken = true;
            }
            rows.Add(row);
        }

        return new SortOutcome
        {
            Stats = r.Stats, Count = r.Items.Count, Correct = r.Correct,
            Stable = r.Stable, HasTies = r.HasTies, Rows = rows
        };
    }

    /// <summary>Evita que el primer tiempo medido incluya la compilación JIT de este tipo.</summary>
    private void Warmup()
    {
        if (_warmed || _data.Count == 0) return;
        _warmed = true;
        var sample = _data.Take(300).ToList();
        foreach (var kind in new[] { TreeKind.BstSimple, TreeKind.Avl })
            foreach (bool d in new[] { false, true })
                TreeSorter<T>.Sort(sample, _cmp, d, kind);
    }

    public override IAnimator CreateAnimator(bool desc, TreeKind kind, TiePlacement ties) =>
        new TreeSortAnimator<T>(_data, _key, _fmt, _cmp, desc, kind, ties);

    public override void ExportLastCsv(string path)
    {
        if (_lastSorted is null) throw new InvalidOperationException("Primero ordena los datos.");
        var sb = new StringBuilder();
        sb.AppendLine(_csvHeader);
        foreach (var v in _lastSorted) sb.AppendLine(_csv(v));
        File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
    }
}
