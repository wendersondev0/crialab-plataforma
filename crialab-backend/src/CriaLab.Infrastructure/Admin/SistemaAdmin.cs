using CriaLab.Application.Admin;
using CriaLab.Domain.Calculos;
using CriaLab.Domain.Entidades;
using CriaLab.Domain.Status;
using Microsoft.EntityFrameworkCore;

namespace CriaLab.Infrastructure.Admin;

public sealed class SistemaAdmin(ContextoAplicacao db) : ISistemaAdmin
{
    private const string Publicado = "publicado";
    private const decimal Cem = 100m;
    private const decimal DescontoMaximo = 90;
    private const decimal TaxaFalhaMaxima = 50;
    private const decimal MargemMaxima = 95;
    private const int ParcelasMaximas = 12;
    private const int PacDiasPadrao = 5;
    private const int SedexDiasPadrao = 2;
    private const int EntregaLocalDiasPadrao = 1;
    private const decimal FreteGratisPadrao = 200;

    public async Task<PainelResposta> ObterPainelAsync(CancellationToken cancelamento = default)
    {
        var porModalidade = await db.Produtos.Where(x => x.Situacao == Publicado)
            .GroupBy(x => x.ModalidadeId)
            .Select(x => new { x.Key, Total = x.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Total, cancelamento);
        return new PainelResposta(
            porModalidade.GetValueOrDefault("pronta-entrega"),
            porModalidade.GetValueOrDefault("sob-demanda"),
            porModalidade.GetValueOrDefault("personalizado"),
            await db.MensagensContato.CountAsync(x => x.Status == "aberto", cancelamento));
    }

    public async Task<SistemaResposta> ObterAsync(CancellationToken cancelamento = default)
    {
        var loja = await db.LojaIdentidades.AsNoTracking().FirstOrDefaultAsync(cancelamento) ?? new LojaIdentidade();
        var config = await db.ConfiguracoesLoja.AsNoTracking().FirstOrDefaultAsync(cancelamento)
            ?? new ConfiguracaoLoja { Parcelas = 3, FreteGratisAPartir = FreteGratisPadrao, DescontoAVista = 0.05m };
        var cupomPausado = await db.Cupons.AsNoTracking().OrderBy(x => x.Id).Select(x => !x.Ativo).FirstOrDefaultAsync(cancelamento);

        return new SistemaResposta(
            new LojaAdmin(loja.Nome, loja.Cnpj, loja.Email, loja.Telefone, loja.Site, loja.Endereco, loja.Horario,
                loja.Whatsapp, loja.Instagram, loja.Tiktok, loja.Youtube, loja.Shopee, loja.MercadoLivre),
            new VendasAdmin(config.FreteGratisAPartir, EmPorcento(config.DescontoAVista), config.Parcelas,
                EmPorcento(config.TaxaFalha), config.FreteCanal, config.RepassarFrete),
            await db.FaixasCep.AsNoTracking().OrderBy(x => x.De)
                .Select(x => new FaixaCepAdmin(x.De, x.Ate, x.Pac, x.PacDias, x.Sedex, x.SedexDias,
                    x.EntregaLocal, x.EntregaLocalPreco, x.EntregaLocalDias, x.EntregaLocalDescricao))
                .ToListAsync(cancelamento),
            await db.TiposInsumoConfig.AsNoTracking().OrderBy(x => x.Ordem)
                .Select(x => new TipoInsumoAdmin(x.Id, x.Nome)).ToListAsync(cancelamento),
            await db.ParametrosCusto.AsNoTracking().OrderBy(x => x.Nome)
                .Select(x => new ParametroCustoAdmin(x.Id, x.Nome, x.Unidade, x.Preco, x.Travado)).ToListAsync(cancelamento),
            await db.MargensCanal.AsNoTracking().OrderBy(x => x.Nome)
                .Select(x => new MargemCanalAdmin(x.Id, x.Nome, Math.Round(x.Percentual * Cem, 1), x.Ativo)).ToListAsync(cancelamento),
            await db.Depoimentos.AsNoTracking().OrderBy(x => x.Autor)
                .Select(x => new PublicavelAdmin(x.Id, x.Autor, x.PodeAparecer)).ToListAsync(cancelamento),
            await db.Parceiros.AsNoTracking().OrderBy(x => x.Nome)
                .Select(x => new PublicavelAdmin(x.Id, x.Nome, x.PodeAparecer)).ToListAsync(cancelamento),
            Avisos(loja, cupomPausado));
    }

    public async Task<ResultadoAdmin> SalvarLojaAsync(LojaAdmin pedido, CancellationToken cancelamento = default)
    {
        if (string.IsNullOrWhiteSpace(pedido.Nome))
            return ResultadoAdmin.Invalido("Informe o nome da loja.");
        var loja = await db.LojaIdentidades.FirstOrDefaultAsync(cancelamento);
        if (loja is null)
        {
            loja = new LojaIdentidade();
            db.LojaIdentidades.Add(loja);
        }

        loja.Nome = Limpo(pedido.Nome);
        loja.Cnpj = Limpo(pedido.Cnpj);
        loja.Email = Limpo(pedido.Email);
        loja.Telefone = Limpo(pedido.Telefone);
        loja.Site = Limpo(pedido.Site);
        loja.Endereco = Limpo(pedido.Endereco);
        loja.Horario = Limpo(pedido.Horario);
        loja.Whatsapp = Limpo(pedido.Whatsapp);
        loja.Instagram = Limpo(pedido.Instagram);
        loja.Tiktok = Limpo(pedido.Tiktok);
        loja.Youtube = Limpo(pedido.Youtube);
        loja.Shopee = Limpo(pedido.Shopee);
        loja.MercadoLivre = Limpo(pedido.MercadoLivre);
        await db.SaveChangesAsync(cancelamento);
        return ResultadoAdmin.Feito;
    }

    public async Task<ResultadoAdmin> SalvarVendasAsync(VendasAdmin pedido, CancellationToken cancelamento = default)
    {
        if (pedido.FreteGratisAPartir < 0 || pedido.FreteCanal < 0)
            return ResultadoAdmin.Invalido("Os valores de frete não podem ser negativos.");
        var config = await db.ConfiguracoesLoja.FirstOrDefaultAsync(cancelamento);
        if (config is null)
        {
            config = new ConfiguracaoLoja();
            db.ConfiguracoesLoja.Add(config);
        }

        config.FreteGratisAPartir = pedido.FreteGratisAPartir;
        config.DescontoAVista = Math.Clamp(pedido.DescontoAVista, 0, DescontoMaximo) / Cem;
        config.Parcelas = Math.Clamp(pedido.Parcelas, 1, ParcelasMaximas);
        config.TaxaFalha = Math.Clamp(pedido.TaxaFalha, 0, TaxaFalhaMaxima) / Cem;
        config.FreteCanal = pedido.FreteCanal;
        config.RepassarFrete = pedido.RepassarFrete;
        await db.SaveChangesAsync(cancelamento);
        return ResultadoAdmin.Feito;
    }

    public async Task<ResultadoAdmin> SalvarFaixasAsync(IReadOnlyList<FaixaCepAdmin>? faixas, CancellationToken cancelamento = default)
    {
        if (faixas is null)
            return ResultadoAdmin.Invalido("Envie as faixas de CEP.");
        if (faixas.Any(x => x.De < 0 || x.Ate < x.De))
            return ResultadoAdmin.Invalido("Em cada faixa, o CEP final precisa ser igual ou maior que o inicial.");
        if (faixas.Any(x => x.Pac < 0 || x.Sedex < 0 || x.EntregaLocalPreco < 0))
            return ResultadoAdmin.Invalido("Os preços de frete não podem ser negativos.");

        db.FaixasCep.RemoveRange(await db.FaixasCep.ToListAsync(cancelamento));
        db.FaixasCep.AddRange(faixas.Select(NovaFaixa));
        await db.SaveChangesAsync(cancelamento);
        return ResultadoAdmin.Feito;
    }

    public async Task<CotacaoTeste> CotarAsync(string? cep, CancellationToken cancelamento = default)
    {
        var faixas = await db.FaixasCep.AsNoTracking().ToListAsync(cancelamento);
        var (erro, opcoes, _) = FreteCalculo.Cotar(cep, 0, faixas, decimal.MaxValue);
        return new CotacaoTeste(erro, opcoes.ToList());
    }

    public async Task<ResultadoAdmin> CriarTipoInsumoAsync(string? nome, CancellationToken cancelamento = default)
    {
        var limpo = Limpo(nome);
        if (limpo.Length == 0)
            return ResultadoAdmin.Invalido("Informe o nome do tipo.");
        if (await db.TiposInsumoConfig.AnyAsync(x => x.Nome.ToLower() == limpo.ToLower(), cancelamento))
            return ResultadoAdmin.Invalido("Esse tipo já está na lista.");
        var ultima = await db.TiposInsumoConfig.MaxAsync(x => (int?)x.Ordem, cancelamento) ?? -1;
        db.TiposInsumoConfig.Add(new TipoInsumoConfig { Nome = limpo, Ordem = ultima + 1 });
        await db.SaveChangesAsync(cancelamento);
        return ResultadoAdmin.Feito;
    }

    public async Task<ResultadoAdmin> RemoverTipoInsumoAsync(int id, CancellationToken cancelamento = default) =>
        Alterado(await db.TiposInsumoConfig.Where(x => x.Id == id).ExecuteDeleteAsync(cancelamento));

    public async Task<ResultadoAdmin> SalvarParametroAsync(string id, decimal preco, bool travado, CancellationToken cancelamento = default)
    {
        if (preco < 0)
            return ResultadoAdmin.Invalido("O preço não pode ser negativo.");
        return Alterado(await db.ParametrosCusto.Where(x => x.Id == id)
            .ExecuteUpdateAsync(x => x.SetProperty(p => p.Preco, preco).SetProperty(p => p.Travado, travado), cancelamento));
    }

    public async Task<ResultadoAdmin> SalvarMargemAsync(string id, decimal percentual, bool ativo, CancellationToken cancelamento = default)
    {
        var fracao = Math.Clamp(percentual, 0, MargemMaxima) / Cem;
        return Alterado(await db.MargensCanal.Where(x => x.Id == id)
            .ExecuteUpdateAsync(x => x.SetProperty(m => m.Percentual, fracao).SetProperty(m => m.Ativo, ativo), cancelamento));
    }

    private static ResultadoAdmin Alterado(int linhas) => linhas == 0 ? ResultadoAdmin.Ausente : ResultadoAdmin.Feito;

    private static string Limpo(string? texto) => (texto ?? "").Trim();

    private static decimal EmPorcento(decimal fracao) => Math.Round(fracao * Cem, 1);

    private static FaixaCep NovaFaixa(FaixaCepAdmin faixa) => new()
    {
        De = faixa.De,
        Ate = faixa.Ate,
        Pac = faixa.Pac,
        PacDias = faixa.PacDias <= 0 ? PacDiasPadrao : faixa.PacDias,
        Sedex = faixa.Sedex,
        SedexDias = faixa.SedexDias <= 0 ? SedexDiasPadrao : faixa.SedexDias,
        EntregaLocal = faixa.EntregaLocal,
        EntregaLocalPreco = faixa.EntregaLocalPreco,
        EntregaLocalDias = faixa.EntregaLocalDias <= 0 ? EntregaLocalDiasPadrao : faixa.EntregaLocalDias,
        EntregaLocalDescricao = faixa.EntregaLocal ? Limpo(faixa.EntregaLocalDescricao) : ""
    };

    private static List<string> Avisos(LojaIdentidade loja, bool cupomPausado)
    {
        var avisos = new List<string>();
        if (string.IsNullOrWhiteSpace(loja.Endereco))
            avisos.Add("Endereço da loja vazio (some do rodapé).");
        if (string.IsNullOrWhiteSpace(loja.Horario))
            avisos.Add("Horário vazio (some do rodapé).");
        if (cupomPausado)
            avisos.Add("Cupom pausado no Marketing.");
        return avisos;
    }
}
