using CriaLab.Application.Conta;
using CriaLab.Domain.Calculos;
using CriaLab.Infrastructure.Comercio;
using Microsoft.EntityFrameworkCore;

namespace CriaLab.Infrastructure.Conta;

public sealed class PedidosContaLoja(ContextoAplicacao db) : IPedidosConta
{
    public async Task<PedidosContaResposta> ListarAsync(string usuarioId, string? filtro, CancellationToken cancelamento = default)
    {
        var normal = PedidosConta.NormalizarFiltro(filtro);
        var todos = await db.Pedidos.AsNoTracking()
            .Include(x => x.Itens)
            .Where(x => x.UsuarioId == usuarioId)
            .OrderByDescending(x => x.CriadoEm)
            .ToListAsync(cancelamento);

        var visiveis = todos.Where(x => PedidosConta.EntraNoFiltro(x.Status, normal)).Select(Mapa).ToList();
        return new PedidosContaResposta(
            todos.Count,
            todos.Count(x => PedidosConta.Aberto(x.Status)),
            todos.Count(x => PedidosConta.EntraNoFiltro(x.Status, "andamento")),
            todos.Count(x => PedidosConta.EntraNoFiltro(x.Status, "entregues")),
            todos.Count(x => PedidosConta.EntraNoFiltro(x.Status, "encerrados")),
            normal,
            visiveis);
    }

    public async Task<AlteracaoPedidoConta> AlterarAsync(string usuarioId, string id, string acao, CancellationToken cancelamento = default)
    {
        var pedido = await db.Pedidos.Include(x => x.Itens).FirstOrDefaultAsync(x => x.Id == id && x.UsuarioId == usuarioId, cancelamento);
        if (pedido is null)
            return new AlteracaoPedidoConta(false, null);

        var proximo = PedidosConta.Proximo(pedido.Status, acao);
        if (proximo is null)
            return new AlteracaoPedidoConta(true, null);

        await EstoquePedido.MudarStatusAsync(db, pedido, proximo, cancelamento);
        return new AlteracaoPedidoConta(true, proximo);
    }

    private static PedidoConta Mapa(Domain.Entidades.Pedido pedido) => new(
        pedido.Id,
        pedido.Status,
        pedido.CriadoEm,
        pedido.Forma,
        pedido.Endereco,
        pedido.Cep,
        pedido.FreteNome,
        pedido.FreteCobrado,
        pedido.Total,
        pedido.Itens.Select(item => new PedidoContaLinha(
            item.Id,
            item.Titulo,
            item.Quantidade,
            item.PrecoUnitario,
            Math.Round(item.PrecoUnitario * item.Quantidade, 2, MidpointRounding.AwayFromZero))).ToList());
}
