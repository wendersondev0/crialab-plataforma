using System.Globalization;

namespace CriaLab.Domain.Calculos;

public static class Competencia
{
    private const string Formato = "yyyy-MM";

    public static string De(DateOnly data) => data.ToString(Formato, CultureInfo.InvariantCulture);

    public static bool Valida(string? competencia) =>
        DateOnly.TryParseExact(competencia, Formato, CultureInfo.InvariantCulture, DateTimeStyles.None, out _);

    public static int DiasNoMes(string competencia)
    {
        var inicio = DateOnly.ParseExact(competencia, Formato, CultureInfo.InvariantCulture);
        return DateTime.DaysInMonth(inicio.Year, inicio.Month);
    }
}
