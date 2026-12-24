using Carter;
using CriaLab.Api.Autorizacao;
using CriaLab.Application.Admin;

namespace CriaLab.Api.Features.Admin;

public sealed class ModuloMarketingAdmin : ICarterModule
{
    public sealed record TextoAjuda(string? Texto);

    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var grupo = app.MapGrupoAdmin("/api/admin/marketing");
        grupo.MapGet("", async (IMarketingAdmin marketing, CancellationToken cancelamento) =>
            Results.Ok(await marketing.ObterAsync(cancelamento)));
        grupo.MapPut("/cupom", (CupomAdmin cupom, IMarketingAdmin marketing, CancellationToken cancelamento) =>
            marketing.SalvarCupomAsync(cupom, cancelamento).ParaHttpAsync());
        grupo.MapPost("/parceiros", (SalvarParceiro parceiro, IMarketingAdmin marketing, CancellationToken cancelamento) =>
            marketing.SalvarParceiroAsync(null, parceiro, cancelamento).ParaHttpAsync());
        grupo.MapPut("/parceiros/{id}", (string id, SalvarParceiro parceiro, IMarketingAdmin marketing, CancellationToken cancelamento) =>
            marketing.SalvarParceiroAsync(id, parceiro, cancelamento).ParaHttpAsync());
        grupo.MapPost("/parceiros/{id}/alternar", (string id, IMarketingAdmin marketing, CancellationToken cancelamento) =>
            marketing.AlternarParceiroAsync(id, cancelamento).ParaHttpAsync());
        grupo.MapDelete("/parceiros/{id}", (string id, IMarketingAdmin marketing, CancellationToken cancelamento) =>
            marketing.RemoverParceiroAsync(id, cancelamento).ParaHttpAsync());
        grupo.MapPut("/ajuda/{id}", (string id, TextoAjuda ajuda, IMarketingAdmin marketing, CancellationToken cancelamento) =>
            marketing.SalvarAjudaAsync(id, ajuda.Texto, cancelamento).ParaHttpAsync());
    }
}
