using System.Text.RegularExpressions;

namespace CriaLab.Domain.Identidade;

public static partial class RegrasConta
{
    private const int DigitosMinimosDoTelefone = 8;

    public static IReadOnlyList<string> Validar(string nome, string email, string telefone, string documento)
    {
        var erros = new List<string>();
        if (nome.Length is < 2 or > 80 || !Nome().IsMatch(nome))
            erros.Add("Informe o nome com 2 a 80 letras ou números.");
        if (email.Length > 120 || !Email().IsMatch(email))
            erros.Add("Informe um e-mail válido.");
        if (telefone.Length > 0 && !TelefoneValido(telefone))
            erros.Add("Informe um telefone válido.");
        if (documento.Length > 0 && (documento.Length > 20 || !Documento().IsMatch(documento)))
            erros.Add("Documento inválido.");
        return erros;
    }

    public static bool PapelValido(string nome) => nome.Length is >= 2 and <= 40 && Papel().IsMatch(nome);

    public static bool PapelDoSistema(string nome) =>
        nome.Equals(Papeis.Usuario, StringComparison.OrdinalIgnoreCase)
        || nome.Equals(Papeis.Administrador, StringComparison.OrdinalIgnoreCase);

    private static bool TelefoneValido(string telefone) =>
        telefone.Length <= 20 && Telefone().IsMatch(telefone) && telefone.Count(char.IsDigit) >= DigitosMinimosDoTelefone;

    [GeneratedRegex(@"^[\p{L}\p{N}][\p{L}\p{N} .'\-]*\z", RegexOptions.CultureInvariant)]
    private static partial Regex Nome();

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+\z", RegexOptions.CultureInvariant)]
    private static partial Regex Email();

    [GeneratedRegex(@"^[\d+\-() ]+\z", RegexOptions.CultureInvariant)]
    private static partial Regex Telefone();

    [GeneratedRegex(@"^[\p{L}\p{N}.\-/]+\z", RegexOptions.CultureInvariant)]
    private static partial Regex Documento();

    [GeneratedRegex(@"^[\p{L}\p{N}][\p{L}\p{N} _\-]*\z", RegexOptions.CultureInvariant)]
    private static partial Regex Papel();
}
