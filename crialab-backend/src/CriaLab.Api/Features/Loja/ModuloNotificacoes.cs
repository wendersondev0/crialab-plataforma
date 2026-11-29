using System.Security.Claims;
using Carter;
using CriaLab.Application.Features.Loja.ObterNotificacoes;

namespace CriaLab.Api.Features.Loja;

public sealed class ModuloNotificacoes : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/loja/notificacoes", async (ClaimsPrincipal usuario, ObterNotificacoesHandler handler) =>
            Results.Ok(await handler.ExecutarAsync(usuario.FindFirstValue(ClaimTypes.NameIdentifier))));
    }
}
