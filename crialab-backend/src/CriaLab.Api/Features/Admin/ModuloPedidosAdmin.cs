using Carter;
using CriaLab.Api.Autorizacao;
using CriaLab.Application.Admin;

namespace CriaLab.Api.Features.Admin;

public sealed class ModuloPedidosAdmin : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var grupo = app.MapGrupoAdmin("/api/admin/pedidos");
        grupo.MapGet("", async (IPedidosAdmin pedidos, CancellationToken cancelamento) =>
            Results.Ok(await pedidos.ListarAsync(cancelamento)));
        grupo.MapPost("/{id}/status", StatusAsync);
        grupo.MapPost("/{id}/nota", NotaAsync);
        grupo.MapPost("/orcamentos/{id}/responder", ResponderAsync);
    }

    private static async Task<IResult> StatusAsync(string id, StatusPedidoAdmin pedido, IPedidosAdmin pedidos, CancellationToken cancelamento)
    {
        var resultado = await pedidos.DefinirStatusAsync(id, pedido.Status, cancelamento);
        if (!resultado.Encontrado)
            return Results.NotFound();
        return resultado.Erros.Count == 0
            ? Results.NoContent()
            : Results.Json(new { erros = resultado.Erros }, statusCode: StatusCodes.Status400BadRequest);
    }

    private static async Task<IResult> NotaAsync(string id, NotaPedidoAdmin pedido, IPedidosAdmin pedidos, CancellationToken cancelamento)
    {
        var ok = await pedidos.GravarNotaAsync(id, pedido.Nota, cancelamento);
        return ok ? Results.NoContent() : Results.NotFound();
    }

    private static async Task<IResult> ResponderAsync(string id, ValorOrcamentoAdmin pedido, IPedidosAdmin pedidos, CancellationToken cancelamento)
    {
        var ok = await pedidos.ResponderOrcamentoAsync(id, pedido.Valor, cancelamento);
        return ok ? Results.NoContent() : Results.NotFound();
    }

    private sealed record StatusPedidoAdmin(string? Status);
    private sealed record ValorOrcamentoAdmin(decimal Valor);
    private sealed record NotaPedidoAdmin(string? Nota);
}
