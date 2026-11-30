namespace CriaLab.Application.Admin;

public sealed record FiscalItem(
    string Id,
    string CriadoEm,
    string Forma,
    string Status,
    string NotaEstado,
    bool TemRecibo,
    bool Personalizado,
    string Endereco,
    decimal Total,
    IReadOnlyList<FiscalLinha> Itens);

public sealed record FiscalLinha(string Titulo, int Quantidade);

public sealed record FiscalLista(
    string Cnpj,
    int TotalPedidos,
    int ComRecibo,
    int Pendentes,
    int Revisadas,
    decimal TotalComRecibo,
    IReadOnlyList<string> Status,
    IReadOnlyList<FiscalItem> Itens);

public sealed record FiscalCsv(byte[] Bytes, string Nome);

public enum MarcarNotaFiscalResultado
{
    Atualizada,
    NaoEncontrado,
    SemRecibo
}

public interface IFiscalAdmin
{
    Task<FiscalLista> ListarAsync(string? q, string? status, string? doc, string? nota, string? ordem, CancellationToken cancelamento = default);

    Task<FiscalCsv> CsvAsync(string? q, string? status, string? doc, string? nota, string? ordem, CancellationToken cancelamento = default);

    Task<MarcarNotaFiscalResultado> MarcarNotaAsync(string id, string nota, CancellationToken cancelamento = default);
}
