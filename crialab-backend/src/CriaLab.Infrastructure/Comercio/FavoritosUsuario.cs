using CriaLab.Application.Comercio;
using CriaLab.Domain.Entidades;
using Microsoft.EntityFrameworkCore;

namespace CriaLab.Infrastructure.Comercio;

public sealed class FavoritosUsuario(ContextoAplicacao db) : IFavoritosUsuario
{
    public Task<bool> ProdutoExisteAsync(string produtoId, CancellationToken cancelamento = default) =>
        db.Produtos.AsNoTracking().AnyAsync(x => x.Id == produtoId, cancelamento);

    public Task<bool> EstaAsync(string usuarioId, string produtoId, CancellationToken cancelamento = default) =>
        db.Favoritos.AsNoTracking().AnyAsync(x => x.UsuarioId == usuarioId && x.ProdutoId == produtoId, cancelamento);

    public async Task<bool> AlternarAsync(string usuarioId, string produtoId, CancellationToken cancelamento = default)
    {
        var favorito = await db.Favoritos.FirstOrDefaultAsync(
            x => x.UsuarioId == usuarioId && x.ProdutoId == produtoId,
            cancelamento);
        if (favorito != null)
        {
            db.Favoritos.Remove(favorito);
            await db.SaveChangesAsync(cancelamento);
            return false;
        }

        db.Favoritos.Add(new Favorito
        {
            UsuarioId = usuarioId,
            ProdutoId = produtoId,
            CriadoEm = DateTime.UtcNow
        });
        await db.SaveChangesAsync(cancelamento);
        return true;
    }

    public async Task<IReadOnlyList<FavoritoContaItem>> ListarDaContaAsync(string usuarioId, CancellationToken cancelamento = default)
    {
        var ids = await db.Favoritos.AsNoTracking()
            .Where(x => x.UsuarioId == usuarioId)
            .OrderByDescending(x => x.CriadoEm)
            .Select(x => x.ProdutoId)
            .ToListAsync(cancelamento);
        if (ids.Count == 0)
            return [];

        var produtos = await db.Produtos.AsNoTracking()
            .Include(x => x.Fotos)
            .Where(x => ids.Contains(x.Id))
            .ToListAsync(cancelamento);
        var porId = produtos.ToDictionary(x => x.Id, StringComparer.OrdinalIgnoreCase);
        var itens = new List<FavoritoContaItem>();
        foreach (var id in ids)
        {
            if (!porId.TryGetValue(id, out var produto))
                continue;
            var foto = produto.Fotos.OrderBy(f => f.Ordem).Select(f => f.Arquivo).FirstOrDefault();
            itens.Add(new FavoritoContaItem(produto.Id, produto.Titulo, produto.Preco, string.IsNullOrWhiteSpace(foto) ? null : foto));
        }

        return itens;
    }

    public async Task RemoverDaContaAsync(string usuarioId, string produtoId, CancellationToken cancelamento = default)
    {
        var favorito = await db.Favoritos.FirstOrDefaultAsync(
            x => x.UsuarioId == usuarioId && x.ProdutoId == produtoId,
            cancelamento);
        if (favorito is null)
            return;

        db.Favoritos.Remove(favorito);
        await db.SaveChangesAsync(cancelamento);
    }

    public async Task MesclarAsync(string usuarioId, IReadOnlyList<string>? ids, CancellationToken cancelamento = default)
    {
        if (ids is null || ids.Count == 0)
            return;

        var existentes = await db.Favoritos.AsNoTracking()
            .Where(x => x.UsuarioId == usuarioId)
            .Select(x => x.ProdutoId)
            .ToListAsync(cancelamento);
        var jaTem = existentes.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var novos = new List<Favorito>();
        foreach (var bruto in ids)
        {
            var id = bruto?.Trim();
            if (string.IsNullOrWhiteSpace(id) || jaTem.Contains(id))
                continue;
            if (!await db.Produtos.AnyAsync(x => x.Id == id, cancelamento))
                continue;
            novos.Add(new Favorito
            {
                UsuarioId = usuarioId,
                ProdutoId = id,
                CriadoEm = DateTime.UtcNow
            });
            jaTem.Add(id);
        }

        if (novos.Count == 0)
            return;

        db.Favoritos.AddRange(novos);
        await db.SaveChangesAsync(cancelamento);
    }
}
