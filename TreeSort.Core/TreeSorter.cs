using System.Diagnostics;

namespace TreeSort.Core;

/// <summary>Variante del árbol que se usa para ordenar.</summary>
public enum TreeKind
{
    /// <summary>Árbol binario de búsqueda sin balanceo: O(n log n) promedio, O(n²) con datos ordenados.</summary>
    BstSimple,
    /// <summary>Árbol AVL (se balancea con rotaciones): O(n log n) garantizado.</summary>
    Avl
}

/// <summary>Hacia dónde se manda un elemento igual a otro que ya está en el árbol.</summary>
public enum TiePlacement
{
    /// <summary>Iguales a la derecha: el algoritmo es ESTABLE.</summary>
    Right,
    /// <summary>Iguales a la izquierda: el algoritmo deja de ser estable (solo para demostrarlo).</summary>
    Left
}

/// <summary>Métricas de una ejecución de Tree Sort.</summary>
public sealed class SortStats
{
    /// <summary>Veces que se llamó al comparador (todas ocurren en la fase de inserción).</summary>
    public long Comparaciones;

    /// <summary>Tree Sort nunca intercambia dos datos de lugar: siempre vale 0.</summary>
    public long Intercambios;

    /// <summary>Movimientos de datos: un dato escrito en la salida (n) + cada rotación del AVL.</summary>
    public long Movimientos;

    /// <summary>Rotaciones realizadas por el AVL (0 con BST simple).</summary>
    public long Rotaciones;

    /// <summary>Altura final del árbol (número de niveles).</summary>
    public int Altura;

    /// <summary>Tiempo total (inserción + recorrido InOrden) en milisegundos.</summary>
    public double Ms;

    /// <summary>Tiempo total en ticks de Stopwatch.</summary>
    public long Ticks;
}

/// <summary>Resultado completo de ordenar una lista.</summary>
public sealed class SortResult<T>
{
    /// <summary>Datos ordenados, cada uno con su posición original.</summary>
    public required List<(T Value, int Index)> Items { get; init; }

    public required SortStats Stats { get; init; }

    /// <summary>El árbol que se construyó (útil para dibujarlo).</summary>
    public required TreeSorter<T> Tree { get; init; }

    /// <summary>true si la salida quedó en el orden pedido.</summary>
    public bool Correct { get; init; }

    /// <summary>true si todos los iguales conservaron su orden de llegada.</summary>
    public bool Stable { get; init; }

    /// <summary>true si en la entrada había al menos dos elementos iguales.</summary>
    public bool HasTies { get; init; }

    public List<T> Values() => Items.Select(i => i.Value).ToList();
}

/// <summary>
/// Tree Sort genérico, escrito desde cero: inserta cada dato en un árbol binario de búsqueda
/// (BST simple o AVL) y luego lo recorre en InOrden.
/// Todo es iterativo (pila y ciclos), así que un árbol degenerado no desborda la pila de llamadas.
/// El orden lo decide un <see cref="Comparison{T}"/>; para descendente se INVIERTE el comparador
/// (no la lista final), de modo que los iguales siguen yendo a la derecha y el orden es estable.
/// </summary>
public sealed class TreeSorter<T>
{
    private readonly Comparison<T> _cmp;
    private readonly bool _desc;
    private readonly TreeKind _kind;
    private readonly TiePlacement _ties;

    public TreeNode<T>? Root { get; private set; }
    public int Count { get; private set; }
    public SortStats Stats { get; } = new();

    /// <summary>Si es true, cada inserción guarda los nodos visitados en <see cref="LastPath"/> (para animar).</summary>
    public bool TrackPath { get; set; }

    /// <summary>Nodos que se compararon en la última inserción (solo con TrackPath).</summary>
    public List<TreeNode<T>> LastPath { get; } = new();

    /// <summary>Nodo creado por la última inserción.</summary>
    public TreeNode<T>? LastInserted { get; private set; }

    /// <summary>Rotaciones que causó la última inserción.</summary>
    public int LastRotations { get; private set; }

    public TreeSorter(Comparison<T>? comparison = null, bool descending = false,
                      TreeKind kind = TreeKind.BstSimple, TiePlacement ties = TiePlacement.Right)
    {
        // Sin comparador explícito se usa el orden natural: IComparable<T>.
        _cmp = comparison ?? Comparer<T>.Default.Compare;
        _desc = descending;
        _kind = kind;
        _ties = ties;
    }

    // ------------------------------------------------------------------ comparar

    /// <summary>Única puerta de comparación: cada llamada suma 1 al contador.</summary>
    private int Compare(T a, T b)
    {
        Stats.Comparaciones++;
        return _desc ? _cmp(b, a) : _cmp(a, b);
    }

    // ------------------------------------------------------------------ fase 1: insertar

    public void Insert(T value, int originalIndex)
    {
        var node = new TreeNode<T>(value, originalIndex);
        Count++;
        LastInserted = node;
        LastRotations = 0;
        if (TrackPath) LastPath.Clear();

        if (Root is null) { Root = node; return; }

        TreeNode<T>? cur = Root;
        TreeNode<T> parent = Root;
        bool goLeft = false;
        while (cur is not null)
        {
            parent = cur;
            if (TrackPath) LastPath.Add(cur);
            int c = Compare(value, cur.Value);
            // Menor -> izquierda. Igual -> depende de TiePlacement (derecha = estable). Mayor -> derecha.
            goLeft = c < 0 || (c == 0 && _ties == TiePlacement.Left);
            cur = goLeft ? cur.Left : cur.Right;
        }

        node.Parent = parent;
        if (goLeft) parent.Left = node; else parent.Right = node;

        if (_kind == TreeKind.Avl) Rebalance(parent);
    }

    // ------------------------------------------------------------------ fase 2: InOrden

    /// <summary>Nodos en InOrden (izquierda, raíz, derecha), con pila explícita.</summary>
    public List<TreeNode<T>> InOrderNodes()
    {
        var result = new List<TreeNode<T>>(Count);
        var stack = new Stack<TreeNode<T>>();
        TreeNode<T>? cur = Root;
        while (cur is not null || stack.Count > 0)
        {
            while (cur is not null) { stack.Push(cur); cur = cur.Left; }
            cur = stack.Pop();
            result.Add(cur);
            cur = cur.Right;
        }
        return result;
    }

    /// <summary>Recorre el árbol en InOrden y escribe la salida (cuenta un movimiento por dato).</summary>
    public List<(T Value, int Index)> InOrder()
    {
        var nodes = InOrderNodes();
        var result = new List<(T Value, int Index)>(nodes.Count);
        foreach (var n in nodes)
        {
            result.Add((n.Value, n.Index));
            Stats.Movimientos++;
        }
        return result;
    }

    /// <summary>Altura (niveles) contada por niveles con una cola. Árbol vacío = 0.</summary>
    public int CalculateHeight()
    {
        if (Root is null) return 0;
        int h = 0;
        var q = new Queue<TreeNode<T>>();
        q.Enqueue(Root);
        while (q.Count > 0)
        {
            h++;
            for (int i = q.Count; i > 0; i--)
            {
                var n = q.Dequeue();
                if (n.Left is not null) q.Enqueue(n.Left);
                if (n.Right is not null) q.Enqueue(n.Right);
            }
        }
        return h;
    }

    // ------------------------------------------------------------------ AVL

    private static int H(TreeNode<T>? n) => n?.Height ?? 0;
    private static void UpdateHeight(TreeNode<T> n) => n.Height = 1 + Math.Max(H(n.Left), H(n.Right));

    private void Rebalance(TreeNode<T>? n)
    {
        while (n is not null)
        {
            UpdateHeight(n);
            int balance = H(n.Left) - H(n.Right);   // factor de equilibrio

            if (balance > 1)                         // pesa a la izquierda
            {
                var a = n.Left!;
                if (H(a.Left) < H(a.Right)) RotateLeft(a);   // caso LR: primero se endereza el hijo
                n = RotateRight(n);                          // caso LL
            }
            else if (balance < -1)                   // pesa a la derecha
            {
                var a = n.Right!;
                if (H(a.Right) < H(a.Left)) RotateRight(a);  // caso RL
                n = RotateLeft(n);                           // caso RR
            }
            n = n.Parent;
        }
    }

    // Las rotaciones no cambian el recorrido InOrden, por eso el AVL también es estable.
    private TreeNode<T> RotateLeft(TreeNode<T> x)
    {
        var y = x.Right!;
        x.Right = y.Left;
        if (y.Left is not null) y.Left.Parent = x;
        y.Parent = x.Parent;
        if (x.Parent is null) Root = y;
        else if (x == x.Parent.Left) x.Parent.Left = y;
        else x.Parent.Right = y;
        y.Left = x;
        x.Parent = y;
        UpdateHeight(x);
        UpdateHeight(y);
        CountRotation();
        return y;
    }

    private TreeNode<T> RotateRight(TreeNode<T> x)
    {
        var y = x.Left!;
        x.Left = y.Right;
        if (y.Right is not null) y.Right.Parent = x;
        y.Parent = x.Parent;
        if (x.Parent is null) Root = y;
        else if (x == x.Parent.Right) x.Parent.Right = y;
        else x.Parent.Left = y;
        y.Right = x;
        x.Parent = y;
        UpdateHeight(x);
        UpdateHeight(y);
        CountRotation();
        return y;
    }

    private void CountRotation()
    {
        Stats.Rotaciones++;
        Stats.Movimientos++;
        LastRotations++;
    }

    // ------------------------------------------------------------------ API de alto nivel

    /// <summary>
    /// Ordena <paramref name="data"/> sin modificarla. Mide el tiempo con Stopwatch (fase 1 + fase 2)
    /// y después, fuera del cronómetro, verifica que la salida esté ordenada y sea estable.
    /// </summary>
    public static SortResult<T> Sort(IList<T> data, Comparison<T>? comparison = null, bool descending = false,
                                     TreeKind kind = TreeKind.BstSimple, TiePlacement ties = TiePlacement.Right)
    {
        var sorter = new TreeSorter<T>(comparison, descending, kind, ties);

        var sw = Stopwatch.StartNew();
        for (int i = 0; i < data.Count; i++) sorter.Insert(data[i], i);   // fase 1
        var items = sorter.InOrder();                                      // fase 2
        sw.Stop();

        sorter.Stats.Ticks = sw.ElapsedTicks;
        sorter.Stats.Ms = sw.Elapsed.TotalMilliseconds;
        sorter.Stats.Altura = sorter.CalculateHeight();

        // Verificación (no se cuenta ni se cronometra).
        var cmp = comparison ?? Comparer<T>.Default.Compare;
        bool correct = true, stable = true, ties2 = false;
        for (int i = 1; i < items.Count; i++)
        {
            int c = descending ? cmp(items[i].Value, items[i - 1].Value) : cmp(items[i - 1].Value, items[i].Value);
            if (c > 0) correct = false;
            if (c == 0)
            {
                ties2 = true;
                if (items[i - 1].Index > items[i].Index) stable = false;
            }
        }

        return new SortResult<T>
        {
            Items = items,
            Stats = sorter.Stats,
            Tree = sorter,
            Correct = correct,
            Stable = stable,
            HasTies = ties2
        };
    }
}
