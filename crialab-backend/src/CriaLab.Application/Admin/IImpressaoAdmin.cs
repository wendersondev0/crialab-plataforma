namespace CriaLab.Application.Admin;

public sealed record TrabalhoImpressao(
    string Id,
    string Titulo,
    string MaquinaId,
    string Maquina,
    string ProdutoId,
    decimal PesoPrevisto,
    decimal PesoReal,
    bool? Sucesso,
    string Motivo,
    decimal Kwh,
    DateTime? Inicio,
    DateTime? Fim,
    string Status,
    bool Choque,
    int Progresso,
    int? MinutosRestantes);

public sealed record MaquinaImpressao(
    string Id,
    string Nome,
    string Rotulo,
    int Sucessos,
    int Falhas,
    decimal Horas,
    decimal Gramas,
    IReadOnlyList<string> Motivos);

public sealed record ProdutoImpressao(string Id, string Titulo);

public sealed record ImpressaoResposta(
    int Total,
    int NaFila,
    int Imprimindo,
    int Choques,
    int Concluidas,
    int Falhas,
    decimal TaxaFalha,
    decimal Horas,
    decimal Gramas,
    IReadOnlyList<MaquinaImpressao> Maquinas,
    IReadOnlyList<TrabalhoImpressao> Mesa,
    IReadOnlyList<TrabalhoImpressao> Trabalhos,
    IReadOnlyList<ProdutoImpressao> Produtos,
    IReadOnlyList<string> TiposManutencao);

public sealed record ConcluirImpressao(bool Sucesso, decimal Peso, string? Motivo, decimal Kwh);

public sealed record NovoTrabalho(string? MaquinaId, string? ProdutoId, decimal Peso, DateTimeOffset? Inicio, DateTimeOffset? Fim);

public sealed record LancarManutencao(string? Tipo, string? MaquinaId, decimal Valor);

public interface IImpressaoAdmin
{
    Task<ImpressaoResposta> ObterAsync(string? maquina, string? status, string? busca, CancellationToken cancelamento = default);

    Task<ResultadoAdmin> DefinirStatusAsync(string id, string? status, CancellationToken cancelamento = default);

    Task<ResultadoAdmin> ConcluirAsync(string id, ConcluirImpressao pedido, CancellationToken cancelamento = default);

    Task<ResultadoAdmin> CriarAsync(NovoTrabalho pedido, CancellationToken cancelamento = default);

    Task<ResultadoAdmin> CopiarTaxaAsync(CancellationToken cancelamento = default);

    Task<ResultadoAdmin> LancarManutencaoAsync(LancarManutencao pedido, CancellationToken cancelamento = default);
}
