using Carter;
using CriaLab.Api.Autorizacao;
using CriaLab.Application.Admin;

namespace CriaLab.Api.Features.Admin;

public sealed class ModuloProdutoAdminEdicao : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var grupo = app.MapGrupoAdmin("/api/admin/produtos");
        grupo.MapGet("/rascunho", async (IProdutoAdminEdicao edicao, CancellationToken cancelamento) =>
            Results.Ok(await edicao.RascunhoAsync(cancelamento)));
        grupo.MapGet("/{id}", async (string id, IProdutoAdminEdicao edicao, CancellationToken cancelamento) =>
        {
            var produto = await edicao.ObterAsync(id, cancelamento);
            return produto is null ? Results.NotFound() : Results.Ok(produto);
        });
        grupo.MapPut("/{id}", SalvarAsync);
        grupo.MapDelete("/{id}/fotos/{fotoId:int}", RemoverFotoAsync);
    }

    private static async Task<IResult> SalvarAsync(string id, ProdutoAdminSalvar pedido, IProdutoAdminEdicao edicao, CancellationToken cancelamento)
    {
        if (string.IsNullOrWhiteSpace(id))
            return Results.Json(new { erros = new[] { "Informe o título." } }, statusCode: StatusCodes.Status400BadRequest);

        var ok = await edicao.SalvarAsync(id, pedido, cancelamento);
        return ok
            ? Results.NoContent()
            : Results.Json(new { erros = new[] { "Informe o título." } }, statusCode: StatusCodes.Status400BadRequest);
    }

    private static async Task<IResult> RemoverFotoAsync(string id, int fotoId, IProdutoAdminEdicao edicao, CancellationToken cancelamento)
    {
        var removeu = await edicao.RemoverFotoAsync(id, fotoId, cancelamento);
        return removeu ? Results.NoContent() : Results.NotFound();
    }
}
