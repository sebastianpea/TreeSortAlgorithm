using System.Globalization;

namespace TreeSort.Core;

/// <summary>Lectura de archivos CSV/TXT con valores sueltos (int, double, char, string) o con estudiantes.</summary>
public static class CsvLoader
{
    private static readonly char[] Separators = { ',', ';', '\n', '\r', '\t' };

    /// <summary>
    /// Lee valores separados por coma, punto y coma o salto de línea: 5,3,8,1.
    /// Las líneas que empiezan con # se ignoran. Si el primer valor no se puede leer
    /// (por ejemplo el encabezado "Valor"), se salta.
    /// </summary>
    public static List<T> LoadValues<T>(string path)
    {
        var result = new List<T>();
        bool first = true;
        foreach (string raw in File.ReadAllLines(path))
        {
            string line = raw.Trim();
            if (line.Length == 0 || line.StartsWith('#')) continue;

            foreach (string token in line.Split(Separators, StringSplitOptions.RemoveEmptyEntries))
            {
                string t = token.Trim();
                if (t.Length == 0) continue;

                if (TryParse(t, out T? value) && !(first && IsHeader(t)))
                    result.Add(value!);
                else if (!first)
                    throw new FormatException($"No se pudo leer '{t}' como {typeof(T).Name}.");
                first = false;
            }
        }
        return result;
    }

    /// <summary>CSV con formato: Nombre,Calificacion (una línea por estudiante; la primera puede ser encabezado).</summary>
    public static List<Estudiante> LoadStudents(string path)
    {
        var list = new List<Estudiante>();
        bool first = true;
        foreach (string raw in File.ReadAllLines(path))
        {
            string line = raw.Trim();
            if (line.Length == 0 || line.StartsWith('#')) continue;

            string[] parts = line.Split(',');
            if (parts.Length >= 2 &&
                double.TryParse(parts[1].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double nota))
                list.Add(new Estudiante(parts[0].Trim(), nota));
            else if (!first)
                throw new FormatException($"Línea inválida: '{line}'. Se espera Nombre,Calificacion.");
            first = false;
        }
        return list;
    }

    private static bool IsHeader(string token) =>
        token.Equals("valor", StringComparison.OrdinalIgnoreCase) ||
        token.Equals("valores", StringComparison.OrdinalIgnoreCase) ||
        token.Equals("value", StringComparison.OrdinalIgnoreCase);

    private static bool TryParse<T>(string s, out T? value)
    {
        value = default;
        if (typeof(T) == typeof(int) &&
            int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out int i))
        { value = (T)(object)i; return true; }

        if (typeof(T) == typeof(double) &&
            double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out double d))
        { value = (T)(object)d; return true; }

        if (typeof(T) == typeof(char) && s.Length == 1)
        { value = (T)(object)s[0]; return true; }

        if (typeof(T) == typeof(string))
        { value = (T)(object)s; return true; }

        return false;
    }
}
