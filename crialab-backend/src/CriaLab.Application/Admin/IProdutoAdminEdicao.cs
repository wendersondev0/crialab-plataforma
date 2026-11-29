namespace CriaLab.Application.Admin;

public sealed record OpcaoCadastro(string Id, string Nome);

public sealed record FotoAdmin(int Id, string Arquivo, string Legenda, int Ordem);

public sealed record OpcaoVariacaoAdmin(string Id, string Nome, string Hex);

public sealed record VariacaoAdmin(string Id, string Nome, string Tipo, IReadOnlyList<OpcaoVariacaoAdmin> Opcoes);

public sealed record EtapaAdmin(string Id, string Nome, string Tipo, decimal Acresce);

public sealed record ProdutoAdminFormulario(
    string Id,
    string Titulo,
    string Descricao,
    string CategoriaId,
    string ModalidadeId,
    string Situacao,
    decimal Preco,
    decimal PrecoComparativo,
    int Estoque,
    int Minimo,
    string Material,
    string Medidas,
    decimal Peso,
    int PrazoDias,
    bool Oferta,
    bool MaisVendido,
    bool Personalizavel,
    bool AVista,
    bool ComArquivo,
    string Sessao,
    string CriadoEm,
    int Vendas,
    IReadOnlyList<FotoAdmin> Fotos,
    IReadOnlyList<VariacaoAdmin> Variacoes,
    IReadOnlyList<EtapaAdmin> Etapas,
    IReadOnlyList<OpcaoCadastro> Categorias,
    IReadOnlyList<OpcaoCadastro> Modalidades);

public sealed record FotoLegendaAdmin(int Id, string? Legenda);

public sealed record ProdutoAdminSalvar(
    string? Titulo,
    string? Descricao,
    string? CategoriaId,
    string? ModalidadeId,
    string? Situacao,
    decimal Preco,
    decimal PrecoComparativo,
    int Estoque,
    int Minimo,
    string? Material,
    string? Medidas,
    decimal Peso,
    int PrazoDias,
    bool Oferta,
    bool MaisVendido,
    bool Personalizavel,
    bool AVista,
    bool ComArquivo,
    IReadOnlyList<FotoLegendaAdmin>? Fotos,
    IReadOnlyList<string>? NovasFotos,
    IReadOnlyList<VariacaoAdmin>? Variacoes,
    IReadOnlyList<EtapaAdmin>? Etapas);

public interface IProdutoAdminEdicao
{
    Task<ProdutoAdminFormulario> RascunhoAsync(CancellationToken cancelamento = default);

    Task<ProdutoAdminFormulario?> ObterAsync(string id, CancellationToken cancelamento = default);

    Task<bool> SalvarAsync(string id, ProdutoAdminSalvar pedido, CancellationToken cancelamento = default);

    Task<bool> RemoverFotoAsync(string produtoId, int fotoId, CancellationToken cancelamento = default);
}
