using Carter;
using CriaLab.Api.Autorizacao;
using CriaLab.Application.Admin;
using CriaLab.Domain.Status;

namespace CriaLab.Api.Features.Admin;

public sealed class ModuloFinanceiroAdmin : ICarterModule
{
    public sealed record MetaPedido(string? Competencia, decimal Valor);

    public sealed record PrecoKwhPedido(decimal Preco);

    public sealed record FechamentoPedido(IReadOnlyList<LinhaEnergia>? Linhas);

    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var financeiro = app.MapGrupoAdmin("/api/admin/financeiro");
        financeiro.MapGet("", async ([AsParameters] FiltroFinanceiro filtro, IFinanceiroAdmin servico, CancellationToken cancelamento) =>
            Results.Ok(await servico.ObterAsync(filtro, cancelamento)));
        financeiro.MapGet("/csv", async ([AsParameters] FiltroFinanceiro filtro, IFinanceiroAdmin servico, CancellationToken cancelamento) =>
        {
            var arquivo = await servico.CsvAsync(filtro, cancelamento);
            return Results.File(arquivo.Bytes, "text/csv", arquivo.Nome);
        });
        financeiro.MapGet("/conciliacao", async (IFinanceiroAdmin servico, CancellationToken cancelamento) =>
            Results.Ok(await servico.ObterConciliacaoAsync(cancelamento)));
        financeiro.MapPost("/contas", (NovaConta pedido, IFinanceiroAdmin servico, CancellationToken cancelamento) =>
            servico.CriarContaAsync(pedido, cancelamento).ParaHttpAsync());
        financeiro.MapPost("/contas/{id}/baixar", (string id, IFinanceiroAdmin servico, CancellationToken cancelamento) =>
            servico.BaixarContaAsync(id, cancelamento).ParaHttpAsync());
        financeiro.MapPut("/meta", (MetaPedido pedido, IFinanceiroAdmin servico, CancellationToken cancelamento) =>
            servico.DefinirMetaAsync(pedido.Competencia ?? "", pedido.Valor, cancelamento).ParaHttpAsync());
        financeiro.MapPost("/balcao", (NovoLancamento pedido, IFinanceiroAdmin servico, CancellationToken cancelamento) =>
            servico.LancarAsync(pedido, OrigemLancamento.Balcao, cancelamento).ParaHttpAsync());
        financeiro.MapPost("/lancamentos", (NovoLancamento pedido, IFinanceiroAdmin servico, CancellationToken cancelamento) =>
            servico.LancarAsync(pedido, OrigemLancamento.Manual, cancelamento).ParaHttpAsync());
        financeiro.MapPost("/compras", (NovaCompra pedido, IFinanceiroAdmin servico, CancellationToken cancelamento) =>
            servico.ComprarAsync(pedido, cancelamento).ParaHttpAsync());
        financeiro.MapPost("/lancamentos/{id}/estornar", (string id, IFinanceiroAdmin servico, CancellationToken cancelamento) =>
            servico.EstornarAsync(id, cancelamento).ParaHttpAsync());

        var mes = app.MapGrupoAdmin("/api/admin/mes");
        mes.MapGet("", async ([AsParameters] FiltroFinanceiro filtro, IFinanceiroAdmin servico, CancellationToken cancelamento) =>
            Results.Ok(await servico.ObterMesAsync(filtro, cancelamento)));
        mes.MapPost("/lancamentos", (NovoLancamento pedido, IFinanceiroAdmin servico, CancellationToken cancelamento) =>
            servico.LancarAsync(pedido, OrigemLancamento.Caderno, cancelamento).ParaHttpAsync());

        var energia = app.MapGrupoAdmin("/api/admin/energia");
        energia.MapGet("", async (IEnergiaAdmin servico, CancellationToken cancelamento) => Results.Ok(await servico.ObterAsync(cancelamento)));
        energia.MapPut("/preco", (PrecoKwhPedido pedido, IEnergiaAdmin servico, CancellationToken cancelamento) =>
            servico.ConfirmarPrecoAsync(pedido.Preco, cancelamento).ParaHttpAsync());
        energia.MapPost("/fechar", (FechamentoPedido pedido, IEnergiaAdmin servico, CancellationToken cancelamento) =>
            servico.FecharAsync(pedido.Linhas, cancelamento).ParaHttpAsync());
    }
}
