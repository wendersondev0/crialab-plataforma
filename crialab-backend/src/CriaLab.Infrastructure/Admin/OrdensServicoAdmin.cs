using CriaLab.Application.Admin;
using CriaLab.Domain.Entidades;
using CriaLab.Domain.Status;
using Microsoft.EntityFrameworkCore;

namespace CriaLab.Infrastructure.Admin;

public sealed class OrdensServicoAdmin(ContextoAplicacao db) : IOrdensServicoAdmin
{
    public async Task<IReadOnlyList<OsListaItem>> ListarAsync(CancellationToken cancelamento = default)
    {
        var pedidos = await db.Pedidos.AsNoTracking()
            .Include(x => x.Itens)
            .Include(x => x.Os)
            .Where(x => x.Os != null || x.Itens.Any(item => item.Tipo == "personalizado"))
            .OrderByDescending(x => x.CriadoEm)
            .ToListAsync(cancelamento);
        return pedidos.Select(x => new OsListaItem(x.Id, x.Status, x.Os?.Status)).ToList();
    }

    public async Task<OsDetalhe?> ObterAsync(string id, CancellationToken cancelamento = default)
    {
        var pedido = await db.Pedidos.AsNoTracking()
            .Include(x => x.Itens)
            .Include(x => x.Os)
            .FirstOrDefaultAsync(x => x.Id == id, cancelamento);
        return pedido is null ? null : Mapa(pedido);
    }

    public async Task<bool> AbrirAsync(string id, CancellationToken cancelamento = default)
    {
        var pedido = await db.Pedidos.Include(x => x.Os).FirstOrDefaultAsync(x => x.Id == id, cancelamento);
        if (pedido is null)
            return false;
        if (pedido.Os != null)
            return true;

        db.PedidoOrdensServico.Add(new PedidoOs
        {
            PedidoId = id,
            Status = StatusOs.Aguardando,
            InsumoBaixado = false
        });
        await db.SaveChangesAsync(cancelamento);
        return true;
    }

    public async Task<bool> ConcluirAsync(string id, CancellationToken cancelamento = default)
    {
        var pedido = await db.Pedidos.Include(x => x.Os).FirstOrDefaultAsync(x => x.Id == id, cancelamento);
        if (pedido is null)
            return false;

        var jaBaixado = pedido.Os?.InsumoBaixado == true;
        pedido.Status = StatusPedido.Entregue;
        if (pedido.Os is null)
        {
            db.PedidoOrdensServico.Add(new PedidoOs
            {
                PedidoId = id,
                Status = StatusOs.Concluida,
                InsumoBaixado = true
            });
        }
        else
        {
            pedido.Os.Status = StatusOs.Concluida;
            pedido.Os.InsumoBaixado = true;
        }

        var insumo = jaBaixado ? null : await db.EstoqueInsumos.OrderBy(x => x.Id).FirstOrDefaultAsync(cancelamento);
        if (insumo != null)
            insumo.Saldo = Math.Max(0, insumo.Saldo - 0.05m);

        await db.SaveChangesAsync(cancelamento);
        return true;
    }

    private static OsDetalhe Mapa(Pedido pedido) => new(
        pedido.Id,
        pedido.Status,
        pedido.Os?.Status,
        pedido.Os?.InsumoBaixado == true,
        pedido.Itens.Select(item => new OsItem(item.Titulo, item.PrecoUnitario, item.Quantidade)).ToList());
}
