using Carter;
using CriaLab.Api.Autorizacao;
using CriaLab.Application.Admin;

namespace CriaLab.Api.Features.Admin;

public sealed class ModuloOrdensServicoAdmin : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var grupo = app.MapGrupoAdmin("/api/admin/os");
        grupo.MapGet("", async (IOrdensServicoAdmin ordens, CancellationToken cancelamento) =>
            Results.Ok(new { itens = await ordens.ListarAsync(cancelamento) }));
        grupo.MapGet("/{id}", async (string id, IOrdensServicoAdmin ordens, CancellationToken cancelamento) =>
        {
            var detalhe = await ordens.ObterAsync(id, cancelamento);
            return detalhe is null ? Results.NotFound() : Results.Ok(detalhe);
        });
        grupo.MapPost("/{id}/abrir", async (string id, IOrdensServicoAdmin ordens, CancellationToken cancelamento) =>
            await ordens.AbrirAsync(id, cancelamento) ? Results.NoContent() : Results.NotFound());
        grupo.MapPost("/{id}/concluir", async (string id, IOrdensServicoAdmin ordens, CancellationToken cancelamento) =>
            await ordens.ConcluirAsync(id, cancelamento) ? Results.NoContent() : Results.NotFound());
    }
}
