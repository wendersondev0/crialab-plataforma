namespace CriaLab.Application.Conta;

public sealed record PerguntaConta(string Id, string ProdutoId, string Texto, string Resposta, DateTime CriadoEm);

public sealed record PerguntasContaResposta(
    int Total,
    int Aguardando,
    int Respondidas,
    string Filtro,
    IReadOnlyList<PerguntaConta> Perguntas);

public interface IPerguntasConta
{
    Task<PerguntasContaResposta> ListarAsync(string usuarioId, string? filtro, CancellationToken cancelamento = default);
}
