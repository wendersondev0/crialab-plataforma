using Carter;
using CriaLab.Api.Autorizacao;
using CriaLab.Application.Admin;

namespace CriaLab.Api.Features.Admin;

public sealed class ModuloFiscalAdmin : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var grupo = app.MapGrupoAdmin("/api/admin/fiscal");
        grupo.MapGet("", async (string? q, string? status, string? doc, string? nota, string? ordem, IFiscalAdmin fiscal, CancellationToken cancelamento) =>
            Results.Ok(await fiscal.ListarAsync(q, status, doc, nota, ordem, cancelamento)));
        grupo.MapGet("/csv", async (string? q, string? status, string? doc, string? nota, string? ordem, IFiscalAdmin fiscal, CancellationToken cancelamento) =>
        {
            var arquivo = await fiscal.CsvAsync(q, status, doc, nota, ordem, cancelamento);
            return Results.File(arquivo.Bytes, "text/csv", arquivo.Nome);
        });
        grupo.MapPost("/{id}/nota", MarcarAsync);
    }

    private static async Task<IResult> MarcarAsync(string id, NotaFiscalPedido pedido, IFiscalAdmin fiscal, CancellationToken cancelamento)
    {
        var resultado = await fiscal.MarcarNotaAsync(id, pedido.Nota, cancelamento);
        return resultado switch
        {
            MarcarNotaFiscalResultado.Atualizada => Results.NoContent(),
            MarcarNotaFiscalResultado.SemRecibo => Results.Json(
                new { erros = new[] { "Recibo liberado após o pagamento." } },
                statusCode: StatusCodes.Status400BadRequest),
            _ => Results.NotFound()
        };
    }
}

public sealed record NotaFiscalPedido(string Nota);
