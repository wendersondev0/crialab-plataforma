using Carter;
using CriaLab.Application.Features.Catalogo.ObterSobre;

namespace CriaLab.Api.Features.Catalogo;

public sealed class ModuloSobre : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/loja/sobre", async (ObterSobreHandler handler) => Results.Ok(await handler.ExecutarAsync()));
    }
}
