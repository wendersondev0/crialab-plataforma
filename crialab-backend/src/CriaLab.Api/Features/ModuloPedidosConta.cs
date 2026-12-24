using System.Security.Claims;
using Carter;
using CriaLab.Application.Conta;

namespace CriaLab.Api.Features;

public sealed class ModuloPedidosConta : ICarterModule
{
    private const string ChaveSimulacao = "Pagamento:PermitirSimulacao";

    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/conta/pedidos").RequireAuthorization();
        grupo.MapGet("", ListarAsync);
        var simulacao = app.ServiceProvider.GetRequiredService<IConfiguration>().GetValue<bool>(ChaveSimulacao);
        grupo.MapGet("/opcoes", () => Results.Ok(new { simularPagamento = simulacao }));
        if (simulacao)
            grupo.MapPost("/{id}/pagar", (string id, IPedidosConta pedidos, ClaimsPrincipal usuario, CancellationToken cancelamento) =>
                AlterarAsync(id, "pagar", "Esse pedido não pode ser pago.", pedidos, usuario, cancelamento));
        grupo.MapPost("/{id}/cancelar", (string id, IPedidosConta pedidos, ClaimsPrincipal usuario, CancellationToken cancelamento) =>
            AlterarAsync(id, "cancelar", "Esse pedido não pode ser cancelado.", pedidos, usuario, cancelamento));
        grupo.MapPost("/{id}/devolver", (string id, IPedidosConta pedidos, ClaimsPrincipal usuario, CancellationToken cancelamento) =>
            AlterarAsync(id, "devolver", "Esse pedido não pode ser devolvido.", pedidos, usuario, cancelamento));
    }

    private static async Task<IResult> ListarAsync(string? filtro, IPedidosConta pedidos, ClaimsPrincipal usuario, CancellationToken cancelamento)
    {
        var id = usuario.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(id))
            return Results.Json(new { erros = new[] { "Não autenticado." } }, statusCode: StatusCodes.Status401Unauthorized);

        return Results.Ok(await pedidos.ListarAsync(id, filtro, cancelamento));
    }

    private static async Task<IResult> AlterarAsync(
        string id,
        string acao,
        string recusa,
        IPedidosConta pedidos,
        ClaimsPrincipal usuario,
        CancellationToken cancelamento)
    {
        var usuarioId = usuario.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(usuarioId))
            return Results.Json(new { erros = new[] { "Não autenticado." } }, statusCode: StatusCodes.Status401Unauthorized);

        var resultado = await pedidos.AlterarAsync(usuarioId, id, acao, cancelamento);
        if (!resultado.Encontrado)
            return Results.NotFound();
        if (resultado.Status is null)
            return Results.Json(new { erros = new[] { recusa } }, statusCode: StatusCodes.Status409Conflict);

        return Results.Ok(new { status = resultado.Status });
    }
}
