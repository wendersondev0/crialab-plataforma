using System.Security.Claims;
using Carter;
using CriaLab.Application.Conta;

namespace CriaLab.Api.Features;

public sealed class ModuloPerguntasConta : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/conta/perguntas", ListarAsync).RequireAuthorization();
    }

    private static async Task<IResult> ListarAsync(string? filtro, IPerguntasConta perguntas, ClaimsPrincipal usuario, CancellationToken cancelamento)
    {
        var id = usuario.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(id))
            return Results.Json(new { erros = new[] { "Não autenticado." } }, statusCode: StatusCodes.Status401Unauthorized);

        return Results.Ok(await perguntas.ListarAsync(id, filtro, cancelamento));
    }
}
