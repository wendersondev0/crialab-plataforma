using System.Diagnostics;
using Carter;
using CriaLab.Application.Features.Loja.ObterErro;

namespace CriaLab.Api.Features.Loja;

public sealed class ModuloErro : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/loja/erro", (HttpContext http, ObterErroHandler handler) =>
        {
            http.Response.Headers.CacheControl = "no-store";
            return Results.Ok(handler.Executar(Activity.Current?.Id, http.TraceIdentifier));
        });
    }
}
