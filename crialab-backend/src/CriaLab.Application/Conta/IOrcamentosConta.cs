namespace CriaLab.Application.Conta;

public sealed record OrcamentoConta(
    string Id,
    string ProdutoId,
    string Titulo,
    string Status,
    string Detalhes,
    decimal? Valor,
    DateTime CriadoEm);

public sealed record OrcamentosContaResposta(
    int Total,
    int Abertos,
    int Aceitos,
    int Recusados,
    string Filtro,
    IReadOnlyList<OrcamentoConta> Orcamentos);

public sealed record AlteracaoOrcamentoConta(bool Encontrado, string? Status, string? PedidoId);

public interface IOrcamentosConta
{
    Task<OrcamentosContaResposta> ListarAsync(string usuarioId, string? filtro, CancellationToken cancelamento = default);

    Task<AlteracaoOrcamentoConta> AceitarAsync(string usuarioId, string id, CancellationToken cancelamento = default);

    Task<AlteracaoOrcamentoConta> RecusarAsync(string usuarioId, string id, CancellationToken cancelamento = default);
}
