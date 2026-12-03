using System.Globalization;

namespace TreeSort.Core;

/// <summary>
/// Tipo propio para demostrar la estabilidad: se ordena por calificación, y con calificaciones
/// repetidas se ve si el algoritmo respetó el orden de llegada.
/// </summary>
public sealed class Estudiante : IComparable<Estudiante>
{
    public string Nombre { get; }
    public double Calificacion { get; }

    public Estudiante(string nombre, double calificacion)
    {
        Nombre = nombre;
        Calificacion = calificacion;
    }

    public int CompareTo(Estudiante? otro) =>
        otro is null ? 1 : Calificacion.CompareTo(otro.Calificacion);

    public override string ToString() =>
        Nombre + " - " + Calificacion.ToString("0.0", CultureInfo.InvariantCulture);
}
