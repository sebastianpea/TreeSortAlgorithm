namespace TreeSort.Core;

/// <summary>Tipo de conjunto de datos que se genera para probar el algoritmo.</summary>
public enum Scenario
{
    Aleatorio,
    Ascendente,         // ya ordenado: PEOR caso del BST simple
    Descendente,        // ordenado al revés: también peor caso del BST simple
    MejorCaso,          // "mediana primero": el BST queda perfectamente balanceado
    MuchosRepetidos     // pocos valores distintos: sirve para ver la estabilidad
}

public static class Comparers
{
    /// <summary>
    /// Comparador por defecto de cada tipo. Para strings se puede elegir orden ordinal (código de caracter,
    /// el más rápido y el que usa el benchmark) o el orden de la cultura actual (Á junto a la A).
    /// </summary>
    public static Comparison<T> For<T>(bool ordinalStrings = false)
    {
        if (ordinalStrings && typeof(T) == typeof(string))
            return (Comparison<T>)(object)(Comparison<string>)((a, b) => string.CompareOrdinal(a, b));
        return Comparer<T>.Default.Compare;
    }
}

/// <summary>
/// Fabrica conjuntos de datos. OJO: aquí se usa LINQ (OrderBy) solo para PREPARAR los datos de prueba
/// (por ejemplo, el escenario "ya ordenado"); el ordenamiento que se evalúa siempre es TreeSorter.
/// </summary>
public static class DataGenerator
{
    /// <summary>
    /// Enteros: en los escenarios normales es una permutación de 1..n (sin repetidos, como en la teoría:
    /// así los conteos de comparaciones coinciden exactamente con n(n−1)/2, etc.).
    /// "MuchosRepetidos" usa solo 10 valores distintos.
    /// </summary>
    public static List<int> Enteros(int n, Scenario s, Random rnd)
    {
        var cmp = Comparers.For<int>();
        if (s == Scenario.MuchosRepetidos)
            return Arrange(Fill(n, rnd, (r, _) => r.Next(0, 10)), s, cmp);

        var list = new List<int>(n);
        for (int i = 1; i <= n; i++) list.Add(i);
        for (int i = n - 1; i > 0; i--)                 // Fisher-Yates
        {
            int j = rnd.Next(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
        return Arrange(list, s, cmp);
    }

    public static List<double> Decimales(int n, Scenario s, Random rnd) =>
        Build(n, s, rnd, Comparers.For<double>(),
              (r, count) => Math.Round(r.NextDouble() * Math.Max(1000, count * 10), 2),
              (r, _) => r.Next(0, 10) + 0.5);

    public static List<char> Letras(int n, Scenario s, Random rnd) =>
        Build(n, s, rnd, Comparers.For<char>(),
              (r, _) => Alfabeto[r.Next(Alfabeto.Length)],
              (r, _) => "abcde"[r.Next(5)]);

    public static List<string> Palabras(int n, Scenario s, Random rnd, bool ordinal = false) =>
        Build(n, s, rnd, Comparers.For<string>(ordinal),
              (r, _) => Palabra(r),
              (r, _) => Pool[r.Next(Pool.Length)]);

    public static List<Estudiante> Estudiantes(int n, Scenario s, Random rnd) =>
        Build(n, s, rnd, Comparers.For<Estudiante>(),
              (r, _) => new Estudiante(Nombres[r.Next(Nombres.Length)] + r.Next(1, 100), Nota(r, 11)),
              (r, _) => new Estudiante(Nombres[r.Next(Nombres.Length)] + r.Next(1, 100), Nota(r, 4)));

    // ------------------------------------------------------------------

    private const string Alfabeto = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz";
    private static readonly string[] Pool = { "árbol", "casa", "abeja", "barco", "zorro", "luna" };
    private static readonly string[] Nombres =
        { "Ana", "Luis", "Sofía", "Diego", "Marta", "Pablo", "Elena", "Jorge", "Lucía", "Iván", "Rosa", "Hugo" };

    private static double Nota(Random r, int pasos) => 6.0 + r.Next(0, pasos) * 0.5;   // 6.0 .. 10.0

    private static string Palabra(Random r)
    {
        int len = r.Next(3, 9);
        var chars = new char[len];
        for (int i = 0; i < len; i++) chars[i] = (char)('a' + r.Next(26));
        return new string(chars);
    }

    private static List<T> Build<T>(int n, Scenario s, Random rnd, Comparison<T> cmp,
                                    Func<Random, int, T> normal, Func<Random, int, T> repeated)
    {
        var factory = s == Scenario.MuchosRepetidos ? repeated : normal;
        return Arrange(Fill(n, rnd, factory), s, cmp);
    }

    private static List<T> Fill<T>(int n, Random rnd, Func<Random, int, T> factory)
    {
        var list = new List<T>(n);
        for (int i = 0; i < n; i++) list.Add(factory(rnd, n));
        return list;
    }

    /// <summary>Acomoda una lista aleatoria según el escenario pedido.</summary>
    private static List<T> Arrange<T>(List<T> list, Scenario s, Comparison<T> cmp)
    {
        var comparer = Comparer<T>.Create(cmp);
        return s switch
        {
            Scenario.Ascendente => list.OrderBy(x => x, comparer).ToList(),
            Scenario.Descendente => list.OrderByDescending(x => x, comparer).ToList(),
            Scenario.MejorCaso => MedianFirst(list.OrderBy(x => x, comparer).ToList()),
            _ => list
        };
    }

    /// <summary>
    /// Reordena una lista ya ordenada para que, al insertarla en un BST simple, el árbol quede perfecto:
    /// primero el elemento del medio, luego el medio de cada mitad. Ej.: 1..7 → 4, 2, 6, 1, 3, 5, 7.
    /// </summary>
    public static List<T> MedianFirst<T>(IList<T> sorted)
    {
        var result = new List<T>(sorted.Count);
        var queue = new Queue<(int Lo, int Hi)>();
        queue.Enqueue((0, sorted.Count - 1));
        while (queue.Count > 0)
        {
            var (lo, hi) = queue.Dequeue();
            if (lo > hi) continue;
            int mid = (lo + hi) / 2;
            result.Add(sorted[mid]);
            queue.Enqueue((lo, mid - 1));
            queue.Enqueue((mid + 1, hi));
        }
        return result;
    }
}
