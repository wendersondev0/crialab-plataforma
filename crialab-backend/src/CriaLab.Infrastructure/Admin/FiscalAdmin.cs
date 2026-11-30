using System.Globalization;
using System.Text;
using CriaLab.Application.Admin;
using CriaLab.Domain.Entidades;
using Microsoft.EntityFrameworkCore;

namespace CriaLab.Infrastructure.Admin;

public sealed class FiscalAdmin(ContextoAplicacao db) : IFiscalAdmin
{
    public Task<FiscalLista> ListarAsync(string? q, string? status, string? doc, string? nota, string? ordem, CancellationToken cancelamento = default) =>
        MontarAsync(q, status, doc, nota, ordem, cancelamento);

    public async Task<FiscalCsv> CsvAsync(string? q, string? status, string? doc, string? nota, string? ordem, CancellationToken cancelamento = default)
    {
        var lista = await MontarAsync(q, status, doc, nota, ordem, cancelamento);
        var sb = new StringBuilder();
        sb.AppendLine("id;status;criado_em;total;nota;endereco;itens");
        foreach (var item in lista.Itens)
        {
            var itens = string.Join(" | ", item.Itens.Select(i => $"{i.Titulo} x{i.Quantidade}"));
            sb.AppendLine(string.Join(';',
                Csv(item.Id),
                Csv(item.Status),
                Csv(item.CriadoEm),
                item.Total.ToString("0.00", CultureInfo.InvariantCulture),
                Csv(item.NotaEstado),
                Csv(item.Endereco),
                Csv(itens)));
        }

        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return new FiscalCsv(bytes, $"fiscal-{DateTime.Now:yyyyMMdd-HHmm}.csv");
    }

    public async Task<MarcarNotaFiscalResultado> MarcarNotaAsync(string id, string nota, CancellationToken cancelamento = default)
    {
        var pedido = await db.Pedidos.FirstOrDefaultAsync(x => x.Id == id, cancelamento);
        if (pedido is null)
            return MarcarNotaFiscalResultado.NaoEncontrado;
        if (!TemRecibo(pedido))
            return MarcarNotaFiscalResultado.SemRecibo;

        pedido.Nota = nota == "revisada" ? "revisada" : "pendente";
        await db.SaveChangesAsync(cancelamento);
        return MarcarNotaFiscalResultado.Atualizada;
    }

    private async Task<FiscalLista> MontarAsync(string? q, string? status, string? doc, string? nota, string? ordem, CancellationToken cancelamento)
    {
        var identidade = await db.LojaIdentidades.AsNoTracking().FirstOrDefaultAsync(cancelamento);
        var todos = await db.Pedidos.AsNoTracking()
            .Include(x => x.Itens)
            .OrderByDescending(x => x.CriadoEm)
            .ToListAsync(cancelamento);
        var recibos = todos.Where(TemRecibo).ToList();
        var ordemEfetiva = ordem is "valor" or "id" ? ordem : "data";
        IEnumerable<Pedido> lista = todos;
        if (!string.IsNullOrWhiteSpace(status))
            lista = lista.Where(x => x.Status == status);
        if (doc == "recibo")
            lista = lista.Where(TemRecibo);
        if (doc == "sem-recibo")
            lista = lista.Where(x => !TemRecibo(x));
        if (!string.IsNullOrWhiteSpace(nota))
            lista = lista.Where(x => EstadoNota(x) == nota);
        if (!string.IsNullOrWhiteSpace(q))
        {
            var t = q.Trim().ToLowerInvariant();
            lista = lista.Where(x =>
                x.Id.ToLower().Contains(t) ||
                x.Status.ToLower().Contains(t) ||
                (x.Endereco ?? "").ToLower().Contains(t) ||
                x.Itens.Any(i => i.Titulo.ToLower().Contains(t)));
        }

        lista = ordemEfetiva switch
        {
            "valor" => lista.OrderByDescending(x => x.Total),
            "id" => lista.OrderBy(x => x.Id),
            _ => lista.OrderByDescending(x => x.CriadoEm)
        };

        return new FiscalLista(
            string.IsNullOrWhiteSpace(identidade?.Cnpj) ? "—" : identidade!.Cnpj,
            todos.Count,
            recibos.Count,
            recibos.Count(x => EstadoNota(x) == "pendente"),
            recibos.Count(x => EstadoNota(x) == "revisada"),
            recibos.Sum(x => x.Total),
            todos.Select(x => x.Status).Distinct().OrderBy(x => x).ToList(),
            lista.Select(Mapa).ToList());
    }

    private static FiscalItem Mapa(Pedido pedido) => new(
        pedido.Id,
        pedido.CriadoEm.ToLocalTime().ToString("yyyy-MM-dd HH:mm"),
        pedido.Forma,
        pedido.Status,
        EstadoNota(pedido),
        TemRecibo(pedido),
        pedido.Itens.Any(i => i.Tipo == "personalizado"),
        pedido.Endereco ?? "",
        pedido.Total,
        pedido.Itens.Select(i => new FiscalLinha(i.Titulo, i.Quantidade)).ToList());

    private static bool TemRecibo(Pedido pedido) =>
        pedido.Status is not ("aguardando pagamento" or "novo" or "cancelado");

    private static string EstadoNota(Pedido pedido)
    {
        if (!TemRecibo(pedido)) return "nao_aplicavel";
        return string.Equals(pedido.Nota, "revisada", StringComparison.OrdinalIgnoreCase) ? "revisada" : "pendente";
    }

    private static string Csv(string? valor)
    {
        var v = (valor ?? "").Replace("\"", "\"\"");
        return $"\"{v}\"";
    }
}
