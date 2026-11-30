using Carter;
using CriaLab.Api.Autorizacao;
using CriaLab.Application.Admin;

namespace CriaLab.Api.Features.Admin;

public sealed class ModuloOrcamentosInternosAdmin : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var grupo = app.MapGrupoAdmin("/api/admin/orcamentos");
        grupo.MapGet("", async (IOrcamentosInternosAdmin orcamentos, CancellationToken cancelamento) =>
            Results.Ok(await orcamentos.ListarAsync(cancelamento)));
        grupo.MapPost("", async (IOrcamentosInternosAdmin orcamentos, CancellationToken cancelamento) =>
            Results.Ok(new { id = await orcamentos.CriarAsync(cancelamento) }));
        grupo.MapPost("/calcular", async (SalvarOrcamentoInterno pedido, IOrcamentosInternosAdmin orcamentos, CancellationToken cancelamento) =>
            Results.Ok(await orcamentos.CalcularAsync(pedido, cancelamento)));
        grupo.MapGet("/{id}", async (string id, IOrcamentosInternosAdmin orcamentos, CancellationToken cancelamento) =>
        {
            var detalhe = await orcamentos.ObterAsync(id, cancelamento);
            return detalhe is null ? Results.NotFound() : Results.Ok(detalhe);
        });
        grupo.MapPut("/{id}", SalvarAsync);
    }

    private static async Task<IResult> SalvarAsync(string id, SalvarOrcamentoInterno pedido, IOrcamentosInternosAdmin orcamentos, CancellationToken cancelamento)
    {
        var resultado = await orcamentos.SalvarAsync(id, pedido, cancelamento);
        return resultado switch
        {
            SalvarOrcamentoInternoResultado.Salvo => Results.NoContent(),
            SalvarOrcamentoInternoResultado.NomeVazio => Results.Json(
                new { erros = new[] { "Informe o nome." } },
                statusCode: StatusCodes.Status400BadRequest),
            _ => Results.NotFound()
        };
    }
}
