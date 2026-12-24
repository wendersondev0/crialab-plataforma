namespace CriaLab.Application.Admin;

public sealed record PedidoAdminLinha(string Titulo, int Quantidade, string? Cor, string? Tamanho, string Detalhes);

public sealed record AlteracaoStatusAdmin(bool Encontrado, IReadOnlyList<string> Erros);

public sealed record PedidoAdminItem(
    string Id,
    string Status,
    DateTime CriadoEm,
    string Forma,
    string Cep,
    decimal Total,
    decimal Liquido,
    string Nota,
    bool TemOs,
    bool TemPersonalizado,
    IReadOnlyList<PedidoAdminLinha> Itens);

public sealed record OrcamentoAdminItem(string Id, string Titulo, string Status, string Detalhes, decimal? Valor);

public sealed record PedidosAdminResposta(
    bool RepassarFrete,
    IReadOnlyList<PedidoAdminItem> Pedidos,
    IReadOnlyList<OrcamentoAdminItem> Orcamentos);

public interface IPedidosAdmin
{
    Task<PedidosAdminResposta> ListarAsync(CancellationToken cancelamento = default);

    Task<AlteracaoStatusAdmin> DefinirStatusAsync(string id, string? status, CancellationToken cancelamento = default);

    Task<bool> GravarNotaAsync(string id, string? nota, CancellationToken cancelamento = default);

    Task<bool> ResponderOrcamentoAsync(string id, decimal valor, CancellationToken cancelamento = default);
}
