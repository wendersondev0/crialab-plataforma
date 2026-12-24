using CriaLab.Application.Admin;
using CriaLab.Domain.Calculos;
using CriaLab.Domain.Entidades;
using CriaLab.Domain.Status;
using Microsoft.EntityFrameworkCore;

namespace CriaLab.Infrastructure.Admin;

public sealed class ImpressaoAdmin(ContextoAplicacao db) : IImpressaoAdmin
{
    private const string InsumoBaixado = "PLA";
    private const decimal GramasPorKg = 1000m;
    private const string TituloAvulso = "Peça avulsa";

    private static readonly string[] StatusDaFila =
        [StatusImpressao.Imprimindo, StatusImpressao.Pausada, StatusImpressao.Erro, StatusImpressao.NaFila];

    public async Task<ImpressaoResposta> ObterAsync(string? maquina, string? status, string? busca, CancellationToken cancelamento = default)
    {
        var maquinas = await db.Maquinas.AsNoTracking().Where(x => x.ControlaHora).OrderBy(x => x.Nome).ToListAsync(cancelamento);
        var jobs = await db.ImpressaoJobs.AsNoTracking().Include(x => x.Maquina).OrderByDescending(x => x.Inicio).ToListAsync(cancelamento);
        var produtos = await db.Produtos.AsNoTracking().OrderBy(x => x.Titulo)
            .Select(x => new ProdutoImpressao(x.Id, x.Titulo))
            .ToListAsync(cancelamento);
        var choques = jobs.Where(x => ImpressaoCalculo.TemChoque(jobs, x)).Select(x => x.Id).ToHashSet();
        var concluidas = jobs.Where(x => x.Status == StatusImpressao.Concluida).ToList();
        var falhas = concluidas.Count(ImpressaoCalculo.Falhou);
        var agora = DateTime.UtcNow;
        TrabalhoImpressao Mapear(ImpressaoJob job) => Mapa(job, choques.Contains(job.Id), agora);

        return new ImpressaoResposta(
            jobs.Count,
            jobs.Count(x => x.Status == StatusImpressao.NaFila),
            jobs.Count(x => x.Status == StatusImpressao.Imprimindo),
            choques.Count,
            concluidas.Count,
            falhas,
            ImpressaoCalculo.TaxaDeFalha(falhas, concluidas.Count),
            concluidas.Sum(ImpressaoCalculo.Horas),
            concluidas.Sum(x => x.PesoReal > 0 ? x.PesoReal : x.PesoPrevisto),
            maquinas.Select(x => MapaMaquina(x, jobs.Where(job => job.MaquinaId == x.Id).ToList())).ToList(),
            jobs.Where(x => StatusDaFila.Contains(x.Status))
                .OrderBy(x => Array.IndexOf(StatusDaFila, x.Status)).ThenBy(x => x.Inicio)
                .Select(Mapear).ToList(),
            jobs.Where(x => Combina(x, maquina, status, busca)).Select(Mapear).ToList(),
            produtos,
            ImpressaoCalculo.TiposManutencao);
    }

    public async Task<ResultadoAdmin> DefinirStatusAsync(string id, string? status, CancellationToken cancelamento = default)
    {
        var novo = (status ?? "").Trim();
        if (novo != StatusImpressao.Cancelada && !StatusDaFila.Contains(novo))
            return ResultadoAdmin.Invalido("Status inválido.");
        var job = await db.ImpressaoJobs.FirstOrDefaultAsync(x => x.Id == id, cancelamento);
        if (job is null)
            return ResultadoAdmin.Ausente;
        if (job.Status == StatusImpressao.Concluida)
            return ResultadoAdmin.Invalido("Esse trabalho já foi concluído.");
        job.Status = novo;
        if (novo == StatusImpressao.Imprimindo)
            job.Inicio ??= DateTime.UtcNow;
        await db.SaveChangesAsync(cancelamento);
        return ResultadoAdmin.Feito;
    }

    public async Task<ResultadoAdmin> ConcluirAsync(string id, ConcluirImpressao pedido, CancellationToken cancelamento = default)
    {
        if (pedido.Peso < 0 || pedido.Kwh < 0)
            return ResultadoAdmin.Invalido("Peso e kWh não podem ser negativos.");
        var job = await db.ImpressaoJobs.FirstOrDefaultAsync(x => x.Id == id, cancelamento);
        if (job is null)
            return ResultadoAdmin.Ausente;
        if (ImpressaoCalculo.Encerrado(job.Status))
            return ResultadoAdmin.Invalido("Esse trabalho já foi encerrado.");

        job.Status = StatusImpressao.Concluida;
        job.Sucesso = pedido.Sucesso;
        job.PesoReal = pedido.Peso;
        job.Motivo = pedido.Sucesso ? "" : MotivoDaFalha(pedido.Motivo);
        job.Kwh = pedido.Kwh > 0 ? pedido.Kwh : job.Kwh;
        job.Fim ??= DateTime.UtcNow;
        await BaixarFilamentoAsync(pedido.Peso, cancelamento);
        if (pedido.Sucesso)
            await BaixarProdutoAsync(job.ProdutoId, cancelamento);
        await db.SaveChangesAsync(cancelamento);
        return ResultadoAdmin.Feito;
    }

    public async Task<ResultadoAdmin> CriarAsync(NovoTrabalho pedido, CancellationToken cancelamento = default)
    {
        if (pedido.Inicio is null || pedido.Fim is null || pedido.Fim <= pedido.Inicio)
            return ResultadoAdmin.Invalido("O fim precisa ser depois do início.");
        if (pedido.Peso < 0)
            return ResultadoAdmin.Invalido("O peso não pode ser negativo.");
        if (!await db.Maquinas.AnyAsync(x => x.Id == pedido.MaquinaId && x.ControlaHora, cancelamento))
            return ResultadoAdmin.Invalido("Escolha a máquina.");

        var produto = await db.Produtos.AsNoTracking().FirstOrDefaultAsync(x => x.Id == pedido.ProdutoId, cancelamento);
        db.ImpressaoJobs.Add(new ImpressaoJob
        {
            Id = "imp-" + Guid.NewGuid().ToString("N")[..8],
            Titulo = produto?.Titulo ?? TituloAvulso,
            MaquinaId = pedido.MaquinaId!,
            ProdutoId = produto?.Id ?? "",
            PesoPrevisto = pedido.Peso,
            Status = StatusImpressao.NaFila,
            Inicio = pedido.Inicio.Value.UtcDateTime,
            Fim = pedido.Fim.Value.UtcDateTime
        });
        await db.SaveChangesAsync(cancelamento);
        return ResultadoAdmin.Feito;
    }

    public async Task<ResultadoAdmin> CopiarTaxaAsync(CancellationToken cancelamento = default)
    {
        var configuracao = await db.ConfiguracoesLoja.FirstOrDefaultAsync(cancelamento);
        if (configuracao is null)
            return ResultadoAdmin.Ausente;
        var concluidas = db.ImpressaoJobs.Where(x => x.Status == StatusImpressao.Concluida);
        configuracao.TaxaFalha = ImpressaoCalculo.TaxaDeFalha(
            await concluidas.CountAsync(x => x.Sucesso == false, cancelamento),
            await concluidas.CountAsync(cancelamento));
        await db.SaveChangesAsync(cancelamento);
        return ResultadoAdmin.Feito;
    }

    public async Task<ResultadoAdmin> LancarManutencaoAsync(LancarManutencao pedido, CancellationToken cancelamento = default)
    {
        if (!ImpressaoCalculo.TiposManutencao.Contains(pedido.Tipo))
            return ResultadoAdmin.Invalido("Escolha o tipo de manutenção.");
        if (pedido.Valor < 0)
            return ResultadoAdmin.Invalido("O valor não pode ser negativo.");
        var maquina = await db.Maquinas.AsNoTracking().FirstOrDefaultAsync(x => x.Id == pedido.MaquinaId, cancelamento);
        var hoje = DateOnly.FromDateTime(DateTime.Today);
        db.LancamentosFinanceiros.Add(new LancamentoFinanceiro
        {
            Id = "lan-" + Guid.NewGuid().ToString("N")[..8],
            Data = hoje,
            Competencia = hoje.ToString("yyyy-MM"),
            Descricao = $"Manutenção {pedido.Tipo}" + (maquina is null ? "" : $" · {maquina.Nome}"),
            Categoria = "gastoFixo",
            Quantidade = 1,
            Valor = pedido.Valor,
            Origem = "manutencao"
        });
        await db.SaveChangesAsync(cancelamento);
        return ResultadoAdmin.Feito;
    }

    private static string MotivoDaFalha(string? motivo) => string.IsNullOrWhiteSpace(motivo) ? "Falha" : motivo.Trim();

    private async Task BaixarFilamentoAsync(decimal gramas, CancellationToken cancelamento)
    {
        var insumo = await db.EstoqueInsumos.FirstOrDefaultAsync(x => x.Nome == InsumoBaixado, cancelamento);
        if (insumo is not null && gramas > 0)
            insumo.Saldo = Math.Max(0, insumo.Saldo - gramas / GramasPorKg);
    }

    private async Task BaixarProdutoAsync(string produtoId, CancellationToken cancelamento)
    {
        var produto = await db.Produtos.FirstOrDefaultAsync(x => x.Id == produtoId, cancelamento);
        if (produto is { Estoque: > 0 })
            produto.Estoque -= 1;
    }

    private static bool Combina(ImpressaoJob job, string? maquina, string? status, string? busca)
    {
        if (!string.IsNullOrWhiteSpace(maquina) && job.MaquinaId != maquina)
            return false;
        if (!string.IsNullOrWhiteSpace(status) && job.Status != status)
            return false;
        var termo = (busca ?? "").Trim();
        return new[] { job.Titulo, job.Maquina?.Nome ?? "", job.Status }
            .Any(texto => texto.Contains(termo, StringComparison.OrdinalIgnoreCase));
    }

    private static MaquinaImpressao MapaMaquina(Maquina maquina, List<ImpressaoJob> jobs)
    {
        var concluidas = jobs.Where(x => x.Status == StatusImpressao.Concluida).ToList();
        var falhas = concluidas.Where(ImpressaoCalculo.Falhou).ToList();
        return new MaquinaImpressao(
            maquina.Id,
            maquina.Nome,
            ImpressaoCalculo.RotuloDaMaquina(jobs.Select(x => x.Status)),
            concluidas.Count - falhas.Count,
            falhas.Count,
            concluidas.Sum(ImpressaoCalculo.Horas),
            concluidas.Sum(x => Math.Max(0, x.PesoReal)),
            falhas.Select(x => x.Motivo).Where(x => x.Length > 0).ToList());
    }

    private static TrabalhoImpressao Mapa(ImpressaoJob job, bool choque, DateTime agora)
    {
        var (progresso, restante) = ImpressaoCalculo.Andamento(job, agora);
        return new TrabalhoImpressao(
            job.Id, job.Titulo, job.MaquinaId, job.Maquina?.Nome ?? "", job.ProdutoId, job.PesoPrevisto, job.PesoReal,
            job.Sucesso, job.Motivo, job.Kwh, job.Inicio, job.Fim, job.Status, choque, progresso, restante);
    }
}
