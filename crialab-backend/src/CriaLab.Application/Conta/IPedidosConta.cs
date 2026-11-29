namespace CriaLab.Application.Conta;

public sealed record PedidoContaLinha(string Id, string Titulo, int Quantidade, decimal PrecoUnitario, decimal TotalLinha);

public sealed record PedidoConta(
    string Id,
    string Status,
    DateTime CriadoEm,
    string Forma,
    string Endereco,
    string Cep,
    string FreteNome,
    decimal FreteCobrado,
    decimal Total,
    IReadOnlyList<PedidoContaLinha> Itens);

public sealed record PedidosContaResposta(
    int Total,
    int Abertos,
    int Andamento,
    int Entregues,
    int Encerrados,
    string Filtro,
    IReadOnlyList<PedidoConta> Pedidos);

public sealed record AlteracaoPedidoConta(bool Encontrado, string? Status);

public interface IPedidosConta
{
    Task<PedidosContaResposta> ListarAsync(string usuarioId, string? filtro, CancellationToken cancelamento = default);

    Task<AlteracaoPedidoConta> AlterarAsync(string usuarioId, string id, string acao, CancellationToken cancelamento = default);
}
