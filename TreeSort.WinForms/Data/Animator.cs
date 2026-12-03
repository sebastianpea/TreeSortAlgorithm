using TreeSort.Core;

namespace TreeSort.WinForms.Data;

/// <summary>Motor de la animación paso a paso (no genérico, para que la ventana no dependa de T).</summary>
internal interface IAnimator
{
    VisualState State { get; }
    SortStats Stats { get; }
    bool Finished { get; }
    int Height { get; }
    /// <summary>Avanza un paso. Devuelve false cuando ya no hay nada más que hacer.</summary>
    bool Step();
    void FastForward();
}

/// <summary>
/// Ejecuta Tree Sort de a un paso: primero una inserción por paso (fase 1) y luego un dato escrito
/// en la salida por paso (fase 2, InOrden). Usa el mismo TreeSorter del benchmark.
/// </summary>
internal sealed class TreeSortAnimator<T> : IAnimator
{
    private readonly List<T> _data;
    private readonly TreeSorter<T> _sorter;
    private readonly Func<T, string> _fmt;
    private List<TreeNode<T>>? _order;
    private int _next, _out;

    public VisualState State { get; } = new();
    public SortStats Stats => _sorter.Stats;
    public bool Finished => State.Phase == VizPhase.Done;
    public int Height => _sorter.CalculateHeight();

    public TreeSortAnimator(List<T> data, Func<T, double> key, Func<T, string> fmt, Comparison<T> cmp,
                            bool desc, TreeKind kind, TiePlacement ties)
    {
        _data = data;
        _fmt = fmt;
        _sorter = new TreeSorter<T>(cmp, desc, kind, ties) { TrackPath = true };

        int n = data.Count;
        State.N = n;
        State.Labels = data.Select(fmt).ToArray();
        State.OutputSource = new int[n];
        State.TreeTitle = kind == TreeKind.Avl ? "ÁRBOL AVL" : "ÁRBOL BST";

        double[] keys = data.Select(key).ToArray();
        double min = keys.Length > 0 ? keys.Min() : 0, max = keys.Length > 0 ? keys.Max() : 1;
        State.Norm = keys.Select(k => max > min ? (k - min) / (max - min) : 0.5).ToArray();

        State.Phase = n == 0 ? VizPhase.Done : VizPhase.Idle;
        State.Message = n == 0 ? "No hay datos." : "Listo. Pulsa «Animar» para ver Tree Sort paso a paso.";
    }

    public bool Step()
    {
        var s = State;
        switch (s.Phase)
        {
            case VizPhase.Idle:
            case VizPhase.Inserting:
                s.Phase = VizPhase.Inserting;
                if (_next < _data.Count)
                {
                    long before = _sorter.Stats.Comparaciones;
                    _sorter.Insert(_data[_next], _next);
                    long used = _sorter.Stats.Comparaciones - before;

                    s.InsertCursor = _next;
                    s.InsertedCount = ++_next;
                    s.Root = _sorter.Root;
                    s.Path = new HashSet<INodeView>(_sorter.LastPath);
                    s.NewNode = _sorter.LastInserted;

                    string rot = _sorter.LastRotations > 0
                        ? $" · {_sorter.LastRotations} rotación(es) AVL" : "";
                    s.Message = $"FASE 1 · Insertar {s.Labels[s.InsertCursor]}  →  {used} comparación(es){rot}   " +
                                $"(total {_sorter.Stats.Comparaciones:N0})";
                }
                else
                {
                    // Pasamos a la fase 2: el árbol ya está completo.
                    _order = _sorter.InOrderNodes();
                    s.Phase = VizPhase.Traversing;
                    s.InsertCursor = -1;
                    s.Path = new HashSet<INodeView>();
                    s.NewNode = null;
                    s.Message = "FASE 2 · Recorrido InOrden: izquierda → raíz → derecha";
                }
                return true;

            case VizPhase.Traversing:
                if (_order is not null && _out < _order.Count)
                {
                    var node = _order[_out];
                    s.OutputSource[_out] = node.Index;
                    _out++;
                    s.OutputFilled = _out;
                    s.Done.Add(node);
                    s.CurrentOut = node;
                    _sorter.Stats.Movimientos++;
                    s.Message = $"FASE 2 · Salida[{_out}] = {s.Labels[node.Index]}";
                }
                else
                {
                    s.Phase = VizPhase.Done;
                    s.CurrentOut = null;
                    s.Message = $"Listo ✓  {_sorter.Stats.Comparaciones:N0} comparaciones · altura {_sorter.CalculateHeight()}";
                }
                return true;

            default:
                return false;
        }
    }

    public void FastForward()
    {
        while (Step()) { }
    }
}
