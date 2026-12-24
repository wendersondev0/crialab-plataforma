using CriaLab.Application.Admin;
using CriaLab.Domain.Status;
using CriaLab.Infrastructure.Comercio;
using Microsoft.EntityFrameworkCore;

namespace CriaLab.Infrastructure.Admin;

public sealed class PedidosAdmin(ContextoAplicacao db) : IPedidosAdmin
{
    public async Task<PedidosAdminResposta> ListarAsync(CancellationToken cancelamento = default)
    {
        var repassar = await db.ConfiguracoesLoja.AsNoTracking()
            .Select(x => x.RepassarFrete)
            .FirstOrDefaultAsync(cancelamento);
        var pedidos = await db.Pedidos.AsNoTracking()
            .Include(x => x.Itens)
            .Include(x => x.Os)
            .OrderByDescending(x => x.CriadoEm)
            .ToListAsync(cancelamento);
        var itens = pedidos.Select(pedido => new PedidoAdminItem(
            pedido.Id,
            pedido.Status,
            pedido.CriadoEm,
            pedido.Forma,
            pedido.Cep,
            pedido.Total,
            repassar
                ? Math.Round(pedido.Total - pedido.FreteCobrado, 2, MidpointRounding.AwayFromZero)
                : pedido.Total,
            pedido.Nota,
            pedido.Os != null,
            pedido.Itens.Any(item => string.Equals(item.Tipo, "personalizado", StringComparison.OrdinalIgnoreCase)),
            pedido.Itens.Select(item => new PedidoAdminLinha(item.Titulo, item.Quantidade, item.CorEscolhida, item.TamanhoEscolhido, item.Detalhes)).ToList())).ToList();
        var orcamentos = await db.OrcamentosCliente.AsNoTracking()
            .Where(x => x.Status == StatusOrcamento.Aguardando || x.Status == StatusOrcamento.Respondido)
            .OrderByDescending(x => x.CriadoEm)
            .Select(x => new OrcamentoAdminItem(x.Id, x.Titulo, x.Status, x.Detalhes, x.Valor))
            .ToListAsync(cancelamento);
        return new PedidosAdminResposta(repassar, itens, orcamentos);
    }

    public async Task<bool> ResponderOrcamentoAsync(string id, decimal valor, CancellationToken cancelamento = default)
    {
        var orcamento = await db.OrcamentosCliente.FirstOrDefaultAsync(x => x.Id == id, cancelamento);
        if (orcamento is null)
            return false;
        orcamento.Valor = valor;
        orcamento.Status = StatusOrcamento.Respondido;
        await db.SaveChangesAsync(cancelamento);
        return true;
    }

    public async Task<AlteracaoStatusAdmin> DefinirStatusAsync(string id, string? status, CancellationToken cancelamento = default)
    {
        var texto = status?.Trim() ?? "";
        if (!StatusPedido.Todos.Contains(texto))
            return new AlteracaoStatusAdmin(true, ["Status inválido."]);
        var pedido = await db.Pedidos.Include(x => x.Itens).FirstOrDefaultAsync(x => x.Id == id, cancelamento);
        if (pedido is null)
            return new AlteracaoStatusAdmin(false, []);
        return new AlteracaoStatusAdmin(true, await EstoquePedido.MudarStatusAsync(db, pedido, texto, cancelamento));
    }

    public async Task<bool> GravarNotaAsync(string id, string? nota, CancellationToken cancelamento = default)
    {
        var pedido = await db.Pedidos.FirstOrDefaultAsync(x => x.Id == id, cancelamento);
        if (pedido is null)
            return false;
        pedido.Nota = nota?.Trim() ?? "";
        await db.SaveChangesAsync(cancelamento);
        return true;
    }
}
