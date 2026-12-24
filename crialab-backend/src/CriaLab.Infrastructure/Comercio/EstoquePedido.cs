using CriaLab.Domain.Calculos;
using CriaLab.Domain.Entidades;
using CriaLab.Domain.Status;
using Microsoft.EntityFrameworkCore;

namespace CriaLab.Infrastructure.Comercio;

public static class EstoquePedido
{
    public static async Task<IReadOnlyList<string>> BaixarAsync(ContextoAplicacao db, IEnumerable<PedidoItem> itens, CancellationToken cancelamento)
    {
        var erros = new List<string>();
        foreach (var item in itens.Where(item => !item.EstoqueBaixado).OrderBy(item => item.ProdutoId, StringComparer.Ordinal))
        {
            var produto = await db.Produtos.AsNoTracking()
                .Where(x => x.Id == item.ProdutoId)
                .Select(x => new { x.ModalidadeId, x.Titulo })
                .FirstOrDefaultAsync(cancelamento);
            if (produto is null || !DisponibilidadeCheckout.ControlaEstoque(produto.ModalidadeId))
                continue;

            var alterados = await db.Produtos
                .Where(x => x.Id == item.ProdutoId && x.Estoque >= item.Quantidade)
                .ExecuteUpdateAsync(x => x.SetProperty(p => p.Estoque, p => p.Estoque - item.Quantidade), cancelamento);
            if (alterados == 0)
            {
                var restante = await db.Produtos.Where(x => x.Id == item.ProdutoId).Select(x => x.Estoque).FirstAsync(cancelamento);
                erros.Add(DisponibilidadeCheckout.SemEstoque(produto.Titulo, restante));
                continue;
            }

            item.EstoqueBaixado = true;
        }

        return erros;
    }

    public static async Task<IReadOnlyList<string>> MudarStatusAsync(ContextoAplicacao db, Pedido pedido, string status, CancellationToken cancelamento)
    {
        await using var transacao = await db.Database.BeginTransactionAsync(cancelamento);
        var cancelando = status == StatusPedido.Cancelado && pedido.Status != StatusPedido.Cancelado;
        var reabrindo = status != StatusPedido.Cancelado && pedido.Status == StatusPedido.Cancelado;
        if (cancelando)
            await DevolverAsync(db, pedido.Itens, cancelamento);

        if (reabrindo)
        {
            var erros = await BaixarAsync(db, pedido.Itens, cancelamento);
            if (erros.Count > 0)
            {
                await transacao.RollbackAsync(cancelamento);
                return erros;
            }
        }

        pedido.Status = status;
        await db.SaveChangesAsync(cancelamento);
        await transacao.CommitAsync(cancelamento);
        return [];
    }

    private static async Task DevolverAsync(ContextoAplicacao db, IEnumerable<PedidoItem> itens, CancellationToken cancelamento)
    {
        foreach (var item in itens.Where(item => item.EstoqueBaixado).OrderBy(item => item.ProdutoId, StringComparer.Ordinal))
        {
            await db.Produtos
                .Where(x => x.Id == item.ProdutoId)
                .ExecuteUpdateAsync(x => x.SetProperty(p => p.Estoque, p => p.Estoque + item.Quantidade), cancelamento);
            item.EstoqueBaixado = false;
        }
    }
}
