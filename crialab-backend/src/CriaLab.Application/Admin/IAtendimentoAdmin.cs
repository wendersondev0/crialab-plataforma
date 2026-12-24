namespace CriaLab.Application.Admin;

public sealed record MensagemAdmin(string Id, string Tipo, string Nome, string Email, string Texto, string Status, DateTime CriadoEm);

public sealed record PerguntaAdmin(string Id, string ProdutoId, string Produto, string Autor, string Texto, string Resposta, DateTime CriadoEm);

public sealed record DepoimentoAdmin(string Id, string Autor, string Texto, bool PodeAparecer);

public sealed record SalvarDepoimento(string? Autor, string? Texto, bool PodeAparecer);

public sealed record AtendimentoAdminResposta(
    int TotalMensagens,
    int Abertas,
    int EmAtendimento,
    int PerguntasPendentes,
    IReadOnlyList<MensagemAdmin> Mensagens,
    IReadOnlyList<PerguntaAdmin> Perguntas,
    IReadOnlyList<DepoimentoAdmin> Depoimentos);

public interface IAtendimentoAdmin
{
    Task<AtendimentoAdminResposta> ObterAsync(string? status, string? busca, CancellationToken cancelamento = default);

    Task<ResultadoAdmin> DefinirStatusAsync(string id, string? status, CancellationToken cancelamento = default);

    Task<ResultadoAdmin> ResponderAsync(string id, string? resposta, CancellationToken cancelamento = default);

    Task<ResultadoAdmin> SalvarDepoimentoAsync(string? id, SalvarDepoimento depoimento, CancellationToken cancelamento = default);

    Task<ResultadoAdmin> AlternarDepoimentoAsync(string id, CancellationToken cancelamento = default);

    Task<ResultadoAdmin> RemoverDepoimentoAsync(string id, CancellationToken cancelamento = default);
}
