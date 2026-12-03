using System.Globalization;

namespace TreeSort.Core;

/// <summary>Vista no genérica de un nodo, para poder dibujar el árbol sin importar T.</summary>
public interface INodeView
{
    INodeView? LeftView { get; }
    INodeView? RightView { get; }
    /// <summary>Texto corto del dato.</summary>
    string Label { get; }
    /// <summary>Posición original del dato en la entrada.</summary>
    int OriginalIndex { get; }
}

/// <summary>Nodo del árbol: un dato, su posición original y dos hijos.</summary>
public sealed class TreeNode<T> : INodeView
{
    public T Value;
    /// <summary>Posición original: sirve para comprobar la estabilidad.</summary>
    public int Index;
    public TreeNode<T>? Left, Right, Parent;
    /// <summary>Altura del subárbol (solo la usa el AVL).</summary>
    public int Height = 1;

    public TreeNode(T value, int index) { Value = value; Index = index; }

    INodeView? INodeView.LeftView => Left;
    INodeView? INodeView.RightView => Right;
    string INodeView.Label => Format(Value);
    int INodeView.OriginalIndex => Index;

    private static string Format(T value) => value switch
    {
        null => "",
        double d => d.ToString("0.##", CultureInfo.InvariantCulture),
        float f => f.ToString("0.##", CultureInfo.InvariantCulture),
        IFormattable fm => fm.ToString(null, CultureInfo.InvariantCulture),
        _ => value.ToString() ?? ""
    };
}

/// <summary>Posición de un nodo para dibujar: columna = lugar en el orden final, fila = profundidad.</summary>
public readonly record struct LayoutItem(INodeView Node, int Column, int Depth);

public static class TreeLayout
{
    /// <summary>
    /// Calcula la posición de cada nodo: la columna es su lugar en el InOrden (por eso el dibujo
    /// queda "ordenado" de izquierda a derecha) y la fila es su profundidad. Es iterativo.
    /// </summary>
    public static List<LayoutItem> Compute(INodeView? root, out int maxDepth)
    {
        var items = new List<LayoutItem>();
        maxDepth = 0;
        var stack = new Stack<(INodeView Node, int Depth)>();
        INodeView? cur = root;
        int depth = 0, col = 0;
        while (cur is not null || stack.Count > 0)
        {
            while (cur is not null) { stack.Push((cur, depth)); cur = cur.LeftView; depth++; }
            var (node, d) = stack.Pop();
            items.Add(new LayoutItem(node, col++, d));
            if (d > maxDepth) maxDepth = d;
            cur = node.RightView;
            depth = d + 1;
        }
        return items;
    }
}
