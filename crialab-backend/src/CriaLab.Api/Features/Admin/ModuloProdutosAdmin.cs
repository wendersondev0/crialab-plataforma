using Carter;
using CriaLab.Api.Autorizacao;
using CriaLab.Application.Admin;

namespace CriaLab.Api.Features.Admin;

public sealed class ModuloProdutosAdmin : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var grupo = app.MapGrupoAdmin("/api/admin/produtos");
        grupo.MapGet("", ListarAsync);
        grupo.MapPost("/{id}/pausar", (string id, IProdutosAdmin produtos, CancellationToken cancelamento) =>
            SituacaoAsync(id, "pausado", produtos, cancelamento));
        grupo.MapPost("/{id}/publicar", (string id, IProdutosAdmin produtos, CancellationToken cancelamento) =>
            SituacaoAsync(id, "publicado", produtos, cancelamento));
        grupo.MapPost("/{id}/duplicar", DuplicarAsync);
        grupo.MapDelete("/{id}", ExcluirAsync);
    }

    private static async Task<IResult> ListarAsync(
        string? q,
        string? modalidade,
        string? situacao,
        string? ordem,
        bool? desc,
        IProdutosAdmin produtos,
        CancellationToken cancelamento)
    {
        return Results.Ok(await produtos.ListarAsync(q, modalidade, situacao, ordem, desc == true, cancelamento));
    }

    private static async Task<IResult> SituacaoAsync(string id, string situacao, IProdutosAdmin produtos, CancellationToken cancelamento)
    {
        var ok = await produtos.DefinirSituacaoAsync(id, situacao, cancelamento);
        return ok ? Results.NoContent() : Results.NotFound();
    }

    private static async Task<IResult> DuplicarAsync(string id, IProdutosAdmin produtos, CancellationToken cancelamento)
    {
        var novoId = await produtos.DuplicarAsync(id, cancelamento);
        return novoId is null ? Results.NotFound() : Results.Ok(new { id = novoId });
    }

    private static async Task<IResult> ExcluirAsync(string id, IProdutosAdmin produtos, CancellationToken cancelamento)
    {
        var resultado = await produtos.ExcluirAsync(id, cancelamento);
        if (resultado is null)
            return Results.NotFound();
        return resultado.Value
            ? Results.NoContent()
            : Results.Json(new { erros = new[] { "Não foi possível excluir esta peça." } }, statusCode: StatusCodes.Status409Conflict);
    }
}
