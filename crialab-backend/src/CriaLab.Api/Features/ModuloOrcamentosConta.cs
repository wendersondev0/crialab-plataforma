using System.Security.Claims;
using Carter;
using CriaLab.Application.Conta;

namespace CriaLab.Api.Features;

public sealed class ModuloOrcamentosConta : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/conta/orcamentos").RequireAuthorization();
        grupo.MapGet("", ListarAsync);
        grupo.MapPost("/{id}/aceitar", AceitarAsync);
        grupo.MapPost("/{id}/recusar", RecusarAsync);
    }

    private static async Task<IResult> ListarAsync(string? filtro, IOrcamentosConta orcamentos, ClaimsPrincipal usuario, CancellationToken cancelamento)
    {
        var id = usuario.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(id))
            return Results.Json(new { erros = new[] { "Não autenticado." } }, statusCode: StatusCodes.Status401Unauthorized);

        return Results.Ok(await orcamentos.ListarAsync(id, filtro, cancelamento));
    }

    private static async Task<IResult> AceitarAsync(string id, IOrcamentosConta orcamentos, ClaimsPrincipal usuario, CancellationToken cancelamento)
    {
        var usuarioId = usuario.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(usuarioId))
            return Results.Json(new { erros = new[] { "Não autenticado." } }, statusCode: StatusCodes.Status401Unauthorized);

        var resultado = await orcamentos.AceitarAsync(usuarioId, id, cancelamento);
        if (!resultado.Encontrado)
            return Results.NotFound();
        if (resultado.Status is null)
            return Results.Json(new { erros = new[] { "Esse orçamento não pode ser aceito." } }, statusCode: StatusCodes.Status409Conflict);

        return Results.Ok(new { status = resultado.Status, pedidoId = resultado.PedidoId });
    }

    private static async Task<IResult> RecusarAsync(string id, IOrcamentosConta orcamentos, ClaimsPrincipal usuario, CancellationToken cancelamento)
    {
        var usuarioId = usuario.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(usuarioId))
            return Results.Json(new { erros = new[] { "Não autenticado." } }, statusCode: StatusCodes.Status401Unauthorized);

        var resultado = await orcamentos.RecusarAsync(usuarioId, id, cancelamento);
        if (!resultado.Encontrado)
            return Results.NotFound();
        if (resultado.Status is null)
            return Results.Json(new { erros = new[] { "Esse orçamento não pode ser recusado." } }, statusCode: StatusCodes.Status409Conflict);

        return Results.Ok(new { status = resultado.Status });
    }
}
