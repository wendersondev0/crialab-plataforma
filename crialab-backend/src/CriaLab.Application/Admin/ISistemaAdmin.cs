using CriaLab.Domain.Calculos;

namespace CriaLab.Application.Admin;

public sealed record LojaAdmin(
    string? Nome, string? Cnpj, string? Email, string? Telefone, string? Site, string? Endereco, string? Horario,
    string? Whatsapp, string? Instagram, string? Tiktok, string? Youtube, string? Shopee, string? MercadoLivre);

public sealed record VendasAdmin(
    decimal FreteGratisAPartir, decimal DescontoAVista, int Parcelas, decimal TaxaFalha, decimal FreteCanal, bool RepassarFrete);

public sealed record FaixaCepAdmin(
    int De, int Ate, decimal Pac, int PacDias, decimal Sedex, int SedexDias,
    bool EntregaLocal, decimal EntregaLocalPreco, int EntregaLocalDias, string? EntregaLocalDescricao);

public sealed record TipoInsumoAdmin(int Id, string Nome);

public sealed record ParametroCustoAdmin(string Id, string Nome, string Unidade, decimal Preco, bool Travado);

public sealed record MargemCanalAdmin(string Id, string Nome, decimal Percentual, bool Ativo);

public sealed record PublicavelAdmin(string Id, string Nome, bool PodeAparecer);

public sealed record SistemaResposta(
    LojaAdmin Loja, VendasAdmin Vendas, IReadOnlyList<FaixaCepAdmin> Faixas, IReadOnlyList<TipoInsumoAdmin> TiposInsumo,
    IReadOnlyList<ParametroCustoAdmin> Parametros, IReadOnlyList<MargemCanalAdmin> Margens,
    IReadOnlyList<PublicavelAdmin> Depoimentos, IReadOnlyList<PublicavelAdmin> Parceiros, IReadOnlyList<string> Avisos);

public sealed record CotacaoTeste(string? Erro, IReadOnlyList<FreteOpcao> Opcoes);

public sealed record PainelResposta(int ProntaEntrega, int SobDemanda, int Personalizados, int MensagensAbertas);

public interface ISistemaAdmin
{
    Task<PainelResposta> ObterPainelAsync(CancellationToken cancelamento = default);
    Task<SistemaResposta> ObterAsync(CancellationToken cancelamento = default);
    Task<ResultadoAdmin> SalvarLojaAsync(LojaAdmin pedido, CancellationToken cancelamento = default);
    Task<ResultadoAdmin> SalvarVendasAsync(VendasAdmin pedido, CancellationToken cancelamento = default);
    Task<ResultadoAdmin> SalvarFaixasAsync(IReadOnlyList<FaixaCepAdmin>? faixas, CancellationToken cancelamento = default);
    Task<CotacaoTeste> CotarAsync(string? cep, CancellationToken cancelamento = default);
    Task<ResultadoAdmin> CriarTipoInsumoAsync(string? nome, CancellationToken cancelamento = default);
    Task<ResultadoAdmin> RemoverTipoInsumoAsync(int id, CancellationToken cancelamento = default);
    Task<ResultadoAdmin> SalvarParametroAsync(string id, decimal preco, bool travado, CancellationToken cancelamento = default);
    Task<ResultadoAdmin> SalvarMargemAsync(string id, decimal percentual, bool ativo, CancellationToken cancelamento = default);
}
