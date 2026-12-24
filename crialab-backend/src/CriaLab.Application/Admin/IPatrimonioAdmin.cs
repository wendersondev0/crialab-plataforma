using CriaLab.Domain.Calculos;

namespace CriaLab.Application.Admin;

public sealed record MaquinaPatrimonio(
    string Id,
    string Nome,
    string Categoria,
    string Imagem,
    string Marca,
    string Modelo,
    string Serial,
    string Local,
    string Status,
    string Notas,
    decimal Watts,
    DateOnly? AdquiridoEm,
    string CompraCompetencia,
    decimal CompraValor);

public sealed record ParteInsumo(string Id, string Nome, string Hex, decimal Saldo, string Unidade);

public sealed record InsumoPatrimonio(
    string Id,
    string Nome,
    string Categoria,
    string Imagem,
    string Unidade,
    string Fornecedor,
    decimal Saldo,
    decimal Minimo,
    bool Alerta,
    IReadOnlyList<ParteInsumo> Cores,
    IReadOnlyList<ParteInsumo> Variantes);

public sealed record CompraPatrimonio(string Descricao, string Competencia, decimal Valor);

public sealed record PatrimonioContagens(
    int Tudo,
    int Impressoras,
    int Filamentos,
    int Embalagens,
    int Insumos,
    int Equipamentos,
    int Alertas);

public sealed record PatrimonioResposta(
    PatrimonioContagens Contagens,
    IReadOnlyList<MaquinaPatrimonio> Maquinas,
    IReadOnlyList<InsumoPatrimonio> Insumos,
    IReadOnlyList<CompraPatrimonio> Compras,
    IReadOnlyList<RefInsumo> Referencias);

public interface IPatrimonioAdmin
{
    Task<PatrimonioResposta> ObterAsync(string? aba, string? busca, CancellationToken cancelamento = default);

    Task<ResultadoAdmin> DefinirStatusAsync(string id, string? status, CancellationToken cancelamento = default);

    Task<ResultadoAdmin> AjustarSaldoAsync(string id, decimal delta, CancellationToken cancelamento = default);

    Task<ResultadoAdmin> AjustarCorAsync(string id, string corId, decimal delta, CancellationToken cancelamento = default);

    Task<ResultadoAdmin> AjustarVarianteAsync(string id, string varianteId, decimal delta, CancellationToken cancelamento = default);
}
