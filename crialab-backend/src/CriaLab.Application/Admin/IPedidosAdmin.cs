namespace CriaLab.Application.Admin;

public sealed record PedidoAdminLinha(string Titulo, int Quantidade);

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

public sealed record PedidosAdminResposta(bool RepassarFrete, IReadOnlyList<PedidoAdminItem> Pedidos);

public interface IPedidosAdmin
{
    Task<PedidosAdminResposta> ListarAsync(CancellationToken cancelamento = default);

    Task<bool?> DefinirStatusAsync(string id, string? status, CancellationToken cancelamento = default);

    Task<bool> GravarNotaAsync(string id, string? nota, CancellationToken cancelamento = default);
}
