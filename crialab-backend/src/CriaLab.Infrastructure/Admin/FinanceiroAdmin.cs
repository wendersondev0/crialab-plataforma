using System.Globalization;
using System.Text;
using System.Text.Json;
using CriaLab.Application.Admin;
using CriaLab.Domain.Calculos;
using CriaLab.Domain.Entidades;
using CriaLab.Domain.Status;
using Microsoft.EntityFrameworkCore;

namespace CriaLab.Infrastructure.Admin;

public sealed class FinanceiroAdmin(ContextoAplicacao db) : IFinanceiroAdmin
{
    private const string PeriodoGeral = "geral";
    private const string PeriodoAno = "ano";
    private const string PeriodoMes = "mes";
    private const string Receita = "receita";
    private const string Filamento = "filamento";
    private const string OutroInsumo = "outroInsumo";
    private const string Pagar = "pagar";
    private const string Receber = "receber";
    private const string CampoDaMeta = "valor";
    private const int MesesDaConciliacao = 7;

    private static readonly IReadOnlyList<CategoriaFinanceira> Categorias =
        FinanceiroResumo.BlocosCaderno.Select(x => new CategoriaFinanceira(x.Id, x.Titulo)).ToList();

    public async Task<FinanceiroResposta> ObterAsync(FiltroFinanceiro filtro, CancellationToken cancelamento = default)
    {
        var todos = await db.LancamentosFinanceiros.AsNoTracking().ToListAsync(cancelamento);
        var contas = await db.ContasFinanceiras.AsNoTracking().OrderBy(x => x.Vencimento).ToListAsync(cancelamento);
        var janela = JanelaFinanceira.Montar(todos.Select(x => x.Competencia), filtro.Ano, filtro.Mes);
        var periodo = filtro.Periodo is PeriodoGeral or PeriodoAno ? filtro.Periodo : PeriodoMes;
        var recorte = Recorte(periodo, janela);
        IReadOnlyList<string> mesesDeReferencia = periodo switch
        {
            PeriodoGeral => janela.Todas,
            PeriodoAno => janela.Meses,
            _ => [janela.Mes]
        };
        var historico = periodo == PeriodoGeral ? janela.Anos : janela.Meses;
        var resumo = FinanceiroResumo.Resumir(todos, recorte);

        return new FinanceiroResposta(
            periodo, janela.Ano, janela.Mes, janela.Anterior, janela.Proximo, janela.Anos, janela.Meses,
            resumo,
            periodo == PeriodoMes && janela.Anterior is not null ? FinanceiroResumo.Resumir(todos, janela.Anterior) : null,
            historico.Select(x => FinanceiroResumo.Resumir(todos, x)).ToList(),
            contas.Where(x => x.Tipo == Pagar && !x.Baixada).Sum(x => x.Valor),
            contas.Where(x => x.Tipo == Receber && !x.Baixada).Sum(x => x.Valor),
            await MontarMetaAsync(todos, janela, cancelamento),
            new FilamentoAdmin(
                FinanceiroResumo.MediaFilamento(todos, recorte, "PLA").Media,
                FinanceiroResumo.MedianaKg(todos, "PLA", mesesDeReferencia),
                FinanceiroResumo.MediaFilamento(todos, recorte, "PETG").Media,
                FinanceiroResumo.MedianaKg(todos, "PETG", mesesDeReferencia)),
            FinanceiroResumo.ReferenciasInsumos(todos, recorte, mesesDeReferencia),
            Ordenar(FiltrarCaderno(FinanceiroResumo.Filtrar(todos, recorte), filtro), filtro.Ordem).Select(Mapa).ToList(),
            contas.Select(x => new ContaAdmin(x.Id, x.Tipo, x.Descricao, x.Valor, x.Vencimento, x.Baixada)).ToList(),
            Categorias,
            await TiposInsumoAsync(cancelamento));
    }

    public async Task<ArquivoCsv> CsvAsync(FiltroFinanceiro filtro, CancellationToken cancelamento = default)
    {
        var dados = await ObterAsync(filtro, cancelamento);
        var texto = new StringBuilder("id;data;competencia;descricao;categoria;tipo_insumo;quantidade;valor;origem\r\n");
        foreach (var item in dados.Caderno)
        {
            texto.AppendJoin(';',
                CampoCsv.Texto(item.Id),
                item.Data?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "",
                CampoCsv.Texto(item.Competencia),
                CampoCsv.Texto(item.Descricao),
                CampoCsv.Texto(FinanceiroResumo.NomeCategoria(item.Categoria)),
                CampoCsv.Texto(item.TipoInsumo),
                CampoCsv.Numero(item.Quantidade),
                CampoCsv.Numero(item.Valor),
                CampoCsv.Texto(item.Origem)).Append("\r\n");
        }

        var recorte = dados.Periodo switch
        {
            PeriodoGeral => PeriodoGeral,
            PeriodoAno => dados.Ano,
            _ => dados.Mes
        };
        return new ArquivoCsv([.. Encoding.UTF8.GetPreamble(), .. Encoding.UTF8.GetBytes(texto.ToString())], $"financeiro-{recorte}.csv");
    }

    public async Task<MesFinanceiroResposta> ObterMesAsync(FiltroFinanceiro filtro, CancellationToken cancelamento = default)
    {
        var todos = await db.LancamentosFinanceiros.AsNoTracking().ToListAsync(cancelamento);
        var janela = JanelaFinanceira.Montar(todos.Select(x => x.Competencia), filtro.Ano, filtro.Mes);
        return new MesFinanceiroResposta(
            janela.Ano, janela.Mes, janela.Anos, janela.Meses,
            FinanceiroResumo.Resumir(todos, janela.Mes),
            Ordenar(FiltrarCaderno(FinanceiroResumo.Filtrar(todos, janela.Mes), filtro), filtro.Ordem).Select(Mapa).ToList(),
            Categorias,
            await TiposInsumoAsync(cancelamento));
    }

    public async Task<ConciliacaoResposta> ObterConciliacaoAsync(CancellationToken cancelamento = default)
    {
        var lancamentos = await db.LancamentosFinanceiros.AsNoTracking().ToListAsync(cancelamento);
        var meses = lancamentos.Select(x => x.Competencia).Where(x => !string.IsNullOrWhiteSpace(x)).Distinct()
            .Order(StringComparer.Ordinal).Take(MesesDaConciliacao).ToList();
        if (meses.Count == 0)
            meses.Add(Competencia.De(Hoje()));
        var resumos = meses.Select(x => FinanceiroResumo.Resumir(lancamentos, x)).ToList();
        var lado = new ConciliacaoLado(
            FinanceiroResumo.MedianaKg(lancamentos, "PLA", meses),
            FinanceiroResumo.MedianaKg(lancamentos, "PETG", meses),
            resumos.Sum(x => x.Quantidade),
            resumos.Sum(x => x.Receita),
            resumos.Sum(x => x.DespesaOperacional + x.Investimento));
        return new ConciliacaoResposta(meses, lado, lado);
    }

    public async Task<ResultadoAdmin> CriarContaAsync(NovaConta pedido, CancellationToken cancelamento = default)
    {
        if (string.IsNullOrWhiteSpace(pedido.Descricao) || pedido.Valor <= 0)
            return ResultadoAdmin.Invalido("Informe a descrição e um valor maior que zero.");
        db.ContasFinanceiras.Add(new ContaFinanceira
        {
            Id = NovoId("conta"),
            Tipo = pedido.Tipo == Receber ? Receber : Pagar,
            Descricao = pedido.Descricao.Trim(),
            Valor = pedido.Valor,
            Vencimento = pedido.Vencimento ?? Hoje()
        });
        await db.SaveChangesAsync(cancelamento);
        return ResultadoAdmin.Feito;
    }

    public async Task<ResultadoAdmin> BaixarContaAsync(string id, CancellationToken cancelamento = default) =>
        await db.ContasFinanceiras.Where(x => x.Id == id).ExecuteUpdateAsync(x => x.SetProperty(c => c.Baixada, true), cancelamento) == 0
            ? ResultadoAdmin.Ausente
            : ResultadoAdmin.Feito;

    public async Task<ResultadoAdmin> DefinirMetaAsync(string competencia, decimal valor, CancellationToken cancelamento = default)
    {
        if (!Competencia.Valida(competencia))
            return ResultadoAdmin.Invalido("Informe o mês da meta.");
        if (valor < 0)
            return ResultadoAdmin.Invalido("A meta não pode ser negativa.");
        var meta = await db.MetasFinanceiras.FirstOrDefaultAsync(x => x.Chave == competencia, cancelamento);
        if (meta is null)
        {
            meta = new MetaFinanceira { Chave = competencia };
            db.MetasFinanceiras.Add(meta);
        }

        meta.ValorJson = JsonSerializer.Serialize(new Dictionary<string, decimal> { [CampoDaMeta] = valor });
        await db.SaveChangesAsync(cancelamento);
        return ResultadoAdmin.Feito;
    }

    public async Task<ResultadoAdmin> LancarAsync(NovoLancamento pedido, string origem, CancellationToken cancelamento = default)
    {
        if (string.IsNullOrWhiteSpace(pedido.Descricao) || pedido.Valor <= 0)
            return ResultadoAdmin.Invalido("Informe a descrição e um valor maior que zero.");
        if (!CompetenciaAceita(pedido.Competencia))
            return ResultadoAdmin.Invalido("Mês inválido.");
        if (!LinkAceito(pedido.Link))
            return ResultadoAdmin.Invalido("O link precisa começar com http:// ou https://.");
        var categoria = FinanceiroResumo.Categorias.Contains(pedido.Categoria) ? pedido.Categoria! : OutroInsumo;
        db.LancamentosFinanceiros.Add(new LancamentoFinanceiro
        {
            Id = NovoId("lan"),
            Data = pedido.Data ?? Hoje(),
            Competencia = CompetenciaOuAtual(pedido.Competencia),
            Descricao = pedido.Descricao.Trim(),
            Categoria = origem == OrigemLancamento.Balcao ? Receita : categoria,
            TipoInsumo = pedido.TipoInsumo?.Trim() ?? "",
            Quantidade = QuantidadeOuUma(pedido.Quantidade),
            Valor = pedido.Valor,
            Link = pedido.Link?.Trim() ?? "",
            Origem = origem
        });
        await db.SaveChangesAsync(cancelamento);
        return ResultadoAdmin.Feito;
    }

    public async Task<ResultadoAdmin> ComprarAsync(NovaCompra pedido, CancellationToken cancelamento = default)
    {
        if (string.IsNullOrWhiteSpace(pedido.Descricao) || pedido.Valor <= 0)
            return ResultadoAdmin.Invalido("Informe a descrição e um valor maior que zero.");
        if (!CompetenciaAceita(pedido.Competencia))
            return ResultadoAdmin.Invalido("Mês inválido.");
        var descricao = pedido.Descricao.Trim();
        var tipo = string.IsNullOrWhiteSpace(pedido.Tipo) ? descricao : pedido.Tipo.Trim();
        var quantidade = QuantidadeOuUma(pedido.Quantidade);
        db.LancamentosFinanceiros.Add(new LancamentoFinanceiro
        {
            Id = NovoId("lan"),
            Data = Hoje(),
            Competencia = CompetenciaOuAtual(pedido.Competencia),
            Descricao = descricao,
            Categoria = Filamento,
            TipoInsumo = tipo,
            Quantidade = quantidade,
            Valor = pedido.Valor,
            Origem = OrigemLancamento.Compra
        });
        var insumo = await db.EstoqueInsumos.FirstOrDefaultAsync(x => x.Nome.ToLower() == tipo.ToLower(), cancelamento);
        if (insumo is not null)
            insumo.Saldo += quantidade;
        await db.SaveChangesAsync(cancelamento);
        return ResultadoAdmin.Feito;
    }

    public async Task<ResultadoAdmin> EstornarAsync(string id, CancellationToken cancelamento = default) =>
        await db.LancamentosFinanceiros.Where(x => x.Id == id).ExecuteUpdateAsync(x => x.SetProperty(l => l.Estornado, true), cancelamento) == 0
            ? ResultadoAdmin.Ausente
            : ResultadoAdmin.Feito;

    private static string NovoId(string prefixo) => $"{prefixo}-{Guid.NewGuid().ToString("N")[..8]}";

    private static DateOnly Hoje() => DateOnly.FromDateTime(DateTime.Today);

    private static decimal QuantidadeOuUma(decimal quantidade) => quantidade <= 0 ? 1 : quantidade;

    private static bool CompetenciaAceita(string? competencia) => string.IsNullOrWhiteSpace(competencia) || Competencia.Valida(competencia);

    private static string CompetenciaOuAtual(string? competencia) =>
        string.IsNullOrWhiteSpace(competencia) ? Competencia.De(Hoje()) : competencia;

    private static bool LinkAceito(string? link) =>
        string.IsNullOrWhiteSpace(link)
        || (Uri.TryCreate(link.Trim(), UriKind.Absolute, out var endereco) && endereco.Scheme is "http" or "https");

    private static string? Recorte(string periodo, JanelaFinanceira janela) => periodo switch
    {
        PeriodoGeral => null,
        PeriodoAno => janela.Ano,
        _ => janela.Mes
    };

    private static IEnumerable<LancamentoFinanceiro> FiltrarCaderno(IEnumerable<LancamentoFinanceiro> lista, FiltroFinanceiro filtro)
    {
        if (!string.IsNullOrWhiteSpace(filtro.Categoria))
            lista = lista.Where(x => x.Categoria == filtro.Categoria);
        var termo = (filtro.Q ?? "").Trim();
        return lista.Where(x => new[] { x.Descricao, x.TipoInsumo, x.Link }
            .Any(texto => texto.Contains(termo, StringComparison.OrdinalIgnoreCase)));
    }

    private static IEnumerable<LancamentoFinanceiro> Ordenar(IEnumerable<LancamentoFinanceiro> lista, string? ordem) => ordem switch
    {
        "valor" => lista.OrderByDescending(x => x.Valor),
        "descricao" => lista.OrderBy(x => x.Descricao, StringComparer.CurrentCultureIgnoreCase),
        "dataAsc" => lista.OrderBy(x => x.Data).ThenBy(x => x.Id, StringComparer.Ordinal),
        _ => lista.OrderByDescending(x => x.Data).ThenByDescending(x => x.Id, StringComparer.Ordinal)
    };

    private static LancamentoAdmin Mapa(LancamentoFinanceiro x) =>
        new(x.Id, x.Data, x.Competencia, x.Descricao, x.Categoria, x.TipoInsumo, x.Quantidade, x.Valor, x.Link, x.Kwh, x.Origem);

    private async Task<MetaAdmin> MontarMetaAsync(List<LancamentoFinanceiro> todos, JanelaFinanceira janela, CancellationToken cancelamento)
    {
        var receita = FinanceiroResumo.Resumir(todos, janela.Mes).Receita;
        var meta = await MetaOuReceitaAnteriorAsync(todos, janela, janela.Mes, cancelamento);
        var anterior = janela.Anterior is null ? 0 : await MetaOuReceitaAnteriorAsync(todos, janela, janela.Anterior, cancelamento);
        return new MetaAdmin(
            meta,
            anterior,
            meta > 0 ? receita / meta * 100m : 0,
            receita / Hoje().Day * Competencia.DiasNoMes(janela.Mes),
            meta > 0 && receita >= meta);
    }

    private async Task<decimal> MetaOuReceitaAnteriorAsync(
        List<LancamentoFinanceiro> todos, JanelaFinanceira janela, string competencia, CancellationToken cancelamento)
    {
        var meta = await db.MetasFinanceiras.AsNoTracking().FirstOrDefaultAsync(x => x.Chave == competencia, cancelamento);
        var valor = LerMeta(meta);
        if (valor > 0)
            return valor;
        var anterior = janela.AnteriorA(competencia);
        return anterior is null ? 0 : FinanceiroResumo.Resumir(todos, anterior).Receita;
    }

    private static decimal LerMeta(MetaFinanceira? meta)
    {
        if (string.IsNullOrWhiteSpace(meta?.ValorJson))
            return 0;
        using var json = JsonDocument.Parse(meta.ValorJson);
        return json.RootElement.TryGetProperty(CampoDaMeta, out var valor) && valor.TryGetDecimal(out var lido) ? lido : 0;
    }

    private Task<List<string>> TiposInsumoAsync(CancellationToken cancelamento) =>
        db.TiposInsumoConfig.AsNoTracking().OrderBy(x => x.Ordem).Select(x => x.Nome).ToListAsync(cancelamento);
}
