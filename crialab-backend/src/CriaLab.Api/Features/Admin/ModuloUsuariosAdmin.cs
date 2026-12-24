using System.Security.Claims;
using Carter;
using CriaLab.Api.Autorizacao;
using CriaLab.Application.Admin;

namespace CriaLab.Api.Features.Admin;

public sealed class ModuloUsuariosAdmin : ICarterModule
{
    public sealed record PapelPedido(string? Nome);

    public sealed record PapeisPedido(IReadOnlyList<string>? Papeis);

    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var grupo = app.MapGrupoAdmin("/api/admin/usuarios");
        grupo.MapGet("", async (string? q, ClaimsPrincipal eu, IUsuariosAdmin usuarios, CancellationToken cancelamento) =>
            Results.Ok(await usuarios.ListarAsync(q, IdDe(eu), cancelamento)));
        grupo.MapPost("", (SalvarUsuario pedido, IUsuariosAdmin usuarios) => usuarios.CriarAsync(pedido).ParaHttpAsync());
        grupo.MapPut("/{id}", (string id, SalvarUsuario pedido, IUsuariosAdmin usuarios) => usuarios.SalvarAsync(id, pedido).ParaHttpAsync());
        grupo.MapPost("/{id}/bloqueio", (string id, ClaimsPrincipal eu, IUsuariosAdmin usuarios) =>
            usuarios.AlternarBloqueioAsync(id, IdDe(eu)).ParaHttpAsync());
        grupo.MapDelete("/{id}", (string id, ClaimsPrincipal eu, IUsuariosAdmin usuarios, CancellationToken cancelamento) =>
            usuarios.ApagarAsync(id, IdDe(eu), cancelamento).ParaHttpAsync());
        grupo.MapPut("/{id}/papeis", (string id, PapeisPedido pedido, ClaimsPrincipal eu, IUsuariosAdmin usuarios) =>
            usuarios.DefinirPapeisAsync(id, pedido.Papeis, IdDe(eu)).ParaHttpAsync());

        var papeis = app.MapGrupoAdmin("/api/admin/papeis");
        papeis.MapPost("", (PapelPedido pedido, IUsuariosAdmin usuarios) => usuarios.CriarPapelAsync(pedido.Nome).ParaHttpAsync());
        papeis.MapDelete("/{nome}", (string nome, IUsuariosAdmin usuarios) => usuarios.ExcluirPapelAsync(nome).ParaHttpAsync());
    }

    private static string IdDe(ClaimsPrincipal eu) => eu.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
}
