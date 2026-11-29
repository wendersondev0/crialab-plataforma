using System.Security.Claims;
using Carter;
using CriaLab.Application.Comercio;

namespace CriaLab.Api.Features;

public sealed class ModuloFavoritosConta : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/conta/favoritos").RequireAuthorization();
        grupo.MapGet("", ListarAsync);
        grupo.MapPost("/mesclar", MesclarAsync);
        grupo.MapDelete("/{produtoId}", RemoverAsync);
    }

    private static async Task<IResult> ListarAsync(IFavoritosUsuario favoritos, ClaimsPrincipal usuario, CancellationToken cancelamento)
    {
        var id = usuario.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(id))
            return Results.Json(new { erros = new[] { "Não autenticado." } }, statusCode: StatusCodes.Status401Unauthorized);

        return Results.Ok(new { itens = await favoritos.ListarDaContaAsync(id, cancelamento) });
    }

    private static async Task<IResult> RemoverAsync(string produtoId, IFavoritosUsuario favoritos, ClaimsPrincipal usuario, CancellationToken cancelamento)
    {
        var id = usuario.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(id))
            return Results.Json(new { erros = new[] { "Não autenticado." } }, statusCode: StatusCodes.Status401Unauthorized);

        await favoritos.RemoverDaContaAsync(id, produtoId, cancelamento);
        return Results.NoContent();
    }

    private static async Task<IResult> MesclarAsync(
        MesclarPedido? pedido,
        IFavoritosUsuario favoritos,
        ClaimsPrincipal usuario,
        CancellationToken cancelamento)
    {
        var id = usuario.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(id))
            return Results.Json(new { erros = new[] { "Não autenticado." } }, statusCode: StatusCodes.Status401Unauthorized);

        await favoritos.MesclarAsync(id, pedido?.Ids, cancelamento);
        return Results.NoContent();
    }

    private sealed record MesclarPedido(IReadOnlyList<string>? Ids);
}
