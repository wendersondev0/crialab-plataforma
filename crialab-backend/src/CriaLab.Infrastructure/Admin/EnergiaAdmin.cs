using CriaLab.Application.Admin;
using CriaLab.Domain.Calculos;
using CriaLab.Domain.Entidades;
using CriaLab.Domain.Status;
using Microsoft.EntityFrameworkCore;

namespace CriaLab.Infrastructure.Admin;

public sealed class EnergiaAdmin(ContextoAplicacao db) : IEnergiaAdmin
{
    private const decimal PrecoKwhPadrao = 0.9m;
    private const int FechamentosNoHistorico = 12;
    private const decimal WattsPorKw = 1000m;
    private const decimal MinutosPorHora = 60m;

    public async Task<EnergiaResposta> ObterAsync(CancellationToken cancelamento = default)
    {
        var maquinas = await db.Maquinas.AsNoTracking().Where(x => x.ControlaHora).OrderBy(x => x.Nome)
            .Select(x => new MaquinaEnergia(x.Id, x.Nome, x.Watts, x.EnergiaPorMinuto))
            .ToListAsync(cancelamento);
        var historico = await db.FechamentosEnergia.AsNoTracking().OrderByDescending(x => x.Competencia).Take(FechamentosNoHistorico)
            .Select(x => new FechamentoAdmin(x.Id, x.Competencia, x.KwhTotal, x.Tarifa, x.Valor, x.Notas))
            .ToListAsync(cancelamento);
        return new EnergiaResposta(await PrecoAtualAsync(cancelamento), maquinas, historico);
    }

    public async Task<ResultadoAdmin> ConfirmarPrecoAsync(decimal preco, CancellationToken cancelamento = default)
    {
        if (preco <= 0)
            return ResultadoAdmin.Invalido("Informe o preço do kWh.");
        return await db.ConfiguracoesLoja.ExecuteUpdateAsync(x => x.SetProperty(c => c.PrecoKwhAtual, preco), cancelamento) == 0
            ? ResultadoAdmin.Ausente
            : ResultadoAdmin.Feito;
    }

    public async Task<ResultadoAdmin> FecharAsync(IReadOnlyList<LinhaEnergia>? linhas, CancellationToken cancelamento = default)
    {
        if (linhas is null || linhas.Count == 0)
            return ResultadoAdmin.Invalido("Informe o consumo das máquinas.");
        if (linhas.Any(x => x.Kwh < 0 || x.Watts < 0 || x.Custo < 0 || x.EnergiaPorMinuto < 0))
            return ResultadoAdmin.Invalido("Os valores não podem ser negativos.");

        var preco = await PrecoAtualAsync(cancelamento);
        var hoje = DateOnly.FromDateTime(DateTime.Today);
        var maquinas = await db.Maquinas.ToDictionaryAsync(x => x.Id, cancelamento);
        var validas = linhas.Where(x => maquinas.ContainsKey(x.MaquinaId ?? "")).ToList();
        foreach (var linha in validas)
        {
            var maquina = maquinas[linha.MaquinaId!];
            maquina.Watts = linha.Watts;
            maquina.EnergiaPorMinuto = linha.EnergiaPorMinuto > 0 ? linha.EnergiaPorMinuto : linha.Watts / WattsPorKw * preco / MinutosPorHora;
            if (Custo(linha, preco) > 0)
                db.LancamentosFinanceiros.Add(Lancamento(maquina, linha, preco, hoje));
        }

        db.FechamentosEnergia.Add(new FechamentoEnergia
        {
            Id = $"energia-{Guid.NewGuid().ToString("N")[..8]}",
            Competencia = Competencia.De(hoje),
            KwhTotal = validas.Sum(x => x.Kwh),
            Tarifa = preco,
            Valor = validas.Sum(x => Custo(x, preco)),
            Notas = "Fechamento admin"
        });
        await db.SaveChangesAsync(cancelamento);
        return ResultadoAdmin.Feito;
    }

    private static decimal Custo(LinhaEnergia linha, decimal preco) => linha.Custo > 0 ? linha.Custo : linha.Kwh * preco;

    private static LancamentoFinanceiro Lancamento(Maquina maquina, LinhaEnergia linha, decimal preco, DateOnly data) => new()
    {
        Id = $"lan-{Guid.NewGuid().ToString("N")[..8]}",
        Data = data,
        Competencia = Competencia.De(data),
        Descricao = $"Energia {maquina.Nome}",
        Categoria = "energia",
        Quantidade = 1,
        Valor = Custo(linha, preco),
        Kwh = linha.Kwh,
        Tarifa = preco,
        Origem = OrigemLancamento.Fechamento
    };

    private async Task<decimal> PrecoAtualAsync(CancellationToken cancelamento)
    {
        var preco = await db.ConfiguracoesLoja.AsNoTracking().Select(x => x.PrecoKwhAtual).FirstOrDefaultAsync(cancelamento);
        return preco > 0 ? preco : PrecoKwhPadrao;
    }
}
