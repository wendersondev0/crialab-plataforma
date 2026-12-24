namespace CriaLab.Domain.Calculos;

public sealed record JanelaFinanceira(
    IReadOnlyList<string> Todas,
    IReadOnlyList<string> Anos,
    IReadOnlyList<string> Meses,
    string Ano,
    string Mes)
{
    private const int TamanhoDoAno = 4;

    public string? Anterior => AnteriorA(Mes);

    public string? Proximo => Todas.FirstOrDefault(x => string.CompareOrdinal(x, Mes) > 0);

    public string? AnteriorA(string competencia) => Todas.LastOrDefault(x => string.CompareOrdinal(x, competencia) < 0);

    public static JanelaFinanceira Montar(IEnumerable<string> competencias, string? ano, string? mes)
    {
        var todas = competencias.Where(Competencia.Valida).Distinct().Order(StringComparer.Ordinal).ToList();
        if (todas.Count == 0)
            todas.Add(Competencia.De(DateOnly.FromDateTime(DateTime.Today)));
        var anos = todas.Select(x => x[..TamanhoDoAno]).Distinct().ToList();

        if (Competencia.Valida(mes))
        {
            var doAno = todas.Where(x => x.StartsWith(mes![..TamanhoDoAno], StringComparison.Ordinal));
            return new JanelaFinanceira(todas, anos, doAno.Append(mes!).Distinct().Order(StringComparer.Ordinal).ToList(), mes![..TamanhoDoAno], mes);
        }

        var escolhido = ano is not null && anos.Contains(ano) ? ano : anos[^1];
        var meses = todas.Where(x => x.StartsWith(escolhido, StringComparison.Ordinal)).ToList();
        return new JanelaFinanceira(todas, anos, meses, escolhido, meses[^1]);
    }
}
