using CriaLab.Domain.Calculos;

namespace CriaLab.Application.Admin;

public sealed record FiltroFinanceiro(string? Periodo, string? Ano, string? Mes, string? Categoria, string? Q, string? Ordem);

public sealed record LancamentoAdmin(
    string Id, DateOnly? Data, string Competencia, string Descricao, string Categoria, string TipoInsumo,
    decimal Quantidade, decimal Valor, string Link, decimal? Kwh, string Origem);

public sealed record ContaAdmin(string Id, string Tipo, string Descricao, decimal Valor, DateOnly Vencimento, bool Baixada);

public sealed record MetaAdmin(decimal Valor, decimal Anterior, decimal Percentual, decimal Projecao, bool Batida);

public sealed record FilamentoAdmin(decimal MediaPla, decimal MedianaPla, decimal MediaPetg, decimal MedianaPetg);

public sealed record CategoriaFinanceira(string Id, string Titulo);

public sealed record FinanceiroResposta(
    string Periodo, string Ano, string Mes, string? MesAnterior, string? MesProximo,
    IReadOnlyList<string> Anos, IReadOnlyList<string> Meses,
    MesResumo Resumo, MesResumo? ResumoAnterior, IReadOnlyList<MesResumo> Historico,
    decimal APagar, decimal AReceber, MetaAdmin Meta, FilamentoAdmin Filamento,
    IReadOnlyList<RefInsumo> Referencias, IReadOnlyList<LancamentoAdmin> Caderno, IReadOnlyList<ContaAdmin> Contas,
    IReadOnlyList<CategoriaFinanceira> Categorias, IReadOnlyList<string> TiposInsumo);

public sealed record MesFinanceiroResposta(
    string Ano, string Mes, IReadOnlyList<string> Anos, IReadOnlyList<string> Meses, MesResumo Resumo,
    IReadOnlyList<LancamentoAdmin> Lancamentos, IReadOnlyList<CategoriaFinanceira> Categorias, IReadOnlyList<string> TiposInsumo);

public sealed record NovaConta(string? Tipo, string? Descricao, decimal Valor, DateOnly? Vencimento);

public sealed record NovoLancamento(
    string? Descricao, string? Categoria, string? TipoInsumo, decimal Quantidade, decimal Valor,
    DateOnly? Data, string? Competencia, string? Link);

public sealed record NovaCompra(string? Descricao, string? Tipo, decimal Quantidade, decimal Valor, string? Competencia);

public sealed record MaquinaEnergia(string Id, string Nome, decimal Watts, decimal EnergiaPorMinuto);

public sealed record FechamentoAdmin(string Id, string Competencia, decimal KwhTotal, decimal Tarifa, decimal Valor, string Notas);

public sealed record EnergiaResposta(decimal PrecoKwh, IReadOnlyList<MaquinaEnergia> Maquinas, IReadOnlyList<FechamentoAdmin> Historico);

public sealed record LinhaEnergia(string? MaquinaId, decimal Kwh, decimal Watts, decimal Custo, decimal EnergiaPorMinuto);

public sealed record ConciliacaoLado(decimal MedianaPla, decimal MedianaPetg, decimal Quantidade, decimal Receita, decimal Despesa);

public sealed record ConciliacaoResposta(IReadOnlyList<string> Meses, ConciliacaoLado Aba, ConciliacaoLado Historico);

public sealed record ArquivoCsv(byte[] Bytes, string Nome);

public interface IFinanceiroAdmin
{
    Task<FinanceiroResposta> ObterAsync(FiltroFinanceiro filtro, CancellationToken cancelamento = default);
    Task<ArquivoCsv> CsvAsync(FiltroFinanceiro filtro, CancellationToken cancelamento = default);
    Task<MesFinanceiroResposta> ObterMesAsync(FiltroFinanceiro filtro, CancellationToken cancelamento = default);
    Task<ConciliacaoResposta> ObterConciliacaoAsync(CancellationToken cancelamento = default);
    Task<ResultadoAdmin> CriarContaAsync(NovaConta pedido, CancellationToken cancelamento = default);
    Task<ResultadoAdmin> BaixarContaAsync(string id, CancellationToken cancelamento = default);
    Task<ResultadoAdmin> DefinirMetaAsync(string competencia, decimal valor, CancellationToken cancelamento = default);
    Task<ResultadoAdmin> LancarAsync(NovoLancamento pedido, string origem, CancellationToken cancelamento = default);
    Task<ResultadoAdmin> ComprarAsync(NovaCompra pedido, CancellationToken cancelamento = default);
    Task<ResultadoAdmin> EstornarAsync(string id, CancellationToken cancelamento = default);
}

public interface IEnergiaAdmin
{
    Task<EnergiaResposta> ObterAsync(CancellationToken cancelamento = default);
    Task<ResultadoAdmin> ConfirmarPrecoAsync(decimal preco, CancellationToken cancelamento = default);
    Task<ResultadoAdmin> FecharAsync(IReadOnlyList<LinhaEnergia>? linhas, CancellationToken cancelamento = default);
}
