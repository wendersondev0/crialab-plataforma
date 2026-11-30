namespace CriaLab.Application.Admin;

public sealed record OrcamentoInternoListaItem(
    string Id,
    string Nome,
    string Material,
    int Minutos,
    decimal PesoG,
    bool Enviado,
    decimal MargemSite);

public sealed record OrcamentoClienteListaItem(
    string Id,
    string Titulo,
    string Status,
    decimal? Valor,
    string CriadoEm,
    string Detalhes);

public sealed record OrcamentosAdminLista(
    IReadOnlyList<OrcamentoInternoListaItem> Internos,
    IReadOnlyList<OrcamentoClienteListaItem> Clientes);

public sealed record OrcamentoItemEdicao(string Nome, decimal Quantidade, decimal Preco);

public sealed record OrcamentoInternoEdicao(
    string Id,
    string Nome,
    string Material,
    int Minutos,
    decimal PesoG,
    decimal LixoG,
    decimal PrecoKg,
    decimal EnergiaPorMinuto,
    decimal Depreciacao,
    decimal Manutencao,
    decimal Servico,
    decimal TaxaFalha,
    decimal MargemSite,
    decimal DescontoPct,
    decimal FreteCanal,
    bool Enviado,
    IReadOnlyList<OrcamentoItemEdicao> Itens);

public sealed record SalvarOrcamentoInterno(
    string Nome,
    string Material,
    int Minutos,
    decimal PesoG,
    decimal LixoG,
    decimal PrecoKg,
    decimal EnergiaPorMinuto,
    decimal Depreciacao,
    decimal Manutencao,
    decimal Servico,
    decimal TaxaFalha,
    decimal MargemSite,
    decimal DescontoPct,
    decimal FreteCanal,
    bool Enviado,
    IReadOnlyList<OrcamentoItemEdicao> Itens);

public enum SalvarOrcamentoInternoResultado
{
    Salvo,
    NaoEncontrado,
    NomeVazio
}

public interface IOrcamentosInternosAdmin
{
    Task<OrcamentosAdminLista> ListarAsync(CancellationToken cancelamento = default);

    Task<string> CriarAsync(CancellationToken cancelamento = default);

    Task<OrcamentoInternoEdicao?> ObterAsync(string id, CancellationToken cancelamento = default);

    Task<SalvarOrcamentoInternoResultado> SalvarAsync(string id, SalvarOrcamentoInterno pedido, CancellationToken cancelamento = default);
}
