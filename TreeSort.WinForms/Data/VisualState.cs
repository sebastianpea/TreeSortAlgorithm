using TreeSort.Core;

namespace TreeSort.WinForms.Data;

internal enum VizPhase { Idle, Inserting, Traversing, Done }

/// <summary>Todo lo que los paneles de dibujo necesitan para pintar un instante de la animación.</summary>
internal sealed class VisualState
{
    public int N;
    /// <summary>Altura relativa (0..1) de la barra de cada dato de entrada.</summary>
    public double[] Norm = Array.Empty<double>();
    public string[] Labels = Array.Empty<string>();

    public VizPhase Phase = VizPhase.Idle;
    /// <summary>Posición (en la entrada) del dato que se está insertando; -1 si ninguno.</summary>
    public int InsertCursor = -1;
    public int InsertedCount;

    /// <summary>Para cada posición de la salida, de qué posición de la entrada vino.</summary>
    public int[] OutputSource = Array.Empty<int>();
    public int OutputFilled;

    public INodeView? Root;
    public HashSet<INodeView> Path = new();
    public INodeView? NewNode;
    public HashSet<INodeView> Done = new();
    public INodeView? CurrentOut;

    public string Message = "";
    public string TreeTitle = "ÁRBOL";
}

/// <summary>Un renglón de las listas (original u ordenada).</summary>
internal sealed class RowItem
{
    public string Text = "";
    public int OrigIndex;
    /// <summary>Grupo de elementos iguales (para pintarlos del mismo color); -1 si es único.</summary>
    public int Group = -1;
    /// <summary>true si este elemento rompió la estabilidad (quedó antes que un igual que llegó primero).</summary>
    public bool Broken;
}

/// <summary>Resultado de una ordenación real (con tiempo medido).</summary>
internal sealed class SortOutcome
{
    public required SortStats Stats { get; init; }
    public int Count { get; init; }
    public bool Correct { get; init; }
    public bool Stable { get; init; }
    public bool HasTies { get; init; }
    public required List<RowItem> Rows { get; init; }
}
