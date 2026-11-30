namespace CriaLab.Application.Admin;

public sealed record OsListaItem(string Id, string StatusPedido, string? StatusOs);

public sealed record OsItem(string Titulo, decimal PrecoUnitario, int Quantidade);

public sealed record OsDetalhe(
    string Id,
    string StatusPedido,
    string? StatusOs,
    bool InsumoBaixado,
    IReadOnlyList<OsItem> Itens);

public interface IOrdensServicoAdmin
{
    Task<IReadOnlyList<OsListaItem>> ListarAsync(CancellationToken cancelamento = default);

    Task<OsDetalhe?> ObterAsync(string id, CancellationToken cancelamento = default);

    Task<bool> AbrirAsync(string id, CancellationToken cancelamento = default);

    Task<bool> ConcluirAsync(string id, CancellationToken cancelamento = default);
}
