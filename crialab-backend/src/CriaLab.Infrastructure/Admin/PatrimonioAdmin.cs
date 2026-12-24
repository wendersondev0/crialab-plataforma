using CriaLab.Application.Admin;
using CriaLab.Domain.Calculos;
using CriaLab.Domain.Entidades;
using CriaLab.Domain.Status;
using Microsoft.EntityFrameworkCore;

namespace CriaLab.Infrastructure.Admin;

public sealed class PatrimonioAdmin(ContextoAplicacao db) : IPatrimonioAdmin
{
    private const string AbaImpressoras = "impressoras";
    private const string AbaEquipamentos = "equipamentos";
    private const string AbaFilamentos = "filamentos";
    private const string AbaEmbalagens = "embalagens";
    private const string AbaInsumos = "insumos";
    private const string AbaCompras = "compras";
    private const string Investimento = "investimento";

    private static readonly string[] StatusPermitidos =
        [StatusMaquina.Ativa, StatusMaquina.Manutencao, StatusMaquina.Parada, StatusMaquina.Baixada];

    public async Task<PatrimonioResposta> ObterAsync(string? aba, string? busca, CancellationToken cancelamento = default)
    {
        var maquinas = await db.Maquinas.AsNoTracking().OrderBy(x => x.Nome).ToListAsync(cancelamento);
        var insumos = await db.EstoqueInsumos.AsNoTracking()
            .Include(x => x.Cores)
            .Include(x => x.Variantes)
            .OrderBy(x => x.Nome)
            .AsSplitQuery()
            .ToListAsync(cancelamento);
        var contagens = Contar(maquinas, insumos);
        if (aba == AbaCompras)
            return new PatrimonioResposta(contagens, [], [], await ComprasAsync(cancelamento), []);

        var termo = (busca ?? "").Trim();
        return new PatrimonioResposta(
            contagens,
            maquinas.Where(x => MaquinaNaAba(x, aba) && Combina(termo, x.Nome, x.Local, x.Marca, x.Modelo, PatrimonioCalculo.NomeCategoria(x.Categoria)))
                .Select(Mapa).ToList(),
            insumos.Where(x => InsumoNaAba(x, aba) && Combina(termo, TextosDe(x))).Select(Mapa).ToList(),
            [],
            await ReferenciasAsync(aba, cancelamento));
    }

    public async Task<ResultadoAdmin> DefinirStatusAsync(string id, string? status, CancellationToken cancelamento = default)
    {
        var novo = (status ?? "").Trim();
        if (!StatusPermitidos.Contains(novo))
            return ResultadoAdmin.Invalido("Status inválido.");
        var maquina = await db.Maquinas.FirstOrDefaultAsync(x => x.Id == id, cancelamento);
        if (maquina is null)
            return ResultadoAdmin.Ausente;
        maquina.Status = novo;
        await db.SaveChangesAsync(cancelamento);
        return ResultadoAdmin.Feito;
    }

    public Task<ResultadoAdmin> AjustarSaldoAsync(string id, decimal delta, CancellationToken cancelamento = default) =>
        AjustarAsync(id, insumo =>
        {
            if (insumo.Cores.Count > 0 || insumo.Variantes.Count > 0)
                return ResultadoAdmin.Invalido("Ajuste o saldo pela cor ou variante deste insumo.");
            insumo.Saldo = PatrimonioCalculo.Ajustar(insumo.Saldo, delta);
            return ResultadoAdmin.Feito;
        }, cancelamento);

    public Task<ResultadoAdmin> AjustarCorAsync(string id, string corId, decimal delta, CancellationToken cancelamento = default) =>
        AjustarAsync(id, insumo =>
        {
            var cor = insumo.Cores.FirstOrDefault(x => x.Id == corId);
            if (cor is null)
                return ResultadoAdmin.Ausente;
            cor.Saldo = PatrimonioCalculo.Ajustar(cor.Saldo, delta);
            return ResultadoAdmin.Feito;
        }, cancelamento);

    public Task<ResultadoAdmin> AjustarVarianteAsync(string id, string varianteId, decimal delta, CancellationToken cancelamento = default) =>
        AjustarAsync(id, insumo =>
        {
            var variante = insumo.Variantes.FirstOrDefault(x => x.Id == varianteId);
            if (variante is null)
                return ResultadoAdmin.Ausente;
            variante.Saldo = PatrimonioCalculo.Ajustar(variante.Saldo, delta);
            return ResultadoAdmin.Feito;
        }, cancelamento);

    private async Task<ResultadoAdmin> AjustarAsync(string id, Func<EstoqueInsumo, ResultadoAdmin> ajuste, CancellationToken cancelamento)
    {
        var insumo = await db.EstoqueInsumos.Include(x => x.Cores).Include(x => x.Variantes).AsSplitQuery()
            .FirstOrDefaultAsync(x => x.Id == id, cancelamento);
        if (insumo is null)
            return ResultadoAdmin.Ausente;
        var resultado = ajuste(insumo);
        if (resultado != ResultadoAdmin.Feito)
            return resultado;
        insumo.Saldo = PatrimonioCalculo.SaldoDe(insumo);
        await db.SaveChangesAsync(cancelamento);
        return resultado;
    }

    private static PatrimonioContagens Contar(List<Maquina> maquinas, List<EstoqueInsumo> insumos)
    {
        var impressoras = maquinas.Count(PatrimonioCalculo.EhImpressora);
        var filamentos = insumos.Count(x => x.Categoria == PatrimonioCalculo.Filamento);
        var embalagens = insumos.Count(x => x.Categoria == PatrimonioCalculo.Embalagem);
        return new PatrimonioContagens(
            maquinas.Count + insumos.Count,
            impressoras,
            filamentos,
            embalagens,
            insumos.Count - filamentos - embalagens,
            maquinas.Count - impressoras,
            insumos.Count(PatrimonioCalculo.AbaixoDoMinimo));
    }

    private static bool MaquinaNaAba(Maquina maquina, string? aba) => aba switch
    {
        AbaImpressoras => PatrimonioCalculo.EhImpressora(maquina),
        AbaEquipamentos => !PatrimonioCalculo.EhImpressora(maquina),
        AbaFilamentos or AbaEmbalagens or AbaInsumos => false,
        _ => true
    };

    private static bool InsumoNaAba(EstoqueInsumo insumo, string? aba) => aba switch
    {
        AbaImpressoras or AbaEquipamentos => false,
        AbaFilamentos => insumo.Categoria == PatrimonioCalculo.Filamento,
        AbaEmbalagens => insumo.Categoria == PatrimonioCalculo.Embalagem,
        AbaInsumos => insumo.Categoria is not (PatrimonioCalculo.Filamento or PatrimonioCalculo.Embalagem),
        _ => true
    };

    private static bool ReferenciaNaAba(RefInsumo referencia, string? aba) => aba switch
    {
        AbaImpressoras or AbaEquipamentos => false,
        AbaFilamentos => referencia.Grupo == "Filamento",
        AbaEmbalagens => referencia.Grupo == "Embalagem",
        AbaInsumos => referencia.Grupo is not ("Filamento" or "Embalagem"),
        _ => true
    };

    private static string[] TextosDe(EstoqueInsumo insumo) =>
    [
        insumo.Nome,
        insumo.Fornecedor,
        insumo.OrigemPlanilha,
        PatrimonioCalculo.NomeCategoria(insumo.Categoria),
        .. insumo.Cores.Select(x => x.Nome),
        .. insumo.Variantes.Select(x => x.Nome)
    ];

    private static bool Combina(string termo, params string[] textos) =>
        termo.Length == 0 || textos.Any(texto => texto.Contains(termo, StringComparison.OrdinalIgnoreCase));

    private async Task<IReadOnlyList<RefInsumo>> ReferenciasAsync(string? aba, CancellationToken cancelamento)
    {
        var lancamentos = await db.LancamentosFinanceiros.AsNoTracking().ToListAsync(cancelamento);
        var competencias = lancamentos.Select(x => x.Competencia).Distinct().ToList();
        return FinanceiroResumo.ReferenciasInsumos(lancamentos, null, competencias).Where(x => ReferenciaNaAba(x, aba)).ToList();
    }

    private async Task<IReadOnlyList<CompraPatrimonio>> ComprasAsync(CancellationToken cancelamento)
    {
        var investimentos = await db.LancamentosFinanceiros.AsNoTracking()
            .Where(x => x.Categoria == Investimento && !x.Estornado)
            .OrderByDescending(x => x.Data)
            .Select(x => new CompraPatrimonio(x.Descricao, x.Competencia, x.Valor))
            .ToListAsync(cancelamento);
        if (investimentos.Count > 0)
            return investimentos;
        return await db.Maquinas.AsNoTracking()
            .Where(x => x.CompraValor > 0)
            .OrderByDescending(x => x.AdquiridoEm)
            .Select(x => new CompraPatrimonio(x.Nome, x.CompraCompetencia, x.CompraValor))
            .ToListAsync(cancelamento);
    }

    private static MaquinaPatrimonio Mapa(Maquina x) => new(
        x.Id, x.Nome, PatrimonioCalculo.NomeCategoria(x.Categoria), x.Imagem, x.Marca, x.Modelo, x.Serial, x.Local,
        x.Status, x.Notas, x.Watts, x.AdquiridoEm, x.CompraCompetencia, x.CompraValor);

    private static InsumoPatrimonio Mapa(EstoqueInsumo x) => new(
        x.Id, x.Nome, PatrimonioCalculo.NomeCategoria(x.Categoria), x.Imagem, x.Unidade, x.Fornecedor,
        PatrimonioCalculo.SaldoDe(x), x.Minimo, PatrimonioCalculo.AbaixoDoMinimo(x),
        x.Cores.OrderBy(cor => cor.Nome).Select(cor => new ParteInsumo(cor.Id, cor.Nome, cor.Hex, cor.Saldo, x.Unidade)).ToList(),
        x.Variantes.OrderBy(v => v.Nome).Select(v => new ParteInsumo(v.Id, v.Nome, "", v.Saldo, v.Unidade)).ToList());
}
