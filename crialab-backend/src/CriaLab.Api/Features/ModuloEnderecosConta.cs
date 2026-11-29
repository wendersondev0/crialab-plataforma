using System.Security.Claims;
using Carter;
using CriaLab.Application.Conta;

namespace CriaLab.Api.Features;

public sealed class ModuloEnderecosConta : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/conta/enderecos").RequireAuthorization();
        grupo.MapGet("", ListarAsync);
        grupo.MapPost("/", GuardarAsync);
        grupo.MapDelete("/{id}", RemoverAsync);
    }

    private static async Task<IResult> ListarAsync(IEnderecosConta enderecos, ClaimsPrincipal usuario, CancellationToken cancelamento)
    {
        var id = usuario.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(id))
            return Results.Json(new { erros = new[] { "Não autenticado." } }, statusCode: StatusCodes.Status401Unauthorized);

        var itens = await enderecos.ListarAsync(id, cancelamento);
        return Results.Ok(new { itens });
    }

    private static async Task<IResult> GuardarAsync(
        EnderecoPedido pedido,
        IEnderecosConta enderecos,
        ClaimsPrincipal usuario,
        CancellationToken cancelamento)
    {
        var id = usuario.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(id))
            return Results.Json(new { erros = new[] { "Não autenticado." } }, statusCode: StatusCodes.Status401Unauthorized);

        var erros = new List<string>();
        if (string.IsNullOrWhiteSpace(pedido.Linha))
            erros.Add("Informe o endereço completo.");
        if (string.IsNullOrWhiteSpace(pedido.Cep) || !pedido.Cep.Any(char.IsDigit))
            erros.Add("Informe o CEP.");
        if (erros.Count > 0)
            return Results.Json(new { erros }, statusCode: StatusCodes.Status400BadRequest);

        var item = await enderecos.GuardarAsync(id, pedido.Rotulo, pedido.Linha, pedido.Cep, cancelamento);
        return item is null
            ? Results.Json(new { erros = new[] { "Informe o endereço completo." } }, statusCode: StatusCodes.Status400BadRequest)
            : Results.Ok(item);
    }

    private static async Task<IResult> RemoverAsync(string id, IEnderecosConta enderecos, ClaimsPrincipal usuario, CancellationToken cancelamento)
    {
        var usuarioId = usuario.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(usuarioId))
            return Results.Json(new { erros = new[] { "Não autenticado." } }, statusCode: StatusCodes.Status401Unauthorized);

        var removeu = await enderecos.RemoverAsync(usuarioId, id, cancelamento);
        return removeu ? Results.NoContent() : Results.NotFound();
    }

    private sealed record EnderecoPedido(string? Rotulo, string? Linha, string? Cep);
}
