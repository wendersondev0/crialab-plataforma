using CriaLab.Application.Conta;
using CriaLab.Domain.Calculos;
using CriaLab.Domain.Entidades;
using CriaLab.Domain.Status;
using Microsoft.EntityFrameworkCore;

namespace CriaLab.Infrastructure.Conta;

public sealed class OrcamentosContaLoja(ContextoAplicacao db) : IOrcamentosConta
{
    public async Task<OrcamentosContaResposta> ListarAsync(string usuarioId, string? filtro, CancellationToken cancelamento = default)
    {
        var normal = OrcamentosConta.NormalizarFiltro(filtro);
        var todos = await db.OrcamentosCliente.AsNoTracking()
            .Where(x => x.UsuarioId == usuarioId)
            .OrderByDescending(x => x.CriadoEm)
            .ToListAsync(cancelamento);
        var visiveis = todos.Where(x => OrcamentosConta.EntraNoFiltro(x.Status, normal)).Select(Mapa).ToList();
        return new OrcamentosContaResposta(
            todos.Count,
            todos.Count(x => OrcamentosConta.Aberto(x.Status)),
            todos.Count(x => x.Status == StatusOrcamento.Aceito),
            todos.Count(x => x.Status == StatusOrcamento.Recusado),
            normal,
            visiveis);
    }

    public async Task<AlteracaoOrcamentoConta> AceitarAsync(string usuarioId, string id, CancellationToken cancelamento = default)
    {
        var orcamento = await db.OrcamentosCliente.FirstOrDefaultAsync(x => x.Id == id && x.UsuarioId == usuarioId, cancelamento);
        if (orcamento is null)
            return new AlteracaoOrcamentoConta(false, null, null);
        if (!OrcamentosConta.PodeAceitar(orcamento.Status, orcamento.Valor))
            return new AlteracaoOrcamentoConta(true, null, null);

        var pedidoId = "ped-" + Guid.NewGuid().ToString("N")[..8];
        var valor = orcamento.Valor!.Value;
        orcamento.Status = StatusOrcamento.Aceito;
        db.Pedidos.Add(new Pedido
        {
            Id = pedidoId,
            UsuarioId = usuarioId,
            Status = StatusPedido.AguardandoPagamento,
            CriadoEm = DateTime.UtcNow,
            Subtotal = valor,
            Total = valor,
            Forma = "orcamento",
            Endereco = "A confirmar",
            Nota = "Gerado do orçamento " + orcamento.Id,
            Itens =
            [
                new PedidoItem
                {
                    Id = Guid.NewGuid().ToString("N"),
                    PedidoId = pedidoId,
                    ProdutoId = orcamento.ProdutoId,
                    Titulo = orcamento.Titulo,
                    Tipo = "personalizado",
                    Fisico = true,
                    Quantidade = 1,
                    PrecoUnitario = valor
                }
            ]
        });
        await db.SaveChangesAsync(cancelamento);
        return new AlteracaoOrcamentoConta(true, orcamento.Status, pedidoId);
    }

    public async Task<AlteracaoOrcamentoConta> RecusarAsync(string usuarioId, string id, CancellationToken cancelamento = default)
    {
        var orcamento = await db.OrcamentosCliente.FirstOrDefaultAsync(x => x.Id == id && x.UsuarioId == usuarioId, cancelamento);
        if (orcamento is null)
            return new AlteracaoOrcamentoConta(false, null, null);
        if (!OrcamentosConta.PodeRecusar(orcamento.Status))
            return new AlteracaoOrcamentoConta(true, null, null);

        orcamento.Status = StatusOrcamento.Recusado;
        await db.SaveChangesAsync(cancelamento);
        return new AlteracaoOrcamentoConta(true, orcamento.Status, null);
    }

    private static OrcamentoConta Mapa(OrcamentoCliente orcamento) => new(
        orcamento.Id,
        orcamento.ProdutoId,
        orcamento.Titulo,
        orcamento.Status,
        orcamento.Detalhes,
        orcamento.Valor,
        orcamento.CriadoEm);
}
