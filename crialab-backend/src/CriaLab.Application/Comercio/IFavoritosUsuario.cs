namespace CriaLab.Application.Comercio;

public sealed record FavoritoContaItem(string Id, string Titulo, decimal Preco, string? Foto);

public interface IFavoritosUsuario
{
    Task<bool> ProdutoExisteAsync(string produtoId, CancellationToken cancelamento = default);

    Task<bool> EstaAsync(string usuarioId, string produtoId, CancellationToken cancelamento = default);

    Task<bool> AlternarAsync(string usuarioId, string produtoId, CancellationToken cancelamento = default);

    Task<IReadOnlyList<FavoritoContaItem>> ListarDaContaAsync(string usuarioId, CancellationToken cancelamento = default);

    Task RemoverDaContaAsync(string usuarioId, string produtoId, CancellationToken cancelamento = default);

    Task MesclarAsync(string usuarioId, IReadOnlyList<string>? ids, CancellationToken cancelamento = default);
}
