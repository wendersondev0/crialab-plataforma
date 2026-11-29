namespace CriaLab.Application.Admin;

public sealed record ProdutoAdminItem(
    string Id,
    string Titulo,
    string ModalidadeId,
    string ModalidadeNome,
    string CategoriaNome,
    string CriadoEm,
    decimal Preco,
    int Estoque,
    int Vendas,
    string Situacao,
    string? Foto);

public sealed record ProdutosAdminResposta(
    int TotalTodos,
    int TotalPronta,
    int TotalDemanda,
    int TotalPers,
    int Quantidade,
    IReadOnlyList<ProdutoAdminItem> Produtos);

public interface IProdutosAdmin
{
    Task<ProdutosAdminResposta> ListarAsync(
        string? texto,
        string? modalidade,
        string? situacao,
        string? ordem,
        bool desc,
        CancellationToken cancelamento = default);

    Task<bool> DefinirSituacaoAsync(string id, string situacao, CancellationToken cancelamento = default);

    Task<string?> DuplicarAsync(string id, CancellationToken cancelamento = default);

    Task<bool?> ExcluirAsync(string id, CancellationToken cancelamento = default);
}
