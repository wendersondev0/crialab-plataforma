using Carter;
using CriaLab.Api.Autorizacao;
using CriaLab.Application.Admin;
using CriaLab.Infrastructure.Seeding;

namespace CriaLab.Api.Features.Admin;

public sealed class ModuloSistemaAdmin : ICarterModule
{
    public sealed record TipoInsumoPedido(string? Nome);

    public sealed record ParametroPedido(decimal Preco, bool Travado);

    public sealed record MargemPedido(decimal Percentual, bool Ativo);

    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapGrupoAdmin().MapGet("/painel", async (ISistemaAdmin sistema, IHostEnvironment ambiente, CancellationToken cancelamento) =>
            Results.Ok(new { contagens = await sistema.ObterPainelAsync(cancelamento), podeRestaurar = ambiente.IsDevelopment() }));

        var grupo = app.MapGrupoAdmin("/api/admin/sistema");
        grupo.MapGet("", async (ISistemaAdmin sistema, IHostEnvironment ambiente, CancellationToken cancelamento) =>
            Results.Ok(new { dados = await sistema.ObterAsync(cancelamento), podeRestaurar = ambiente.IsDevelopment() }));
        grupo.MapPut("/loja", (LojaAdmin pedido, ISistemaAdmin sistema, CancellationToken cancelamento) =>
            sistema.SalvarLojaAsync(pedido, cancelamento).ParaHttpAsync());
        grupo.MapPut("/vendas", (VendasAdmin pedido, ISistemaAdmin sistema, CancellationToken cancelamento) =>
            sistema.SalvarVendasAsync(pedido, cancelamento).ParaHttpAsync());
        grupo.MapPut("/faixas", (List<FaixaCepAdmin> pedido, ISistemaAdmin sistema, CancellationToken cancelamento) =>
            sistema.SalvarFaixasAsync(pedido, cancelamento).ParaHttpAsync());
        grupo.MapGet("/cotar", async (string? cep, ISistemaAdmin sistema, CancellationToken cancelamento) =>
            Results.Ok(await sistema.CotarAsync(cep, cancelamento)));
        grupo.MapPost("/tipos-insumo", (TipoInsumoPedido pedido, ISistemaAdmin sistema, CancellationToken cancelamento) =>
            sistema.CriarTipoInsumoAsync(pedido.Nome, cancelamento).ParaHttpAsync());
        grupo.MapDelete("/tipos-insumo/{id:int}", (int id, ISistemaAdmin sistema, CancellationToken cancelamento) =>
            sistema.RemoverTipoInsumoAsync(id, cancelamento).ParaHttpAsync());
        grupo.MapPut("/parametros/{id}", (string id, ParametroPedido pedido, ISistemaAdmin sistema, CancellationToken cancelamento) =>
            sistema.SalvarParametroAsync(id, pedido.Preco, pedido.Travado, cancelamento).ParaHttpAsync());
        grupo.MapPut("/margens/{id}", (string id, MargemPedido pedido, ISistemaAdmin sistema, CancellationToken cancelamento) =>
            sistema.SalvarMargemAsync(id, pedido.Percentual, pedido.Ativo, cancelamento).ParaHttpAsync());
        grupo.MapPost("/restaurar", RestaurarAsync);
    }

    private static async Task<IResult> RestaurarAsync(IHostEnvironment ambiente, IServiceProvider servicos)
    {
        if (!ambiente.IsDevelopment())
            return Results.Json(new { erros = new[] { "Restauração só disponível em Development." } }, statusCode: StatusCodes.Status400BadRequest);
        await DbSeeder.RestaurarDemoAsync(servicos);
        return Results.NoContent();
    }
}
