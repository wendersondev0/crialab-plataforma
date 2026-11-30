using System.Text.Json;
using CriaLab.Application.Admin;
using CriaLab.Domain.Calculos;
using CriaLab.Domain.Entidades;
using Microsoft.EntityFrameworkCore;

namespace CriaLab.Infrastructure.Admin;

public sealed class OrcamentosInternosAdmin(ContextoAplicacao db) : IOrcamentosInternosAdmin
{
    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };

    public async Task<OrcamentosAdminLista> ListarAsync(CancellationToken cancelamento = default)
    {
        var internos = await db.OrcamentosInternos.AsNoTracking()
            .OrderByDescending(x => x.Id)
            .Select(x => new OrcamentoInternoListaItem(x.Id, x.Nome, x.Material, x.Minutos, x.PesoG, x.Enviado, x.MargemSite))
            .ToListAsync(cancelamento);
        var clientes = await db.OrcamentosCliente.AsNoTracking()
            .OrderByDescending(x => x.CriadoEm)
            .ToListAsync(cancelamento);
        return new OrcamentosAdminLista(
            internos,
            clientes.Select(x => new OrcamentoClienteListaItem(
                x.Id,
                x.Titulo,
                x.Status,
                x.Valor,
                x.CriadoEm.ToLocalTime().ToString("yyyy-MM-dd"),
                x.Detalhes)).ToList());
    }

    public async Task<string> CriarAsync(CancellationToken cancelamento = default)
    {
        var id = "orc-" + Guid.NewGuid().ToString("N")[..8];
        db.OrcamentosInternos.Add(new OrcamentoInterno
        {
            Id = id,
            Nome = "Novo orçamento",
            Material = "PLA",
            Minutos = 60,
            PesoG = 20,
            MargemSite = 0.4m,
            PrecoKg = 85,
            PrecoKgOrigem = "manual",
            EnergiaPorMinuto = 0.005m,
            Depreciacao = 0.02m,
            Manutencao = 0.01m,
            TaxaFalha = 0.05m
        });
        await db.SaveChangesAsync(cancelamento);
        return id;
    }

    public async Task<OrcamentoInternoEdicao?> ObterAsync(string id, CancellationToken cancelamento = default)
    {
        var orcamento = await db.OrcamentosInternos.AsNoTracking()
            .Include(x => x.Itens)
            .FirstOrDefaultAsync(x => x.Id == id, cancelamento);
        if (orcamento is null)
            return null;
        var calculo = await CalcularAsync(ParaSalvar(orcamento), cancelamento);
        return Mapa(orcamento, calculo);
    }

    public async Task<CalculoOrcamento> CalcularAsync(SalvarOrcamentoInterno pedido, CancellationToken cancelamento = default)
    {
        var desconto = Math.Clamp(pedido.DescontoPct, 0, 90) / 100m;
        var itens = (pedido.Itens ?? [])
            .Where(x => !string.IsNullOrWhiteSpace(x.Nome))
            .Select(x => new OrcamentoCalculoHelper.ItemEntrada { Quantidade = x.Quantidade, Preco = x.Preco });
        var conta = OrcamentoCalculoHelper.Orcar(
            pedido.PrecoKg,
            pedido.PesoG,
            pedido.LixoG,
            pedido.EnergiaPorMinuto,
            pedido.Depreciacao,
            pedido.Manutencao,
            pedido.Minutos,
            pedido.Servico,
            pedido.MargemSite,
            pedido.TaxaFalha,
            desconto,
            itens);
        var faixas = await db.FaixasMarketplace.AsNoTracking()
            .Where(x => x.Canal == "Shopee")
            .OrderBy(x => x.De)
            .ToListAsync(cancelamento);
        var shopee = OrcamentoCalculoHelper.PrecoCanal(conta.Original, faixas, pedido.FreteCanal);
        return new CalculoOrcamento(
            new CalculoContaOrcamento(
                conta.Filamento,
                conta.Tempo,
                conta.Parametros,
                conta.Custo,
                conta.Lucro,
                conta.Reserva,
                conta.Horas,
                conta.Dias,
                conta.Direto),
            new CalculoShopeeOrcamento(shopee.FaixasVazias, shopee.Preco, shopee.Liquido, shopee.Comissao, shopee.Aviso ?? ""));
    }

    public async Task<SalvarOrcamentoInternoResultado> SalvarAsync(string id, SalvarOrcamentoInterno pedido, CancellationToken cancelamento = default)
    {
        var existente = await db.OrcamentosInternos.Include(x => x.Itens).FirstOrDefaultAsync(x => x.Id == id, cancelamento);
        if (existente is null)
            return SalvarOrcamentoInternoResultado.NaoEncontrado;
        if (string.IsNullOrWhiteSpace(pedido.Nome))
            return SalvarOrcamentoInternoResultado.NomeVazio;

        existente.Nome = pedido.Nome.Trim();
        existente.Material = pedido.Material ?? "";
        existente.Minutos = pedido.Minutos;
        existente.PesoG = pedido.PesoG;
        existente.LixoG = pedido.LixoG;
        existente.Servico = pedido.Servico;
        existente.MargemSite = pedido.MargemSite;
        existente.PrecoKg = pedido.PrecoKg;
        existente.EnergiaPorMinuto = pedido.EnergiaPorMinuto;
        existente.Depreciacao = pedido.Depreciacao;
        existente.Manutencao = pedido.Manutencao;
        existente.TaxaFalha = pedido.TaxaFalha;
        existente.FreteCanal = pedido.FreteCanal;
        existente.Enviado = pedido.Enviado;
        existente.DescontosMarcadosJson = JsonSerializer.Serialize(new[] { Math.Clamp(pedido.DescontoPct, 0, 90) / 100m });

        db.OrcamentoItens.RemoveRange(existente.Itens);
        existente.Itens.Clear();
        foreach (var item in (pedido.Itens ?? []).Where(x => !string.IsNullOrWhiteSpace(x.Nome)))
        {
            existente.Itens.Add(new OrcamentoItem
            {
                OrcamentoInternoId = existente.Id,
                Nome = item.Nome.Trim(),
                Quantidade = item.Quantidade,
                Preco = item.Preco
            });
        }

        await db.SaveChangesAsync(cancelamento);
        return SalvarOrcamentoInternoResultado.Salvo;
    }

    private static SalvarOrcamentoInterno ParaSalvar(OrcamentoInterno orcamento) => new(
        orcamento.Nome,
        orcamento.Material,
        orcamento.Minutos,
        orcamento.PesoG,
        orcamento.LixoG,
        orcamento.PrecoKg,
        orcamento.EnergiaPorMinuto,
        orcamento.Depreciacao,
        orcamento.Manutencao,
        orcamento.Servico,
        orcamento.TaxaFalha,
        orcamento.MargemSite,
        DescontoPct(orcamento.DescontosMarcadosJson),
        orcamento.FreteCanal,
        orcamento.Enviado,
        orcamento.Itens.Select(x => new OrcamentoItemEdicao(x.Nome, x.Quantidade, x.Preco)).ToList());

    private static OrcamentoInternoEdicao Mapa(OrcamentoInterno orcamento, CalculoOrcamento calculo) => new(
        orcamento.Id,
        orcamento.Nome,
        orcamento.Material,
        orcamento.Minutos,
        orcamento.PesoG,
        orcamento.LixoG,
        orcamento.PrecoKg,
        orcamento.EnergiaPorMinuto,
        orcamento.Depreciacao,
        orcamento.Manutencao,
        orcamento.Servico,
        orcamento.TaxaFalha,
        orcamento.MargemSite,
        DescontoPct(orcamento.DescontosMarcadosJson),
        orcamento.FreteCanal,
        orcamento.Enviado,
        orcamento.Itens.Select(x => new OrcamentoItemEdicao(x.Nome, x.Quantidade, x.Preco)).ToList(),
        calculo);

    private static decimal DescontoPct(string? json)
    {
        try
        {
            var marcados = JsonSerializer.Deserialize<List<decimal>>(json ?? "[]", Json) ?? new();
            return Math.Round(marcados.FirstOrDefault() * 100m, 1);
        }
        catch (JsonException)
        {
            return 0;
        }
    }
}
