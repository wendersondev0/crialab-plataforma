using Carter;
using CriaLab.Api.Autorizacao;
using CriaLab.Application.Admin;

namespace CriaLab.Api.Features.Admin;

public sealed class ModuloPatrimonioAdmin : ICarterModule
{
    public sealed record StatusMaquinaPedido(string? Status);

    public sealed record AjustePedido(decimal Delta);

    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var grupo = app.MapGrupoAdmin("/api/admin/patrimonio");
        grupo.MapGet("", async (string? aba, string? q, IPatrimonioAdmin patrimonio, CancellationToken cancelamento) =>
            Results.Ok(await patrimonio.ObterAsync(aba, q, cancelamento)));
        grupo.MapPost("/maquinas/{id}/status", (string id, StatusMaquinaPedido pedido, IPatrimonioAdmin patrimonio, CancellationToken cancelamento) =>
            patrimonio.DefinirStatusAsync(id, pedido.Status, cancelamento).ParaHttpAsync());
        grupo.MapPost("/insumos/{id}/ajuste", (string id, AjustePedido pedido, IPatrimonioAdmin patrimonio, CancellationToken cancelamento) =>
            patrimonio.AjustarSaldoAsync(id, pedido.Delta, cancelamento).ParaHttpAsync());
        grupo.MapPost("/insumos/{id}/cores/{corId}/ajuste", (string id, string corId, AjustePedido pedido, IPatrimonioAdmin patrimonio, CancellationToken cancelamento) =>
            patrimonio.AjustarCorAsync(id, corId, pedido.Delta, cancelamento).ParaHttpAsync());
        grupo.MapPost("/insumos/{id}/variantes/{varianteId}/ajuste", (string id, string varianteId, AjustePedido pedido, IPatrimonioAdmin patrimonio, CancellationToken cancelamento) =>
            patrimonio.AjustarVarianteAsync(id, varianteId, pedido.Delta, cancelamento).ParaHttpAsync());
    }
}
