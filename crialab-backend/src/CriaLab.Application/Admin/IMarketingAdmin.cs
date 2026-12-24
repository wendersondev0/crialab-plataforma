namespace CriaLab.Application.Admin;

public sealed record CupomAdmin(string Codigo, decimal Percentual, bool Ativo);

public sealed record ParceiroAdmin(string Id, string Nome, string Url, string Logo, bool PodeAparecer);

public sealed record MenuAjudaAdmin(string Id, string Texto);

public sealed record MarketingAdminResposta(
    CupomAdmin Cupom,
    IReadOnlyList<ParceiroAdmin> Parceiros,
    IReadOnlyList<MenuAjudaAdmin> Menus);

public sealed record SalvarParceiro(string? Nome, string? Url, string? Logo, bool PodeAparecer);

public interface IMarketingAdmin
{
    Task<MarketingAdminResposta> ObterAsync(CancellationToken cancelamento = default);

    Task<ResultadoAdmin> SalvarCupomAsync(CupomAdmin cupom, CancellationToken cancelamento = default);

    Task<ResultadoAdmin> SalvarParceiroAsync(string? id, SalvarParceiro parceiro, CancellationToken cancelamento = default);

    Task<ResultadoAdmin> AlternarParceiroAsync(string id, CancellationToken cancelamento = default);

    Task<ResultadoAdmin> RemoverParceiroAsync(string id, CancellationToken cancelamento = default);

    Task<ResultadoAdmin> SalvarAjudaAsync(string id, string? texto, CancellationToken cancelamento = default);
}
