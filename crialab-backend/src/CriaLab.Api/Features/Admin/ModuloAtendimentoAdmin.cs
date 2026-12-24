using Carter;
using CriaLab.Api.Autorizacao;
using CriaLab.Application.Admin;

namespace CriaLab.Api.Features.Admin;

public sealed class ModuloAtendimentoAdmin : ICarterModule
{
    public sealed record StatusMensagemPedido(string? Status);

    public sealed record RespostaPedido(string? Resposta);

    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var grupo = app.MapGrupoAdmin("/api/admin/atendimento");
        grupo.MapGet("", async (string? status, string? q, IAtendimentoAdmin atendimento, CancellationToken cancelamento) =>
            Results.Ok(await atendimento.ObterAsync(status, q, cancelamento)));
        grupo.MapPost("/mensagens/{id}/status", (string id, StatusMensagemPedido pedido, IAtendimentoAdmin atendimento, CancellationToken cancelamento) =>
            atendimento.DefinirStatusAsync(id, pedido.Status, cancelamento).ParaHttpAsync());
        grupo.MapPost("/perguntas/{id}/responder", (string id, RespostaPedido pedido, IAtendimentoAdmin atendimento, CancellationToken cancelamento) =>
            atendimento.ResponderAsync(id, pedido.Resposta, cancelamento).ParaHttpAsync());
        grupo.MapPost("/depoimentos", (SalvarDepoimento depoimento, IAtendimentoAdmin atendimento, CancellationToken cancelamento) =>
            atendimento.SalvarDepoimentoAsync(null, depoimento, cancelamento).ParaHttpAsync());
        grupo.MapPut("/depoimentos/{id}", (string id, SalvarDepoimento depoimento, IAtendimentoAdmin atendimento, CancellationToken cancelamento) =>
            atendimento.SalvarDepoimentoAsync(id, depoimento, cancelamento).ParaHttpAsync());
        grupo.MapPost("/depoimentos/{id}/alternar", (string id, IAtendimentoAdmin atendimento, CancellationToken cancelamento) =>
            atendimento.AlternarDepoimentoAsync(id, cancelamento).ParaHttpAsync());
        grupo.MapDelete("/depoimentos/{id}", (string id, IAtendimentoAdmin atendimento, CancellationToken cancelamento) =>
            atendimento.RemoverDepoimentoAsync(id, cancelamento).ParaHttpAsync());
    }
}
