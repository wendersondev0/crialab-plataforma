using System.Globalization;

namespace CriaLab.Infrastructure.Admin;

public static class CampoCsv
{
    private const string InicioDeFormula = "=+-@";

    public static string Texto(string valor)
    {
        var limpo = valor.ReplaceLineEndings(" ");
        if (limpo.Length > 0 && InicioDeFormula.Contains(limpo[0]))
            limpo = "'" + limpo;
        return $"\"{limpo.Replace("\"", "\"\"")}\"";
    }

    public static string Numero(decimal valor) => valor.ToString("0.##", CultureInfo.GetCultureInfo("pt-BR"));
}
