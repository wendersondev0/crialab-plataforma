using Carter;
using CriaLab.Api.Autorizacao;
using CriaLab.Application.Admin;

namespace CriaLab.Api.Features.Admin;

public sealed class ModuloImpressaoAdmin : ICarterModule
{
    public sealed record StatusImpressaoPedido(string? Status);

    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var grupo = app.MapGrupoAdmin("/api/admin/impressao");
        grupo.MapGet("", async (string? maquina, string? status, string? q, IImpressaoAdmin impressao, CancellationToken cancelamento) =>
            Results.Ok(await impressao.ObterAsync(maquina, status, q, cancelamento)));
        grupo.MapPost("", (NovoTrabalho pedido, IImpressaoAdmin impressao, CancellationToken cancelamento) =>
            impressao.CriarAsync(pedido, cancelamento).ParaHttpAsync());
        grupo.MapPost("/{id}/status", (string id, StatusImpressaoPedido pedido, IImpressaoAdmin impressao, CancellationToken cancelamento) =>
            impressao.DefinirStatusAsync(id, pedido.Status, cancelamento).ParaHttpAsync());
        grupo.MapPost("/{id}/concluir", (string id, ConcluirImpressao pedido, IImpressaoAdmin impressao, CancellationToken cancelamento) =>
            impressao.ConcluirAsync(id, pedido, cancelamento).ParaHttpAsync());
        grupo.MapPost("/taxa-falha", (IImpressaoAdmin impressao, CancellationToken cancelamento) =>
            impressao.CopiarTaxaAsync(cancelamento).ParaHttpAsync());
        grupo.MapPost("/manutencao", (LancarManutencao pedido, IImpressaoAdmin impressao, CancellationToken cancelamento) =>
            impressao.LancarManutencaoAsync(pedido, cancelamento).ParaHttpAsync());
    }
}
